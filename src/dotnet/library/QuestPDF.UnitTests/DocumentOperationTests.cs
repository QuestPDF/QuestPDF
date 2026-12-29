using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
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
    public void LoadSelectedPagesTest()
    {
        GenerateSampleDocument("load-pages-input.pdf", Colors.Red.Medium, 10);

        DocumentOperation
            .Load("load-pages-input.pdf", "2-5")
            .Save("operation-load-pages.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-load-pages.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
    }

    [Test]
    public void MergeAfterLoadingSelectedPagesTest()
    {
        GenerateSampleDocument("load-pages-merge-first.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("load-pages-merge-second.pdf", Colors.Green.Medium, 5);

        // only the selected pages of the loaded file are followed by the merged file
        DocumentOperation
            .Load("load-pages-merge-first.pdf", "1-2")
            .Merge("load-pages-merge-second.pdf")
            .Save("operation-load-pages-merge.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-load-pages-merge.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(2 + 5));
    }
    
    [Test]
    public void MergeTest()
    {
        GenerateSampleDocument("merge-first.pdf", Colors.Red.Medium, 3);
        GenerateSampleDocument("merge-second.pdf", Colors.Green.Medium, 5);
        GenerateSampleDocument("merge-third.pdf", Colors.Blue.Medium, 7);
        
        DocumentOperation
            .Load("merge-first.pdf")
            .Merge("merge-second.pdf")
            .Merge("merge-third.pdf")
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
            .Load("merge-pages-first.pdf")
            .Merge("merge-pages-second.pdf", "2-3")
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
            .Load("merge-encrypted-second-input.pdf")
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("merge-encrypted-second.pdf");

        DocumentOperation
            .Load("merge-encrypted-first.pdf")
            .Merge("merge-encrypted-second.pdf", password: "user_password")
            .Save("operation-merged-encrypted.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-merged-encrypted.pdf"));
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5));
    }

    [Test]
    public void OverlayTest()
    {
        GenerateSampleDocument("overlay-main.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("overlay-watermark.pdf", Colors.Green.Medium, 1);
        
        DocumentOperation
            .Load("overlay-main.pdf")
            .AddOverlay("overlay-watermark.pdf")
            .Save("operation-overlay.pdf");

        AssertPagesContainWatermark("operation-overlay.pdf", expectedPageCount: 10, watermarkedPageCount: 10);
        Assert.That(IsLayerDrawnAbovePageContent(File.ReadAllBytes("operation-overlay.pdf")), Is.True);
    }
    
    [Test]
    public void UnderlayTest()
    {
        GenerateSampleDocument("underlay-main.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("underlay-watermark.pdf", Colors.Green.Medium, 5);
        
        DocumentOperation
            .Load("underlay-main.pdf")
            .AddUnderlay("underlay-watermark.pdf")
            .Save("operation-underlay.pdf");

        AssertPagesContainWatermark("operation-underlay.pdf", expectedPageCount: 10, watermarkedPageCount: 5);
        Assert.That(IsLayerDrawnAbovePageContent(File.ReadAllBytes("operation-underlay.pdf")), Is.False);
    }

    /// <summary>
    /// The methods describe one output document and are not steps performed in the order of calls:
    /// an overlay added before the Merge call is drawn on the merged pages as well.
    /// </summary>
    [Test]
    public void OverlayAddedBeforeMergeCoversMergedPagesTest()
    {
        var main = GenerateSampleDocument(Colors.Red.Medium, 3);
        var merged = GenerateSampleDocument(Colors.Blue.Medium, 2);
        var watermark = GenerateSampleDocument(Colors.Green.Medium, 1);

        var overlayFirst = DocumentOperation.Load(main).AddOverlay(watermark).Merge(merged).Save();
        var mergeFirst = DocumentOperation.Load(main).Merge(merged).AddOverlay(watermark).Save();

        AssertPagesContainWatermark(overlayFirst, expectedPageCount: 5, watermarkedPageCount: 5);
        AssertPagesContainWatermark(mergeFirst, expectedPageCount: 5, watermarkedPageCount: 5);
    }

    /// <summary>
    /// The target pages of a layer are numbered in the output, after the page selection and the merge:
    /// here, pages 3 and 4 of the output are the last selected page of the loaded file and the first merged page.
    /// </summary>
    [Test]
    public void LayerTargetPagesAreNumberedInOutputTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 10), "6-8")
            .AddOverlay(new DocumentOverlay
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5),
                TargetPages = "3-4"
            })
            .Merge(GenerateSampleDocument(Colors.Blue.Medium, 2))
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { null, null, A5Width, A5Width, null }));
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
    /// A longer layer file is applied page by page, and its last page does not repeat on the remaining pages,
    /// e.g. a filled form must not put its last page on the pages that follow it.
    /// </summary>
    [Test]
    public void LongerLayerFileIsAppliedPageByPageTest()
    {
        var watermark = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 5))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = watermark
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A4Width, A4Width, A5Width, null, null }));
    }

    /// <summary>
    /// A watermark on every page except the cover: the one-page layer file repeats on the selected target pages.
    /// </summary>
    [Test]
    public void OnePageLayerFileCoversSelectedTargetPagesTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 4))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5),
                TargetPages = "2-z"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { null, A5Width, A5Width, A5Width }));
    }

    /// <summary>
    /// When only the repeated pages are selected, only they are used, e.g. to draw a single page of the watermark file on every page.
    /// qpdf alone would first apply all watermark pages, once each.
    /// </summary>
    [Test]
    public void RepeatedLayerPagesAreUsedAloneTest()
    {
        var watermark = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 4))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = watermark,
                RepeatingSourcePages = "3"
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
            .Load(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 4))
            .AddUnderlay(new DocumentOverlay
            {
                FileContent = letterhead,
                SourcePages = "1",
                RepeatingSourcePages = "2"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A4Width, A5Width, A5Width, A5Width }));
    }

    [Test]
    public void SelectedLayerPagesAreAppliedOnceTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddUnderlay(new DocumentOverlay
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
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddOverlay(new DocumentOverlay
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
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddUnderlay(new DocumentOverlay
            {
                FileContent = EncryptSampleDocument(GenerateSampleDocument(Colors.Green.Medium, 1)),
                Password = "user_password"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    /// <summary>
    /// 128-bit encryption stores a password such as "café" in an older text encoding. When the password does not open the file as given,
    /// qpdf tries it in the other encodings while saving. The pages of the layer file must be counted the same way:
    /// otherwise the file counts as unreadable, and its only page is drawn on the first page alone.
    /// </summary>
    [Test]
    public void OnePageLayerFileEncryptedWithNonAsciiPasswordCoversEveryPageTest(
        [Values("café", "Müller2024", "€uro", "zażółć", "日本語")] string password,
        [Values] DocumentEncryptionAlgorithm algorithm)
    {
        var watermark = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                UserPassword = password
            })
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = watermark,
                Password = password
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    [Test]
    public void OnePageLayerFileFromPathEncryptedWithNonAsciiPasswordCoversEveryPageTest()
    {
        DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = DocumentEncryptionAlgorithm.Aes128,
                UserPassword = "café"
            })
            .Save("layer-encrypted-café.pdf");

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddUnderlay(new DocumentOverlay
            {
                FilePath = "layer-encrypted-café.pdf",
                Password = "café"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    /// <summary>
    /// A layer file that only limits permissions opens without a password, and its pages are counted without one as well.
    /// </summary>
    [Test]
    public void OnePageLayerFileEncryptedWithoutUserPasswordCoversEveryPageTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        var watermark = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                AllowPrinting = false
            })
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddOverlay(watermark)
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    /// <summary>
    /// An empty selector means the same as one that is not set, as in the Load and Merge methods.
    /// qpdf alone reads an empty selector of target or source pages as no pages, so the layer would silently not be drawn.
    /// </summary>
    [TestCase("", null, null)]
    [TestCase(null, "", null)]
    [TestCase(null, null, "")]
    [TestCase("", "", "")]
    public void EmptyLayerPageSelectorCountsAsNotSetTest(string targetPages, string sourcePages, string repeatingSourcePages)
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 1),
                TargetPages = targetPages,
                SourcePages = sourcePages,
                RepeatingSourcePages = repeatingSourcePages
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
    }

    /// <summary>
    /// With empty selectors, a longer layer file is still applied page by page, as when the selectors are not set.
    /// </summary>
    [Test]
    public void EmptyLayerPageSelectorsKeepLongerLayerFilePageByPageTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 5))
            .AddUnderlay(new DocumentOverlay
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 2),
                TargetPages = "",
                SourcePages = "",
                RepeatingSourcePages = ""
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 5, watermarkedPageCount: 2);
    }

    /// <summary>
    /// An empty selector of source pages next to the repeated pages gives the repeated pages alone, the same as when it is not set.
    /// </summary>
    [Test]
    public void EmptySourcePagesWithRepeatedLayerPagesTest()
    {
        var watermark = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 4))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = watermark,
                SourcePages = "",
                RepeatingSourcePages = "3"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A5Width, A5Width, A5Width, A5Width }));
    }

    /// <summary>
    /// The configuration can be created without repeating its type name, as callers of the obsolete OverlayFile method could do.
    /// This call compiles only because the configuration overload takes priority over the ones that take a file path or a byte array.
    /// </summary>
    [Test]
    public void OverlayConfigurationWithoutTypeNameTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddOverlay(new()
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5),
                TargetPages = "2-z"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { null, A5Width, A5Width }));
        Assert.That(IsLayerDrawnAbovePageContent(output, pageNumber: 2), Is.True);
    }

    /// <summary>
    /// The attachment can be created without repeating its type name. The obsolete AddAttachment overload, which takes the nested
    /// DocumentOperation.DocumentAttachment class, accepts such an argument too, so the call compiles only because the compiler prefers the current overload.
    /// The expression tree shows which overload the compiler has chosen.
    /// </summary>
    [Test]
    public void AttachmentWithoutTypeNameUsesCurrentClassTest()
    {
        Expression<Func<DocumentOperation, DocumentOperation>> call = operation => operation.AddAttachment(new() { FilePath = "attachment.txt" });

        var chosenOverload = ((MethodCallExpression)call.Body).Method;
        Assert.That(chosenOverload.GetParameters().Single().ParameterType, Is.EqualTo(typeof(DocumentAttachment)));
    }

    /// <summary>
    /// The configuration can be created without repeating its type name, as callers of the obsolete UnderlayFile method could do.
    /// This call compiles only because the configuration overload takes priority over the ones that take a file path or a byte array.
    /// </summary>
    [Test]
    public void UnderlayConfigurationWithoutTypeNameTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .AddUnderlay(new()
            {
                FileContent = GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5),
                TargetPages = "2-z"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { null, A5Width, A5Width }));
        Assert.That(IsLayerDrawnAbovePageContent(output, pageNumber: 2), Is.False);
    }

    /// <summary>
    /// Each call adds one more overlay. All of them are drawn above the page content, a later one on top of an earlier one.
    /// The overlays use different page sizes, so the size shows which one is drawn.
    /// </summary>
    [Test]
    public void SeveralOverlaysAreDrawnInCallOrderTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddOverlay(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A4))
            .AddOverlay(GenerateSampleDocument(Colors.Blue.Medium, 1, PageSizes.A5))
            .Save();

        Assert.That(GetDrawingOrder(output), Is.EqualTo(new[] { PageContent, A4Width, A5Width }));
    }

    /// <summary>
    /// Each call adds one more underlay. All of them are drawn beneath the page content, a later one on top of an earlier one.
    /// </summary>
    [Test]
    public void SeveralUnderlaysAreDrawnInCallOrderTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddUnderlay(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A4))
            .AddUnderlay(GenerateSampleDocument(Colors.Blue.Medium, 1, PageSizes.A5))
            .Save();

        Assert.That(GetDrawingOrder(output), Is.EqualTo(new[] { A4Width, A5Width, PageContent }));
    }

    /// <summary>
    /// An underlay stays beneath the page content and an overlay above it, whichever of the two methods is called first.
    /// </summary>
    [Test]
    public void OverlayAndUnderlayKeepTheirSideOfPageContentTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddOverlay(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A4))
            .AddUnderlay(GenerateSampleDocument(Colors.Blue.Medium, 1, PageSizes.A5))
            .Save();

        Assert.That(GetDrawingOrder(output), Is.EqualTo(new[] { A5Width, PageContent, A4Width }));
    }

    /// <summary>
    /// qpdf wraps the original page content as /Fx0 and the layer page as /Fx1, and draws them in order:
    /// an overlay after the original content, an underlay before it.
    /// </summary>
    private static bool IsLayerDrawnAbovePageContent(byte[] document, int pageNumber = 1)
    {
        using var inspector = PdfInspector.Load(document);

        var pageContent = inspector.GetStreamText(inspector.Pages.ElementAt(pageNumber - 1).GetProperty("/Contents"));
        return pageContent.IndexOf("/Fx1", StringComparison.Ordinal) > pageContent.IndexOf("/Fx0", StringComparison.Ordinal);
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

    /// <summary>Stands for the original page content in the result of <see cref="GetDrawingOrder"/>.</summary>
    private static readonly int? PageContent = null;

    /// <summary>
    /// Lists what is drawn on the page, from the bottom to the top: the width of each overlay or underlay page, and <see cref="PageContent"/> for the original page content.
    /// qpdf wraps the original page content as /Fx0, names the overlay and underlay pages /Fx1, /Fx2, etc., and draws all of them in order.
    /// </summary>
    private static List<int?> GetDrawingOrder(byte[] document, int pageNumber = 1)
    {
        using var inspector = PdfInspector.Load(document);

        var page = inspector.Pages.ElementAt(pageNumber - 1);
        var xObjects = inspector.Resolve(inspector.Resolve(page.GetProperty("/Resources")).GetProperty("/XObject"));
        var pageContent = inspector.GetStreamText(page.GetProperty("/Contents"));

        return System.Text.RegularExpressions.Regex
            .Matches(pageContent, @"/(Fx\d+) Do")
            .Select(match => match.Groups[1].Value)
            .Select(name =>
            {
                if (name == "Fx0")
                    return PageContent;

                var form = inspector.Resolve(xObjects.GetProperty("/" + name));
                var boundingBox = inspector.Resolve(form.GetProperty("dict").GetProperty("/BBox"));
                return (int?)(int)Math.Round(boundingBox[2].GetDouble() - boundingBox[0].GetDouble());
            })
            .ToList();
    }

    [Test]
    public void AttachmentTest()
    {
        GenerateSampleDocument("attachment-main.pdf", Colors.Red.Medium, 10);
        GenerateSampleDocument("attachment-file.pdf", Colors.Green.Medium, 5);
        
        DocumentOperation
            .Load("attachment-main.pdf")
            .AddAttachment(new DocumentAttachment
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
            .Load(inputFileName, "2-5")
            .Encrypt(new DocumentEncryption
            {
                Algorithm = DocumentEncryptionAlgorithm.Aes128,
                UserPassword = userPassword,
                OwnerPassword = ownerPassword
            })
            .AddAttachment(new DocumentAttachment()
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
    public void EncryptUsesAes256ByDefaultTest()
    {
        GenerateSampleDocument("encrypt-default-input.pdf", Colors.Red.Medium, 10);

        DocumentOperation
            .Load("encrypt-default-input.pdf")
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("operation-encrypt-default.pdf");

        AssertEncryption("operation-encrypt-default.pdf", expectedRevision: 6, expectedMethod: "AESv3");
    }

    /// <summary>
    /// The encryption can be created without repeating its type name. The three obsolete Encrypt overloads accept such an argument too,
    /// so the call compiles only because the DocumentEncryption overload takes priority over them.
    /// The expression tree shows which overload the compiler has chosen.
    /// </summary>
    [Test]
    public void EncryptConfigurationWithoutTypeNameTest()
    {
        Expression<Func<DocumentOperation, DocumentOperation>> call = operation => operation.Encrypt(new() { UserPassword = "user_password" });

        var chosenOverload = ((MethodCallExpression)call.Body).Method;
        Assert.That(chosenOverload.GetParameters().Single().ParameterType, Is.EqualTo(typeof(DocumentEncryption)));

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        AssertEncryption(output, expectedRevision: 6, expectedMethod: "AESv3");
    }

    [TestCase(DocumentEncryptionAlgorithm.Aes256, 6, "AESv3")]
    [TestCase(DocumentEncryptionAlgorithm.Aes128, 4, "AESv2")]
    public void EncryptWithSelectedAlgorithmTest(DocumentEncryptionAlgorithm algorithm, int expectedRevision, string expectedMethod)
    {
        GenerateSampleDocument("encrypt-algorithm-input.pdf", Colors.Red.Medium, 10);

        var outputPath = $"operation-encrypt-{algorithm}.pdf";

        DocumentOperation
            .Load("encrypt-algorithm-input.pdf")
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save(outputPath);

        AssertEncryption(outputPath, expectedRevision, expectedMethod);
    }

    [Test]
    public void EncryptRejectsUnsupportedAlgorithmTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var encryption = new DocumentEncryption
        {
            Algorithm = (DocumentEncryptionAlgorithm)123,
            OwnerPassword = "owner_password"
        };

        Assert.That(() => operation.Encrypt(encryption), Throws.TypeOf<ArgumentOutOfRangeException>()
            .With.Message.Contains("Algorithm")
            .And.Property("ParamName").EqualTo("encryption"));
    }

    /// <summary>
    /// 128-bit encryption can never silently fall back to the insecure RC4 algorithm.
    /// If the option that selects AES were ever lost, qpdf rejects the job, because weak encryption is allowed only for the obsolete 40-bit encryption.
    /// </summary>
    [Test]
    public void Encrypt128WithoutAesOptionIsRejectedTest()
    {
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = DocumentEncryptionAlgorithm.Aes128,
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            });

        // simulates a mistake in the library: the option is removed from the qpdf job directly
        operation.Configuration.Encrypt.Options128Bit.UseAES = null;

        Assert.That(() => operation.Save(), Throws.TypeOf<DocumentOperationException>().With.Message.Contains("weak"));
    }

    /// <summary>
    /// Checks that the document is encrypted using the expected standard security handler revision and cipher:
    /// revision 2 with RC4 for 40-bit encryption, revision 4 with AESv2 for 128-bit AES, revision 6 with AESv3 for 256-bit AES.
    /// </summary>
    private static void AssertEncryption(string filePath, int expectedRevision, string expectedMethod)
    {
        AssertEncryption(File.ReadAllBytes(filePath), expectedRevision, expectedMethod);
    }

    private static void AssertEncryption(byte[] document, int expectedRevision, string expectedMethod)
    {
        using var inspector = PdfInspector.Load(document, password: "user_password");

        var encrypt = inspector.Root.GetProperty("encrypt");
        var parameters = encrypt.GetProperty("parameters");

        Assert.Multiple(() =>
        {
            Assert.That(encrypt.GetProperty("encrypted").GetBoolean(), Is.True);
            Assert.That(parameters.GetProperty("R").GetInt32(), Is.EqualTo(expectedRevision));
            Assert.That(parameters.GetProperty("streammethod").GetString(), Is.EqualTo(expectedMethod));
            Assert.That(parameters.GetProperty("stringmethod").GetString(), Is.EqualTo(expectedMethod));
        });
    }

    [Test]
    public void EncryptAllowModificationTest(
        [Values] DocumentEncryptionAlgorithm algorithm,
        [Values] bool allowModification)
    {
        GenerateSampleDocument("encrypt-modify-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt-{algorithm}-modify-{allowModification}.pdf";

        DocumentOperation
            .Load("encrypt-modify-input.pdf")
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowModification = allowModification
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "modifyother"), Is.EqualTo(allowModification));
    }

    [Test]
    public void EncryptWithoutUserPasswordTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        GenerateSampleDocument("encrypt-no-user-password-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"operation-encrypt-{algorithm}-no-user-password.pdf";

        DocumentOperation
            .Load("encrypt-no-user-password-input.pdf")
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                OwnerPassword = "owner_password"
            })
            .Save(outputPath);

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
            .Load("linearize-input.pdf")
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
            .Load("decrypt-input-not-encrypted.pdf")
            .Encrypt(new DocumentEncryption()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("decrypt-input-encrypted.pdf");
        
        DocumentOperation
            .Load("decrypt-input-encrypted.pdf", password: "owner_password")
            .Decrypt()
            .Save("operation-decrypt.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-decrypt.pdf"));
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
    }
    
    /// <summary>
    /// A one-page document with two signature fields: "SignedField" holds a certifying signature, "EmptyField" waits for one.
    /// </summary>
    private static byte[] LoadSignedDocument()
    {
        return File.ReadAllBytes("Resources/signed-document.pdf");
    }

    private static List<string> GetSignatureFieldNames(byte[] document, string password = null)
    {
        using var inspector = PdfInspector.Load(document, password);

        return inspector.Root
            .GetProperty("acroform")
            .GetProperty("fields")
            .EnumerateArray()
            .Where(field => field.GetProperty("fieldtype").GetString() == "/Sig")
            .Select(field => field.GetProperty("fullname").GetString()!)
            .ToList();
    }

    /// <summary>
    /// Prepares a signed file for further editing: both the signature and the field that is not signed yet are gone.
    /// </summary>
    [Test]
    public void RemoveSignaturesRemovesSignedAndEmptySignatureFieldsTest()
    {
        var signed = LoadSignedDocument();
        Assert.That(GetSignatureFieldNames(signed), Is.EqualTo(new[] { "SignedField", "EmptyField" }));

        var output = DocumentOperation
            .Load(signed)
            .RemoveSignatures()
            .Save();

        Assert.That(GetSignatureFieldNames(output), Is.Empty);
    }

    /// <summary>
    /// A certifying signature forbids changes with the /Perms entry of the document catalog, which PDF editors obey even without the signature.
    /// </summary>
    [Test]
    public void RemoveSignaturesRemovesCertificationLockTest()
    {
        var output = DocumentOperation
            .Load(LoadSignedDocument())
            .RemoveSignatures()
            .Save();

        using var inspector = PdfInspector.Load(output);
        var catalog = inspector.Resolve(inspector.Trailer.GetProperty("/Root"));
        Assert.That(catalog.TryGetProperty("/Perms", out _), Is.False);
    }

    /// <summary>
    /// The page looks the same afterwards: the boxes of both signatures stay, and the signed one keeps its picture.
    /// </summary>
    [Test]
    public void RemoveSignaturesKeepsSignatureAppearanceOnPageTest()
    {
        var output = DocumentOperation
            .Load(LoadSignedDocument())
            .RemoveSignatures()
            .Save();

        using var inspector = PdfInspector.Load(output);

        var annotations = inspector.Pages.Single()
            .GetProperty("/Annots")
            .EnumerateArray()
            .Select(inspector.Resolve)
            .ToList();

        Assert.That(annotations, Has.Count.EqualTo(2));
        Assert.That(annotations.First().TryGetProperty("/AP", out _), Is.True);
    }

    /// <summary>
    /// Removes the signatures of a password-protected file: the output still needs the password.
    /// </summary>
    [Test]
    public void RemoveSignaturesKeepsEncryptionOfLoadedFileTest()
    {
        var signedAndEncrypted = EncryptSampleDocument(LoadSignedDocument());

        var output = DocumentOperation
            .Load(signedAndEncrypted, password: "owner_password")
            .RemoveSignatures()
            .Save();

        Assert.That(() => PdfInspector.Load(output), Throws.TypeOf<DocumentOperationException>());
        Assert.That(GetSignatureFieldNames(output, "user_password"), Is.Empty);
    }

    /// <summary>
    /// Removes the password of a signed file: the signature fields are left as they are.
    /// </summary>
    [Test]
    public void DecryptKeepsSignaturesTest()
    {
        var signedAndEncrypted = EncryptSampleDocument(LoadSignedDocument());

        var output = DocumentOperation
            .Load(signedAndEncrypted, password: "owner_password")
            .Decrypt()
            .Save();

        Assert.That(GetSignatureFieldNames(output), Is.EqualTo(new[] { "SignedField", "EmptyField" }));
    }

    /// <summary>
    /// Turns an uploaded file of unknown origin into a plain one: no password and no signatures.
    /// </summary>
    [Test]
    public void DecryptWithRemoveSignaturesSavesPlainDocumentTest()
    {
        var signedAndEncrypted = EncryptSampleDocument(LoadSignedDocument());

        var output = DocumentOperation
            .Load(signedAndEncrypted, password: "owner_password")
            .Decrypt()
            .RemoveSignatures()
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
        Assert.That(GetSignatureFieldNames(output), Is.Empty);
    }

    [Test]
    public void DecryptAfterEncryptRemovesEncryptionTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentEncryption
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
            .Load(encrypted, password: "owner_password")
            .Decrypt()
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "new_user_password",
                OwnerPassword = "new_owner_password"
            })
            .Save();

        using var inspector = PdfInspector.Load(output, "new_user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    [Test]
    public void EncryptCalledTwiceUsesLastSettingsTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = DocumentEncryptionAlgorithm.Aes128,
                UserPassword = "first_user_password",
                OwnerPassword = "first_owner_password"
            })
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        // revision 6 is 256-bit AES, revision 4 would be the first 128-bit settings
        using var inspector = PdfInspector.Load(output, "user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("parameters").GetProperty("R").GetInt32(), Is.EqualTo(6));
    }

    /// <summary>
    /// Stamps an encrypted document: when neither Encrypt nor Decrypt is called, the output is protected like the loaded file.
    /// </summary>
    [Test]
    public void OutputKeepsEncryptionOfLoadedFileTest()
    {
        var encrypted = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password",
                AllowPrinting = false
            })
            .Save();

        var output = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .AddOverlay(GenerateSampleDocument(Colors.Green.Medium, 1))
            .Save();

        Assert.That(() => PdfInspector.Load(output), Throws.TypeOf<DocumentOperationException>());

        using var inspector = PdfInspector.Load(output, "user_password");
        var encryption = inspector.Root.GetProperty("encrypt");
        Assert.That(encryption.GetProperty("encrypted").GetBoolean(), Is.True);
        Assert.That(encryption.GetProperty("capabilities").GetProperty("printhigh").GetBoolean(), Is.False);
    }

    /// <summary>
    /// Changes the passwords of an encrypted file: the new encryption replaces the one of the loaded file, so Decrypt is not needed.
    /// </summary>
    [Test]
    public void EncryptReplacesEncryptionOfLoadedFileTest()
    {
        var encrypted = EncryptSampleDocument(GenerateSampleDocument(Colors.Red.Medium, 3));

        var output = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "new_user_password",
                OwnerPassword = "new_owner_password"
            })
            .Save();

        Assert.That(() => PdfInspector.Load(output, "user_password"), Throws.TypeOf<DocumentOperationException>());

        using var inspector = PdfInspector.Load(output, "new_user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    /// <summary>
    /// Appends pages to an encrypted document: the output is protected like the loaded file.
    /// </summary>
    [Test]
    public void OutputKeepsEncryptionOfLoadedFileWhenMergingTest()
    {
        var encrypted = EncryptSampleDocument(GenerateSampleDocument(Colors.Red.Medium, 3));

        var output = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 2))
            .Save();

        Assert.That(() => PdfInspector.Load(output), Throws.TypeOf<DocumentOperationException>());

        using var inspector = PdfInspector.Load(output, "user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 2));
    }

    /// <summary>
    /// Only the loaded file decides: the encryption of a merged file is not carried over to the output.
    /// </summary>
    [Test]
    public void MergedEncryptedFileDoesNotEncryptOutputTest()
    {
        var encrypted = EncryptSampleDocument(GenerateSampleDocument(Colors.Green.Medium, 2));

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Merge(encrypted, password: "owner_password")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 2));
    }

    /// <summary>
    /// Without an owner password, a random one is generated. The user password opens the document but does not give the owner access,
    /// so the denied permission applies to everyone. With the user password in its place, PDF readers could treat it as the owner password.
    /// </summary>
    [Test]
    public void EncryptWithoutOwnerPasswordGeneratesRandomOneTest(
        [Values] DocumentEncryptionAlgorithm algorithm,
        [Values(null, "")] string ownerPassword)
    {
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                UserPassword = "user_password",
                OwnerPassword = ownerPassword,
                AllowPrinting = false
            });

        var generatedPassword = operation.Configuration.Encrypt!.OwnerPassword;
        Assert.That(generatedPassword, Has.Length.EqualTo(32));

        var output = operation.Save();

        using var userInspector = PdfInspector.Load(output, password: "user_password");
        var userAccess = userInspector.Root.GetProperty("encrypt");

        using var ownerInspector = PdfInspector.Load(output, password: generatedPassword);
        var ownerAccess = ownerInspector.Root.GetProperty("encrypt");

        Assert.Multiple(() =>
        {
            Assert.That(userAccess.GetProperty("userpasswordmatched").GetBoolean(), Is.True);
            Assert.That(userAccess.GetProperty("ownerpasswordmatched").GetBoolean(), Is.False);
            Assert.That(userAccess.GetProperty("capabilities").GetProperty("printhigh").GetBoolean(), Is.False);

            // the generated password is a regular owner password, used by the encryption in full
            Assert.That(ownerAccess.GetProperty("ownerpasswordmatched").GetBoolean(), Is.True);
        });
    }

    [Test]
    public void EncryptGeneratesDifferentOwnerPasswordEachTimeTest()
    {
        var document = GenerateSampleDocument(Colors.Red.Medium, 1);

        var generatedPasswords = Enumerable
            .Range(0, 20)
            .Select(_ => DocumentOperation
                .Load(document)
                .Encrypt(new DocumentEncryption { UserPassword = "user_password" })
                .Configuration.Encrypt!.OwnerPassword)
            .ToList();

        Assert.That(generatedPasswords, Is.Unique);
    }

    /// <summary>
    /// Permissions can be denied without any password: the document opens freely, and nobody has the owner password that lifts them.
    /// </summary>
    [Test]
    public void EncryptWithoutAnyPasswordAppliesPermissionsTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                AllowPrinting = false
            })
            .Save();

        using var inspector = PdfInspector.Load(output);
        var encrypt = inspector.Root.GetProperty("encrypt");

        Assert.Multiple(() =>
        {
            Assert.That(encrypt.GetProperty("encrypted").GetBoolean(), Is.True);
            Assert.That(encrypt.GetProperty("ownerpasswordmatched").GetBoolean(), Is.False);
            Assert.That(encrypt.GetProperty("capabilities").GetProperty("printhigh").GetBoolean(), Is.False);
        });
    }

    private static readonly (string Name, Action<DocumentEncryption> Deny)[] EncryptionPermissions =
    {
        (nameof(DocumentEncryption.AllowAnnotation), x => x.AllowAnnotation = false),
        (nameof(DocumentEncryption.AllowAssembly), x => x.AllowAssembly = false),
        (nameof(DocumentEncryption.AllowContentExtraction), x => x.AllowContentExtraction = false),
        (nameof(DocumentEncryption.AllowFillingForms), x => x.AllowFillingForms = false),
        (nameof(DocumentEncryption.AllowModification), x => x.AllowModification = false),
        (nameof(DocumentEncryption.AllowPrinting), x => x.AllowPrinting = false)
    };

    /// <summary>
    /// PDF readers cannot tell two equal passwords apart, and some of them then give full access to everyone who opens the document.
    /// A denied permission would silently have no effect, so this combination is rejected, for each of the permissions.
    /// </summary>
    [Test]
    public void EncryptRejectsOwnerPasswordEqualToUserPasswordWhenPermissionIsDeniedTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            foreach (var permission in EncryptionPermissions)
            {
                var encryption = new DocumentEncryption
                {
                    Algorithm = algorithm,
                    UserPassword = "same_password",
                    OwnerPassword = "same_password"
                };

                permission.Deny(encryption);

                Assert.That(() => operation.Encrypt(encryption), Throws.ArgumentException
                    .With.Message.Contains("must differ")
                    .And.Property("ParamName").EqualTo("encryption"), permission.Name);
            }
        });
    }

    /// <summary>
    /// With every permission allowed, equal passwords take nothing away: whoever opens the document has full access either way.
    /// </summary>
    [Test]
    public void EncryptAcceptsOwnerPasswordEqualToUserPasswordWhenNothingIsDeniedTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                UserPassword = "same_password",
                OwnerPassword = "same_password"
            })
            .Save();

        using var inspector = PdfInspector.Load(output, password: "same_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    /// <summary>
    /// 128-bit encryption uses only the first 32 bytes of each password. Two longer passwords that start with the same 32 bytes
    /// therefore work as one password, and PDF readers then give full access to everyone who opens the document.
    /// </summary>
    [TestCase("user password is a longer copy", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-user", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-owner")]
    [TestCase("user password is the shared beginning", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-owner")]
    [TestCase("owner password is the shared beginning", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-user", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [TestCase("characters that take two bytes each", "пппппппппппппппп-user", "пппппппппппппппп-owner")]
    public void Encrypt128RejectsPasswordsThatShareTheirFirst32BytesWhenPermissionIsDeniedTest(string description, string userPassword, string ownerPassword)
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            foreach (var permission in EncryptionPermissions)
            {
                var encryption = new DocumentEncryption
                {
                    Algorithm = DocumentEncryptionAlgorithm.Aes128,
                    UserPassword = userPassword,
                    OwnerPassword = ownerPassword
                };

                permission.Deny(encryption);

                Assert.That(() => operation.Encrypt(encryption), Throws.ArgumentException
                    .With.Message.Contains("first 32 bytes")
                    .And.Property("ParamName").EqualTo("encryption"), permission.Name);
            }
        });
    }

    /// <summary>
    /// The check above must not reject passwords that 128-bit encryption can tell apart:
    /// those that differ within their first 32 bytes, and short ones where one is the beginning of the other.
    /// </summary>
    [TestCase("difference in the last used byte", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa1-user", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa2-owner")]
    [TestCase("short password that begins the other", "password", "password-owner")]
    [TestCase("31 bytes that begin the other", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-owner")]
    public void Encrypt128AcceptsPasswordsThatDifferWithinTheirFirst32BytesTest(string description, string userPassword, string ownerPassword)
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = DocumentEncryptionAlgorithm.Aes128,
                UserPassword = userPassword,
                OwnerPassword = ownerPassword,
                AllowPrinting = false
            })
            .Save();

        // the owner password is still a different password: the user password is not accepted in its place
        using var inspector = PdfInspector.Load(output, password: userPassword);
        var encryption = inspector.Root.GetProperty("encrypt");

        Assert.That(encryption.GetProperty("userpasswordmatched").GetBoolean(), Is.True);
        Assert.That(encryption.GetProperty("ownerpasswordmatched").GetBoolean(), Is.False);
    }

    /// <summary>
    /// 256-bit encryption uses whole passwords, so two passwords that start the same way stay different. With every permission allowed,
    /// 128-bit encryption accepts them as well: whoever opens the document has full access either way.
    /// </summary>
    [TestCase(DocumentEncryptionAlgorithm.Aes256, false)]
    [TestCase(DocumentEncryptionAlgorithm.Aes128, true)]
    public void EncryptAcceptsPasswordsThatShareTheirFirst32BytesWhenTheyStayDifferentOrNothingIsDeniedTest(DocumentEncryptionAlgorithm algorithm, bool allowPrinting)
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var encryption = new DocumentEncryption
        {
            Algorithm = algorithm,
            UserPassword = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-user",
            OwnerPassword = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-owner",
            AllowPrinting = allowPrinting
        };

        Assert.That(() => operation.Encrypt(encryption), Throws.Nothing);
    }

    /// <summary>
    /// A configuration with no password and no denied permission would give an encrypted document that anyone opens with full access.
    /// </summary>
    [Test]
    public void EncryptRejectsConfigurationThatProtectsNothingTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var configurations = new[]
        {
            new DocumentEncryption { Algorithm = algorithm },
            new DocumentEncryption { Algorithm = algorithm, UserPassword = "", OwnerPassword = "" },
            new DocumentEncryption { Algorithm = algorithm, EncryptMetadata = false }
        };

        Assert.Multiple(() =>
        {
            foreach (var encryption in configurations)
            {
                Assert.That(() => operation.Encrypt(encryption), Throws.ArgumentException
                    .With.Message.Contains("does not protect")
                    .And.Property("ParamName").EqualTo("encryption"));
            }
        });
    }

    /// <summary>
    /// Any single denied permission is enough to make a configuration without passwords meaningful.
    /// </summary>
    [Test]
    public void EncryptAcceptsEachDeniedPermissionWithoutAnyPasswordTest([Values] DocumentEncryptionAlgorithm algorithm)
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            foreach (var permission in EncryptionPermissions)
            {
                var encryption = new DocumentEncryption { Algorithm = algorithm };
                permission.Deny(encryption);

                Assert.That(() => operation.Encrypt(encryption), Throws.Nothing, permission.Name);
            }
        });
    }

    /// <summary>
    /// With 256-bit encryption, PDF readers use only the first 127 bytes of a typed password, while qpdf encrypts the document
    /// with the whole password. A longer password would give a document that cannot be opened, so it is rejected.
    /// </summary>
    [Test]
    public void Encrypt256RejectsUserPasswordLongerThan127BytesTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var encryption = new DocumentEncryption
        {
            UserPassword = new string('u', 128),
            OwnerPassword = "owner_password"
        };

        Assert.That(() => operation.Encrypt(encryption), Throws.ArgumentException
            .With.Message.Contains("UserPassword")
            .And.Property("ParamName").EqualTo("encryption"));
    }

    [Test]
    public void Encrypt256RejectsOwnerPasswordLongerThan127BytesTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var encryption = new DocumentEncryption
        {
            UserPassword = "user_password",
            OwnerPassword = new string('o', 128)
        };

        Assert.That(() => operation.Encrypt(encryption), Throws.ArgumentException
            .With.Message.Contains("OwnerPassword")
            .And.Property("ParamName").EqualTo("encryption"));
    }

    /// <summary>
    /// The limit counts bytes of the UTF-8 encoding, not characters: 64 accented letters take 128 bytes.
    /// </summary>
    [Test]
    public void Encrypt256MeasuresPasswordLengthInUtf8BytesTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var encryption = new DocumentEncryption
        {
            UserPassword = new string('é', 64),
            OwnerPassword = "owner_password"
        };

        Assert.That(() => operation.Encrypt(encryption), Throws.ArgumentException.With.Message.Contains("UserPassword"));
    }

    [Test]
    public void Encrypt256WithPasswordsOf127BytesTest()
    {
        var userPassword = new string('u', 127);
        var ownerPassword = new string('o', 127);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption { UserPassword = userPassword, OwnerPassword = ownerPassword })
            .Save();

        using var openedWithUserPassword = PdfInspector.Load(output, userPassword);
        using var openedWithOwnerPassword = PdfInspector.Load(output, ownerPassword);

        Assert.Multiple(() =>
        {
            Assert.That(openedWithUserPassword.Root.GetProperty("encrypt").GetProperty("userpasswordmatched").GetBoolean(), Is.True);
            Assert.That(openedWithOwnerPassword.Root.GetProperty("encrypt").GetProperty("ownerpasswordmatched").GetBoolean(), Is.True);
        });
    }

    /// <summary>
    /// The password length limit applies to 256-bit encryption only.
    /// 128-bit encryption uses the first 32 bytes of a password, both when encrypting and when opening, so a longer password keeps working.
    /// </summary>
    [Test]
    public void Encrypt128WithLongPasswordsTest()
    {
        var userPassword = new string('u', 200);
        var ownerPassword = new string('o', 200);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentEncryption
            {
                Algorithm = DocumentEncryptionAlgorithm.Aes128,
                UserPassword = userPassword,
                OwnerPassword = ownerPassword
            })
            .Save();

        using var openedWithUserPassword = PdfInspector.Load(output, userPassword);
        using var openedWithOwnerPassword = PdfInspector.Load(output, ownerPassword);

        Assert.Multiple(() =>
        {
            Assert.That(openedWithUserPassword.Root.GetProperty("encrypt").GetProperty("userpasswordmatched").GetBoolean(), Is.True);
            Assert.That(openedWithOwnerPassword.Root.GetProperty("encrypt").GetProperty("ownerpasswordmatched").GetBoolean(), Is.True);
        });
    }

    [Test]
    public void NullArgumentsAreRejectedTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            Assert.That(() => DocumentOperation.Load((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => DocumentOperation.Load((byte[])null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.Merge((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => operation.Merge((byte[])null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.AddOverlay((DocumentOverlay)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("configuration"));
            Assert.That(() => operation.AddOverlay((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => operation.AddOverlay((byte[])null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.AddUnderlay((DocumentOverlay)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("configuration"));
            Assert.That(() => operation.AddUnderlay((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => operation.AddUnderlay((byte[])null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.AddAttachment(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("attachment"));
            Assert.That(() => operation.ExtendMetadata(null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("metadata"));
            Assert.That(() => operation.Encrypt((DocumentEncryption)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));
            Assert.That(() => operation.Save((string)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("filePath"));
            Assert.That(() => operation.Save((Stream)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("stream"));
        });
    }

    /// <summary>
    /// qpdf rejects an empty file as well, but only when the document is saved, after several lines of repair warnings.
    /// </summary>
    [Test]
    public void EmptyFileContentIsRejectedImmediatelyTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            Assert.That(() => DocumentOperation.Load(Array.Empty<byte>()), Throws.ArgumentException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.Merge(Array.Empty<byte>()), Throws.ArgumentException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.AddOverlay(Array.Empty<byte>()), Throws.ArgumentException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.AddUnderlay(Array.Empty<byte>()), Throws.ArgumentException.With.Property("ParamName").EqualTo("fileContent"));
            Assert.That(() => operation.AddOverlay(new DocumentOverlay { FileContent = [] }), Throws.ArgumentException.With.Property("ParamName").EqualTo("FileContent"));
            Assert.That(() => operation.AddUnderlay(new DocumentOverlay { FileContent = [] }), Throws.ArgumentException.With.Property("ParamName").EqualTo("FileContent"));
        });
    }

    [TestCase("", 10)]
    [TestCase("5", 1)]
    [TestCase("05", 1)]
    [TestCase("2-5", 4)]
    [TestCase("5-2", 4)]
    [TestCase("z", 1)]
    [TestCase("r3-z", 3)]
    [TestCase("1,3,5", 3)]
    [TestCase("1-10,x3-4", 8)]
    [TestCase("1-z:odd", 5)]
    [TestCase("1-z:even", 5)]
    public void PageSelectorSyntaxTest(string pageSelector, int expectedPageCount)
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 10), pageSelector)
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(expectedPageCount));
    }

    /// <summary>
    /// qpdf rejects these as well, but only when the document is saved.
    /// </summary>
    [TestCase("0")]
    [TestCase("r0")]
    [TestCase("Z")]
    [TestCase("x1")]
    [TestCase("1,")]
    [TestCase("1-")]
    [TestCase("1 - 3")]
    [TestCase("1-z:all")]
    [TestCase("1-5:odd,7")]
    [TestCase("first")]
    public void InvalidPageSelectorIsRejectedImmediatelyTest(string pageSelector)
    {
        var content = GenerateSampleDocument(Colors.Red.Medium, 10);

        Assert.That(() => DocumentOperation.Load(content, pageSelector), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
    }

    [Test]
    public void InvalidPageSelectorIsRejectedByEveryMethodTest()
    {
        GenerateSampleDocument("invalid-page-selector.pdf", Colors.Red.Medium, 1);
        var content = File.ReadAllBytes("invalid-page-selector.pdf");
        var operation = DocumentOperation.Load(content);

        Assert.Multiple(() =>
        {
            Assert.That(() => DocumentOperation.Load("invalid-page-selector.pdf", "0"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
            Assert.That(() => DocumentOperation.Load(content, "0"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
            Assert.That(() => operation.Merge("invalid-page-selector.pdf", "0"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
            Assert.That(() => operation.Merge(content, "0"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
            Assert.That(() => operation.AddOverlay(new DocumentOverlay { FileContent = content, TargetPages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("TargetPages"));
            Assert.That(() => operation.AddOverlay(new DocumentOverlay { FileContent = content, SourcePages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("SourcePages"));
            Assert.That(() => operation.AddUnderlay(new DocumentOverlay { FileContent = content, RepeatingSourcePages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("RepeatingSourcePages"));
        });
    }

    /// <summary>
    /// qpdf accepts a suffix without any pages before it, and then selects no pages at all: the saved document would have no pages.
    /// </summary>
    [TestCase(":odd")]
    [TestCase(":even")]
    public void PageSelectorSuffixWithoutPagesIsRejectedTest(string pageSelector)
    {
        var content = GenerateSampleDocument(Colors.Red.Medium, 10);
        var operation = DocumentOperation.Load(content);

        Assert.Multiple(() =>
        {
            Assert.That(() => DocumentOperation.Load(content, pageSelector), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector").And.Message.Contains("1-z:even"));
            Assert.That(() => operation.Merge(content, pageSelector), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
            Assert.That(() => operation.AddOverlay(new DocumentOverlay { FileContent = content, TargetPages = pageSelector }), Throws.ArgumentException.With.Property("ParamName").EqualTo("TargetPages"));
        });
    }

    /// <summary>
    /// The Load and Merge methods take the page selector before the password, while the obsolete LoadFile method took the password there.
    /// A password that lands in the page selector is reported as an invalid selector, so the message says how to pass it.
    /// </summary>
    [Test]
    public void InvalidPageSelectorErrorSaysHowToPassPasswordTest()
    {
        GenerateSampleDocument("password-as-page-selector.pdf", Colors.Red.Medium, 1);
        var content = File.ReadAllBytes("password-as-page-selector.pdf");
        var operation = DocumentOperation.Load(content);

        Assert.Multiple(() =>
        {
            Assert.That(() => DocumentOperation.Load("password-as-page-selector.pdf", "secret_password"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector").And.Message.Contains("password: \"...\""));
            Assert.That(() => DocumentOperation.Load(content, "secret_password"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector").And.Message.Contains("password: \"...\""));
            Assert.That(() => operation.Merge("password-as-page-selector.pdf", "secret_password"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector").And.Message.Contains("password: \"...\""));
            Assert.That(() => operation.Merge(content, "secret_password"), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector").And.Message.Contains("password: \"...\""));

            // an overlay takes its password in a property of its own, so the hint would not help there
            Assert.That(() => operation.AddOverlay(new DocumentOverlay { FileContent = content, TargetPages = "secret_password" }), Throws.ArgumentException.With.Message.Not.Contains("password"));
        });
    }

    /// <summary>
    /// A password passed in place of the page selector by mistake must not end up in logs.
    /// </summary>
    [Test]
    public void InvalidPageSelectorErrorDoesNotShowItsValueTest()
    {
        var content = GenerateSampleDocument(Colors.Red.Medium, 1);

        var exception = Assert.Throws<ArgumentException>(() => DocumentOperation.Load(content, "secret_password"));
        Assert.That(exception!.Message, Does.Not.Contain("secret_password"));
    }

    [Test]
    public void LoadEncryptedWithIncorrectPasswordTest()
    {
        GenerateSampleDocument("load-encrypted-input-not-encrypted.pdf", Colors.Red.Medium, 10);
        
        DocumentOperation
            .Load("load-encrypted-input-not-encrypted.pdf")
            .Encrypt(new DocumentEncryption()
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save("load-encrypted-input-encrypted.pdf");
        
        Assert.Throws<DocumentOperationException>(() =>
        {
            DocumentOperation
                .Load("load-encrypted-input-encrypted.pdf", password: "wrong_password")
                .Save("operation-load-encrypted.pdf");
        });
    }
    
    [Test]
    public void ExtendMetadataTest()
    {
        GenerateSampleDocument("extend-metadata-input.pdf", Colors.Red.Medium, 10);
        
        // requires PDF/A-3b
        DocumentOperation
            .Load("extend-metadata-input.pdf")
            .ExtendMetadata("<rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\" rdf:about=\"\"></rdf:Description>")
            .Save("operation-extend-metadata.pdf");

        using var inspector = PdfInspector.Load(File.ReadAllBytes("operation-extend-metadata.pdf"));

        var catalog = inspector.Resolve(inspector.Trailer.GetProperty("/Root"));
        var metadata = inspector.GetStreamText(catalog.GetProperty("/Metadata"));
        Assert.That(metadata, Does.Contain("http://purl.org/dc/elements/1.1/"));
    }

    [Test]
    public void ExtendMetadataWithInvalidXmlIsRejectedImmediatelyTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        // the closing rdf:Description tag is missing
        Assert.That(() => operation.ExtendMetadata("<rdf:Description rdf:about=\"\">"), Throws.ArgumentException.With.Property("ParamName").EqualTo("metadata"));
    }

    [Test]
    public void ExtendMetadataOfDocumentWithoutRdfElementTest()
    {
        // the XMP stays well-formed, but its rdf:RDF element is renamed
        var document = ReplaceSameLengthText(GenerateSampleDocument(Colors.Red.Medium, 1), "rdf:RDF", "rdf:Rdf");

        var operation = DocumentOperation
            .Load(document)
            .ExtendMetadata("<rdf:Description rdf:about=\"\"></rdf:Description>");

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("rdf:RDF"));
    }

    [Test]
    public void ExtendMetadataOfDocumentWithMalformedXmpTest()
    {
        // the closing tag no longer matches the opening one
        var document = ReplaceSameLengthText(GenerateSampleDocument(Colors.Red.Medium, 1), "</rdf:RDF>", "</rdf:Rdf>");

        var operation = DocumentOperation
            .Load(document)
            .ExtendMetadata("<rdf:Description rdf:about=\"\"></rdf:Description>");

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.InnerException, Is.TypeOf<System.Xml.XmlException>());
    }

    // a replacement of the same length keeps the stream lengths and the cross-reference offsets valid
    private static byte[] ReplaceSameLengthText(byte[] document, string oldValue, string newValue)
    {
        Assert.That(newValue.Length, Is.EqualTo(oldValue.Length));

        // Latin1 maps every byte to one character and back, so binary content survives
        var text = Encoding.Latin1.GetString(document);
        Assert.That(text, Does.Contain(oldValue));

        return Encoding.Latin1.GetBytes(text.Replace(oldValue, newValue));
    }

    [Test]
    public void SaveOverInputFileTest()
    {
        var directory = CreateEmptyDirectory("save-over-input");
        var filePath = Path.Combine(directory, "document.pdf");
        GenerateSampleDocument(filePath, Colors.Red.Medium, 10);

        DocumentOperation
            .Load(filePath, "2-5")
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
            .Load(GenerateSampleDocument(Colors.Green.Medium, 5))
            .Merge("this is not a PDF file"u8.ToArray());

        Assert.Catch(() => operation.Save(filePath));
        Assert.That(File.ReadAllBytes(filePath), Is.EqualTo(existingContent));
        Assert.That(Directory.GetFiles(directory), Is.EqualTo(new[] { filePath }));
    }

    [Test]
    public void SaveToMissingDirectoryTest()
    {
        var directory = CreateEmptyDirectory("save-missing-directory");
        var filePath = Path.Combine(directory, "missing", "document.pdf");

        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        // the error names the path passed to the method, not the temporary file used while saving
        var exception = Assert.Throws<DirectoryNotFoundException>(() => operation.Save(filePath));
        Assert.That(exception!.Message, Does.Contain(filePath));
    }

    /// <summary>
    /// File systems limit a file name to 255 characters. The temporary file used while saving must fit as well,
    /// so its name must not be built by extending the name of the output file.
    /// </summary>
    [Test]
    public void SaveWithLongFileNameTest()
    {
        var directory = CreateEmptyDirectory("save-long-file-name");
        var filePath = Path.Combine(directory, new string('a', 246) + ".pdf");

        DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Save(filePath);

        using (var inspector = PdfInspector.Load(File.ReadAllBytes(filePath)))
            Assert.That(inspector.Pages.Count(), Is.EqualTo(3));

        // a path this long is a burden for tools that later collect or clean the test output
        Directory.Delete(directory, recursive: true);
    }

    [Test]
    public void SaveToReadOnlyDirectoryNamesOutputPathTest()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Ignore("A read-only directory still accepts new files on Windows, and from a privileged process such as root in a container.");
            return;
        }

        var directory = CreateEmptyDirectory("save-read-only-directory");
        var filePath = Path.Combine(directory, "document.pdf");
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        try
        {
            // the error names the path passed to the method, not the temporary file used while saving
            var exception = Assert.Throws<DocumentOperationException>(() => operation.Save(filePath));
            Assert.That(exception!.Message, Does.Contain(filePath));
        }
        finally
        {
            // otherwise the next run could not delete the directory
            File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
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
            .Load(input, "2-5");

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
            .Load(first)
            .Merge(second)
            .Merge("merge-memory-third.pdf")
            .Merge(first, "1")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5 + 7 + 1));
    }

    [Test]
    public void LoadSelectedPagesFromMemoryTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 10), "2-5")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
    }

    [Test]
    public void LoadSelectedPagesOfEncryptedFileTest()
    {
        var encrypted = EncryptSampleDocument(GenerateSampleDocument(Colors.Red.Medium, 10));

        // the page selector comes second and the password third, as in the Merge method
        var output = DocumentOperation
            .Load(encrypted, "2-5", "owner_password")
            .Decrypt()
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(4));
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
            .Load(first)
            .Merge(second, "1-2")
            .Merge(second, "3-5")
            .Save();

        var copied = DocumentOperation
            .Load(first)
            .Merge(second, "1-2")
            .Merge(secondCopy, "3-5")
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
        var operation = DocumentOperation.Load(input);

        foreach (var _ in Enumerable.Range(0, 20))
            operation.Merge(input);

        var output = operation.Save();
        Assert.That(output.Length, Is.GreaterThan(4 * 64 * 1024));

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(50 * 21));
    }

    [Test]
    public void OverlayFromMemoryTest()
    {
        var main = GenerateSampleDocument(Colors.Red.Medium, 10);
        var watermark = GenerateSampleDocument(Colors.Green.Medium, 1);

        var output = DocumentOperation
            .Load(main)
            .AddOverlay(watermark)
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 10, watermarkedPageCount: 10);
        Assert.That(IsLayerDrawnAbovePageContent(output), Is.True);
    }

    [Test]
    public void UnderlayFromMemoryTest()
    {
        var main = GenerateSampleDocument(Colors.Red.Medium, 10);
        var watermark = GenerateSampleDocument(Colors.Green.Medium, 5);

        var output = DocumentOperation
            .Load(main)
            .AddUnderlay(watermark)
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 10, watermarkedPageCount: 5);
        Assert.That(IsLayerDrawnAbovePageContent(output), Is.False);
    }

    [Test]
    public void LayerRequiresEitherFilePathOrFileContentTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Throws<ArgumentException>(() => operation.AddOverlay(new DocumentOverlay()));

        Assert.Throws<ArgumentException>(() => operation.AddOverlay(new DocumentOverlay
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
            .Load(main)
            .AddAttachment(new DocumentAttachment
            {
                FileContent = content,
                AttachmentName = "invoice.xml",
                Relationship = DocumentAttachmentRelationship.Data
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        // the key defaults to the attachment name, not the internal buffer name
        var attachment = inspector.Root.GetProperty("attachments").GetProperty("invoice.xml");
        Assert.That(attachment.GetProperty("preferredname").GetString(), Is.EqualTo("invoice.xml"));
        Assert.That(inspector.GetStreamData(attachment.GetProperty("preferredcontents")), Is.EqualTo(content));
    }

    [Test]
    public void AttachmentDatesTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FileContent = [1, 2, 3],
                AttachmentName = "data.bin",
                CreationDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                ModificationDate = new DateTime(2026, 11, 12, 13, 14, 15, DateTimeKind.Utc)
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        // read from the file itself: the qpdf attachment summary reports the creation date as the modification date
        var attachment = inspector.Root.GetProperty("attachments").GetProperty("data.bin");
        var parameters = inspector.Resolve(attachment.GetProperty("preferredcontents")).GetProperty("dict").GetProperty("/Params");
        Assert.That(parameters.GetProperty("/CreationDate").GetString(), Is.EqualTo("u:D:20260102030405Z"));
        Assert.That(parameters.GetProperty("/ModDate").GetString(), Is.EqualTo("u:D:20261112131415Z"));
    }

    /// <summary>
    /// A PDF date is written in the Gregorian calendar (ISO 32000, section 7.9.4), also when the current culture uses another one.
    /// </summary>
    [TestCase("th-TH", Description = "Thai Buddhist calendar, where January 2026 is in the year 2569")]
    [TestCase("ar-SA", Description = "Um Al Qura calendar, where January 2026 is in the year 1447")]
    [TestCase("fa-IR", Description = "Persian calendar, where January 2026 is in the year 1404")]
    public void AttachmentDatesUseGregorianCalendarInAnyCultureTest(string cultureName)
    {
        var creationDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var modificationDate = new DateTime(2026, 11, 12, 13, 14, 15, DateTimeKind.Utc);

        // without culture data, every culture uses the Gregorian calendar and the test would pass without checking anything
        var culture = FindCulture();

        if (culture == null || creationDate.ToString("yyyy", culture) == "2026")
            Assert.Ignore("This test needs the culture data of the operating system, which is not available in the invariant globalization mode.");

        var previousCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = culture;

            var output = DocumentOperation
                .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
                .AddAttachment(new DocumentAttachment
                {
                    FileContent = [1, 2, 3],
                    AttachmentName = "data.bin",
                    CreationDate = creationDate,
                    ModificationDate = modificationDate
                })
                .Save();

            using var inspector = PdfInspector.Load(output);

            var attachment = inspector.Root.GetProperty("attachments").GetProperty("data.bin");
            var parameters = inspector.Resolve(attachment.GetProperty("preferredcontents")).GetProperty("dict").GetProperty("/Params");
            Assert.That(parameters.GetProperty("/CreationDate").GetString(), Is.EqualTo("u:D:20260102030405Z"));
            Assert.That(parameters.GetProperty("/ModDate").GetString(), Is.EqualTo("u:D:20261112131415Z"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        CultureInfo FindCulture()
        {
            try
            {
                return new CultureInfo(cultureName);
            }
            catch (CultureNotFoundException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Unlike a PDF input, an attachment may be an empty file.
    /// </summary>
    [Test]
    public void EmptyAttachmentFromMemoryIsAllowedTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FileContent = [],
                AttachmentName = "notes.txt"
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        var attachment = inspector.Root.GetProperty("attachments").GetProperty("notes.txt");
        Assert.That(inspector.GetStreamData(attachment.GetProperty("preferredcontents")), Is.Empty);
    }

    [Test]
    public void AttachmentFromMemoryRequiresNameTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Throws<ArgumentException>(() => operation.AddAttachment(new DocumentAttachment
        {
            FileContent = [1, 2, 3]
        }));

        Assert.Throws<ArgumentException>(() => operation.AddAttachment(new DocumentAttachment
        {
            FilePath = "attachment.pdf",
            FileContent = [1, 2, 3],
            AttachmentName = "attachment.pdf"
        }));
    }

    /// <summary>
    /// An in-memory attachment has no file name to fall back on: with an empty name, qpdf would name it after the internal input buffer.
    /// </summary>
    [Test]
    public void AttachmentFromMemoryRejectsEmptyNameTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        var attachment = new DocumentAttachment
        {
            FileContent = [1, 2, 3],
            AttachmentName = ""
        };

        Assert.That(() => operation.AddAttachment(attachment), Throws.ArgumentException.With.Message.Contains("AttachmentName"));
    }

    /// <summary>
    /// An empty key means the default key. qpdf alone would take it from the input, which for an in-memory attachment is the internal input buffer.
    /// </summary>
    [Test]
    public void AttachmentFromMemoryWithEmptyKeyUsesNameTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FileContent = [1, 2, 3],
                AttachmentName = "data.bin",
                Key = ""
            })
            .Save();

        using var inspector = PdfInspector.Load(output);
        var keys = inspector.Root.GetProperty("attachments").EnumerateObject().Select(x => x.Name);
        Assert.That(keys, Is.EqualTo(new[] { "data.bin" }));
    }

    [Test]
    public void AttachmentWithBothSourcesTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        // both sources are reported first, even though the name required for the in-memory content is missing as well
        var exception = Assert.Throws<ArgumentException>(() => operation.AddAttachment(new DocumentAttachment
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
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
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

    /// <summary>
    /// The attachment name is what the reader of the document sees and saves the file as, so its extension decides the default type,
    /// e.g. for an uploaded file that is stored under a temporary name.
    /// </summary>
    [Test]
    public void AttachmentMimeTypeFollowsAttachmentNameTest()
    {
        File.WriteAllText("attachment-upload.tmp", "<invoice />");

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FilePath = "attachment-upload.tmp",
                AttachmentName = "factur-x.xml"
            })
            .Save();

        Assert.That(GetAttachmentMimeType(output, "attachment-upload.tmp"), Is.EqualTo("/text/xml"));
    }

    /// <summary>
    /// A name that does not tell the file type, such as a title, leaves the choice to the file path, as before.
    /// </summary>
    [TestCase("Invoice data")]
    [TestCase("invoice.v2")]
    [TestCase("")]
    public void AttachmentMimeTypeFallsBackToFilePathTest(string attachmentName)
    {
        File.WriteAllText("attachment-invoice.xml", "<invoice />");

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FilePath = "attachment-invoice.xml",
                AttachmentName = attachmentName
            })
            .Save();

        Assert.That(GetAttachmentMimeType(output, "attachment-invoice.xml"), Is.EqualTo("/text/xml"));
    }

    [Test]
    public void AttachmentMimeTypePropertyOverridesDefaultTest()
    {
        File.WriteAllText("attachment-typed.xml", "<invoice />");

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FilePath = "attachment-typed.xml",
                AttachmentName = "invoice.xml",
                MimeType = "application/vnd.custom"
            })
            .Save();

        Assert.That(GetAttachmentMimeType(output, "attachment-typed.xml"), Is.EqualTo("/application/vnd.custom"));
    }

    private static string GetAttachmentMimeType(byte[] document, string key)
    {
        using var inspector = PdfInspector.Load(document);

        var attachment = inspector.Root.GetProperty("attachments").GetProperty(key);
        var stream = inspector.Resolve(attachment.GetProperty("preferredcontents"));
        return stream.GetProperty("dict").GetProperty("/Subtype").GetString();
    }

    /// <summary>
    /// An attachment name is a display name, not a path. On .NET Framework, reading its extension with Path.GetExtension
    /// throws an exception for characters that are not allowed in a path.
    /// </summary>
    [Test]
    public void AttachmentNameWithCharactersNotAllowedInPathTest()
    {
        const string name = "Summary <draft> | \"final\".txt";

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FileContent = [1, 2, 3],
                AttachmentName = name
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        var attachment = inspector.Root.GetProperty("attachments").GetProperty(name);
        Assert.That(attachment.GetProperty("preferredname").GetString(), Is.EqualTo(name));

        var stream = inspector.Resolve(attachment.GetProperty("preferredcontents"));
        Assert.That(stream.GetProperty("dict").GetProperty("/Subtype").GetString(), Is.EqualTo("/text/plain"));
    }

    /// <summary>
    /// Text may come from outside the application, for example a description copied from another system, and contain control characters.
    /// </summary>
    [TestCase("line one\nline two")]
    [TestCase("tab\tseparated")]
    [TestCase("unit\u0001separator")]
    [TestCase("escape\u001bsequence")]
    [TestCase("quote \" and backslash \\")]
    public void AttachmentDescriptionWithSpecialCharactersTest(string description)
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment
            {
                FileContent = [1, 2, 3],
                AttachmentName = "data.bin",
                Description = description
            })
            .Save();

        using var inspector = PdfInspector.Load(output);

        var attachment = inspector.Root.GetProperty("attachments").GetProperty("data.bin");
        Assert.That(attachment.GetProperty("description").GetString(), Is.EqualTo(description));
    }

    /// <summary>
    /// qpdf explains how to solve this error with the options of its command line tool. The message names the matching properties instead.
    /// </summary>
    [Test]
    public void DuplicateAttachmentErrorNamesPropertiesTest()
    {
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddAttachment(new DocumentAttachment { FileContent = [1], AttachmentName = "data.bin" })
            .AddAttachment(new DocumentAttachment { FileContent = [2], AttachmentName = "data.bin", Replace = false });

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());

        Assert.That(exception!.Message, Does.Contain("data.bin").And.Contain("Replace property").And.Contain("different Key"));
        Assert.That(exception.Message, Does.Not.Contain("--replace").And.Not.Contain("--key"));
    }

    /// <summary>
    /// Operations do not share any state, so many of them can run at the same time, also when they read the same input arrays.
    /// Each output carries the number of its operation as an attachment, which detects content mixed up between them.
    /// </summary>
    [Test]
    public void OperationsRunAtTheSameTimeTest()
    {
        var document = GenerateSampleDocument(Colors.Red.Medium, 3, PageSizes.A4);
        var appendix = GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A5);
        var watermark = GenerateSampleDocument(Colors.Blue.Medium, 1, PageSizes.A5);

        var outputs = new byte[64][];

        System.Threading.Tasks.Parallel.For(0, outputs.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 8 }, index =>
        {
            outputs[index] = DocumentOperation
                .Load(document)
                .Merge(appendix)
                .AddOverlay(watermark)
                .AddAttachment(new DocumentAttachment { FileContent = [(byte)index], AttachmentName = "index.bin" })
                .Save();
        });

        Assert.Multiple(() =>
        {
            for (var index = 0; index < outputs.Length; index++)
            {
                Assert.That(GetPageWidths(outputs[index]), Is.EqualTo(new[] { A4Width, A4Width, A4Width, A5Width, A5Width }), $"pages of operation {index}");
                Assert.That(GetLayerWidths(outputs[index]), Is.EqualTo(new int?[] { A5Width, A5Width, A5Width, A5Width, A5Width }), $"overlay of operation {index}");

                using var inspector = PdfInspector.Load(outputs[index]);
                var attachment = inspector.Root.GetProperty("attachments").GetProperty("index.bin");
                Assert.That(inspector.GetStreamData(attachment.GetProperty("preferredcontents")), Is.EqualTo(new[] { (byte)index }), $"attachment of operation {index}");
            }
        });
    }

    [Test]
    public void ErrorNamesBrokenLoadedFileTest()
    {
        var operation = DocumentOperation.Load("not a PDF file"u8.ToArray());

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to Load (14 bytes)"));

        // the internal buffer reference is replaced, not shown next to the description
        Assert.That(exception.Message, Does.Not.Contain("qpdf-buffer"));
    }

    [Test]
    public void ErrorDoesNotShowQpdfMessagePrefixTest()
    {
        var operation = DocumentOperation.Load("not a PDF file"u8.ToArray());

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Not.Contain("qpdfjob json"));
    }

    [Test]
    public void ErrorNamesBrokenMergedFileTest()
    {
        // the size tells the broken file apart from the other merged one
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 2))
            .Merge("not a PDF file"u8.ToArray());

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to Merge (14 bytes)"));
    }

    [Test]
    public void ErrorNamesBrokenOverlayFileTest()
    {
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddOverlay(new DocumentOverlay { FileContent = "not a PDF file"u8.ToArray() });

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to AddOverlay (14 bytes)"));
    }

    /// <summary>
    /// A missing file is rejected when the layer is added, so here it is removed only after that.
    /// The job, which reads the file again when saving, must report it by name.
    /// </summary>
    [Test]
    public void ErrorNamesOverlayFileRemovedBeforeSavingTest()
    {
        GenerateSampleDocument("removed-overlay.pdf", Colors.Green.Medium, 1);

        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddOverlay("removed-overlay.pdf");

        File.Delete("removed-overlay.pdf");

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("removed-overlay.pdf"));
    }

    [Test]
    public void ErrorForOverlayWithIncorrectPasswordTest()
    {
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddOverlay(new DocumentOverlay
            {
                FileContent = EncryptSampleDocument(GenerateSampleDocument(Colors.Green.Medium, 1)),
                Password = "incorrect_password"
            });

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("password"));
    }

    [Test]
    public void ErrorNamesBrokenUnderlayFileTest()
    {
        var operation = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .AddUnderlay(new DocumentOverlay { FileContent = "not a PDF file"u8.ToArray() });

        var exception = Assert.Throws<DocumentOperationException>(() => operation.Save());
        Assert.That(exception!.Message, Does.Contain("in-memory file passed to AddUnderlay (14 bytes)"));
    }

    [Test]
    public void SaveToReadOnlyStreamTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));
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
            .Load(input, "1-3")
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
        var operation = DocumentOperation.Load(input);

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
            .Load(input)
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        var decrypted = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .Decrypt()
            .Save();

        using var inspector = PdfInspector.Load(decrypted);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);

        Assert.Catch(() => DocumentOperation.Load(encrypted, password: "wrong_password").Save());
    }

    [Test]
    public void MergeEncryptedFileFromMemoryTest()
    {
        var encrypted = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 5))
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Merge(encrypted, password: "user_password")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 5));
    }

    [Test]
    public void LinearizeToMemoryTest()
    {
        var input = GenerateSampleDocument(Colors.Red.Medium, 10);

        var output = DocumentOperation
            .Load(input)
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
            .Load(input)
            .ExtendMetadata("<rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\" rdf:about=\"\"></rdf:Description>")
            .Save();

        using var inspector = PdfInspector.Load(output);

        var catalog = inspector.Resolve(inspector.Trailer.GetProperty("/Root"));
        var metadata = inspector.GetStreamText(catalog.GetProperty("/Metadata"));
        Assert.That(metadata, Does.Contain("http://purl.org/dc/elements/1.1/"));
    }

    #endregion

    #region Obsolete Methods

