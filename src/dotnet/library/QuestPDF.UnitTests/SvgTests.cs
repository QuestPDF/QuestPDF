using System;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SvgImage = QuestPDF.Infrastructure.SvgImage;

namespace QuestPDF.UnitTests;

public class SvgTests
{
    private const string Circle =
        """
        <svg xmlns="http://www.w3.org/2000/svg" width="200" height="100" viewBox="0 0 200 100">
            <circle cx="100" cy="50" r="40" fill="#2196F3" />
        </svg>
        """;

    [Test]
    public void SvgImageObjectCanBeUsedInMultipleDocuments()
    {
        using var image = SvgImage.FromText(Circle);

        var firstDocumentSize = TestDocument.GetPdfSize(container => container.Svg(image));
        var secondDocumentSize = TestDocument.GetPdfSize(container => container.Svg(image));

        Assert.That(secondDocumentSize, Is.EqualTo(firstDocumentSize));
    }

    [TestCase(null)]
    [TestCase("")]
    public void SvgContentIsRejected(string? svg)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
        {
            EmptyContainer.Create().Svg(svg);
        });

        Assert.That(exception.Message, Is.EqualTo("SVG content cannot be null or empty. (Parameter 'svg')"));
    }
    
    [TestCase("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"200\"")]
    [TestCase("3ri23i0rjowihf89wh9")]
    public void MalformedSvgContentIsRejected(string? svg)
    {
        var exception = Assert.Throws<Exception>(() =>
        {
            EmptyContainer.Create().Svg(svg);
        });

        Assert.That(exception.Message, Is.EqualTo("Cannot decode the provided SVG image."));
    }

    [Test]
    public void ObsoleteFitAreaMethodConfiguresContain()
    {
        var container = EmptyContainer.Create();
#pragma warning disable CS0618
        container.Svg(Circle).FitArea();
#pragma warning restore CS0618

        var image = container.Child as Elements.SvgImage;
        Assert.That(image?.Fit, Is.EqualTo(Elements.ImageFit.Contain));

        // the image is not part of any generated document, so it is released manually
        ((Element)container).ReleaseDisposableChildren();
    }

    [Test]
    public void CompanionHintShowsFitMode()
    {
        var container = EmptyContainer.Create();
        container.Svg(Circle).Contain();

        var image = container.Child as Elements.SvgImage;
        Assert.That(image?.GetCompanionHint(), Is.EqualTo("Contain"));

        // the image is not part of any generated document, so it is released manually
        ((Element)container).ReleaseDisposableChildren();
    }

    [Test]
    public void CompanionLocatesSvgFromRightToLeftWhereItIsDrawn()
    {
        // the 100x50 image is drawn at the right edge of the 300-wide page
        var document = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(300, 200);
                page.Content().ContentFromRightToLeft().Height(50).Svg(Circle);
            });
        });

        var location = TestDocument.GetCompanionLocation(document, "SvgImage");

        Assert.That(location.Left, Is.EqualTo(200));
        Assert.That(location.Top, Is.EqualTo(0));
        Assert.That(location.Right, Is.EqualTo(300));
        Assert.That(location.Bottom, Is.EqualTo(50));
    }
}
