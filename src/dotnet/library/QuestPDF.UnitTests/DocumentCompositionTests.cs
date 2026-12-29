using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Drawing;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;

namespace QuestPDF.UnitTests;

/// <summary>
/// Mistakes in the structure of a document that were accepted silently, and are now reported with an exception:
/// a document without pages, a Page method called inside another one or during generation,
/// and the PDF/UA conformance requested without a title and a language.
/// </summary>
public class DocumentCompositionTests
{
    private static void ComposePage(PageDescriptor page)
    {
        page.Content().Text("Content");
    }

    #region Document without pages

    private const string MissingPagesMessage = "The document does not contain any pages.";

    [Test]
    public void DocumentWithoutPagesIsRejected()
    {
        var document = Document.Create(_ => { });

        AssertIsRejected(() => document.GeneratePdf(), MissingPagesMessage);
        AssertIsRejected(() => document.GenerateImages().ToList(), MissingPagesMessage);
        AssertIsRejected(() => document.GenerateSvg(), MissingPagesMessage);
    }

    [Test]
    public void DocumentWithoutPagesIsReportedInCompanionPreview()
    {
        var document = Document.Create(_ => { });

        AssertIsRejected(() => DocumentGenerator.GenerateCompanionContent(document).Dispose(), MissingPagesMessage);
    }

    [Test]
    public void DocumentThatAddsNoPagesUnderConditionIsRejected()
    {
        var items = Array.Empty<string>();

        var document = Document.Create(document =>
        {
            foreach (var item in items)
                document.Page(page => page.Content().Text(item));
        });

        AssertIsRejected(() => document.GeneratePdf(), MissingPagesMessage);
    }

    [Test]
    public void MergedDocumentIsRejectedWhenOneOfItsDocumentsHasNoPages()
    {
        var withPage = Document.Create(document => document.Page(ComposePage));
        var withoutPages = Document.Create(_ => { });

        AssertIsRejected(() => Document.Merge(withPage, withoutPages).GeneratePdf(), MissingPagesMessage);
        AssertIsRejected(() => Document.Merge(withPage, withoutPages).UseContinuousPageNumbers().GeneratePdf(), MissingPagesMessage);
    }

    [Test]
    public void DocumentWithoutPagesCanBeComposedInsideAnotherOneThatHasPages()
    {
        var withoutPages = Document.Create(document => document.Title("Report"));

        var document = Document.Create(document =>
        {
            withoutPages.Compose(document);
            document.Page(ComposePage);
        });

        Assert.That(CountPages(document.GeneratePdf()), Is.EqualTo(1));
    }

    #endregion

    #region Page method called in a wrong place

    private const string NestedPageMessage = "The Page method was called inside the handler of another Page method.";
    private const string LatePageMessage = "Pages can be added only while the document is being composed";

