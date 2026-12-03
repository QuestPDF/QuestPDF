using System;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class PageSizeTests
{
    [TestCase(-float.Epsilon)]
    [TestCase(-10)]
    [TestCase(float.NegativeInfinity)]
    public void NegativeWidthThrowsException(float width)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PageSize(width, 100));

        Assert.That(exception.ParamName, Is.EqualTo("width"));
        Assert.That(exception.ActualValue, Is.EqualTo(width));
        Assert.That(exception.Message, Does.StartWith("The page size must be greater than or equal to 0."));
    }

    [TestCase(-float.Epsilon)]
    [TestCase(-10)]
    [TestCase(float.NegativeInfinity)]
    public void NegativeHeightThrowsException(float height)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PageSize(100, height));

        Assert.That(exception.ParamName, Is.EqualTo("height"));
        Assert.That(exception.ActualValue, Is.EqualTo(height));
        Assert.That(exception.Message, Does.StartWith("The page size must be greater than or equal to 0."));
    }

    [TestCase(14_400.01f)]
    [TestCase(20_000)]
    [TestCase(float.MaxValue)]
    [TestCase(float.PositiveInfinity)]
    public void WidthLargerThanPdfMaximumThrowsException(float width)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PageSize(width, 100));

        Assert.That(exception.ParamName, Is.EqualTo("width"));
        Assert.That(exception.ActualValue, Is.EqualTo(width));
        Assert.That(exception.Message, Does.StartWith("The page size cannot be larger than 14,400 points (200 inches), the maximum page size of the PDF format."));
    }

    [TestCase(14_400.01f)]
    [TestCase(20_000)]
    [TestCase(float.MaxValue)]
    [TestCase(float.PositiveInfinity)]
    public void HeightLargerThanPdfMaximumThrowsException(float height)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PageSize(100, height));

        Assert.That(exception.ParamName, Is.EqualTo("height"));
        Assert.That(exception.ActualValue, Is.EqualTo(height));
        Assert.That(exception.Message, Does.StartWith("The page size cannot be larger than 14,400 points (200 inches), the maximum page size of the PDF format."));
    }

    [Test]
    public void WidthThatIsNotANumberThrowsException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PageSize(float.NaN, 100));

        Assert.That(exception.ParamName, Is.EqualTo("width"));
        Assert.That((float)exception.ActualValue, Is.NaN);
        Assert.That(exception.Message, Does.StartWith("The page size must be a number."));
    }

    [Test]
    public void HeightThatIsNotANumberThrowsException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PageSize(100, float.NaN));

        Assert.That(exception.ParamName, Is.EqualTo("height"));
        Assert.That((float)exception.ActualValue, Is.NaN);
        Assert.That(exception.Message, Does.StartWith("The page size must be a number."));
    }

    [Test]
    public void ZeroPageSizeIsAllowed()
    {
        var pageSize = new PageSize(0, 0);

        Assert.That(pageSize.Width, Is.EqualTo(0));
        Assert.That(pageSize.Height, Is.EqualTo(0));
    }

    [Test]
    public void PdfMaximumPageSizeIsAllowed()
    {
        var pageSize = new PageSize(14_400, 14_400);

        Assert.That(pageSize.Width, Is.EqualTo(14_400));
        Assert.That(pageSize.Height, Is.EqualTo(14_400));
    }

    [Test]
    public void SizeSetsTheSameMinimumAndMaximumPageSize()
    {
        var page = new PageDescriptor();

        page.Size(300, 400);

        Assert.That(page.Page.MinSize, Is.EqualTo(new Size(300, 400)));
        Assert.That(page.Page.MaxSize, Is.EqualTo(new Size(300, 400)));
    }

    [Test]
    public void ContinuousSizeKeepsTheWidthAndLetsTheHeightGrowUpToPdfMaximum()
    {
        var page = new PageDescriptor();

        page.ContinuousSize(300);

        Assert.That(page.Page.MinSize, Is.EqualTo(new Size(300, 0)));
        Assert.That(page.Page.MaxSize, Is.EqualTo(new Size(300, 14_400)));
    }

    [TestCase(-10)]
    [TestCase(20_000)]
    [TestCase(float.NaN)]
    public void ContinuousSizeWithInvalidWidthThrowsException(float width)
    {
        var page = new PageDescriptor();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => page.ContinuousSize(width));

        Assert.That(exception.ParamName, Is.EqualTo("width"));
    }

    [Test]
    public void InvalidPageSizeStopsDocumentGenerationWithClearError()
    {
        var document = Document.Create(document => document.Page(page => page.Size(20_000, 100)));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => document.GeneratePdf());

        Assert.That(exception.ParamName, Is.EqualTo("width"));
        Assert.That(exception.Message, Does.StartWith("The page size cannot be larger than 14,400 points (200 inches), the maximum page size of the PDF format."));
    }
}
