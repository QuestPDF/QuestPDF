using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements.Table;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

[TestFixture]
public class TableTests
{
    #region Columns
    
    [TestCase(-10)]
    [TestCase(-float.Epsilon)]
    public void FixedColumnCannotHaveNegativeWidth(float width)
    {
        var descriptor = new TableColumnsDescriptor();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.Fixed(width));

        Assert.That(exception?.Message, Is.EqualTo("The fixed column width cannot be negative. (Parameter 'width')"));
    }

    [TestCase(0)]
    [TestCase(float.Epsilon)]
    [TestCase(50)]
    public void FixedColumnStoresItsWidth(float width)
    {
        var descriptor = new TableColumnsDescriptor();

        descriptor.Fixed(width);

        var column = descriptor.Columns.Single();
        Assert.That(column.ConstantSize, Is.EqualTo(width));
        Assert.That(column.RelativeSize, Is.EqualTo(0));
    }
    
    [Test]
    public void FixedColumnSupportsUnitConversion()
    {
        var descriptor = new TableColumnsDescriptor();
        
        descriptor.Fixed(2.Inch());
        
        var column = descriptor.Columns.Single();
        Assert.That(column.ConstantSize, Is.EqualTo(144));
        Assert.That(column.RelativeSize, Is.EqualTo(0));
    }
    
    [TestCase(-10)]
    [TestCase(-float.Epsilon)]
    [TestCase(0)]
    public void FlexColumnCannotHaveWeightSmallerOrEqualToZero(float weight)
    {
        var descriptor = new TableColumnsDescriptor();
        
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.Flex(weight));

        Assert.That(exception?.Message, Is.EqualTo("Flex column weight must be greater than zero. (Parameter 'weight')"));
    }
    
    [TestCase(float.Epsilon)]
    [TestCase(3)]
    public void FlexColumnStoresItsWeight(float weight)
    {
        var descriptor = new TableColumnsDescriptor();
        
        descriptor.Flex(weight);
        
        var column = descriptor.Columns.Single();
        Assert.That(column.RelativeSize, Is.EqualTo(weight));
        Assert.That(column.ConstantSize, Is.EqualTo(0));
    }
    
    [Test]
    public void FlexColumnHasWeightOfOneByDefault()
    {
        var descriptor = new TableColumnsDescriptor();
        
        descriptor.Flex();
        
        var column = descriptor.Columns.Single();
        Assert.That(column.RelativeSize, Is.EqualTo(1));
        Assert.That(column.ConstantSize, Is.EqualTo(0));
    }
    
    [Test]
    public void ColumnsKeepTheOrderOfCalls()
    {
        var descriptor = new TableColumnsDescriptor();
        
        descriptor.Fixed(50);
        descriptor.Flex(2);
        descriptor.Fixed(125);
        
        Assert.That(descriptor.Columns.Select(x => x.ConstantSize), Is.EqualTo(new[] { 50, 0, 125 }));
        Assert.That(descriptor.Columns.Select(x => x.RelativeSize), Is.EqualTo(new[] { 0, 2, 0 }));
    }
    
    [Test]
    public void ColumnsCannotBeDefinedTwice()
    {
        var exception = Assert.Throws<DocumentComposeException>(() =>
        {
            EmptyContainer
                .Create()
                .Table(table =>
                {
                    table.Columns(columns => columns.Flex());
                    table.Columns(columns => columns.Flex());
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("Table columns have already been defined. Please call the 'Table.Columns' method only once."));
    }
    
    [Test]
    public void TableWithoutColumnsThrowsException()
    {
        var exception = Assert.Throws<DocumentComposeException>(() =>
        {
            EmptyContainer
                .Create()
                .Table(table =>
                {
                    table.Cell();
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("Table should have at least one column. Please call the 'Columns' method to define columns."));
    }
    
    [Test]
    public void ObsoleteColumnsDefinitionDescriptorStillDefinesColumns()
    {
#pragma warning disable CS0618
        var descriptor = new TableColumnsDefinitionDescriptor();
        
        descriptor.ConstantColumn(50);
        descriptor.RelativeColumn(2);
#pragma warning restore CS0618
        
        Assert.That(descriptor.Columns.Select(x => x.ConstantSize), Is.EqualTo(new[] { 50, 0 }));
        Assert.That(descriptor.Columns.Select(x => x.RelativeSize), Is.EqualTo(new[] { 0, 2 }));
    }
    
    #endregion
    
    #region Cell Position

    [Test]
    public void CellStoresItsRowAndColumn()
    {
        var cells = new List<TableCell>();
        var descriptor = new TableCellDescriptor(cells);

        descriptor.Cell().Row(3).Column(2);

        var cell = cells.Single();
        Assert.That(cell.Row, Is.EqualTo(3));
        Assert.That(cell.Column, Is.EqualTo(2));
    }

    [Test]
    public void CellRowCannotBeZero()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Table(table =>
                {
                    table.Columns(columns => columns.Flex());
                    table.Cell().Row(0);
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("The cell row position cannot be 0. Rows are numbered starting with 1. To let the table choose the row, do not call the Row method. (Parameter 'value')"));
    }

    [Test]
    public void CellColumnCannotBeZero()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Table(table =>
                {
                    table.Columns(columns => columns.Flex());
                    table.Cell().Column(0);
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("The cell column position cannot be 0. Columns are numbered starting with 1. To let the table choose the column, do not call the Column method. (Parameter 'value')"));
    }

    #endregion

    #region Cell Span

    [Test]
    public void CellSpansOneRowAndOneColumnByDefault()
    {
        var cells = new List<TableCell>();
        var descriptor = new TableCellDescriptor(cells);

        descriptor.Cell();

        var cell = cells.Single();
        Assert.That(cell.RowSpan, Is.EqualTo(1));
        Assert.That(cell.ColumnSpan, Is.EqualTo(1));
    }

    [Test]
    public void CellStoresItsRowSpanAndColumnSpan()
    {
        var cells = new List<TableCell>();
        var descriptor = new TableCellDescriptor(cells);

        descriptor.Cell().RowSpan(3).ColumnSpan(2);

        var cell = cells.Single();
        Assert.That(cell.RowSpan, Is.EqualTo(3));
        Assert.That(cell.ColumnSpan, Is.EqualTo(2));
    }

    [Test]
    public void CellRowSpanCannotBeZero()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Table(table =>
                {
                    table.Columns(columns => columns.Flex());
                    table.Cell().RowSpan(0);
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("The cell row span cannot be 0. A cell spans at least one row. To span one row, do not call the RowSpan method. (Parameter 'value')"));
    }

    [Test]
    public void CellColumnSpanCannotBeZero()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            EmptyContainer
                .Create()
                .Table(table =>
                {
                    table.Columns(columns => columns.Flex());
                    table.Cell().ColumnSpan(0);
                });
        });

        Assert.That(exception?.Message, Is.EqualTo("The cell column span cannot be 0. A cell spans at least one column. To span one column, do not call the ColumnSpan method. (Parameter 'value')"));
    }

    #endregion
}
