using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.ReportSample.Layouts
{
    public class DifferentHeadersTemplate : IDocument
    {
        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.Margin(40);

                    page.Size(PageSizes.A4);

                    page.Header().Compose(Header);
                    page.Content().Compose(Content);
                    page.Footer().Compose(Footer);
                });
        }

        private void Header(IContainer container)
        {
            container.Background(Colors.Grey.Lighten3).Border(1).Column(column =>
            {
                column.Item().ShowOnlyFirstOccurrence().Padding(5).AlignMiddle().Row(row =>
                {
                    row.RelativeItem(2).AlignMiddle().Text("PRIMARY HEADER").FontColor(Colors.Grey.Darken3).FontSize(30).Bold();
                    row.RelativeItem(1).AlignRight().MinimalBox().AlignMiddle().Background(Colors.Blue.Darken2).Padding(30);
                });
                column.Item().SkipFirstOccurrence().Padding(5).Row(row =>
                {
                    row.RelativeItem(2).Text("SECONDARY HEADER").FontColor(Colors.Grey.Darken3).FontSize(30).Bold();
                    row.RelativeItem(1).AlignRight().MinimalBox().Background(Colors.Blue.Lighten4).Padding(15);
                });
            });
        }

        private void Content(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().PaddingVertical(80).Text("First");
                column.Item().PageBreak();
                column.Item().PaddingVertical(80).Text("Second");
                column.Item().PageBreak();
                column.Item().PaddingVertical(80).Text("Third");
                column.Item().PageBreak();
            });
        }

        private void Footer(IContainer container)
        {
            container.Background(Colors.Grey.Lighten3).Column(column =>
            {
                column.Item().ShowOnlyFirstOccurrence().Background(Colors.Grey.Lighten3).Row(row =>
                {
                    row.RelativeItem().Text(x =>
                    {
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                    row.RelativeItem().AlignRight().Text("Footer for header");
                });

                column.Item().SkipFirstOccurrence().Background(Colors.Grey.Lighten3).Row(row =>
                {
                    row.RelativeItem().Text(x =>
                    {
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                    row.RelativeItem().AlignRight().Text("Footer for every page except header");
                });
            });
        }
    }
}