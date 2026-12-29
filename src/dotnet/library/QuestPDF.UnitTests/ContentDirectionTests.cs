using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

[TestFixture]
public class ContentDirectionTests
{
    #region Page

    [Test]
    public void PageHasNoDirectionOfItsOwnByDefault()
    {
        var page = new PageDescriptor();

        Assert.That(page.Page.ContentDirection, Is.Null);
    }

    #endregion

    #region Document settings

    /// <summary>
    /// Two boxes placed in a row on a 200-wide page. The red one is first:
    /// it is at the left edge of the page in the left-to-right direction, and at the right edge otherwise.
    /// </summary>
    private sealed class BoxesDocument : IDocument
    {
        public DocumentSettings Settings { get; } = new();
        public Action<PageDescriptor> ConfigurePage { get; init; } = _ => { };

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => Settings;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(200, 100);
                ConfigurePage(page);

                page.Content().Row(row =>
                {
                    row.FixedItem(50).Height(50).Background(Colors.Red.Medium);
                    row.FixedItem(50).Height(50).Background(Colors.Blue.Medium);
                });
            });
        }
    }

    private static byte[] GenerateImage(IDocument document) => document.GenerateImages().Single();

    [Test]
    public void DirectionFromDocumentSettingsAppliesToPagesWithoutTheirOwn()
    {
        var leftToRight = new BoxesDocument();
        var rightToLeftPage = new BoxesDocument { ConfigurePage = page => page.ContentFromRightToLeft() };

        var rightToLeftSettings = new BoxesDocument();
        rightToLeftSettings.Settings.ContentDirection = ContentDirection.RightToLeft;

        Assert.That(GenerateImage(rightToLeftPage), Is.Not.EqualTo(GenerateImage(leftToRight)));

        Assert.That(GenerateImage(rightToLeftSettings), Is.EqualTo(GenerateImage(rightToLeftPage)));
        Assert.That(rightToLeftSettings.GenerateSvg(), Is.EqualTo(rightToLeftPage.GenerateSvg()));
        Assert.That(rightToLeftSettings.GeneratePdf().Length, Is.EqualTo(rightToLeftPage.GeneratePdf().Length));
    }

    [Test]
    public void DirectionFromDocumentSettingsAppliesToCompanionPreview()
    {
        // the preview uses the default settings, with the exception of the content direction, as it changes the layout
        var document = new BoxesDocument();
        document.Settings.ContentDirection = ContentDirection.RightToLeft;

        // the first item of the row is placed at the right edge of the page
        var location = TestDocument.GetCompanionLocation(document, "Background");
        Assert.That(location.Left, Is.EqualTo(150));
        Assert.That(location.Right, Is.EqualTo(200));
    }

    [Test]
    public void DirectionOfPageTakesPrecedenceOverDocumentSettings()
    {
        var leftToRight = new BoxesDocument();

        var document = new BoxesDocument { ConfigurePage = page => page.ContentFromLeftToRight() };
        document.Settings.ContentDirection = ContentDirection.RightToLeft;

        Assert.That(GenerateImage(document), Is.EqualTo(GenerateImage(leftToRight)));
    }

    #endregion
}
