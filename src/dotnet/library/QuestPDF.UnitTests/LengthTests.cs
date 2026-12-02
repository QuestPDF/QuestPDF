using NUnit.Framework;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

[TestFixture]
public class LengthTests
{
    [TestCase(0, 0)]
    [TestCase(1, 2.8346457f)]
    [TestCase(25.4, 72)]         // 25.4 mm = 1 inch
    [TestCase(50.8, 144)]
    [TestCase(-25.4, -72)]
    public void MmConvertsMillimetresToPoints(double millimetres, float expectedPoints)
    {
        Assert.That(Length.Mm(millimetres), Is.EqualTo(expectedPoints));
    }

    [TestCase(0, 0)]
    [TestCase(1, 28.346457f)]
    [TestCase(2.54, 72)]         // 2.54 cm = 1 inch
    [TestCase(5.08, 144)]
    [TestCase(-2.54, -72)]
    public void CmConvertsCentimetresToPoints(double centimetres, float expectedPoints)
    {
        Assert.That(Length.Cm(centimetres), Is.EqualTo(expectedPoints));
    }

    [TestCase(0, 0)]
    [TestCase(1, 72)]
    [TestCase(0.25, 18)]
    [TestCase(8.5, 612)]         // width of the Letter page
    [TestCase(-1, -72)]
    public void InchConvertsInchesToPoints(double inches, float expectedPoints)
    {
        Assert.That(Length.Inch(inches), Is.EqualTo(expectedPoints));
    }

    [Test]
    public void WholeNumbersAndFloatsAndDoublesGiveTheSameResult()
    {
        const int wholeNumber = 3;
        const float singlePrecision = 3f;
        const double doublePrecision = 3d;

        Assert.That(Length.Cm(wholeNumber), Is.EqualTo(Length.Cm(doublePrecision)));
        Assert.That(Length.Cm(singlePrecision), Is.EqualTo(Length.Cm(doublePrecision)));
    }

    // Documents created before the Length class used single-precision arithmetic for unit conversion.
    // The helpers must keep it: the same conversion done with double precision gives 14.173228 and 28.346457,
    // which would move content by a tiny amount in existing documents.
    [TestCase(5, 14.173229f)]
    [TestCase(10, 28.346458f)]
    public void ConversionUsesSinglePrecisionArithmetic(double millimetres, float expectedPoints)
    {
        Assert.That(Length.Mm(millimetres), Is.EqualTo(expectedPoints));
    }

#pragma warning disable CS0618 // the obsolete Unit enum is used on purpose, to compare both conversions

    [Test]
    public void ResultsAreIdenticalToTheConversionOfTheObsoleteUnitEnum()
    {
        for (var i = -10_000; i <= 10_000; i++)
        {
            var value = i / 100f;

            Assert.That(Length.Mm(value), Is.EqualTo(value.ToPoints(Unit.Millimetre)), $"{value} mm");
            Assert.That(Length.Cm(value), Is.EqualTo(value.ToPoints(Unit.Centimetre)), $"{value} cm");
            Assert.That(Length.Inch(value), Is.EqualTo(value.ToPoints(Unit.Inch)), $"{value} inch");
        }
    }

#pragma warning restore CS0618
}
