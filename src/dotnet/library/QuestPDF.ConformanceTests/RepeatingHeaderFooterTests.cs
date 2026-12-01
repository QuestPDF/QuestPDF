using QuestPDF.ConformanceTests.TestEngine;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace QuestPDF.ConformanceTests;

internal class RepeatingHeaderFooterTests : ConformanceTestBase
{
    protected override Document GetDocumentUnderTest()
    {
        QuestPDF.Settings.EnableDetailedLayoutErrors = true;

        return Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(600, 975);
                    page.Margin(50);

                    page.Content()
                        .RepeatingHeader(header => header.Column(column =>
                        {
                            column.Item()
                                .ShowOnlyFirstOccurrence()
                                .Height(50)
                                .Width(200)
                                .SemanticImage("First page: header")
                                .Image(Placeholders.Image);

                            column.Item()
                                .SkipFirstOccurrence()
                                .Text("Second page: header");
                        }))
                        .RepeatingFooter(footer => footer.Column(column =>
                        {
                            column.Item()
                                .ShowOnlyFirstOccurrence()
                                .Height(50)
                                .Width(200)
                                .SemanticImage("First page: footer")
                                .Image(Placeholders.Image);

                            column.Item()
                                .SkipFirstOccurrence()
                                .Text("Second page: footer");
                        }))
                        .PaddingVertical(25)
                        .Column(column =>
                        {
                            column.Spacing(25);

                            foreach (var i in Enumerable.Range(1, 15))
                            {
                                column.Item()
                                    .Width(200)
                                    .Height(50)
                                    .Background(Colors.Grey.Lighten3)
                                    .AlignCenter()
                                    .AlignMiddle()
                                    .Text($"Item {i}");
                            }
                        });
                });
            });
    }

    protected override SemanticTreeNode? GetExpectedSemanticTree()
    {
        // the first occurrence of the header and the footer is tagged as regular content,
        // their repetitions on the second page are pagination artifacts and do not appear in the semantic tree
        return ExpectedSemanticTree.DocumentRoot(root =>
        {
            root.Child("Figure", figure => figure
                .Alt("First page: header")
                .Attribute("Layout", "BBox", new[] { 50f, 875f, 250f, 925f }));

            foreach (var i in Enumerable.Range(1, 10))
                root.Child("P");

            root.Child("Figure", figure => figure
                .Alt("First page: footer")
                .Attribute("Layout", "BBox", new[] { 50f, 50f, 250f, 100f }));

            foreach (var i in Enumerable.Range(1, 5))
                root.Child("P");
        });
    }
}
