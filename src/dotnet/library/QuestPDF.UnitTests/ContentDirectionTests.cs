using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

[TestFixture]
public class ContentDirectionTests
{
    #region Container

    [Test]
    public void ContainerMethodSetsLeftToRightDirection()
    {
        var container = EmptyContainer.Create();

        container.ContentDirectionFromLeftToRight();

        var setter = container.Child as ContentDirectionSetter;
        Assert.That(setter?.ContentDirection, Is.EqualTo(ContentDirection.LeftToRight));
    }

    [Test]
    public void ContainerMethodSetsRightToLeftDirection()
    {
        var container = EmptyContainer.Create();

        container.ContentDirectionFromRightToLeft();

        var setter = container.Child as ContentDirectionSetter;
        Assert.That(setter?.ContentDirection, Is.EqualTo(ContentDirection.RightToLeft));
    }

    #endregion

    #region Page

    [Test]
    public void PageHasNoDirectionOfItsOwnByDefault()
    {
        var page = new PageDescriptor();

        Assert.That(page.Page.ContentDirection, Is.Null);
    }

    [Test]
    public void PageMethodSetsLeftToRightDirection()
    {
        var page = new PageDescriptor();

        page.ContentDirectionFromLeftToRight();

        Assert.That(page.Page.ContentDirection, Is.EqualTo(ContentDirection.LeftToRight));
    }

    [Test]
    public void PageMethodSetsRightToLeftDirection()
    {
        var page = new PageDescriptor();

        page.ContentDirectionFromRightToLeft();

        Assert.That(page.Page.ContentDirection, Is.EqualTo(ContentDirection.RightToLeft));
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
        var rightToLeftPage = new BoxesDocument { ConfigurePage = page => page.ContentDirectionFromRightToLeft() };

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

        var document = new BoxesDocument { ConfigurePage = page => page.ContentDirectionFromLeftToRight() };
        document.Settings.ContentDirection = ContentDirection.RightToLeft;

        Assert.That(GenerateImage(document), Is.EqualTo(GenerateImage(leftToRight)));
    }

    #endregion

    #region Obsolete methods

    [Test]
    public void ObsoleteContainerMethodsSetTheSameDirectionAsTheirReplacements()
    {
        var leftToRight = EmptyContainer.Create();
        var rightToLeft = EmptyContainer.Create();

#pragma warning disable CS0618
        leftToRight.ContentFromLeftToRight();
        rightToLeft.ContentFromRightToLeft();
#pragma warning restore CS0618

        Assert.That((leftToRight.Child as ContentDirectionSetter)?.ContentDirection, Is.EqualTo(ContentDirection.LeftToRight));
        Assert.That((rightToLeft.Child as ContentDirectionSetter)?.ContentDirection, Is.EqualTo(ContentDirection.RightToLeft));
    }

    [Test]
    public void ObsoletePageMethodsSetTheSameDirectionAsTheirReplacements()
    {
        var leftToRight = new PageDescriptor();
        var rightToLeft = new PageDescriptor();

#pragma warning disable CS0618
        leftToRight.ContentFromLeftToRight();
        rightToLeft.ContentFromRightToLeft();
#pragma warning restore CS0618

        Assert.That(leftToRight.Page.ContentDirection, Is.EqualTo(ContentDirection.LeftToRight));
        Assert.That(rightToLeft.Page.ContentDirection, Is.EqualTo(ContentDirection.RightToLeft));
    }

    #endregion
}
