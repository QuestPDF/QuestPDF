using NUnit.Framework;
using QuestPDF.Fluent;

namespace QuestPDF.UnitTests;

public class PageMarginTests
{
    [Test]
    public void MarginValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().Margin(x));
    }

    [Test]
    public void MarginHorizontalValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().MarginHorizontal(x));
    }

    [Test]
    public void MarginVerticalValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().MarginVertical(x));
    }

    [Test]
    public void MarginLeftValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().MarginLeft(x));
    }

    [Test]
    public void MarginTopValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().MarginTop(x));
    }

    [Test]
    public void MarginRightValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().MarginRight(x));
    }

    [Test]
    public void MarginBottomValidatesValue()
    {
        AssertGuard.Finite(x => new PageDescriptor().MarginBottom(x));
    }

    [Test]
    public void MarginCanBeNegative()
    {
        var page = new PageDescriptor();

        page.Margin(-10);

        Assert.That(page.Page.MarginLeft, Is.EqualTo(-10));
        Assert.That(page.Page.MarginTop, Is.EqualTo(-10));
        Assert.That(page.Page.MarginRight, Is.EqualTo(-10));
        Assert.That(page.Page.MarginBottom, Is.EqualTo(-10));
    }
}
