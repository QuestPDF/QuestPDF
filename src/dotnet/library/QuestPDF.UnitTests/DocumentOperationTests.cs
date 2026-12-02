using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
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
    public void MergeSelectedPagesTest()
    {
        GenerateSampleDocument("merge-pages-first.pdf", Colors.Red.Medium, 3);
        GenerateSampleDocument("merge-pages-second.pdf", Colors.Green.Medium, 5);

        DocumentOperation
            .LoadFile("merge-pages-first.pdf")
            .MergeFile("merge-pages-second.pdf", "2-3")
            .Save("operation-merged-pages.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-merged-pages.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 2));
    }

    [Test]
    public void MergeEncryptedFileTest()
    {
        GenerateSampleDocument("merge-encrypted-first.pdf", Colors.Red.Medium, 3);
        GenerateSampleDocument("merge-encrypted-second-input.pdf", Colors.Green.Medium, 5);

        DocumentOperation
            .LoadFile("merge-encrypted-second-input.pdf")
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("merge-encrypted-second.pdf");

        DocumentOperation
            .LoadFile("merge-encrypted-first.pdf")
            .MergeFile("merge-encrypted-second.pdf", password: "user_password")
            .Save("operation-merged-encrypted.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-merged-encrypted.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5));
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

        AssertPagesContainWatermark("operation-overlay.pdf", expectedPageCount: 10, watermarkedPageCount: 10);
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

        AssertPagesContainWatermark("operation-underlay.pdf", expectedPageCount: 10, watermarkedPageCount: 10);
    }

    /// <summary>
    /// The sample documents do not use any XObjects on their own,
    /// while qpdf draws the overlay / underlay content as a form XObject on the target pages.
    /// The first pages of the output, up to the watermarked page count, are expected to have the watermark.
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

    /// <summary>
    /// The watermark pages use different sizes, so the size of the drawn watermark shows which page is applied.
    /// </summary>
    [Test]
    public void LastLayerPageRepeatsByDefaultTest()
    {
        var watermark = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A4))
            .MergeFile(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 5))
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = watermark
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A4Width, A4Width, A5Width, A5Width, A5Width }));
    }

    /// <summary>
    /// When only the repeated pages are selected, only they are used, e.g. to draw a single page of the watermark file on every page.
    /// qpdf alone would first apply all watermark pages, once each.
    /// </summary>
    [Test]
    public void RepeatedLayerPagesAreUsedAloneTest()
    {
        var watermark = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A4))
            .MergeFile(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 4))
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = watermark,
                RepeatSourcePages = "3"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A5Width, A5Width, A5Width, A5Width }));
    }

    /// <summary>
    /// A letterhead: the first page of the layer file goes on the first page, and the second one on every following page.
    /// </summary>
    [Test]
    public void SourceAndRepeatedLayerPagesTest()
    {
        var letterhead = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A4))
            .MergeFile(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 4))
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = letterhead,
                SourcePages = "1",
                RepeatSourcePages = "2"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A4Width, A5Width, A5Width, A5Width }));
    }

    [Test]
    public void SelectedLayerPagesAreAppliedOnceTest()
    {
        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 3))
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 1),
                SourcePages = "1"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 1);
    }

    [Test]
    public void OverlayEncryptedFileTest()
    {
        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 3))
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = EncryptSampleDocument(GenerateSampleDocument(Colors.Green.Medium, 1)),
                Password = "user_password"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    [Test]
    public void UnderlayEncryptedFileTest()
    {
        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 3))
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FileContent = EncryptSampleDocument(GenerateSampleDocument(Colors.Green.Medium, 1)),
                Password = "user_password"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    private static readonly int A4Width = (int)Math.Round(PageSizes.A4.Width);
    private static readonly int A5Width = (int)Math.Round(PageSizes.A5.Width);

    private static List<int?> GetLayerWidths(byte[] document)
    {
        using var inspector = PdfInspector.Load(document);

        return inspector.Pages
            .Select(page =>
            {
                var resources = inspector.Resolve(page.GetProperty("/Resources"));

                if (!resources.TryGetProperty("/XObject", out var xObjects))
                    return (int?)null;

                // qpdf wraps the original page content as /Fx0, and names the layer pages /Fx1, /Fx2, etc.
                var layerReference = inspector.Resolve(xObjects).EnumerateObject().Single(xObject => xObject.Name != "/Fx0").Value;
                var layer = inspector.Resolve(layerReference);
                var boundingBox = inspector.Resolve(layer.GetProperty("dict").GetProperty("/BBox"));
                return (int)Math.Round(boundingBox[2].GetDouble() - boundingBox[0].GetDouble());
            })
            .ToList();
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
    public void DecryptAfterEncryptRemovesEncryptionTest()
    {
        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Decrypt()
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
    }

    /// <summary>
    /// Changes the passwords of an encrypted file.
    /// </summary>
    [Test]
    public void EncryptAfterDecryptEncryptsTest()
    {
        var encrypted = EncryptSampleDocument(GenerateSampleDocument(Colors.Red.Medium, 3));

        var output = DocumentOperation
            .LoadFile(encrypted, "owner_password")
            .Decrypt()
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "new_user_password",
                OwnerPassword = "new_owner_password"
            })
            .Save();

        using var inspector = PdfInspector.Load(output, "new_user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    /// <summary>
    /// Removing the restrictions concerns the loaded file, so the output is still encrypted as configured.
    /// </summary>
    [Test]
    public void RemoveRestrictionsKeepsConfiguredEncryptionTest()
    {
        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .RemoveRestrictions()
            .Save();

        using var inspector = PdfInspector.Load(output, "user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    [Test]
    public void EncryptRequiresOwnerPasswordTest()
    {
        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            Assert.That(() => operation.Encrypt(new DocumentOperation.Encryption40Bit { UserPassword = "user_password" }), Throws.ArgumentException.With.Message.Contains("OwnerPassword"));
            Assert.That(() => operation.Encrypt(new DocumentOperation.Encryption128Bit { UserPassword = "user_password" }), Throws.ArgumentException.With.Message.Contains("OwnerPassword"));
            Assert.That(() => operation.Encrypt(new DocumentOperation.Encryption256Bit { UserPassword = "user_password" }), Throws.ArgumentException.With.Message.Contains("OwnerPassword"));
        });
    }

    [Test]
    public void NullArgumentsAreRejectedTest()
    {
        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            Assert.That(() => DocumentOperation.LoadFile((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => DocumentOperation.LoadFile((byte[])null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.TakePages(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("pageSelector"));
            Assert.That(() => operation.MergeFile((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => operation.MergeFile((byte[])null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.OverlayFile(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("configuration"));
            Assert.That(() => operation.UnderlayFile(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("configuration"));
            Assert.That(() => operation.AddAttachment(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("attachment"));
            Assert.That(() => operation.ExtendMetadata(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("metadata"));
            Assert.That(() => operation.Encrypt((DocumentOperation.Encryption40Bit)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));
            Assert.That(() => operation.Encrypt((DocumentOperation.Encryption128Bit)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));
            Assert.That(() => operation.Encrypt((DocumentOperation.Encryption256Bit)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));
            Assert.That(() => operation.Save((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => operation.Save((Stream)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("stream"));
        });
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
        
        Assert.Throws<DocumentOperationException>(() =>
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

    [Test]
    public void SaveToMissingDirectoryTest()
    {
        var directory = CreateEmptyDirectory("save-missing-directory");
        var filePath = Path.Combine(directory, "missing", "document.pdf");

        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));

        // the error names the path passed to the method, not the temporary file used while saving
        var exception = Assert.Throws<DirectoryNotFoundException>(() => operation.Save(filePath));
        Assert.That(exception!.Message, Does.Contain(filePath));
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

    /// <summary>
    /// The same array passed again is read by qpdf only once, so its fonts and other shared content are stored once in the output.
    /// </summary>
    [Test]
    public void SameArrayMergedTwiceSharesItsContentTest()
    {
        var first = GenerateSampleDocument(Colors.Red.Medium, 1);
        var second = GenerateSampleDocument(Colors.Green.Medium, 5);
        var secondCopy = (byte[])second.Clone();

        var reused = DocumentOperation
            .LoadFile(first)
            .MergeFile(second, "1-2")
            .MergeFile(second, "3-5")
            .Save();

        var copied = DocumentOperation
            .LoadFile(first)
            .MergeFile(second, "1-2")
            .MergeFile(secondCopy, "3-5")
            .Save();

        using var inspector = PdfInspector.Load(reused);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(1 + 2 + 3));
        Assert.That(reused.Length, Is.LessThan(copied.Length));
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

        AssertPagesContainWatermark(output, expectedPageCount: 10, watermarkedPageCount: 10);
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

        AssertPagesContainWatermark(output, expectedPageCount: 10, watermarkedPageCount: 10);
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
    public void AttachmentWithBothSourcesTest()
    {
        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));

        // both sources are reported first, even though the name required for the in-memory content is missing as well
        var exception = Assert.Throws<ArgumentException>(() => operation.AddAttachment(new DocumentOperation.DocumentAttachment
        {
            FilePath = "attachment.pdf",
            FileContent = [1, 2, 3]
        }));

        Assert.That(exception!.Message, Does.Contain("not both"));
    }

    [Test]
    public void AttachmentWithUnknownFileTypeTest()
    {
        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentOperation.DocumentAttachment
            {
                FileContent = [1, 2, 3],
                AttachmentName = "measurements.dat1"
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        var attachment = inspector.Root.GetProperty("attachments").GetProperty("measurements.dat1");
        var stream = inspector.Resolve(attachment.GetProperty("preferredcontents"));
        Assert.That(stream.GetProperty("dict").GetProperty("/Subtype").GetString(), Is.EqualTo("/application/octet-stream"));
    }

    [Test]
    public void ErrorNamesBrokenLoadedFileTest()
    {
        var operation = DocumentOperation.LoadFile("not a PDF file"u8.ToArray());

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to LoadFile (14 bytes)"));

        // the internal buffer reference is replaced, not shown next to the description
        Assert.That(exception.Message, Does.Not.Contain("qpdf-buffer"));
    }

    [Test]
    public void ErrorNamesBrokenMergedFileTest()
    {
        // the size tells the broken file apart from the other merged one
        var operation = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1))
            .MergeFile(GenerateSampleDocument(Colors.Green.Medium, 2))
            .MergeFile("not a PDF file"u8.ToArray());

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to MergeFile (14 bytes)"));
    }

    [Test]
    public void ErrorNamesBrokenOverlayFileTest()
    {
        var operation = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1))
            .OverlayFile(new DocumentOperation.LayerConfiguration { FileContent = "not a PDF file"u8.ToArray() });

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to OverlayFile (14 bytes)"));
    }

    [Test]
    public void ErrorNamesBrokenUnderlayFileTest()
    {
        var operation = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1))
            .UnderlayFile(new DocumentOperation.LayerConfiguration { FileContent = "not a PDF file"u8.ToArray() });

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to UnderlayFile (14 bytes)"));
    }

    [Test]
    public void SaveToReadOnlyStreamTest()
    {
        var operation = DocumentOperation.LoadFile(GenerateSampleDocument(Colors.Red.Medium, 1));
        using var stream = new MemoryStream(new byte[100], writable: false);

        Assert.Throws<ArgumentException>(() => operation.Save(stream));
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
    public void MergeEncryptedFileFromMemoryTest()
    {
        var encrypted = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Green.Medium, 5))
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        var output = DocumentOperation
            .LoadFile(GenerateSampleDocument(Colors.Red.Medium, 3))
            .MergeFile(encrypted, password: "user_password")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5));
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

    private static byte[] EncryptSampleDocument(byte[] document)
    {
        return DocumentOperation
            .LoadFile(document)
            .Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();
    }

    private static byte[] GenerateSampleDocument(Color color, int length, PageSize? pageSize = null)
    {
        return Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(pageSize ?? PageSizes.A4);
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