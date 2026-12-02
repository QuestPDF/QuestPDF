using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

[TestFixture]
public class LengthExtensionsTests
{
    [Test]
    public void NumbersAreConvertedToPoints()
    {
        Assert.That(25.4.Mm(), Is.EqualTo(72));     // 25.4 mm = 1 inch
        Assert.That(2.54.Cm(), Is.EqualTo(72));     // 2.54 cm = 1 inch
        Assert.That(1.Inch(), Is.EqualTo(72));
    }

    [Test]
    public void MmGivesTheSameResultAsLengthClassForEveryNumberType()
    {
        const int wholeNumber = 5;
        const float singlePrecision = 2.5f;
        const double doublePrecision = 2.5;

        Assert.That(wholeNumber.Mm(), Is.EqualTo(Length.Mm(wholeNumber)));
        Assert.That(singlePrecision.Mm(), Is.EqualTo(Length.Mm(singlePrecision)));
        Assert.That(doublePrecision.Mm(), Is.EqualTo(Length.Mm(doublePrecision)));
    }

    [Test]
    public void CmGivesTheSameResultAsLengthClassForEveryNumberType()
    {
        const int wholeNumber = 5;
        const float singlePrecision = 2.5f;
        const double doublePrecision = 2.5;

        Assert.That(wholeNumber.Cm(), Is.EqualTo(Length.Cm(wholeNumber)));
        Assert.That(singlePrecision.Cm(), Is.EqualTo(Length.Cm(singlePrecision)));
        Assert.That(doublePrecision.Cm(), Is.EqualTo(Length.Cm(doublePrecision)));
    }

    [Test]
    public void InchGivesTheSameResultAsLengthClassForEveryNumberType()
    {
        const int wholeNumber = 5;
        const float singlePrecision = 2.5f;
        const double doublePrecision = 2.5;

        Assert.That(wholeNumber.Inch(), Is.EqualTo(Length.Inch(wholeNumber)));
        Assert.That(singlePrecision.Inch(), Is.EqualTo(Length.Inch(singlePrecision)));
        Assert.That(doublePrecision.Inch(), Is.EqualTo(Length.Inch(doublePrecision)));
    }

    [Test]
    public void NegativeNumbersCanBeConverted()
    {
        Assert.That(-1.Inch(), Is.EqualTo(-72));
        Assert.That((-0.5).Inch(), Is.EqualTo(-36));
    }
}
