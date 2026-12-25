using System;
using NUnit.Framework;
using QuestPDF.Fluent;

namespace QuestPDF.UnitTests;

public class MultiColumnTests
{
    [TestCase(1)]
    [TestCase(0)]
    [TestCase(-1)]
    public void MultiColumnMustHaveAtLeastTwoColumns(int value)
    {
        var descriptor = new MultiColumnDescriptor();
        using var element = descriptor.MultiColumn;

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.Columns(value));
        Assert.That(exception.Message, Does.StartWith("The MultiColumn element must have at least 2 columns. (Parameter 'value')"));
    }

    [Test]
    public void SpacingValidatesValue()
    {
        var descriptor = new MultiColumnDescriptor();
        using var element = descriptor.MultiColumn;

        AssertGuard.NotNegative(x => descriptor.Spacing(x));
    }
}