    [Test]
    public void PageCalledInsideHandlerOfAnotherPageIsRejected()
    {
        var document = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Content().Text("Outer");
                document.Page(ComposePage);
            });
        });

        AssertIsRejected(() => document.GeneratePdf(), NestedPageMessage);
    }

    [Test]
    public void PageCalledInsideContentOfAnotherPageIsRejected()
    {
        var document = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Content().Column(column =>
                {
                    column.Item().Text("Outer");
                    document.Page(ComposePage);
                });
            });
        });

        AssertIsRejected(() => document.GeneratePdf(), NestedPageMessage);
    }

    [Test]
    public void PageCalledDuringGenerationIsRejected()
    {
        // the content of the Lazy element is created during generation, when the list of pages is already in use
        var document = Document.Create(document =>
        {
            document.Page(page => page.Content().Lazy(content =>
            {
                document.Page(ComposePage);
                content.Text("Content");
            }));
        });

        AssertIsRejected(() => document.GeneratePdf(), LatePageMessage);
    }

    [Test]
    public void PagesCanBeAddedOneAfterAnother()
    {
        var document = Document.Create(document =>
        {
            document.Page(ComposePage);
            document.Page(ComposePage).Page(ComposePage);

            foreach (var _ in Enumerable.Range(0, 3))
                document.Page(ComposePage);
        });

        Assert.That(CountPages(document.GeneratePdf()), Is.EqualTo(6));
    }

    [Test]
    public void PagesCanBeAddedAfterPageHandlerHasFailed()
    {
        var document = Document.Create(document =>
        {
            try
            {
                document.Page(_ => throw new InvalidOperationException());
            }
            catch (InvalidOperationException)
            {
                // the failed page is skipped
            }

            document.Page(ComposePage);
        });

        Assert.That(CountPages(document.GeneratePdf()), Is.EqualTo(1));
    }

    [Test]
    public void AnotherDocumentCanBeGeneratedInsidePageHandler()
    {
        // for example, to place a preview of another document as an image
        var preview = Document.Create(document => document.Page(page =>
        {
            page.Size(200, 100);
            page.Content().Text("Preview");
        }));

        var document = Document.Create(document =>
        {
            document.Page(page =>
            {
                var image = preview.GenerateImages().Single();
                page.Content().Image(image);
            });
        });

        Assert.That(CountPages(document.GeneratePdf()), Is.EqualTo(1));
    }

    #endregion

    #region PDF/UA requires a title and a language

    private static Document CreateDocumentWithPdfUa(string title, string language)
    {
        return Document.Create(document =>
        {
            document.PDFUA_Conformance(PDFUA_Conformance.PDFUA_1);

            if (title != null)
                document.Title(title);

            if (language != null)
                document.Language(language);

            document.Page(ComposePage);
        });
    }

    [TestCase(null, null, "it does not have a title and a language.", "for example: document.Title(\"Annual report\"); document.Language(\"en-US\");")]
    [TestCase(null, "en-US", "it does not have a title.", "for example: document.Title(\"Annual report\"); For")]
    [TestCase("Report", null, "it does not have a language.", "for example: document.Language(\"en-US\"); For")]
    [TestCase("", "  ", "it does not have a title and a language.", "for example: document.Title(\"Annual report\"); document.Language(\"en-US\");")]
    public void PdfUaWithoutTitleOrLanguageIsRejected(string title, string language, string expectedProblem, string expectedExample)
    {
        var document = CreateDocumentWithPdfUa(title, language);

        var exception = Assert.Throws<DocumentComposeException>(() => document.GeneratePdf());

        Assert.That(exception!.Message, Does.Contain("The document requests the PDF/UA conformance"));
        Assert.That(exception.Message, Does.Contain(expectedProblem));
        Assert.That(exception.Message, Does.Contain(expectedExample));
    }

    [Test]
    public void PdfUaWithTitleAndLanguageIsGenerated()
    {
        var pdf = CreateDocumentWithPdfUa("Report", "en-US").GeneratePdf();

        using var result = PdfDocument.Open(pdf);
        Assert.That(result.Information.Title, Is.EqualTo("Report"));
    }

    [Test]
    public void TitleAndLanguageCanBeProvidedByGetMetadata()
    {
        var document = new DocumentWithPdfUa();
        AssertIsRejected(() => document.GeneratePdf(), "it does not have a title and a language.");

        document.Metadata.Title = "Report";
        document.Metadata.Language = "en-US";
        Assert.DoesNotThrow(() => document.GeneratePdf());
    }

    [Test]
    public void TitleAndLanguageAreRequiredOnlyByPdfUa()
    {
        var document = Document.Create(document =>
        {
            // the PDF/A-3A files are tagged too, but that standard does not require a title
            document.PDFA_Conformance(PDFA_Conformance.PDFA_3A);
            document.Page(ComposePage);
        });

        Assert.DoesNotThrow(() => document.GeneratePdf());
    }

    [Test]
    public void TitleAndLanguageAreRequiredOnlyInPdfFiles()
    {
        var document = CreateDocumentWithPdfUa(null, null);

        Assert.DoesNotThrow(() => document.GenerateImages().ToList());
        Assert.DoesNotThrow(() => document.GenerateSvg());
    }

    [Test]
    public void MergedDocumentWithPdfUaRequiresTitleAndLanguageInItsOwnMetadata()
    {
        // metadata set inside the merged documents is not used
        var first = CreateDocumentWithPdfUa("First", "en-US");
        var second = CreateDocumentWithPdfUa("Second", "en-US");

        var settings = new DocumentSettings { PDFUA_Conformance = PDFUA_Conformance.PDFUA_1 };

        var withoutMetadata = Document.Merge(first, second).WithSettings(settings);
        AssertIsRejected(() => withoutMetadata.GeneratePdf(), "please provide them with its WithMetadata method");

        var withMetadata = Document
            .Merge(first, second)
            .WithSettings(settings)
            .WithMetadata(new DocumentMetadata { Title = "Merged", Language = "en-US" });

        Assert.That(CountPages(withMetadata.GeneratePdf()), Is.EqualTo(2));
    }

    private sealed class DocumentWithPdfUa : IDocument
    {
        public DocumentMetadata Metadata { get; } = new();

        public DocumentMetadata GetMetadata() => Metadata;
        public DocumentSettings GetSettings() => new DocumentSettings { PDFUA_Conformance = PDFUA_Conformance.PDFUA_1 };
        public void Compose(IDocumentContainer container) => container.Page(ComposePage);
    }

    #endregion

    #region Helpers

    private static void AssertIsRejected(Action action, string expectedMessage)
    {
        var exception = Assert.Throws<DocumentComposeException>(() => action());
        Assert.That(exception!.Message, Does.Contain(expectedMessage));
    }

    private static int CountPages(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return document.NumberOfPages;
    }

    #endregion
}
