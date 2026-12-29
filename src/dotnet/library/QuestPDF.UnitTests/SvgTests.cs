using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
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

    [Test]
    public void SvgImageObjectCanBeDrawnByManyThreads()
    {
        // referenced elements, such as gradients, used to be missing when another thread was drawing the same image
        const string circlesWithGradients =
            """
            <svg xmlns="http://www.w3.org/2000/svg" width="200" height="100" viewBox="0 0 200 100">
                <defs>
                    <linearGradient id="gradient"><stop offset="0" stop-color="red" /><stop offset="1" stop-color="blue" /></linearGradient>
                    <circle id="circle" cx="50" cy="50" r="40" fill="url(#gradient)" />
                </defs>
                <use href="#circle" />
                <use href="#circle" x="100" />
            </svg>
            """;

        using var image = SvgImage.FromText(circlesWithGradients);
        var expectedSize = TestDocument.GetPdfSize(container => container.Svg(image));

        var sizes = new int[200];
        Parallel.For(0, sizes.Length, i => sizes[i] = TestDocument.GetPdfSize(container => container.Svg(image)));

        Assert.That(sizes, Is.All.EqualTo(expectedSize));
    }

    [Test]
    public void TooComplexSvgIsReported()
    {
        // every level draws the next one 10 times, so this short content describes 10^12 rectangles
        var levels = Enumerable
            .Range(0, 12)
            .Select(level => $"<g id=\"g{level}\">{string.Concat(Enumerable.Repeat($"<use href=\"#g{level + 1}\" />", 10))}</g>");

        var content = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100\" height=\"100\">{string.Concat(levels)}<rect id=\"g12\" width=\"10\" height=\"10\" /></svg>";

        var exception = Assert.Throws<DocumentDrawingException>(() =>
        {
            TestDocument.GetPdfSize(container => container.Svg(content));
        });

        Assert.That(exception.Message, Is.EqualTo("The provided SVG image is too complex to be drawn."));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("  \n ")]
    public void SvgContentIsRejected(string? svg)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
        {
            EmptyContainer.Create().Svg(svg);
        });

        Assert.That(exception.Message, Is.EqualTo("SVG content cannot be null or empty. (Parameter 'svg')"));
    }
    
    [TestCase("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"200\"")]
    [TestCase("<html></html>")]
    public void MalformedSvgContentIsRejected(string? svg)
    {
        var exception = Assert.Throws<DocumentComposeException>(() =>
        {
            EmptyContainer.Create().Svg(svg);
        });

        Assert.That(exception.Message, Is.EqualTo("Cannot decode the provided SVG image."));
    }

    #region Content Or File Path

    private const string NeitherContentNorFilePathMessage =
        "The provided text is neither SVG content nor a path to an SVG file. " +
        "To load an SVG file without the '.svg' extension, please use the SvgImage.FromFile method. (Parameter 'svg')";
    
    [TestCase("<svg />", true)]
    [TestCase("<?xml version=\"1.0\"?><svg />", true)]
    [TestCase("  \r\n\t<svg />", true)]
    [TestCase("\uFEFF<svg />", true)]
    [TestCase("<html></html>", true)]
    [TestCase("logo.svg", false)]
    [TestCase("Resources/logo.svg", false)]
    [TestCase("C:\\Images\\logo.svg", false)]
    [TestCase("logo", false)]
    [TestCase("   ", false)]
    [TestCase("3ri23i0rjowihf89wh9", false)]
    public void TextStartingWithAngleBracketLooksLikeMarkup(string text, bool expected)
    {
        Assert.That(SvgExtensions.LooksLikeMarkup(text), Is.EqualTo(expected));
    }

    [Test]
    public void LargeSvgContentIsRecognizedByItsBeginningOnly()
    {
        // the content is not valid SVG as a whole; only its first character decides how it is read
        var content = "<svg>" + new string('x', 5_000_000);
        
        Assert.That(SvgExtensions.LooksLikeMarkup(content), Is.True);
    }
    
    [Test]
    public void SvgContentWithLeadingWhitespaceIsDrawn()
    {
        var container = EmptyContainer.Create();
        container.Svg("\n   " + Circle);

        Assert.That(container.Child, Is.InstanceOf<Elements.SvgImage>());
        ((Element)container).ReleaseDisposableChildren();
    }
    
    [TestCase(".svg")]
    [TestCase(".SVG")]
    public void FileWithSvgExtensionIsLoaded(string extension)
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"questpdf-test-{Guid.NewGuid():N}{extension}");
        File.WriteAllText(filePath, Circle);

        try
        {
            var container = EmptyContainer.Create();
            container.Svg(filePath);

            Assert.That(container.Child, Is.InstanceOf<Elements.SvgImage>());
            ((Element)container).ReleaseDisposableChildren();
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Test]
    public void MissingSvgFileIsReported()
    {
        var exception = Assert.Throws<FileNotFoundException>(() =>
        {
            EmptyContainer.Create().Svg("non-existing-file.svg");
        });

        Assert.That(exception.Message, Does.StartWith("File not found under the provided relative path: non-existing-file.svg"));
        Assert.That(exception.FileName, Is.EqualTo("non-existing-file.svg"));
    }
    
    [TestCase("3ri23i0rjowihf89wh9")]
    [TestCase("logo.png")]
    [TestCase("Resources/logo")]
    [TestCase("logo.svg ")]
    public void TextThatIsNeitherSvgContentNorSvgFilePathIsRejected(string text)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
        {
            EmptyContainer.Create().Svg(text);
        });

        Assert.That(exception.Message, Is.EqualTo(NeitherContentNorFilePathMessage));
    }

    [Test]
    public void LongTextThatIsNeitherSvgContentNorSvgFilePathIsNotRepeatedInMessage()
    {
        // e.g. SVG content encoded as Base64
        var text = new string('x', 5_000_000);
        
        var exception = Assert.Throws<ArgumentException>(() =>
        {
            EmptyContainer.Create().Svg(text);
        });

        Assert.That(exception.Message, Is.EqualTo(NeitherContentNorFilePathMessage));
    }

    [Test]
    public void ExistingFileWithoutSvgExtensionIsNotRead()
    {
        // The text may come from an untrusted source, so only a path that ends with .svg is read from the file system.
        // The file contains a correct SVG image: it would be drawn if the method opened it.
        var filePath = Path.Combine(Path.GetTempPath(), $"questpdf-test-{Guid.NewGuid():N}");
        File.WriteAllText(filePath, Circle);

        try
        {
            var exception = Assert.Throws<ArgumentException>(() =>
            {
                EmptyContainer.Create().Svg(filePath);
            });

            Assert.That(exception.Message, Is.EqualTo(NeitherContentNorFilePathMessage));
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    #endregion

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
                page.Content().ContentDirectionFromRightToLeft().Height(50).Svg(Circle);
            });
        });

        var location = TestDocument.GetCompanionLocation(document, "SvgImage");

        Assert.That(location.Left, Is.EqualTo(200));
        Assert.That(location.Top, Is.EqualTo(0));
        Assert.That(location.Right, Is.EqualTo(300));
        Assert.That(location.Bottom, Is.EqualTo(50));
    }
}
