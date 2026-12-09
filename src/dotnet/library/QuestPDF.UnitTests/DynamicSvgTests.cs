using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class DynamicSvgTests
{
    private const string Rectangle =
        """
        <svg xmlns="http://www.w3.org/2000/svg" width="200" height="100" viewBox="0 0 200 100">
            <rect width="200" height="100" fill="#2196F3" />
        </svg>
        """;

    [Test]
    public void SourceReceivesAvailableSpace()
    {
        Size receivedSize = default;

        Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Content()
                        .Width(40)
                        .Height(60)
                        .Svg(size =>
                        {
                            receivedSize = size;
                            return Rectangle;
                        });
                });
            })
            .GeneratePdf();

        Assert.That(receivedSize.Width, Is.EqualTo(40));
        Assert.That(receivedSize.Height, Is.EqualTo(60));
    }

    [Test]
    public void SourceReturningNullLeavesTheAreaEmpty()
    {
        Assert.DoesNotThrow(() =>
        {
            Document
                .Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Content()
                            .Width(40)
                            .Height(60)
                            .Svg(_ => null);
                    });
                })
                .GeneratePdf();
        });
    }

    [Test]
    public void SourceReturningMalformedSvgIsRejected()
    {
        var exception = Assert.Throws<DocumentDrawingException>(() =>
        {
            Document
                .Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Content()
                            .Width(40)
                            .Height(60)
                            .Svg(_ => "3ri23i0rjowihf89wh9");
                    });
                })
                .GeneratePdf();
        });

        Assert.That(exception.InnerException?.Message, Is.EqualTo("Cannot decode the provided SVG image."));
    }

    [Test]
    public void SourceIsInvokedOnceWhenImageRepeatsOnEveryPage()
    {
        var invocationCount = 0;

        Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Header()
                        .Height(50)
                        .Svg(_ =>
                        {
                            invocationCount++;
                            return Rectangle;
                        });

                    page.Content().Column(column =>
                    {
                        column.Item().Text("First page");
                        column.Item().PageBreak();
                        column.Item().Text("Second page");
                    });
                });
            })
            .GeneratePdf();

        Assert.That(invocationCount, Is.EqualTo(1));
    }
}
