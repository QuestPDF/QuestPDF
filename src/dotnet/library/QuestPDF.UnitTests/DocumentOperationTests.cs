using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

/// <summary>
/// This test suite focuses on executing various QPDF operations.
/// Each test checks the primary effect of the operation using the qpdf JSON representation of the output document.
/// </summary>
public class DocumentOperationTests
{
    [Test]
    public void TakePages()
    {
        GenerateSampleDocument("take-input.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("take-input.pdf")
            .TakePages("2-5")
            .Save("operation-take.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-take.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
    }
    
    [Test]
    public void MergeTest()
    {
        GenerateSampleDocument("merge-first.pdf", Colors.Red.Medium, 3);
        GenerateSampleDocument("merge-second.pdf", Colors.Green.Medium, 5);
        GenerateSampleDocument("merge-third.pdf", Colors.Blue.Medium, 7);
        
        DocumentOperation
            .LoadFile("merge-first.pdf")
            .MergeFile("merge-second.pdf")
            .MergeFile("merge-third.pdf")
            .Save("operation-merged.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-merged.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5 + 7));
    }
    
    [Test]
    public void OverlayTest()
    {
        GenerateSampleDocument("overlay-main.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("overlay-watermark.pdf", Colors.Green.Medium, 5);
        
        DocumentOperation
            .LoadFile("overlay-main.pdf")
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "overlay-watermark.pdf"
            })
            .Save("operation-overlay.pdf");

        AssertPagesContainWatermark("operation-overlay.pdf", expectedPageCount: 10, watermarkedPageCount: 5);
    }
    
    [Test]
    public void UnderlayTest()
    {
        GenerateSampleDocument("underlay-main.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("underlay-watermark.pdf", Colors.Green.Medium, 5);
        
        DocumentOperation
            .LoadFile("underlay-main.pdf")
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "underlay-watermark.pdf",
            })
            .Save("operation-underlay.pdf");

        AssertPagesContainWatermark("operation-underlay.pdf", expectedPageCount: 10, watermarkedPageCount: 5);
    }

    /// <summary>
    /// The sample documents do not use any XObjects on their own,
    /// while qpdf draws the overlay / underlay content as a form XObject on the target pages.
    /// The watermark pages are applied in sequence, so once they are exhausted,
    /// the remaining output pages stay unchanged.
    /// </summary>
    private static void AssertPagesContainWatermark(string filePath, int expectedPageCount, int watermarkedPageCount)
    {
        AssertPagesContainWatermark(File.ReadAllBytes(filePath), expectedPageCount, watermarkedPageCount);
    }

    private static void AssertPagesContainWatermark(byte[] document, int expectedPageCount, int watermarkedPageCount)
    {
        using var inspector = PdfInspector.Load(document);

        var pages = inspector.Pages.ToList();
        Assert.That(pages, Has.Count.EqualTo(expectedPageCount));

        foreach (var (page, pageIndex) in pages.Select((page, pageIndex) => (page, pageIndex)))
        {
            var resources = inspector.Resolve(page.GetProperty("/Resources"));
            Assert.That(resources.TryGetProperty("/XObject", out _), Is.EqualTo(pageIndex < watermarkedPageCount));
        }
    }

    [Test]
    public void AttachmentTest()
    {
        GenerateSampleDocument("attachment-main.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("attachment-file.pdf", Colors.Green.Medium, 5);
        
        DocumentOperation
            .LoadFile("attachment-main.pdf")
            .AddAttachment(new DocumentOperation.DocumentAttachment
            {
                FilePath = "attachment-file.pdf"
            })
            .Save("operation-attachment.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-attachment.pdf"));
        Assert.That(inspector.Root.GetProperty("attachments").TryGetProperty("attachment-file.pdf", out _), Is.True);
    }
    
    [Test]
    public void NonAsciiCharactersAreSupported()
    {
        const string inputFileName = "Hallå där 🎉.pdf";
        const string outputFileName = "operation-non-ascii-🎯.pdf";
        const string userPassword = "zażółć gęślą jaźń";
        const string ownerPassword = "ελληνικά";
        const string attachmentFileName = "你好.pdf";
        const string attachmentKey = "Привет 🔑";

        GenerateSampleDocument(inputFileName, Colors.Red.Medium, 10);
        GenerateSampleDocument(attachmentFileName, Colors.Red.Medium, 10);

        DocumentOperation
            .LoadFile(inputFileName)
            .TakePages("2-5")
            .Encrypt(new DocumentOperation.Encryption128Bit()
            {
                UserPassword = userPassword,
                OwnerPassword = ownerPassword
            })
            .AddAttachment(new DocumentOperation.DocumentAttachment()
            {
                Key = attachmentKey,
                FilePath = attachmentFileName,
                AttachmentName = "こんにちは 안녕"
            })
            .Save(outputFileName);

        using var inspector = PdfInspector.Load(File.ReadAllBytes(outputFileName), userPassword);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
        
        var attachment = inspector.Root.GetProperty("attachments").GetProperty(attachmentKey);
        Assert.That(attachment.GetProperty("preferredname").GetString(), Is.EqualTo("こんにちは 안녕"));
    }

    [Test]
    public void Encrypt40Test()
    {
        GenerateSampleDocument("encrypt40-input.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("encrypt40-input.pdf")
            .Encrypt(new DocumentOperation.Encryption40Bit()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("operation-encrypt40.pdf");

        AssertEncryptionRevision("operation-encrypt40.pdf", expectedRevision: 2);
    }
    
    [Test]
    public void Encrypt128Test()
    {
        GenerateSampleDocument("encrypt128-input.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("encrypt128-input.pdf")
            .Encrypt(new DocumentOperation.Encryption128Bit()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("operation-encrypt128.pdf");

        AssertEncryptionRevision("operation-encrypt128.pdf", expectedRevision: 4);
    }
    
    [Test]
    public void Encrypt256Test()
    {
        GenerateSampleDocument("encrypt256-input.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("encrypt256-input.pdf")
            .Encrypt(new DocumentOperation.Encryption256Bit()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("operation-encrypt256.pdf");

        AssertEncryptionRevision("operation-encrypt256.pdf", expectedRevision: 6);
    }

    /// <summary>
    /// Checks that the document is encrypted using the expected standard security handler revision:
    /// 2 for 40-bit RC4, 4 for 128-bit AES, 6 for 256-bit AES.
    /// </summary>
    private static void AssertEncryptionRevision(string filePath, int expectedRevision)
    {
        using var inspector = PdfInspector.Load(File.ReadAllBytes(filePath), password: "user_password");

        var encrypt = inspector.Root.GetProperty("encrypt");
        Assert.That(encrypt.GetProperty("encrypted").GetBoolean(), Is.True);
        Assert.That(encrypt.GetProperty("parameters").GetProperty("R").GetInt32(), Is.EqualTo(expectedRevision));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Encrypt40AllowModificationTest(bool allowModification)
    {
        GenerateSampleDocument("encrypt40-modify-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt40-modify-{allowModification}.pdf";

        DocumentOperation
            .LoadFile("encrypt40-modify-input.pdf")
            .Encrypt(new DocumentOperation.Encryption40Bit()
            {
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowModification = allowModification
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "modifyother"), Is.EqualTo(allowModification));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Encrypt40AllowPrintingTest(bool allowPrinting)
    {
        GenerateSampleDocument("encrypt40-print-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt40-print-{allowPrinting}.pdf";

        DocumentOperation
            .LoadFile("encrypt40-print-input.pdf")
            .Encrypt(new DocumentOperation.Encryption40Bit()
            {
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowPrinting = allowPrinting
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "printhigh"), Is.EqualTo(allowPrinting));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Encrypt128AllowModificationTest(bool allowModification)
    {
        GenerateSampleDocument("encrypt128-modify-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt128-modify-{allowModification}.pdf";

        DocumentOperation
            .LoadFile("encrypt128-modify-input.pdf")
            .Encrypt(new DocumentOperation.Encryption128Bit()
            {
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowModification = allowModification
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "modifyother"), Is.EqualTo(allowModification));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Encrypt256AllowModificationTest(bool allowModification)
    {
        GenerateSampleDocument("encrypt256-modify-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt256-modify-{allowModification}.pdf";

        DocumentOperation
            .LoadFile("encrypt256-modify-input.pdf")
            .Encrypt(new DocumentOperation.Encryption256Bit()
            {
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowModification = allowModification
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "modifyother"), Is.EqualTo(allowModification));
    }

    [TestCase(40)]
    [TestCase(128)]
    [TestCase(256)]
    public void EncryptWithoutUserPasswordTest(int encryptionLevel)
    {
        GenerateSampleDocument("encrypt-no-user-password-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt{encryptionLevel}-no-user-password.pdf";

        var operation = DocumentOperation.LoadFile("encrypt-no-user-password-input.pdf");

        operation = encryptionLevel switch
        {
            40 => operation.Encrypt(new DocumentOperation.Encryption40Bit { OwnerPassword = "owner_password" }),
            128 => operation.Encrypt(new DocumentOperation.Encryption128Bit { OwnerPassword = "owner_password" }),
            256 => operation.Encrypt(new DocumentOperation.Encryption256Bit { OwnerPassword = "owner_password" }),
            _ => throw new ArgumentOutOfRangeException(nameof(encryptionLevel))
        };

        operation.Save(outputPath);

        // the output document should be encrypted, yet possible to open without providing any password
        using var inspector = PdfInspector.Load(File.ReadAllBytes(outputPath));
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    /// <summary>
    /// Reads the effective encryption permission as reported by qpdf,
    /// e.g. "modifyother" for the "modify contents" permission, or "printhigh" for printing.
    /// </summary>
    private static bool ReadEncryptionCapability(string filePath, string capability)
    {
        using var inspector = PdfInspector.Load(File.ReadAllBytes(filePath));

        return inspector.Root
            .GetProperty("encrypt")
            .GetProperty("capabilities")
            .GetProperty(capability)
            .GetBoolean();
    }

    [Test]
    public void LinearizeTest()
    {
        GenerateSampleDocument("linearize-input.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("linearize-input.pdf")
            .Linearize()
            .Save("operation-linearize.pdf");

        // the linearization dictionary is always located at the beginning of the file
        var fileHeader = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes("operation-linearize.pdf"), 0, 1024);
        Assert.That(fileHeader, Does.Contain("/Linearized"));
    }
    
    [Test]
    public void DecryptTest()
    {
        GenerateSampleDocument("decrypt-input-not-encrypted.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("decrypt-input-not-encrypted.pdf")
            .Encrypt(new DocumentOperation.Encryption256Bit()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("decrypt-input-encrypted.pdf");
        
        DocumentOperation
            .LoadFile("decrypt-input-encrypted.pdf", "owner_password")
            .Decrypt()
            .Save("operation-decrypt.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-decrypt.pdf"));
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
    }
    
    [Test]
    public void RemoveRestrictionsTest()
    {
        GenerateSampleDocument("remove-restrictions-input-not-encrypted.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("remove-restrictions-input-not-encrypted.pdf")
            .Encrypt(new DocumentOperation.Encryption256Bit()
            {
                UserPassword = string.Empty,
                OwnerPassword = "owner_password",
                AllowPrinting = false,
                AllowContentExtraction = false
            })
            .Save("remove-restrictions-input-encrypted.pdf");
        
        DocumentOperation
            .LoadFile("remove-restrictions-input-encrypted.pdf", "owner_password")
            .RemoveRestrictions()
            .Save("operation-remove-restrictions.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-remove-restrictions.pdf"));
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
    }
    
    [Test]
    public void LoadEncryptedWithIncorrectPasswordTest()
    {
        GenerateSampleDocument("load-encrypted-input-not-encrypted.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .LoadFile("load-encrypted-input-not-encrypted.pdf")
            .Encrypt(new DocumentOperation.Encryption256Bit()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("load-encrypted-input-encrypted.pdf");
        
        Assert.Catch(() =>
        {
            DocumentOperation
                .LoadFile("load-encrypted-input-encrypted.pdf", "wrong_password")
                .Save("operation-load-encrypted.pdf");
        });
    }
    
    [Test]
    public void ExtendMetadataTest()
    {
        GenerateSampleDocument("extend-metadata-input.pdf", Colors.Red.Medium, 10);
        
        // requires PDF/A-3b
        DocumentOperation
            .LoadFile("extend-metadata-input.pdf")
            .ExtendMetadata("<rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\" rdf:about=\"\"></rdf:Description>")
            .Save("operation-extend-metadata.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-extend-metadata.pdf"));

        var catalog = inspector.Resolve(inspector.Trailer.GetProperty("/Root"));
        var metadata = inspector.GetStreamText(catalog.GetProperty("/Metadata"));
        Assert.That(metadata, Does.Contain("http://purl.org/dc/elements/1.1/"));
    }

    [Test]
    public void SaveOverInputFileTest()
    {
        var directory = CreateEmptyDirectory("save-over-input");
        var filePath = Path.Combine(directory, "document.pdf");
        GenerateSampleDocument(filePath, Colors.Red.Medium, 10);

        DocumentOperation
            .LoadFile(filePath)
            .TakePages("2-5")
            .Save(filePath);

        using var inspector = PdfInspector.Load(File.ReadAllBytes(filePath));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
        Assert.That(Directory.GetFiles(directory), Is.EqualTo(new[] { filePath }));
    }

    [Test]
    public void FailedSaveKeepsExistingFileTest()
    {
        var directory = CreateEmptyDirectory("failed-save");
        var filePath = Path.Combine(directory, "document.pdf");
        var existingContent = GenerateSampleDocument(Colors.Red.Medium, 10);
        File.WriteAllBytes(filePath, existingContent);

        var operation = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Green.Medium, 5))
            .MergeFile("this is not a PDF file"u8.ToArray());

        Assert.Catch(() => operation.Save(filePath));
        Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(existingContent));
        Assert.That(Directory.GetFiles(directory), Is.EqualTo(new[] { filePath }));
    }

    private static string CreateEmptyDirectory(string name)
    {
        var path = Path.GetFullPath(name);

        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);

        Directory.CreateDirectory(path);
        return path;
    }

    #region In-Memory Processing

    [Test]
    public void LoadFromMemoryAndSaveToMemoryTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);

        var operation = DocumentOperation
            .LoadFile(input)
            .TakePages("2-5");

        // the operation can be saved more than once
        foreach (var output in new[] { operation.Save(), operation.Save() })
        {
            using var inspector = PdfInspector.Load(output);
            Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
        }
    }

    [Test]
    public void MergeFromMemoryTest()
    {
        var first = GenerateSampleDocument(Colors.Red.Medium, 3);
        var second = GenerateSampleDocument(Colors.Green.Medium, 5);
        GenerateSampleDocument("merge-memory-third.pdf", Colors.Blue.Medium, 7);

        // memory and file inputs can be mixed, and the same content can be used twice
        var output = DocumentOperation
            .LoadFile(first)
            .MergeFile(second)
            .MergeFile("merge-memory-third.pdf")
            .MergeFile(first, "1")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5 + 7 + 1));
    }

    [Test]
    public void LargeOutputToMemoryTest()
    {
        // the output spans many of the 64 KiB chunks that qpdf passes on
        var input = GenerateSampleDocument(Colors.Red.Medium, 50);
        var operation = DocumentOperation.LoadFile(input);

        foreach (var _ in Enumerable.Range(0, 20))
            operation.MergeFile(input);

        var output = operation.Save();
        Assert.That(output.Length, Is.GreaterThan(4 * 64 * 1024));

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(50 * 21));
    }

    [Test]
    public void OverlayFromMemoryTest()
    {
        var main = GenerateSampleDocument(Colors.Red.Medium, 10);
        var watermark = GenerateSampleDocument(Colors.Green.Medium, 5);

        var output = DocumentOperation
            .LoadFile(main)
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = watermark
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 10, watermarkedPageCount: 5);
    }

    [Test]
    public void UnderlayFromMemoryTest()
    {
        var main = GenerateSampleDocument(Colors.Red.Medium, 10);
        var watermark = GenerateSampleDocument(Colors.Green.Medium, 5);

        var output = DocumentOperation
            .LoadFile(main)
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = watermark
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 10, watermarkedPageCount: 5);
    }

    [Test]
    public void LayerRequiresEitherFilePathOrFileContentTest()
    {
        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Throws<ArgumentException>(() => operation.OverlayFile(new DocumentOperation.LayerConfiguration()));

        Assert.Throws<ArgumentException>(() => operation.OverlayFile(new DocumentOperation.LayerConfiguration
        {
            FilePath = "overlay.pdf",
            FileContent = [1, 2, 3]
        }));
    }

    [Test]
    public void AttachmentFromMemoryTest()
    {
        var main = GenerateSampleDocument(Colors.Red.Medium, 10);
        var content = Encoding.UTF8.GetBytes("<invoice>created in memory</invoice>");

        var output = DocumentOperation
            .LoadFile(main)
            .AddAttachment(new DocumentOperation.DocumentAttachment
            {
                FileContent = content,
                AttachmentName = "invoice.xml",
                Relationship = DocumentOperation.DocumentAttachmentRelationship.Data
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        // the key defaults to the attachment name, not the internal buffer name
        var attachment = inspector.Root.GetProperty("attachments").GetProperty("invoice.xml");
        Assert.That(attachment.GetProperty("preferredname").GetString(), Is.EqualTo("invoice.xml"));
        Assert.That(inspector.GetStreamData(attachment.GetProperty("preferredcontents")), Is.EqualTo(content));
    }

    [Test]
    public void AttachmentFromMemoryRequiresNameTest()
    {
        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Throws<ArgumentException>(() => operation.AddAttachment(new DocumentOperation.DocumentAttachment
        {
            FileContent = [1, 2, 3]
        }));

        Assert.Throws<ArgumentException>(() => operation.AddAttachment(new DocumentOperation.DocumentAttachment
        {
            FilePath = "attachment.pdf",
            FileContent = [1, 2, 3],
            AttachmentName = "attachment.pdf"
        }));
    }

    [Test]
    public void SaveToStreamTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);
        byte[] prefix = [1, 2, 3];

        using var stream = new MemoryStream();
        stream.Write(prefix);

        DocumentOperation
            .LoadFile(input)
            .TakePages("1-3")
            .Save(stream);

        // the output is written at the current position, and the stream stays open
        Assert.That(stream.CanWrite, Is.True);

        var written = stream.ToArray();
        Assert.That(written.Take(prefix.Length), Is.EqualTo(prefix));

        using var inspector = PdfInspector.Load(written.Skip(prefix.Length).ToArray());
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3));
    }

    [Test]
    public void SaveToFailingStreamTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);
        var operation = DocumentOperation.LoadFile(input);

        // the stream's exception reaches the caller instead of crashing the native code
        var exception = Assert.Throws<IOException>(() => operation.Save(new FailingStream()));
        Assert.That(exception!.Message, Is.EqualTo(FailingStream.ErrorMessage));

        // the operation remains usable
        using var inspector = PdfInspector.Load(operation.Save());
        Assert.That(inspector.Pages.Count(), Is.EqualTo(10));
    }

    private sealed class FailingStream : Stream
    {
        public const string ErrorMessage = "The stream refused the data.";

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Write(byte[] buffer, int offset, int count) => throw new IOException(ErrorMessage);
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }

    [Test]
    public void EncryptedInputFromMemoryTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);

        var encrypted = DocumentOperation
            .LoadFile(input)
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        var decrypted = DocumentOperation
            .LoadFile(encrypted, "owner_password")
            .Decrypt()
            .Save();

        using var inspector = PdfInspector.Load(decrypted);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);

        Assert.Catch(() => DocumentOperation.LoadFile(encrypted, "wrong_password").Save());
    }

    [Test]
    public void LinearizeToMemoryTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);

