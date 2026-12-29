using System.Linq;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;

namespace QuestPDF.UnitTests;

public class PageDefaultTextStyleTests
{
    [Test]
    public void StylesAreCombined()
    {
        var page = new PageDescriptor();

        page.DefaultTextStyle(x => x.FontColor(Colors.Red.Medium).FontSize(10));
        page.DefaultTextStyle(TextStyle.Default.Bold());
        page.DefaultTextStyle(x => x.FontSize(20));

        var style = page.Page.DefaultTextStyle;

        Assert.That(style.Color, Is.EqualTo(Colors.Red.Medium));
        Assert.That(style.FontWeight, Is.EqualTo(FontWeight.Bold));
        Assert.That(style.Size, Is.EqualTo(20));
    }

    [Test]
    public void PageAndContainerProduceTheSameDocument()
    {
        TextStyle First(TextStyle style) => style.FontColor(Colors.Red.Medium).FontSize(10).LetterSpacing(0.1f);
        TextStyle Second(TextStyle style) => style.FontSize(20).Underline();

        var stylesOnPage = Document.Create(document => document.Page(page =>
        {
            page.DefaultTextStyle(First);
            page.DefaultTextStyle(Second);
            page.Content().Text("text");
        }));

        var stylesOnContainer = Document.Create(document => document.Page(page =>
        {
            page.Content().DefaultTextStyle(First).DefaultTextStyle(Second).Text("text");
        }));

        Assert.That(ReadLetters(stylesOnPage), Is.EqualTo(ReadLetters(stylesOnContainer)));

        static string[] ReadLetters(IDocument document)
        {
            using var pdf = PdfDocument.Open(document.GeneratePdf());
            return pdf.GetPage(1).Letters.Select(x => $"{x.Value} {x.PointSize} {x.Color} {x.Location}").ToArray();
        }
    }
}
