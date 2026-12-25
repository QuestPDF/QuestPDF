using System;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class GuardTests
{
    [TestCase(float.MinValue)]
    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(float.MaxValue)]
    public void FiniteAcceptsEveryFiniteNumber(float value)
    {
        Assert.DoesNotThrow(() => Guard.Finite(value, "Padding"));
    }

    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    public void FiniteRejectsOtherValues(float value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.Finite(value, "Padding"));
        Assert.That(exception.Message, Does.StartWith("The Padding value must be a finite number. NaN and infinity are usually results of a division by zero. (Parameter 'value')"));
    }

    [TestCase(-0f)]
    [TestCase(0)]
    [TestCase(float.Epsilon)]
    [TestCase(float.MaxValue)]
    public void NotNegativeAcceptsZeroAndPositiveNumbers(float value)
    {
        // the negative zero can be a result of a calculation, for example 0 * -1
        Assert.DoesNotThrow(() => Guard.NotNegative(value, "Width"));
    }

    [TestCase(float.MinValue)]
    [TestCase(-1)]
    [TestCase(-float.Epsilon)]
    public void NotNegativeRejectsNegativeNumbers(float value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NotNegative(value, "Width"));
        Assert.That(exception.Message, Does.StartWith("The Width value cannot be negative. (Parameter 'value')"));
    }

    [TestCase(float.Epsilon)]
    [TestCase(float.MaxValue)]
    public void PositiveAcceptsPositiveNumbers(float value)
    {
        Assert.DoesNotThrow(() => Guard.Positive(value, "FontSize"));
    }

    [TestCase(-0f)]
    [TestCase(0)]
    [TestCase(-1)]
    public void PositiveRejectsZeroAndNegativeNumbers(float value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.Positive(value, "FontSize"));
        Assert.That(exception.Message, Does.StartWith("The FontSize value must be greater than zero. (Parameter 'value')"));
    }

    [TestCase(-1)]
    [TestCase(float.Epsilon)]
    public void NotZeroAcceptsOtherNumbers(float value)
    {
        Assert.DoesNotThrow(() => Guard.NotZero(value, "Scale"));
    }

    [TestCase(-0f)]
    [TestCase(0)]
    public void NotZeroRejectsZero(float value)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NotZero(value, "Scale"));
        Assert.That(exception.Message, Does.StartWith("The Scale value cannot be zero. (Parameter 'value')"));
    }

    [Test]
    public void InfinityIsAcceptedOnlyOnRequest()
    {
        Assert.DoesNotThrow(() => Guard.NotNegative(float.PositiveInfinity, "MaxWidth", allowInfinity: true));
        Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NotNegative(float.PositiveInfinity, "Width"));

        var negativeInfinityException = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NotNegative(float.NegativeInfinity, "MaxWidth", allowInfinity: true));
        Assert.That(negativeInfinityException.Message, Does.StartWith("The MaxWidth value cannot be negative."));

        var notNumberException = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NotNegative(float.NaN, "MaxWidth", allowInfinity: true));
        Assert.That(notNumberException.Message, Does.StartWith("The MaxWidth value must be a number."));
    }

    [Test]
    public void ExceptionContainsNameAndValueOfArgument()
    {
        var spacing = -5f;
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Guard.NotNegative(spacing, "Spacing"));

        Assert.That(exception.ParamName, Is.EqualTo("spacing"));
        Assert.That(exception.ActualValue, Is.EqualTo(-5f));
        Assert.That(exception.Message, Does.StartWith("The Spacing value cannot be negative. (Parameter 'spacing')"));
    }

    [Test]
    public void StackTraceStartsInThePublicMethod()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => EmptyContainer.Create().Width(-5));

        var firstFrame = exception.StackTrace?.TrimStart().Split('\n')[0];
        Assert.That(firstFrame, Does.Contain("ConstrainedExtensions.Width("));
    }

    [Test]
    public void DocumentWithNaNIsNotGeneratedWithMissingContent()
    {
        var done = 0f;
        var total = 0f;

        // before, this document was generated without the second row item and without the text below the row
        var document = Document.Create(document => document.Page(page =>
        {
            page.Content().Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.FlexItem(1 + done / total).Text("done");
                    row.FlexItem().Text("remaining");
                });

                column.Item().Text("Total amount due");
            });
        }));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => document.GeneratePdf());
        Assert.That(exception.Message, Does.StartWith("The FlexItem value must be a finite number. NaN and infinity are usually results of a division by zero. (Parameter 'weight')"));
    }
}
