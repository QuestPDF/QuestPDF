using QuestPDF.ConformanceTests.TestEngine;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.ConformanceTests;

/// <summary>
/// Links defined as text spans (TextDescriptor.Hyperlink / TextDescriptor.SectionLink) must have their annotations
/// owned by a Link structure element (ISO 14289-1:2014, 7.18.5), not by the paragraph containing them.
/// </summary>
internal class InlineLinkTests : ConformanceTestBase
{
    private const string Url = "https://www.questpdf.com";

    protected override Document GetDocumentUnderTest()
    {
        return Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Margin(60);
                    page.DefaultTextStyle(x => x.FontSize(16));

                    page.Content()
                        .PaddingVertical(25)
                        .Column(column =>
                        {
                            column.Spacing(15);

                            column.Item()
                                .SemanticHeading1()
                                .Text("Conformance Test: Inline Links")
                                .FontSize(24)
                                .Bold()
                                .FontColor(Colors.Blue.Darken2);

                            column.Item().Text(text =>
                            {
                                text.Span("Please visit ");
                                text.Hyperlink("the QuestPDF website", Url).Underline().FontColor(Colors.Blue.Darken2);
                                text.Span(" to learn more.");
                            });

                            // the hyperlink wraps onto multiple lines and produces multiple annotations
                            column.Item().Width(150).Text(text =>
                            {
                                text.Span("This sentence contains ");
                                text.Hyperlink("a long hyperlink wrapping onto several lines", Url).Underline().FontColor(Colors.Blue.Darken2);
                                text.Span(".");
                            });

                            // explicit Link tag directly wrapping the text: no intermediate paragraph, no nested Link
                            column.Item()
                                .SemanticLink("Link to the QuestPDF website")
                                .Text(text => text.Hyperlink("QuestPDF website", Url).Underline().FontColor(Colors.Blue.Darken2));

                            // explicit Link tag wrapping the text indirectly: still no paragraph and no nested Link
                            column.Item()
                                .SemanticLink("Padded link to the QuestPDF website")
                                .PaddingLeft(10)
                                .AlignCenter()
                                .Text(text => text.Hyperlink("Padded QuestPDF website", Url).Underline().FontColor(Colors.Blue.Darken2));

                            // explicit Link tag wrapping several texts and another semantic tag in between
                            column.Item()
                                .SemanticLink("Link group")
                                .Column(linkColumn =>
                                {
                                    linkColumn.Item().Text(text => text.Hyperlink("First line of the link", Url));
                                    linkColumn.Item().SemanticSpan().Text(text => text.Hyperlink("Second line of the link", Url));
                                });

                            column.Item().Text(text =>
                            {
                                text.Span("Jump to ");
                                text.SectionLink("the target section", "target").Underline().FontColor(Colors.Blue.Darken2);
                                text.Span(".");
                            });

                            column.Item().PageBreak();

                            column.Item()
                                .Section("target")
                                .SemanticHeading2()
                                .Text("Target section")
                                .FontSize(20)
                                .Bold();
                        });

                    // the footer repeats on every page: only its first occurrence is content, the rest are artifacts
                    page.Footer().Text(text =>
                    {
                        text.Span("Source: ");
                        text.Hyperlink("questpdf.com", Url).Underline().FontColor(Colors.Blue.Darken2);
                    });
                });
            });
    }

    protected override SemanticTreeNode? GetExpectedSemanticTree()
    {
        return ExpectedSemanticTree.DocumentRoot(root =>
        {
            root.Child("H1", h1 => h1.Alt("Conformance Test: Inline Links"));

            root.Child("P", p => p.Child("Link", link => link.Alt("the QuestPDF website")));
            root.Child("P", p => p.Child("Link", link => link.Alt("a long hyperlink wrapping onto several lines")));
            root.Child("Link", link => link.Alt("Link to the QuestPDF website"));
            root.Child("Link", link => link.Alt("Padded link to the QuestPDF website"));
            root.Child("Link", link =>
            {
                link.Alt("Link group");
                link.Child("Span");
            });
            root.Child("P", p => p.Child("Link", link => link.Alt("the target section")));

            root.Child("P", p => p.Child("Link", link => link.Alt("questpdf.com")));

            root.Child("H2", h2 => h2.Alt("Target section"));
        });
    }
}
