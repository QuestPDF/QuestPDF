using QuestPDF.ConformanceTests.TestEngine;
using QuestPDF.Drawing;
using QuestPDF.Fluent;

namespace QuestPDF.ConformanceTests;

/// <summary>
/// Lazy content is built again in the final rendering pass, which writes the PDF.
/// Each link annotation in it must still be owned by its own Link structure element (ISO 14289-1:2014, 7.18.5),
/// not by a Link built earlier in that pass.
/// </summary>
internal class InlineLinkInLazyContentTests : ConformanceTestBase
{
    private const string Url = "https://www.questpdf.com";

    protected override Document GetDocumentUnderTest()
    {
        return Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Content().Column(column =>
                    {
                        // the Link tag is the first tag that Lazy builds again in the final rendering pass
                        column.Item().Lazy(lazy => lazy.SemanticLink("Outer link").Hyperlink(Url).Text("Outer link"));
                        column.Item().Lazy(lazy => lazy.Text(text => text.Hyperlink("First inline link", Url)));
                        column.Item().Lazy(lazy => lazy.Text(text => text.Hyperlink("Second inline link", Url)));
                    });
                });
            });
    }

    protected override SemanticTreeNode? GetExpectedSemanticTree()
    {
        return ExpectedSemanticTree.DocumentRoot(root =>
        {
            root.Child("Link", link => link.Alt("Outer link").LinkAnnotation("Outer link"));
            root.Child("P", p => p.Child("Link", link => link.Alt("First inline link").LinkAnnotation("First inline link")));
            root.Child("P", p => p.Child("Link", link => link.Alt("Second inline link").LinkAnnotation("Second inline link")));
        });
    }
}
