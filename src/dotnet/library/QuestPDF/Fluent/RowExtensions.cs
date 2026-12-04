using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public sealed class RowDescriptor
    {
        internal Row Row { get; } = new();

        internal RowDescriptor()
        {
            
        }
        
        /// <summary>
        /// Adjusts horizontal spacing between items.
        /// </summary>
        /// <param name="spacing">The length in points. To use another unit, convert the number, for example <c>2.Cm()</c>, <c>5.Mm()</c> or <c>0.5.Inch()</c>.</param>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks"]/*' />
        public void Spacing(float spacing)
        {
            if (spacing < 0)
                throw new ArgumentOutOfRangeException(nameof(spacing), "The row spacing cannot be negative.");
            
            Row.Spacing = spacing;
        }

        private IContainer Item(RowItemType type, float size = 0)
        {
            var item = new RowItem
            {
                Type = type,
                Size = size
            };
            
            Row.Items.Add(item);
            return item;
        }
        
        [Obsolete("This element has been renamed since version 2022.2. Please use the FlexItem method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public IContainer RelativeColumn(float size = 1)
        {
            return Item(RowItemType.Flex, size);
        }
        
        [Obsolete("This element has been renamed since version 2022.2. Please use the FixedItem method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public IContainer ConstantColumn(float size)
        {
            return Item(RowItemType.Fixed, size);
        }

        /// <summary>
        /// Adds a new item to the row element. This item takes a share of the width left by other items, in proportion to its weight.
        /// </summary>
        /// <example>
        /// For a row element with a width of 100 points that has three items (a flex item of weight 1, a flex item of weight 5, and a fixed item of 10 points),
        /// the items will occupy sizes of 15 points, 75 points, and 10 points respectively.
        /// </example>
        /// <param name="weight">Decides how the width left by other items is shared between flex items. An item of weight 2 is twice as wide as an item of weight 1.</param>
        /// <returns>The container of the newly added item.</returns>
        public IContainer FlexItem(float weight = 1)
        {
            if (weight <= 0)
                throw new ArgumentOutOfRangeException(nameof(weight), "The flex item weight must be greater than zero.");
            
            return Item(RowItemType.Flex, weight);
        }
        
        /// <summary>
        /// Adds a new item to the row element with a fixed width.
        /// </summary>
        /// <returns>The container of the newly created item.</returns>
        /// <param name="width">The length in points. To use another unit, convert the number, for example <c>2.Cm()</c>, <c>5.Mm()</c> or <c>0.5.Inch()</c>.</param>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks"]/*' />
        public IContainer FixedItem(float width)
        {
            if (width < 0)
                throw new ArgumentOutOfRangeException(nameof(width), "The fixed item width cannot be negative.");
            
            return Item(RowItemType.Fixed, width);
        }

        /// <summary>
        /// Adds a new item to the row element. The size of this item adjusts based on its content.
        /// </summary>
        /// <remarks>
        /// <para>The AutoItem requests as much horizontal space as its content requires.</para>
        /// <para>It doesn't adjust its size based on other items and may frequently result in a <see cref="DocumentLayoutException" />.</para>
        /// <para>It's recommended to use this API in conjunction with the <see cref="ConstrainedExtensions.MaxWidth(IContainer, float)">MaxWidth</see> element.</para>
        /// </remarks>
        /// <returns>The container of the newly created item.</returns>
        public IContainer AutoItem()
        {
            return Item(RowItemType.Auto);
        }
        
        #region Obsolete
        
        /// <inheritdoc cref="Spacing(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Spacing(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void Spacing(float spacing, Unit unit)
        {
            Spacing(spacing.ToPoints(unit));
        }
        
        /// <inheritdoc cref="FlexItem(float)" />
        [Obsolete("This element has been renamed since version 2026.12. Please use the FlexItem method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public IContainer RelativeItem(float size = 1)
        {
            return FlexItem(size);
        }
        
        /// <inheritdoc cref="FixedItem(float)" />
        [Obsolete("This element has been renamed since version 2026.12. Please use the FixedItem method with a value in points, for example: FixedItem(50) or FixedItem(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public IContainer ConstantItem(float size, Unit unit = Unit.Point)
        {
            return FixedItem(size.ToPoints(unit));
        }
        
        #endregion
    }
    
    public static class RowExtensions
    {
        /// <summary>
        /// Draws a collection of elements horizontally.
        /// Depending on the content direction mode, elements will be drawn from left to right, or from right to left.
        /// <br />
        /// <a href="https://www.questpdf.com/api-reference/row.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>Supports paging.</para>
        /// </remarks>
        /// <param name="handler">The action to configure the row's content.</param>
        public static void Row(this IContainer element, Action<RowDescriptor> handler)
        {
            var descriptor = new RowDescriptor();
            handler(descriptor);
            element.Element(descriptor.Row);
        }
    }
}