#pragma warning disable CS0618 // the obsolete methods are called on purpose

    [Test]
    public void ObsoleteLoadFileTakesPasswordAsSecondArgumentTest()
    {
        File.WriteAllBytes("obsolete-load-encrypted.pdf", EncryptSampleDocument(GenerateSampleDocument(Colors.Red.Medium, 3)));

        var output = DocumentOperation
            .LoadFile("obsolete-load-encrypted.pdf", "owner_password")
            .Decrypt()
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3));
    }

    [Test]
    public void ObsoleteMergeFileTakesPageSelectorAsSecondArgumentTest()
    {
        GenerateSampleDocument("obsolete-merge-first.pdf", Colors.Red.Medium, 3);
        GenerateSampleDocument("obsolete-merge-second.pdf", Colors.Green.Medium, 5);

        var output = DocumentOperation
            .Load("obsolete-merge-first.pdf")
            .MergeFile("obsolete-merge-second.pdf", "2-3")
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 2));
    }

    [Test]
    public void ObsoleteOverlayFileDrawsLayerAbovePageContentTest()
    {
        GenerateSampleDocument("obsolete-overlay-above-layer.pdf", Colors.Green.Medium, 3);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "obsolete-overlay-above-layer.pdf"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
        Assert.That(IsLayerDrawnAbovePageContent(output), Is.True);
    }

    [Test]
    public void ObsoleteUnderlayFileDrawsLayerBelowPageContentTest()
    {
        GenerateSampleDocument("obsolete-underlay-below-layer.pdf", Colors.Green.Medium, 3);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "obsolete-underlay-below-layer.pdf"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 3);
        Assert.That(IsLayerDrawnAbovePageContent(output), Is.False);
    }

    /// <summary>
    /// The obsolete method keeps the rule it was released with: each layer page is applied once.
    /// The Overlay method repeats a one-page layer file on every page instead.
    /// </summary>
    [Test]
    public void ObsoleteOverlayFileAppliesEachLayerPageOnceTest()
    {
        GenerateSampleDocument("obsolete-overlay-once-layer.pdf", Colors.Green.Medium, 1);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .OverlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "obsolete-overlay-once-layer.pdf"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 1);
    }

    /// <summary>
    /// The obsolete method keeps the rule it was released with: each layer page is applied once.
    /// The Underlay method repeats a one-page layer file on every page instead.
    /// </summary>
    [Test]
    public void ObsoleteUnderlayFileAppliesEachLayerPageOnceTest()
    {
        GenerateSampleDocument("obsolete-underlay-once-layer.pdf", Colors.Green.Medium, 1);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "obsolete-underlay-once-layer.pdf"
            })
            .Save();

        AssertPagesContainWatermark(output, expectedPageCount: 3, watermarkedPageCount: 1);
    }

    /// <summary>
    /// A letterhead as written for the obsolete method: all layer pages are used once, and then the selected page repeats.
    /// The Underlay method would draw only the repeated page.
    /// </summary>
    [Test]
    public void ObsoleteUnderlayFileUsesAllLayerPagesBeforeRepeatedOnesTest()
    {
        var letterhead = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 1, PageSizes.A5))
            .Save();

        File.WriteAllBytes("obsolete-underlay-letterhead.pdf", letterhead);

        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 4))
            .UnderlayFile(new DocumentOperation.LayerConfiguration
            {
                FilePath = "obsolete-underlay-letterhead.pdf",
                RepeatSourcePages = "2"
            })
            .Save();

        Assert.That(GetLayerWidths(output), Is.EqualTo(new int?[] { A4Width, A5Width, A5Width, A5Width }));
    }

    /// <summary>
    /// The obsolete class keeps the property name it was released with, RepeatSourcePages, while the current class calls it RepeatingSourcePages.
    /// An error names the property that the caller has set.
    /// </summary>
    [Test]
    public void ObsoleteNestedLayerClassReportsItsOwnPropertyNamesTest()
    {
        var content = GenerateSampleDocument(Colors.Red.Medium, 1);
        var operation = DocumentOperation.Load(content);

        File.WriteAllBytes("obsolete-layer-property-names.pdf", content);

        Assert.Multiple(() =>
        {
            Assert.That(() => operation.OverlayFile(new DocumentOperation.LayerConfiguration { FilePath = "obsolete-layer-property-names.pdf", TargetPages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("TargetPages"));
            Assert.That(() => operation.OverlayFile(new DocumentOperation.LayerConfiguration { FilePath = "obsolete-layer-property-names.pdf", SourcePages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("SourcePages"));
            Assert.That(() => operation.OverlayFile(new DocumentOperation.LayerConfiguration { FilePath = "obsolete-layer-property-names.pdf", RepeatSourcePages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("RepeatSourcePages"));
            Assert.That(() => operation.UnderlayFile(new DocumentOperation.LayerConfiguration { FilePath = "obsolete-layer-property-names.pdf", RepeatSourcePages = "0" }), Throws.ArgumentException.With.Property("ParamName").EqualTo("RepeatSourcePages"));

            // the obsolete class takes the file only as a path: it has no FileContent property to mention
            Assert.That(() => operation.OverlayFile(new DocumentOperation.LayerConfiguration()), Throws.ArgumentException.With.Message.Contain("FilePath").And.Message.Not.Contain("FileContent"));
            Assert.That(() => operation.UnderlayFile(new DocumentOperation.LayerConfiguration()), Throws.ArgumentException.With.Message.Contain("FilePath").And.Message.Not.Contain("FileContent"));
        });
    }

    /// <summary>
    /// The nested DocumentOperation.LayerConfiguration class passes every setting on to the DocumentOverlay class.
    /// With the source pages selected, the obsolete methods and the current ones give the same qpdf job.
    /// </summary>
    [Test]
    public void ObsoleteNestedLayerClassPassesEverySettingOnTest()
    {
        GenerateSampleDocument("obsolete-layer-settings-input.pdf", Colors.Red.Medium, 4);
        GenerateSampleDocument("obsolete-layer-settings-layer.pdf", Colors.Green.Medium, 3);

        var obsoleteConfiguration = new DocumentOperation.LayerConfiguration
        {
            FilePath = "obsolete-layer-settings-layer.pdf",
            TargetPages = "2-4",
            SourcePages = "1",
            RepeatSourcePages = "3"
        };

        var currentConfiguration = new DocumentOverlay
        {
            FilePath = "obsolete-layer-settings-layer.pdf",
            TargetPages = "2-4",
            SourcePages = "1",
            RepeatingSourcePages = "3"
        };

        Assert.Multiple(() =>
        {
            Assert.That(
                SerializeJob(DocumentOperation.Load("obsolete-layer-settings-input.pdf").OverlayFile(obsoleteConfiguration)),
                Is.EqualTo(SerializeJob(DocumentOperation.Load("obsolete-layer-settings-input.pdf").AddOverlay(currentConfiguration))));

            Assert.That(
                SerializeJob(DocumentOperation.Load("obsolete-layer-settings-input.pdf").UnderlayFile(obsoleteConfiguration)),
                Is.EqualTo(SerializeJob(DocumentOperation.Load("obsolete-layer-settings-input.pdf").AddUnderlay(currentConfiguration))));
        });
    }

    /// <summary>
    /// The current methods read an empty selector as one that is not set. The obsolete methods keep passing it to qpdf, as they were released.
    /// </summary>
    [Test]
    public void ObsoleteLayerMethodsPassEmptySelectorsOnTest()
    {
        GenerateSampleDocument("obsolete-layer-empty-selectors.pdf", Colors.Red.Medium, 2);

        var configuration = new DocumentOperation.LayerConfiguration
        {
            FilePath = "obsolete-layer-empty-selectors.pdf",
            TargetPages = "",
            SourcePages = "",
            RepeatSourcePages = ""
        };

        var obsoleteOperation = DocumentOperation.Load("obsolete-layer-empty-selectors.pdf").OverlayFile(configuration);

        var currentOperation = DocumentOperation.Load("obsolete-layer-empty-selectors.pdf").AddOverlay(new DocumentOverlay
        {
            FilePath = "obsolete-layer-empty-selectors.pdf",
            TargetPages = "",
            SourcePages = "",
            RepeatingSourcePages = ""
        });

        // the job is read as JSON and not compared as text, because its formatting differs between the target frameworks
        using var obsoleteJob = System.Text.Json.JsonDocument.Parse(SerializeJob(obsoleteOperation));
        using var currentJob = System.Text.Json.JsonDocument.Parse(SerializeJob(currentOperation));

        var obsoleteLayer = obsoleteJob.RootElement.GetProperty("overlay")[0];
        var currentLayer = currentJob.RootElement.GetProperty("overlay")[0];

        Assert.Multiple(() =>
        {
            foreach (var selector in new[] { "to", "from", "repeat" })
            {
                Assert.That(obsoleteLayer.GetProperty(selector).GetString(), Is.Empty, selector);
                Assert.That(currentLayer.TryGetProperty(selector, out _), Is.False, selector);
            }
        });
    }

    /// <summary>
    /// The nested DocumentOperation.DocumentAttachment class and DocumentOperation.DocumentAttachmentRelationship enum still work as released:
    /// the obsolete AddAttachment overload passes every setting on, so it gives the same qpdf job as the current class.
    /// The relationships are matched by name, which detects two enums that list their values in a different order.
    /// </summary>
    [Test]
    public void ObsoleteNestedAttachmentClassGivesSameJobAsCurrentClassTest()
    {
        GenerateSampleDocument("obsolete-attachment-input.pdf", Colors.Red.Medium, 1);
        File.WriteAllText("obsolete-attachment.txt", "attachment content");

        var creationDate = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var modificationDate = new DateTime(2025, 6, 7, 8, 9, 10, DateTimeKind.Utc);

        var relationships = Enum
            .GetValues<DocumentOperation.DocumentAttachmentRelationship>()
            .Cast<DocumentOperation.DocumentAttachmentRelationship?>()
            .Append(null);

        Assert.Multiple(() =>
        {
            foreach (var relationship in relationships)
            foreach (var replace in new[] { true, false })
            {
                var obsolete = DocumentOperation.Load("obsolete-attachment-input.pdf").AddAttachment(new DocumentOperation.DocumentAttachment
                {
                    Key = "attachment-key",
                    FilePath = "obsolete-attachment.txt",
                    AttachmentName = "attachment-name.txt",
                    CreationDate = creationDate,
                    ModificationDate = modificationDate,
                    MimeType = "text/plain",
                    Description = "attachment description",
                    Replace = replace,
                    Relationship = relationship
                });

                var current = DocumentOperation.Load("obsolete-attachment-input.pdf").AddAttachment(new DocumentAttachment
                {
                    Key = "attachment-key",
                    FilePath = "obsolete-attachment.txt",
                    AttachmentName = "attachment-name.txt",
                    CreationDate = creationDate,
                    ModificationDate = modificationDate,
                    MimeType = "text/plain",
                    Description = "attachment description",
                    Replace = replace,
                    Relationship = relationship == null ? null : Enum.Parse<DocumentAttachmentRelationship>(relationship.ToString()!)
                });

                Assert.That(SerializeJob(obsolete), Is.EqualTo(SerializeJob(current)), $"relationship: {relationship}, replace: {replace}");
            }
        });
    }

    [Test]
    public void ObsoleteNestedAttachmentRelationshipHasSameMembersAsCurrentEnumTest()
    {
        var obsolete = Enum.GetValues<DocumentOperation.DocumentAttachmentRelationship>().Select(x => (x.ToString(), (int)x));
        var current = Enum.GetValues<DocumentAttachmentRelationship>().Select(x => (x.ToString(), (int)x));

        Assert.That(obsolete, Is.EqualTo(current));
    }

    /// <summary>
    /// An attachment of the current class converts to the obsolete nested class without losing anything, the in-memory content included.
    /// The conversion exists to make calls such as AddAttachment(new() { ... }) choose the current overload.
    /// </summary>
    [Test]
    public void ObsoleteNestedAttachmentClassConvertsFromCurrentClassTest()
    {
        GenerateSampleDocument("obsolete-attachment-conversion-input.pdf", Colors.Red.Medium, 1);

        var content = Encoding.UTF8.GetBytes("attachment content");

        var attachment = new DocumentAttachment
        {
            Key = "attachment-key",
            FileContent = content,
            AttachmentName = "attachment-name.txt",
            CreationDate = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            ModificationDate = new DateTime(2025, 6, 7, 8, 9, 10, DateTimeKind.Utc),
            MimeType = "text/plain",
            Description = "attachment description",
            Replace = false,
            Relationship = DocumentAttachmentRelationship.Supplement
        };

        DocumentOperation.DocumentAttachment converted = attachment;

        var throughObsoleteClass = DocumentOperation.Load("obsolete-attachment-conversion-input.pdf").AddAttachment(converted);
        var direct = DocumentOperation.Load("obsolete-attachment-conversion-input.pdf").AddAttachment(attachment);

        Assert.That(SerializeJobWithoutBufferNames(throughObsoleteClass), Is.EqualTo(SerializeJobWithoutBufferNames(direct)));

        using var inspector = PdfInspector.Load(throughObsoleteClass.Save());
        var saved = inspector.Root.GetProperty("attachments").GetProperty("attachment-key");

        Assert.That(inspector.GetStreamData(saved.GetProperty("preferredcontents")), Is.EqualTo(content));

        // each in-memory input gets a random buffer name, so the names are left out of the comparison
        static string SerializeJobWithoutBufferNames(DocumentOperation operation)
        {
            return System.Text.RegularExpressions.Regex.Replace(SerializeJob(operation), "qpdf-buffer://[0-9a-f]+", "qpdf-buffer://name");
        }
    }

    private static string SerializeJob(DocumentOperation operation)
    {
        return QuestPDF.Qpdf.QpdfJobSerializer.Serialize(operation.Configuration);
    }

    /// <summary>
    /// The loaded file has A4 pages and the merged one A5 pages, so the page widths show where each page comes from.
    /// </summary>
    [Test]
    public void ObsoleteTakePagesAddsPagesOfLoadedFileTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A5))
            .TakePages("1")
            .Save();

        // the selected page is added after the merged pages, rather than selecting pages of the result
        Assert.That(GetPageWidths(output), Is.EqualTo(new[] { A4Width, A4Width, A4Width, A5Width, A5Width, A4Width }));
    }

    /// <summary>
    /// The method was released without a check of its argument, and a null selector took all pages of the loaded file.
    /// </summary>
    [Test]
    public void ObsoleteTakePagesWithNullTakesAllPagesTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3, PageSizes.A4))
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 2, PageSizes.A5))
            .TakePages(null!)
            .Save();

        // as with any other selector, the pages are added after the merged ones
        Assert.That(GetPageWidths(output), Is.EqualTo(new[] { A4Width, A4Width, A4Width, A5Width, A5Width, A4Width, A4Width, A4Width }));
    }

    /// <summary>
    /// A selector with only a suffix selects no pages: without the check, the document would be saved with no pages and no error.
    /// </summary>
    [TestCase("1-")]
    [TestCase(":odd")]
    [TestCase(":even")]
    public void ObsoleteTakePagesRejectsInvalidPageSelectorTest(string pageSelector)
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 3));

        Assert.That(() => operation.TakePages(pageSelector), Throws.ArgumentException.With.Property("ParamName").EqualTo("pageSelector"));
    }

    private static List<int> GetPageWidths(byte[] document)
    {
        using var inspector = PdfInspector.Load(document);

        return inspector.Pages
            .Select(page => inspector.Resolve(page.GetProperty("/MediaBox")))
            .Select(mediaBox => (int)Math.Round(mediaBox[2].GetDouble() - mediaBox[0].GetDouble()))
            .ToList();
    }

    /// <summary>
    /// The method keeps the result it was released with: it removes the encryption as well as the signatures.
    /// </summary>
    [Test]
    public void ObsoleteRemoveRestrictionsRemovesEncryptionAndSignaturesTest()
    {
        var signedAndEncrypted = EncryptSampleDocument(LoadSignedDocument());

        var output = DocumentOperation
            .Load(signedAndEncrypted, password: "owner_password")
            .RemoveRestrictions()
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
        Assert.That(GetSignatureFieldNames(output), Is.Empty);
    }

    /// <summary>
    /// Unlike Decrypt, the method removes only the encryption of the loaded file: the output is still encrypted as configured.
    /// </summary>
    [Test]
    public void ObsoleteRemoveRestrictionsKeepsConfiguredEncryptionTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .RemoveRestrictions()
            .Save();

        using var inspector = PdfInspector.Load(output, "user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    /// <summary>
    /// Unlocks a restricted file and protects the result with new passwords: the order of the two calls does not matter.
    /// </summary>
    [Test]
    public void ObsoleteRemoveRestrictionsBeforeEncryptEncryptsTest()
    {
        var encrypted = EncryptSampleDocument(GenerateSampleDocument(Colors.Red.Medium, 3));

        var output = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .RemoveRestrictions()
            .Encrypt(new DocumentEncryption
            {
                UserPassword = "new_user_password",
                OwnerPassword = "new_owner_password"
            })
            .Save();

        using var inspector = PdfInspector.Load(output, "new_user_password");
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    [Test]
    public void ObsoleteEncryption40BitTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 3))
            .Encrypt(new DocumentOperation.Encryption40Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();

        AssertEncryption(output, expectedRevision: 2, expectedMethod: "RC4");
    }

    [Test]
    public void ObsoleteEncryption40BitAllowModificationTest([Values] bool allowModification)
    {
        GenerateSampleDocument("obsolete-encrypt40-modify-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"obsolete-encrypt40-modify-{allowModification}.pdf";

        DocumentOperation
            .Load("obsolete-encrypt40-modify-input.pdf")
            .Encrypt(new DocumentOperation.Encryption40Bit
            {
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowModification = allowModification
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "modifyother"), Is.EqualTo(allowModification));
    }

    [Test]
    public void ObsoleteEncryption40BitAllowPrintingTest([Values] bool allowPrinting)
    {
        GenerateSampleDocument("obsolete-encrypt40-print-input.pdf", Colors.Red.Medium, 1);

        var outputPath = $"obsolete-encrypt40-print-{allowPrinting}.pdf";

        DocumentOperation
            .Load("obsolete-encrypt40-print-input.pdf")
            .Encrypt(new DocumentOperation.Encryption40Bit
            {
                UserPassword = "",
                OwnerPassword = "owner_password",
                AllowPrinting = allowPrinting
            })
            .Save(outputPath);

        Assert.That(ReadEncryptionCapability(outputPath, "printhigh"), Is.EqualTo(allowPrinting));
    }

    [Test]
    public void ObsoleteEncryption40BitWithoutUserPasswordTest()
    {
        var output = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(new DocumentOperation.Encryption40Bit { OwnerPassword = "owner_password" })
            .Save();

        // the output document should be encrypted, yet possible to open without providing any password
        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.True);
    }

    /// <summary>
    /// A file that already uses the insecure RC4 encryption can still be processed, and the output keeps that encryption.
    /// qpdf needs its weak encryption flag only to apply a new RC4 encryption, not to keep an existing one.
    /// </summary>
    [Test]
    public void OutputKeepsObsolete40BitEncryptionOfLoadedFileTest()
    {
        var encrypted = EncryptSampleDocumentWith40Bit(GenerateSampleDocument(Colors.Red.Medium, 3));

        var output = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .Merge(GenerateSampleDocument(Colors.Green.Medium, 2))
            .Save();

        AssertEncryption(output, expectedRevision: 2, expectedMethod: "RC4");

        using var inspector = PdfInspector.Load(output, "user_password");
        Assert.That(inspector.Pages.Count(), Is.EqualTo(3 + 2));
    }

    [Test]
    public void DecryptRemovesObsolete40BitEncryptionOfLoadedFileTest()
    {
        var encrypted = EncryptSampleDocumentWith40Bit(GenerateSampleDocument(Colors.Red.Medium, 3));

        var output = DocumentOperation
            .Load(encrypted, password: "owner_password")
            .Decrypt()
            .Save();

        using var inspector = PdfInspector.Load(output);
        Assert.That(inspector.Root.GetProperty("encrypt").GetProperty("encrypted").GetBoolean(), Is.False);
    }

    /// <summary>
    /// The last Encrypt call decides, also between the obsolete 40-bit encryption and the current one, in either order.
    /// </summary>
    [Test]
    public void ObsoleteEncryption40BitAndEncryptUseLastSettingsTest()
    {
        var obsolete = new DocumentOperation.Encryption40Bit { UserPassword = "user_password", OwnerPassword = "owner_password" };
        var current = new DocumentEncryption { UserPassword = "user_password", OwnerPassword = "owner_password" };

        var obsoleteLast = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(current)
            .Encrypt(obsolete)
            .Save();

        var currentLast = DocumentOperation
            .Load(GenerateSampleDocument(Colors.Red.Medium, 1))
            .Encrypt(obsolete)
            .Encrypt(current)
            .Save();

        AssertEncryption(obsoleteLast, expectedRevision: 2, expectedMethod: "RC4");
        AssertEncryption(currentLast, expectedRevision: 6, expectedMethod: "AESv3");
    }

    private static byte[] EncryptSampleDocumentWith40Bit(byte[] document)
    {
        return DocumentOperation
            .Load(document)
            .Encrypt(new DocumentOperation.Encryption40Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password"
            })
            .Save();
    }

    /// <summary>
    /// The obsolete 128-bit and 256-bit classes pass every setting on to the EncryptionConfiguration class, so they produce the same qpdf job.
    /// Every combination of the seven switches is compared, which detects a setting that is left out or mixed up with another one.
    /// </summary>
    [Test]
    public void ObsoleteEncryptionClassesGiveSameJobAsEncryptionConfigurationTest()
    {
        GenerateSampleDocument("obsolete-encrypt-forward-input.pdf", Colors.Red.Medium, 1);

        for (var combination = 0; combination < 1 << 7; combination++)
        {
            var settings = Enumerable.Range(0, 7).Select(index => (combination & (1 << index)) != 0).ToArray();

            var obsolete128 = SerializeJob(operation => operation.Encrypt(new DocumentOperation.Encryption128Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password",
                AllowAnnotation = settings[0],
                AllowAssembly = settings[1],
                AllowContentExtraction = settings[2],
                AllowFillingForms = settings[3],
                AllowModification = settings[4],
                AllowPrinting = settings[5],
                EncryptMetadata = settings[6]
            }));

            var obsolete256 = SerializeJob(operation => operation.Encrypt(new DocumentOperation.Encryption256Bit
            {
                UserPassword = "user_password",
                OwnerPassword = "owner_password",
                AllowAnnotation = settings[0],
                AllowAssembly = settings[1],
                AllowContentExtraction = settings[2],
                AllowFillingForms = settings[3],
                AllowModification = settings[4],
                AllowPrinting = settings[5],
                EncryptMetadata = settings[6]
            }));

            Assert.Multiple(() =>
            {
                Assert.That(obsolete128, Is.EqualTo(SerializeCurrentJob(DocumentEncryptionAlgorithm.Aes128, settings)), $"128-bit, combination {combination}");
                Assert.That(obsolete256, Is.EqualTo(SerializeCurrentJob(DocumentEncryptionAlgorithm.Aes256, settings)), $"256-bit, combination {combination}");
            });
        }

        static string SerializeCurrentJob(DocumentEncryptionAlgorithm algorithm, bool[] settings)
        {
            return SerializeJob(operation => operation.Encrypt(new DocumentEncryption
            {
                Algorithm = algorithm,
                UserPassword = "user_password",
                OwnerPassword = "owner_password",
                AllowAnnotation = settings[0],
                AllowAssembly = settings[1],
                AllowContentExtraction = settings[2],
                AllowFillingForms = settings[3],
                AllowModification = settings[4],
                AllowPrinting = settings[5],
                EncryptMetadata = settings[6]
            }));
        }

        static string SerializeJob(Func<DocumentOperation, DocumentOperation> configure)
        {
            var operation = configure(DocumentOperation.Load("obsolete-encrypt-forward-input.pdf"));
            return QuestPDF.Qpdf.QpdfJobSerializer.Serialize(operation.Configuration);
        }
    }

    [Test]
    public void ObsoleteEncryptionClassesRejectInvalidArgumentsTest()
    {
        var operation = DocumentOperation.Load(GenerateSampleDocument(Colors.Red.Medium, 1));

        Assert.Multiple(() =>
        {
            Assert.That(() => operation.Encrypt((DocumentOperation.Encryption40Bit)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));
            Assert.That(() => operation.Encrypt((DocumentOperation.Encryption128Bit)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));
            Assert.That(() => operation.Encrypt((DocumentOperation.Encryption256Bit)null!), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("encryption"));

            Assert.That(() => operation.Encrypt(new DocumentOperation.Encryption40Bit { UserPassword = "user_password" }), Throws.ArgumentException.With.Message.Contains("OwnerPassword"));
        });
    }

    /// <summary>
    /// The obsolete 128-bit and 256-bit classes follow the rules of the EncryptionConfiguration class: a missing owner password is replaced with a random one.
    /// </summary>
    [Test]
    public void ObsoleteEncryptionClassesGenerateMissingOwnerPasswordTest()
    {
        var document = GenerateSampleDocument(Colors.Red.Medium, 1);

        var obsolete128 = DocumentOperation.Load(document).Encrypt(new DocumentOperation.Encryption128Bit { UserPassword = "user_password", OwnerPassword = "" });
        var obsolete256 = DocumentOperation.Load(document).Encrypt(new DocumentOperation.Encryption256Bit { UserPassword = "user_password" });

        Assert.Multiple(() =>
        {
            Assert.That(obsolete128.Configuration.Encrypt!.OwnerPassword, Has.Length.EqualTo(32));
            Assert.That(obsolete256.Configuration.Encrypt!.OwnerPassword, Has.Length.EqualTo(32));
        });
    }

#pragma warning restore CS0618

    #endregion

    private void GenerateSampleDocument(string filePath, Color color, int length)
    {
        File.WriteAllBytes(filePath, GenerateSampleDocument(color, length));
    }

    private static byte[] EncryptSampleDocument(byte[] document)
    {
        return DocumentOperation
            .Load(document)
            .Encrypt(new DocumentEncryption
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