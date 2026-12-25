using System;
using NUnit.Framework;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class ColorTests
{
    private static readonly Color Orange = new(0xFFFF8800);

    #region Alpha (0 - 255)

    [TestCase(0, 0x00FF8800u)]
    [TestCase(1, 0x01FF8800u)]
    [TestCase(128, 0x80FF8800u)]
    [TestCase(255, 0xFFFF8800u)]
    public void WithAlphaSetsAlphaComponentAsNumberFromZeroTo255(byte alpha, uint expected)
    {
        Assert.That(Orange.WithAlpha(alpha).Hex, Is.EqualTo(expected));
    }

    [Test]
    public void WithAlphaReplacesExistingAlphaComponent()
    {
        var halfTransparent = new Color(0x80FF8800);
        
        Assert.That(halfTransparent.WithAlpha(255).Hex, Is.EqualTo(0xFFFF8800));
    }

    #endregion

    #region Opacity (0 - 1)

    [TestCase(0f, 0x00FF8800u)]
    [TestCase(0.25f, 0x3FFF8800u)]
    [TestCase(0.5f, 0x7FFF8800u)]
    [TestCase(1f, 0xFFFF8800u)]
    public void WithOpacitySetsAlphaComponentAsValueFromZeroToOne(float opacity, uint expected)
    {
        Assert.That(Orange.WithOpacity(opacity).Hex, Is.EqualTo(expected));
    }

    [Test]
    public void WithOpacityKeepsColorComponents()
    {
        var color = Colors.Red.Medium.WithOpacity(0.5f);

        Assert.That(color.Red, Is.EqualTo(Colors.Red.Medium.Red));
        Assert.That(color.Green, Is.EqualTo(Colors.Red.Medium.Green));
        Assert.That(color.Blue, Is.EqualTo(Colors.Red.Medium.Blue));
    }

    [Test]
    public void WholeNumberOneMeansAlmostTransparentAlphaButFullOpacity()
    {
        // the two scales have separate methods, so the meaning of the number does not depend on its type
        Assert.That(Orange.WithAlpha(1).Alpha, Is.EqualTo(1));
        Assert.That(Orange.WithOpacity(1).Alpha, Is.EqualTo(255));
    }

    [TestCase(-0.01f)]
    [TestCase(1.01f)]
    [TestCase(128f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void OpacityMustBeValueFromZeroToOne(float opacity)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Orange.WithOpacity(opacity));

        Assert.That(exception.Message, Is.EqualTo("The opacity must be a value from 0 to 1. (Parameter 'opacity')"));
    }

    #endregion

    #region Obsolete WithAlpha(float)

    // The overload is obsolete, but existing code must keep producing the same colors.
    // These tests can be deleted together with the obsolete overload.

#pragma warning disable CS0618
    [TestCase(0f)]
    [TestCase(0.1f)]
    [TestCase(0.25f)]
    [TestCase(0.5f)]
    [TestCase(0.7f)]
    [TestCase(1f)]
    public void ObsoleteWithAlphaOverloadGivesTheSameColorAsWithOpacity(float value)
    {
        Assert.That(Orange.WithAlpha(value), Is.EqualTo(Orange.WithOpacity(value)));
    }

    [Test]
    public void ObsoleteWithAlphaOverloadStillRejectsValuesOutsideRange()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Orange.WithAlpha(1.5f));

        Assert.That(exception.Message, Is.EqualTo("Alpha value must be between 0 and 1. (Parameter 'alpha')"));
    }
#pragma warning restore CS0618

    #endregion
}