        var output = DocumentOperation
            .LoadFile(input)
            .Linearize()
            .Save();

        // the linearization dictionary is always located at the beginning of the file
        var fileHeader = Encoding.Latin1.GetString(output, 0, 1024);
        Assert.That(fileHeader, Does.Contain("/Linearized"));
    }

    [Test]
    public void ExtendMetadataInMemoryTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);

        // requires PDF/A-3b
        var output = DocumentOperation
            .LoadFile(input)
            .ExtendMetadata("<rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\" rdf:about=\"\"></rdf:Description>")
            .Save();

        using var inspector = PdfInspector.Load(output);

        var catalog = inspector.Resolve(inspector.Trailer.GetProperty("/Root"));
        var metadata = inspector.GetStreamText(catalog.GetProperty("/Metadata"));
        Assert.That(metadata, Does.Contain("http://purl.org/dc/elements/1.1/"));
    }

    #endregion

    private void GenerateSampleDocument(string filePath, Color color, int length)
    {
        File.WriteAllBytes(filePath, GenerateSampleDocument(color, length));
    }

    private static byte[] GenerateSampleDocument(Color color, int length)
    {
        return Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.PageColor(Colors.Transparent);
                    
                    page.Content().Column(column =>
                    {
                        foreach (var i in Enumerable.Range(1, length))
                        {
                            if (i != 1)
                                column.Item().PageBreak();
                            
                            var width = Random.Shared.Next(100, 200);
                            var height = Random.Shared.Next(100, 200);
                            
                            var horizontalTranslation = Random.Shared.Next(0, (int)PageSizes.A4.Width - width);
                            var verticalTranslation = Random.Shared.Next(0, (int)PageSizes.A4.Height - height);
                            
                            column.Item()
                                .OffsetX(horizontalTranslation)
                                .OffsetY(verticalTranslation)
                                .Width(width)
                                .Height(height)
                                .Background(color.WithAlpha(64))
                                .AlignCenter()
                                .AlignMiddle()
                                .Text($"Page {i}")
                                .FontColor(color)
                                .Bold()
                                .FontSize(16);
                        }
                    });
                });
            })
            .WithSettings(new DocumentSettings
            {
                PDFA_Conformance = PDFA_Conformance.PDFA_3B
            })
            .GeneratePdf();
    }
} 