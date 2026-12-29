using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;

namespace QuestPDF.ConformanceTests;

internal class NumberedFooterLinkTests
{
    [TestCase(PDFA_Conformance.PDFA_3A, PDFUA_Conformance.None, false)]
    [TestCase(PDFA_Conformance.PDFA_3A, PDFUA_Conformance.None, true)]
    [TestCase(PDFA_Conformance.None, PDFUA_Conformance.PDFUA_1, false)]
    [TestCase(PDFA_Conformance.None, PDFUA_Conformance.PDFUA_1, true)]
    public void NumberedFooterTextHasNoLinkAndSeparateLazyLinkKeepsItsLabel(
        PDFA_Conformance pdfa, PDFUA_Conformance pdfua, bool padded)
    {
        const string label = "Return to the document title";

        var document = Document.Create(document =>
        {
            document.Title("Footer links");
            document.Language("en-US");
            
            document.PDFA_Conformance(pdfa);
            document.PDFUA_Conformance(pdfua);
            
            document.Page(page =>
            {
                page.Content().Column(column =>
                {
                    column.Item().Section("title").SemanticHeading1().Text("Title");
                    column.Item().PageBreak();
                    column.Item().Text("Second page");
                });

                page.Footer().Column(column =>
                {
                    var numbered = column.Item().SemanticLink("Numbered footer link");
                    if (padded)
                        numbered = numbered.PaddingLeft(5);

                    numbered.Text(text =>
                    {
                        text.Hyperlink("Website", "https://example.com");
                        text.Span(" on page ");
                        text.CurrentPageNumber();
                    });

                    column.Item().SemanticLink(label).Lazy(container =>
                        container.Text(text => text.SectionLink("Back", "title")));
                });
            });
        });

        using var pdf = PdfDocument.Open(document.GeneratePdf());
        Assert.That(pdf.NumberOfPages, Is.EqualTo(2));
        var first = pdf.GetPage(1);
        var second = pdf.GetPage(2);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Text, Does.Contain("Website on page 1"));
            Assert.That(second.Text, Does.Contain("Website on page 2"));
            Assert.That(first.GetAnnotations().Select(x => x.Content), Is.EqualTo(new[] { label }),
                "Only the separate link should be clickable, with its author-supplied label.");
            Assert.That(second.GetAnnotations(), Is.Empty, "The repeated footer should have no clickable links.");
        }
    }
}
