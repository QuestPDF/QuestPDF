using NUnit.Framework;
using QuestPDF.Fluent;

namespace QuestPDF.UnitTests;

public class InlinedTests
{
    [Test]
    public void SpacingValidatesValue()
    {
        AssertGuard.NotNegative(x => new InlinedDescriptor().Spacing(x));
    }

    [Test]
    public void VerticalSpacingValidatesValue()
    {
        AssertGuard.NotNegative(x => new InlinedDescriptor().VerticalSpacing(x));
    }

    [Test]
    public void HorizontalSpacingValidatesValue()
    {
        AssertGuard.NotNegative(x => new InlinedDescriptor().HorizontalSpacing(x));
    }
}
