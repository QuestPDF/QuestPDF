using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

[TestFixture]
public class RowTests
{
    #region Spacing
    
    [TestCase(float.MinValue)]
    [TestCase(-5)]
    [TestCase(-float.Epsilon)]
    public void NegativeSpacingThrowsException(float spacingValue)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Row(row =>
                {
                    row.Spacing(spacingValue);
                });
        });
        
        Assert.That(exception.Message, Is.EqualTo("The row spacing cannot be negative. (Parameter 'spacing')"));
    }
    
    [TestCase(0)]
    [TestCase(float.Epsilon)]
    [TestCase(10)]
    public void ValidSpacingIsCorrectlyApplied(float spacingValue)
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.Spacing(spacingValue);
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Spacing, Is.EqualTo(spacingValue));
    }
    
    [Test]
    public void SpacingSupportsUnitConversion()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.Spacing(5.Inch());
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Spacing, Is.EqualTo(360));
    }
    
    #endregion
    
    #region Flex Item
    
    [TestCase(-10)]
    [TestCase(-float.Epsilon)]
    [TestCase(0)]
    public void FlexItemCannotHaveWeightSmallerOrEqualToZero(float weight)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Row(row =>
                {
                    row.FlexItem(weight);
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("The flex item weight must be greater than zero. (Parameter 'weight')"));
    }
    
    [TestCase(float.Epsilon)]
    [TestCase(1)]
    [TestCase(5)]
    public void FlexItemMustHaveWeightLargerThanZero(float weight)
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.FlexItem(weight);
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Items.Count, Is.EqualTo(1));
        
        var firstItem = rowContainer?.Items.Single();
        Assert.That(firstItem.Type, Is.EqualTo(RowItemType.Flex));
        Assert.That(firstItem.Size, Is.EqualTo(weight));
    }
    
    [Test]
    public void FlexItemHasWeightOfOneByDefault()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.FlexItem();
        });
        
        var rowContainer = container.Child as Row;
        
        var firstItem = rowContainer?.Items.Single();
        Assert.That(firstItem.Type, Is.EqualTo(RowItemType.Flex));
        Assert.That(firstItem.Size, Is.EqualTo(1));
    }
    
    [Test]
    public void ObsoleteRelativeItemCreatesFlexItem()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
#pragma warning disable CS0618
            row.RelativeItem(3);
#pragma warning restore CS0618
        });
        
        var rowContainer = container.Child as Row;
        
        var firstItem = rowContainer?.Items.Single();
        Assert.That(firstItem.Type, Is.EqualTo(RowItemType.Flex));
        Assert.That(firstItem.Size, Is.EqualTo(3));
    }
    
    #endregion
    
    #region Fixed Item
    
    [TestCase(-10)]
    [TestCase(-float.Epsilon)]
    public void FixedItemCannotHaveWidthSmallerThanZero(float width)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Row(row =>
                {
                    row.FixedItem(width);
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("The fixed item width cannot be negative. (Parameter 'width')"));
    }
    
    [TestCase(0)]
    [TestCase(float.Epsilon)]
    [TestCase(100)]
    public void FixedItemMustHaveWidthLargerOrEqualToZero(float width)
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.FixedItem(width);
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Items.Count, Is.EqualTo(1));
        
        var firstItem = rowContainer?.Items.Single();
        Assert.That(firstItem.Type, Is.EqualTo(RowItemType.Fixed));
        Assert.That(firstItem.Size, Is.EqualTo(width));
    }
    
    [Test]
    public void FixedItemSupportsUnitConversion()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.FixedItem(2.Inch());
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Items.Count, Is.EqualTo(1));
        
        var firstItem = rowContainer?.Items.Single();
        Assert.That(firstItem.Type, Is.EqualTo(RowItemType.Fixed));
        Assert.That(firstItem.Size, Is.EqualTo(144));
    }
    
    [Test]
    public void ObsoleteConstantItemCreatesFixedItem()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
#pragma warning disable CS0618
            row.ConstantItem(100);
#pragma warning restore CS0618
        });
        
        var rowContainer = container.Child as Row;
        
        var firstItem = rowContainer?.Items.Single();
        Assert.That(firstItem.Type, Is.EqualTo(RowItemType.Fixed));
        Assert.That(firstItem.Size, Is.EqualTo(100));
    }
    
    #endregion
    
    [Test]
    public void CompanionHints()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            row.FlexItem(3);
            row.FixedItem(2.Inch());
            row.AutoItem();
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Items.Count, Is.EqualTo(3));
        
        var items = rowContainer?.Items;
        
        Assert.That(items[0].GetCompanionHint(), Is.EqualTo("Flex 3"));
        Assert.That(items[1].GetCompanionHint(), Is.EqualTo("Fixed 144"));
        Assert.That(items[2].GetCompanionHint(), Is.EqualTo("Auto"));
    }
    
    [Test]
    [Repeat(10)]
    public void RowSupportsStatefulOperations()
    {
        var container = EmptyContainer.Create();
        
        container.Row(row =>
        {
            foreach (var i in Enumerable.Range(0, 10))
                row.FlexItem();
        });
        
        var rowContainer = container.Child as Row;
        Assert.That(rowContainer?.Items.Count, Is.EqualTo(10));
        
        rowContainer.ResetState();
        Assert.That(rowContainer.GetState(), Is.EquivalentTo(new bool[10]));
        
        var newState = Enumerable
            .Range(0, 10)
            .Select(x => Random.Shared.Next() % 2 == 0)
            .ToArray();
        
        rowContainer.SetState(newState);
        Assert.That(rowContainer.GetState(), Is.EquivalentTo(newState));
        
        rowContainer.ResetState();
        Assert.That(rowContainer.GetState(), Is.EquivalentTo(new bool[10]));
    }
}