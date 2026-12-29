using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;

namespace QuestPDF.Fluent;

public sealed class MultiColumnDescriptor
{
    internal MultiColumn MultiColumn { get; } = new MultiColumn();

    internal MultiColumnDescriptor()
    {
        
    }
        
    /// <summary>
    /// Configures the horizontal spacing between adjacent columns in the layout.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method affects the visual presentation of the column arrangement.
    /// Positive values increase separation, while negative values may cause overlap.
    /// </para>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks.para"]/*' />
    /// </remarks>
    /// <param name="value">The length in points. To use another unit, convert the number, for example <c>2.Cm()</c>, <c>5.Mm()</c> or <c>0.5.Inch()</c>.</param>
    public void Spacing(float value)
    {
        Guard.NotNegative(value);
        MultiColumn.Spacing = value;
    }
    
    #region Obsolete
    
    /// <inheritdoc cref="Spacing(float)" />
    [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Spacing(5.Mm()).")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [ExcludeFromCodeCoverage]
    public void Spacing(float value, Unit unit)
    {
        Spacing(value.ToPoints(unit));
    }
    
    #endregion
    
    /// <summary>
    /// Defines the number of vertical columns in the layout.
    /// </summary>
    /// <remarks>
    /// This method determines the basic structure of the grid layout.
    /// Setting this value will redistribute the existing elements across the new column count.
    /// </remarks>
    public void Columns(int value = 2)
    {
        if (value < 2)
            throw new ArgumentOutOfRangeException(nameof(value), value, "The MultiColumn element must have at least 2 columns.");
        
        MultiColumn.ColumnCount = value;
    }

    /// <summary>
    /// Controls the content distribution across columns to achieve balanced heights.
    /// </summary>
    /// <remarks>
    /// <para>When enabled: content flow is adjusted to equalize column heights; each column will have approximately the same height.</para>
    /// <para>When disabled: layout occupies the full vertical space, the last column may be shorter or empty, depending on content quantity.</para>
    /// </remarks>
    public void BalanceHeight(bool enable = true)
    {
        MultiColumn.BalanceHeight = enable;
    }

    /// <summary>
    /// Retrieves a container for the primary content to be distributed across multiple columns.
    /// </summary>
    /// <remarks>
    /// The returned container serves as the main content area for the multi-column layout.
    /// It supports all available layout elements and automatically divides its content among the defined columns.
    /// </remarks>
    public IContainer Content()
    {
        if (MultiColumn.Content is not Empty)
            throw new DocumentComposeException("The 'MultiColumn.Content' layer has already been defined. Please call this method only once.");
        
        var container = new Container();
        MultiColumn.Content = container;
        return container;
    }
    
    /// <summary>
    /// Retrieves a container for content positioned between columns in the layout.
    /// </summary>
    /// <remarks>
    /// The container's dimensions are determined by the height of the columns and the configured spacing.
    /// This container supports all available layout elements, allowing for flexible design of inter-column content.
    /// </remarks>
    public IContainer Spacer()
    {
        if (MultiColumn.Spacer is not Empty)
            throw new DocumentComposeException("The 'MultiColumn.Spacer' layer has already been defined. Please call this method only once.");
        
        var container = new Container();
        MultiColumn.Spacer = container;
        
        return container
            .Artifact(SkSemanticNodeSpecialId.LayoutArtifact)
            .Repeat();
    }
}

public static class MultiColumnExtensions
{
    /// <summary>
    /// Creates a multi-column layout within the current container element.
    /// </summary>
    /// <remarks>
    /// A multi-column layout organizes content into vertical columns, similar to a newspaper or magazine layout.
    /// This approach allows for efficient use of horizontal space and can improve readability, especially
    /// for wide containers or screens. The content flows from one column to the next, and the number of
    /// columns can be adjusted based on the container's width or specific design requirements.
    /// </remarks>
    /// <param name="handler">The action to configure the column's content and behavior.</param>
    public static void MultiColumn(this IContainer element, Action<MultiColumnDescriptor> handler)
    {
        var descriptor = new MultiColumnDescriptor();
        handler(descriptor);

        element
            .NonTrackingElement(x => descriptor.MultiColumn.BalanceHeight ? x.ShrinkVertical() : x)
            .Element(descriptor.MultiColumn);
    }
}