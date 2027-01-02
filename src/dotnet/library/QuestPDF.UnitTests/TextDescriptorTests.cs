using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Elements;
using QuestPDF.Elements.Text;
using QuestPDF.Elements.Text.Items;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class TextDescriptorTests
{
    [Test]
    public void ParagraphSpacingOfSimpleTextValidatesValue()
    {
        AssertGuard.NotNegative(x => EmptyContainer.Create().Text("text").ParagraphSpacing(x));
    }

    [Test]
    public void ParagraphSpacingOfRichTextValidatesValue()
    {
        AssertGuard.NotNegative(x => EmptyContainer.Create().Text(text => text.ParagraphSpacing(x)));
    }

    [Test]
    public void ParagraphFirstLineIndentationOfSimpleTextValidatesValue()
    {
        AssertGuard.NotNegative(x => EmptyContainer.Create().Text("text").ParagraphFirstLineIndentation(x));
    }

    [Test]
    public void ParagraphFirstLineIndentationOfRichTextValidatesValue()
    {
        AssertGuard.NotNegative(x => EmptyContainer.Create().Text(text => text.ParagraphFirstLineIndentation(x)));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void ClampLinesOfSimpleTextMustBeGreaterThanZero(int maxLines)
    {
        var text = EmptyContainer.Create().Text("text");

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => text.ClampLines(maxLines));
        Assert.That(exception.Message, Does.StartWith("The ClampLines value must be greater than zero. (Parameter 'maxLines')"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void ClampLinesOfRichTextMustBeGreaterThanZero(int maxLines)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => EmptyContainer.Create().Text(text => text.ClampLines(maxLines)));
        Assert.That(exception.Message, Does.StartWith("The ClampLines value must be greater than zero. (Parameter 'maxLines')"));
    }

    [Test]
    public void ClampLinesOfSimpleTextUsesDefaultEllipsisWhenNull()
    {
        var container = EmptyContainer.Create();
        container.Text("text").ClampLines(2, null);

        Assert.That(((TextBlock)container.Child!).LineClampEllipsis, Is.EqualTo(TextDescriptor.DefaultLineClampEllipsis));
    }

    [Test]
    public void ClampLinesOfRichTextUsesDefaultEllipsisWhenNull()
    {
        var container = EmptyContainer.Create();
        container.Text(text => text.ClampLines(2, null));

        Assert.That(((TextBlock)container.Child!).LineClampEllipsis, Is.EqualTo(TextDescriptor.DefaultLineClampEllipsis));
    }

    [Test]
    public void DefaultTextStylesOfRichTextAreCombined()
    {
        var container = EmptyContainer.Create();

        container.Text(text =>
        {
            text.DefaultTextStyle(x => x.FontColor(Colors.Red.Medium).FontSize(10));
            text.DefaultTextStyle(TextStyle.Default.Bold());
            text.DefaultTextStyle(x => x.FontSize(20));
        });

        var style = ((DefaultTextStyle)container.Child!).TextStyle;

        Assert.That(style.Color, Is.EqualTo(Colors.Red.Medium));
        Assert.That(style.FontWeight, Is.EqualTo(FontWeight.Bold));
        Assert.That(style.Size, Is.EqualTo(20));
    }

    #region Obsolete Line And EmptyLine

    // The Line and EmptyLine methods are obsolete, but existing code must keep producing the same documents.
    // These tests can be deleted together with the obsolete methods.

    [Test]
    public void ObsoleteLineAppendsTextFollowedByLineBreak()
    {
        var container = EmptyContainer.Create();

        container.Text(text =>
        {
#pragma warning disable CS0618
            text.Line("First").Bold();
            text.Line("Second");
#pragma warning restore CS0618
        });

        var spans = GetTextBlockSpans(container);

        Assert.That(spans.Select(x => x.Text), Is.EqualTo(new[] { "First\n", "Second\n" }));
        Assert.That(spans[0].Style.FontWeight, Is.EqualTo(FontWeight.Bold));
        Assert.That(spans[1].Style.FontWeight, Is.Null);
    }

    [Test]
    public void ObsoleteLineTreatsNullAsEmptyText()
    {
        var container = EmptyContainer.Create();

        container.Text(text =>
        {
#pragma warning disable CS0618
            text.Line(null);
#pragma warning restore CS0618
        });

        var spans = GetTextBlockSpans(container);

        Assert.That(spans.Select(x => x.Text), Is.EqualTo(new[] { "\n" }));
    }

    [Test]
    public void ObsoleteEmptyLineAppendsLineBreak()
    {
        var container = EmptyContainer.Create();

        container.Text(text =>
        {
            text.Span("First");
#pragma warning disable CS0618
            text.EmptyLine().FontSize(30);
#pragma warning restore CS0618
            text.Span("Second");
        });

        var spans = GetTextBlockSpans(container);

        Assert.That(spans.Select(x => x.Text), Is.EqualTo(new[] { "First", "\n", "Second" }));
        Assert.That(spans[1].Style.Size, Is.EqualTo(30));
    }

    private static TextBlockSpan[] GetTextBlockSpans(IContainer container)
    {
        var textBlock = (TextBlock)container.Child!;
        return textBlock.Items.Cast<TextBlockSpan>().ToArray();
    }

    #endregion
}
