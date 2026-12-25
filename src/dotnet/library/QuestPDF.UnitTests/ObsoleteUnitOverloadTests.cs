using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Elements;
using QuestPDF.Elements.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

// This file calls the obsolete overloads that accept the Unit enum on purpose.
#pragma warning disable CS0618

namespace QuestPDF.UnitTests;

/// <summary>
/// Every method that accepted the Unit enum is obsolete and forwards to its replacement, which takes a single value in points.
/// There is one test for each obsolete overload. It calls the overload with inches and checks the stored points (1 inch = 72 points).
/// It also checks the neighbouring values, so an overload that sets the wrong place, or too many places, is noticed.
/// This file can be deleted together with the obsolete overloads.
/// </summary>
[TestFixture]
public class ObsoleteUnitOverloadTests
{
    #region Padding

    [Test]
    public void PaddingOfAllSidesIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.Padding(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(72));
        Assert.That(padding.Top, Is.EqualTo(72));
        Assert.That(padding.Right, Is.EqualTo(72));
        Assert.That(padding.Bottom, Is.EqualTo(72));
    }

    [Test]
    public void PaddingHorizontalIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.PaddingHorizontal(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(72));
        Assert.That(padding.Top, Is.EqualTo(0));
        Assert.That(padding.Right, Is.EqualTo(72));
        Assert.That(padding.Bottom, Is.EqualTo(0));
    }

    [Test]
    public void PaddingVerticalIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.PaddingVertical(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(0));
        Assert.That(padding.Top, Is.EqualTo(72));
        Assert.That(padding.Right, Is.EqualTo(0));
        Assert.That(padding.Bottom, Is.EqualTo(72));
    }

    [Test]
    public void PaddingLeftIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.PaddingLeft(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(72));
        Assert.That(padding.Top, Is.EqualTo(0));
        Assert.That(padding.Right, Is.EqualTo(0));
        Assert.That(padding.Bottom, Is.EqualTo(0));
    }

    [Test]
    public void PaddingTopIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.PaddingTop(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(0));
        Assert.That(padding.Top, Is.EqualTo(72));
        Assert.That(padding.Right, Is.EqualTo(0));
        Assert.That(padding.Bottom, Is.EqualTo(0));
    }

    [Test]
    public void PaddingRightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.PaddingRight(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(0));
        Assert.That(padding.Top, Is.EqualTo(0));
        Assert.That(padding.Right, Is.EqualTo(72));
        Assert.That(padding.Bottom, Is.EqualTo(0));
    }

    [Test]
    public void PaddingBottomIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.PaddingBottom(1, Unit.Inch);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(0));
        Assert.That(padding.Top, Is.EqualTo(0));
        Assert.That(padding.Right, Is.EqualTo(0));
        Assert.That(padding.Bottom, Is.EqualTo(72));
    }

    #endregion

    #region Offset

    [Test]
    public void OffsetXIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.OffsetX(1, Unit.Inch);

        var offset = (Offset)container.Child!;
        Assert.That(offset.OffsetX, Is.EqualTo(72));
        Assert.That(offset.OffsetY, Is.EqualTo(0));
    }

    [Test]
    public void OffsetYIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.OffsetY(1, Unit.Inch);

        var offset = (Offset)container.Child!;
        Assert.That(offset.OffsetX, Is.EqualTo(0));
        Assert.That(offset.OffsetY, Is.EqualTo(72));
    }

    [Test]
    public void TranslateXIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.TranslateX(1, Unit.Inch);

        var offset = (Offset)container.Child!;
        Assert.That(offset.OffsetX, Is.EqualTo(72));
        Assert.That(offset.OffsetY, Is.EqualTo(0));
    }

    [Test]
    public void TranslateYIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.TranslateY(1, Unit.Inch);

        var offset = (Offset)container.Child!;
        Assert.That(offset.OffsetX, Is.EqualTo(0));
        Assert.That(offset.OffsetY, Is.EqualTo(72));
    }

    #endregion

    #region Width and height

    // a size without an upper limit has its maximum set to infinity

    [Test]
    public void WidthIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.Width(1, Unit.Inch);

        var constrained = (Constrained)container.Child!;
        Assert.That(constrained.MinWidth, Is.EqualTo(72));
        Assert.That(constrained.MaxWidth, Is.EqualTo(72));
        Assert.That(constrained.MinHeight, Is.EqualTo(0));
        Assert.That(constrained.MaxHeight, Is.EqualTo(float.PositiveInfinity));
    }

    [Test]
    public void MinWidthIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.MinWidth(1, Unit.Inch);

        var constrained = (Constrained)container.Child!;
        Assert.That(constrained.MinWidth, Is.EqualTo(72));
        Assert.That(constrained.MaxWidth, Is.EqualTo(float.PositiveInfinity));
        Assert.That(constrained.MinHeight, Is.EqualTo(0));
        Assert.That(constrained.MaxHeight, Is.EqualTo(float.PositiveInfinity));
    }

    [Test]
    public void MaxWidthIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.MaxWidth(1, Unit.Inch);

        var constrained = (Constrained)container.Child!;
        Assert.That(constrained.MinWidth, Is.EqualTo(0));
        Assert.That(constrained.MaxWidth, Is.EqualTo(72));
        Assert.That(constrained.MinHeight, Is.EqualTo(0));
        Assert.That(constrained.MaxHeight, Is.EqualTo(float.PositiveInfinity));
    }

    [Test]
    public void HeightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.Height(1, Unit.Inch);

        var constrained = (Constrained)container.Child!;
        Assert.That(constrained.MinWidth, Is.EqualTo(0));
        Assert.That(constrained.MaxWidth, Is.EqualTo(float.PositiveInfinity));
        Assert.That(constrained.MinHeight, Is.EqualTo(72));
        Assert.That(constrained.MaxHeight, Is.EqualTo(72));
    }

    [Test]
    public void MinHeightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.MinHeight(1, Unit.Inch);

        var constrained = (Constrained)container.Child!;
        Assert.That(constrained.MinWidth, Is.EqualTo(0));
        Assert.That(constrained.MaxWidth, Is.EqualTo(float.PositiveInfinity));
        Assert.That(constrained.MinHeight, Is.EqualTo(72));
        Assert.That(constrained.MaxHeight, Is.EqualTo(float.PositiveInfinity));
    }

    [Test]
    public void MaxHeightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.MaxHeight(1, Unit.Inch);

        var constrained = (Constrained)container.Child!;
        Assert.That(constrained.MinWidth, Is.EqualTo(0));
        Assert.That(constrained.MaxWidth, Is.EqualTo(float.PositiveInfinity));
        Assert.That(constrained.MinHeight, Is.EqualTo(0));
        Assert.That(constrained.MaxHeight, Is.EqualTo(72));
    }

    #endregion

    #region Border

    [Test]
    public void BorderMethodsAcceptOriginalArgumentName()
    {
        // the argument has been renamed to thickness, code that uses the original name still compiles
        var container = EmptyContainer.Create();

        container
            .Border(value: 1)
            .BorderVertical(value: 2)
            .BorderHorizontal(value: 3)
            .BorderLeft(value: 4)
            .BorderRight(value: 5)
            .BorderTop(value: 6)
            .BorderBottom(value: 7);

        var box = (StyledBox)container.Child;
        Assert.That(box.BorderLeft, Is.EqualTo(4));
        Assert.That(box.BorderRight, Is.EqualTo(5));
        Assert.That(box.BorderTop, Is.EqualTo(6));
        Assert.That(box.BorderBottom, Is.EqualTo(7));
    }

    [Test]
    public void BorderOfAllSidesIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.Border(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(72));
        Assert.That(box.BorderTop, Is.EqualTo(72));
        Assert.That(box.BorderRight, Is.EqualTo(72));
        Assert.That(box.BorderBottom, Is.EqualTo(72));
    }

    [Test]
    public void BorderHorizontalIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.BorderHorizontal(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(0));
        Assert.That(box.BorderTop, Is.EqualTo(72));
        Assert.That(box.BorderRight, Is.EqualTo(0));
        Assert.That(box.BorderBottom, Is.EqualTo(72));
    }

    [Test]
    public void BorderVerticalIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.BorderVertical(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(72));
        Assert.That(box.BorderTop, Is.EqualTo(0));
        Assert.That(box.BorderRight, Is.EqualTo(72));
        Assert.That(box.BorderBottom, Is.EqualTo(0));
    }

    [Test]
    public void BorderLeftIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.BorderLeft(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(72));
        Assert.That(box.BorderTop, Is.EqualTo(0));
        Assert.That(box.BorderRight, Is.EqualTo(0));
        Assert.That(box.BorderBottom, Is.EqualTo(0));
    }

    [Test]
    public void BorderTopIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.BorderTop(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(0));
        Assert.That(box.BorderTop, Is.EqualTo(72));
        Assert.That(box.BorderRight, Is.EqualTo(0));
        Assert.That(box.BorderBottom, Is.EqualTo(0));
    }

    [Test]
    public void BorderRightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.BorderRight(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(0));
        Assert.That(box.BorderTop, Is.EqualTo(0));
        Assert.That(box.BorderRight, Is.EqualTo(72));
        Assert.That(box.BorderBottom, Is.EqualTo(0));
    }

    [Test]
    public void BorderBottomIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.BorderBottom(1, Unit.Inch);

        var box = (StyledBox)container.Child!;
        Assert.That(box.BorderLeft, Is.EqualTo(0));
        Assert.That(box.BorderTop, Is.EqualTo(0));
        Assert.That(box.BorderRight, Is.EqualTo(0));
        Assert.That(box.BorderBottom, Is.EqualTo(72));
    }

    #endregion

    #region Corner radius

    [Test]
    public void CornerRadiusOfAllCornersIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.CornerRadius(1, Unit.Inch);

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(72));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(72));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(72));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(72));
    }

    [Test]
    public void CornerRadiusTopLeftIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.CornerRadiusTopLeft(1, Unit.Inch);

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(72));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(0));
    }

    [Test]
    public void CornerRadiusTopRightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.CornerRadiusTopRight(1, Unit.Inch);

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(72));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(0));
    }

    [Test]
    public void CornerRadiusBottomLeftIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.CornerRadiusBottomLeft(1, Unit.Inch);

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(72));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(0));
    }

    [Test]
    public void CornerRadiusBottomRightIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.CornerRadiusBottomRight(1, Unit.Inch);

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(72));
    }

    #endregion

    #region Line

    [Test]
    public void LineVerticalThicknessIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.LineVertical(1, Unit.Inch);

        var line = (Line)container.Child!;
        Assert.That(line.Type, Is.EqualTo(LineType.Vertical));
        Assert.That(line.Thickness, Is.EqualTo(72));
    }

    [Test]
    public void LineHorizontalThicknessIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.LineHorizontal(1, Unit.Inch);

        var line = (Line)container.Child!;
        Assert.That(line.Type, Is.EqualTo(LineType.Horizontal));
        Assert.That(line.Thickness, Is.EqualTo(72));
    }

    [Test]
    public void LineDashPatternIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container
            .LineHorizontal(1)
            .LineDashPattern([1, 2], Unit.Inch);

        var line = (Line)container.Child!;
        Assert.That(line.DashPattern, Is.EqualTo(new float[] { 72, 144 }));
    }

    #endregion

    #region Page

    [Test]
    public void PageSizeIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.Size(1, 2, Unit.Inch);

        Assert.That(descriptor.Page.MinSize, Is.EqualTo(new Size(72, 144)));
        Assert.That(descriptor.Page.MaxSize, Is.EqualTo(new Size(72, 144)));
    }

    [Test]
    public void PageContinuousSizeIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.ContinuousSize(1, Unit.Inch);

        Assert.That(descriptor.Page.MinSize, Is.EqualTo(new Size(72, 0)));
        Assert.That(descriptor.Page.MaxSize, Is.EqualTo(new Size(72, Size.Max.Height)));
    }

    [Test]
    public void PageMarginOfAllSidesIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.Margin(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(72));
    }

    [Test]
    public void PageMarginHorizontalIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.MarginHorizontal(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(0));
    }

    [Test]
    public void PageMarginVerticalIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.MarginVertical(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(72));
    }

    [Test]
    public void PageMarginLeftIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.MarginLeft(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(0));
    }

    [Test]
    public void PageMarginTopIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.MarginTop(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(0));
    }

    [Test]
    public void PageMarginRightIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.MarginRight(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(72));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(0));
    }

    [Test]
    public void PageMarginBottomIsConvertedToPoints()
    {
        var descriptor = new PageDescriptor();

        descriptor.MarginBottom(1, Unit.Inch);

        Assert.That(descriptor.Page.MarginLeft, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginTop, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginRight, Is.EqualTo(0));
        Assert.That(descriptor.Page.MarginBottom, Is.EqualTo(72));
    }

    [Test]
    public void PageSizeCreatedWithUnitIsConvertedToPoints()
    {
        var pageSize = new PageSize(1, 2, Unit.Inch);

        Assert.That(pageSize.Width, Is.EqualTo(72));
        Assert.That(pageSize.Height, Is.EqualTo(144));
    }

    #endregion

    #region Row, column and multi-column

    [Test]
    public void RowSpacingIsConvertedToPoints()
    {
        var descriptor = new RowDescriptor();

        descriptor.Spacing(1, Unit.Inch);

        Assert.That(descriptor.Row.Spacing, Is.EqualTo(72));
    }

    [Test]
    public void RowConstantItemIsConvertedToPoints()
    {
        var descriptor = new RowDescriptor();

        descriptor.ConstantItem(1, Unit.Inch);

        var item = descriptor.Row.Items.Single();
        Assert.That(item.Type, Is.EqualTo(RowItemType.Fixed));
        Assert.That(item.Size, Is.EqualTo(72));
    }

    [Test]
    public void ColumnSpacingIsConvertedToPoints()
    {
        var descriptor = new ColumnDescriptor();

        descriptor.Spacing(1, Unit.Inch);

        Assert.That(descriptor.Column.Spacing, Is.EqualTo(72));
    }

    [Test]
    public void MultiColumnSpacingIsConvertedToPoints()
    {
        var descriptor = new MultiColumnDescriptor();
        using var multiColumn = descriptor.MultiColumn; // a multi-column that is never disposed fails the Debug test run

        descriptor.Spacing(1, Unit.Inch);

        Assert.That(multiColumn.Spacing, Is.EqualTo(72));
    }

    #endregion

    #region Grid and inlined

    [Test]
    public void GridSpacingOfBothDirectionsIsConvertedToPoints()
    {
        var descriptor = new GridDescriptor();

        descriptor.Spacing(1, Unit.Inch);

        Assert.That(descriptor.Grid.VerticalSpacing, Is.EqualTo(72));
        Assert.That(descriptor.Grid.HorizontalSpacing, Is.EqualTo(72));
    }

    [Test]
    public void GridVerticalSpacingIsConvertedToPoints()
    {
        var descriptor = new GridDescriptor();

        descriptor.VerticalSpacing(1, Unit.Inch);

        Assert.That(descriptor.Grid.VerticalSpacing, Is.EqualTo(72));
        Assert.That(descriptor.Grid.HorizontalSpacing, Is.EqualTo(0));
    }

    [Test]
    public void GridHorizontalSpacingIsConvertedToPoints()
    {
        var descriptor = new GridDescriptor();

        descriptor.HorizontalSpacing(1, Unit.Inch);

        Assert.That(descriptor.Grid.VerticalSpacing, Is.EqualTo(0));
        Assert.That(descriptor.Grid.HorizontalSpacing, Is.EqualTo(72));
    }

    [Test]
    public void InlinedSpacingOfBothDirectionsIsConvertedToPoints()
    {
        var descriptor = new InlinedDescriptor();

        descriptor.Spacing(1, Unit.Inch);

        Assert.That(descriptor.Inlined.VerticalSpacing, Is.EqualTo(72));
        Assert.That(descriptor.Inlined.HorizontalSpacing, Is.EqualTo(72));
    }

    [Test]
    public void InlinedVerticalSpacingIsConvertedToPoints()
    {
        var descriptor = new InlinedDescriptor();

        descriptor.VerticalSpacing(1, Unit.Inch);

        Assert.That(descriptor.Inlined.VerticalSpacing, Is.EqualTo(72));
        Assert.That(descriptor.Inlined.HorizontalSpacing, Is.EqualTo(0));
    }

    [Test]
    public void InlinedHorizontalSpacingIsConvertedToPoints()
    {
        var descriptor = new InlinedDescriptor();

        descriptor.HorizontalSpacing(1, Unit.Inch);

        Assert.That(descriptor.Inlined.VerticalSpacing, Is.EqualTo(0));
        Assert.That(descriptor.Inlined.HorizontalSpacing, Is.EqualTo(72));
    }

    #endregion

    #region Table

    [Test]
    public void TableConstantColumnIsConvertedToPoints()
    {
        var descriptor = new TableColumnsDefinitionDescriptor();

        descriptor.ConstantColumn(1, Unit.Inch);

        var column = descriptor.Columns.Single();
        Assert.That(column.ConstantSize, Is.EqualTo(72));
        Assert.That(column.RelativeSize, Is.EqualTo(0));
    }

    #endregion

    #region Text

    [Test]
    public void ParagraphSpacingOfSimpleTextIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container
            .Text("Sample")
            .ParagraphSpacing(1, Unit.Inch);

        var textBlock = (TextBlock)container.Child!;
        Assert.That(textBlock.ParagraphSpacing, Is.EqualTo(72));
        Assert.That(textBlock.ParagraphFirstLineIndentation, Is.EqualTo(0));
    }

    [Test]
    public void ParagraphFirstLineIndentationOfSimpleTextIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container
            .Text("Sample")
            .ParagraphFirstLineIndentation(1, Unit.Inch);

        var textBlock = (TextBlock)container.Child!;
        Assert.That(textBlock.ParagraphSpacing, Is.EqualTo(0));
        Assert.That(textBlock.ParagraphFirstLineIndentation, Is.EqualTo(72));
    }

    [Test]
    public void ParagraphSpacingOfRichTextIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.Text(text => text.ParagraphSpacing(1, Unit.Inch));

        var textBlock = (TextBlock)container.Child!;
        Assert.That(textBlock.ParagraphSpacing, Is.EqualTo(72));
        Assert.That(textBlock.ParagraphFirstLineIndentation, Is.EqualTo(0));
    }

    [Test]
    public void ParagraphFirstLineIndentationOfRichTextIsConvertedToPoints()
    {
        var container = EmptyContainer.Create();

        container.Text(text => text.ParagraphFirstLineIndentation(1, Unit.Inch));

        var textBlock = (TextBlock)container.Child!;
        Assert.That(textBlock.ParagraphSpacing, Is.EqualTo(0));
        Assert.That(textBlock.ParagraphFirstLineIndentation, Is.EqualTo(72));
    }

    #endregion

    #region Call forms that must keep compiling

    [Test]
    public void CornerRadiusCalledWithoutArgumentsStillSetsZeroRadius()
    {
        var container = EmptyContainer.Create();

        container
            .CornerRadius(5)
            .CornerRadius();

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(0));
    }

    [Test]
    public void CornerRadiusOfEachCornerCalledWithoutArgumentsStillSetsZeroRadius()
    {
        var container = EmptyContainer.Create();

        container
            .CornerRadius(5)
            .CornerRadiusTopLeft()
            .CornerRadiusTopRight()
            .CornerRadiusBottomLeft()
            .CornerRadiusBottomRight();

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(0));
    }

    [Test]
    public void CornerRadiusCalledWithOnlyTheUnitStillSetsZeroRadius()
    {
        var container = EmptyContainer.Create();

        container
            .CornerRadius(5)
            .CornerRadius(unit: Unit.Inch);

        var corners = ((StyledBox)container.Child!).ExtendedConfiguration!;
        Assert.That(corners.BorderRadiusTopLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusTopRight, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomLeft, Is.EqualTo(0));
        Assert.That(corners.BorderRadiusBottomRight, Is.EqualTo(0));
    }

    [Test]
    public void ArgumentsCanStillBePassedByName()
    {
        var container = EmptyContainer.Create();

        container.Padding(unit: Unit.Inch, value: 1);

        var padding = (Padding)container.Child!;
        Assert.That(padding.Left, Is.EqualTo(72));
        Assert.That(padding.Top, Is.EqualTo(72));
        Assert.That(padding.Right, Is.EqualTo(72));
        Assert.That(padding.Bottom, Is.EqualTo(72));
    }

    [Test]
    public void ObsoleteLineDashPatternStillRejectsMissingPattern()
    {
        var line = EmptyContainer.Create().LineHorizontal(1);

        var exception = Assert.Throws<ArgumentNullException>(() => line.LineDashPattern(null!, Unit.Inch));

        Assert.That(exception!.Message, Is.EqualTo("The dash pattern cannot be null. (Parameter 'dashPattern')"));
    }

    #endregion
}
