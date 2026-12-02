using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public sealed class ColumnDescriptor
    {
        internal Column Column { get; } = new();

        internal ColumnDescriptor()
        {
            
        }

        /// <summary>
        /// Adjusts vertical spacing between items.
        /// </summary>
        /// <remarks>
        /// <para>Spacing is added only between items that have height. Items of zero height (for example, content hidden with ShowIf) do not receive any spacing.</para>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks.para"]/*' />
        /// </remarks>
        /// <param name="value">The length in points. To use another unit, convert the number, for example <c>2.Cm()</c>, <c>5.Mm()</c> or <c>0.5.Inch()</c>.</param>
        public void Spacing(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), "The column spacing must be a finite number.");
            
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "The column spacing cannot be negative.");
            
            Column.Spacing = value;
        }
        
        /// <summary>
        /// Adds a new item to the column element.
        /// </summary>
        /// <returns>The container of the newly created item.</returns>
        public IContainer Item()
        {
            var container = new Container();
            Column.Items.Add(container);
            return container;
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
    }
    
    public static class ColumnExtensions
    {
        [Obsolete("This element has been renamed since version 2022.2. Please use the 'Column' method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Stack(this IContainer element, Action<ColumnDescriptor> handler)
        {
            element.Column(handler);
        }
        
        /// <summary>
        /// Draws a collection of elements vertically (from top to bottom).
        /// <a href="https://www.questpdf.com/api-reference/column.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// Supports paging.
        /// </remarks>
        /// <param name="handler">The action to configure the column's content.</param>
        public static void Column(this IContainer element, Action<ColumnDescriptor> handler)
        {
            var descriptor = new ColumnDescriptor();
            handler(descriptor);
            element.Element(descriptor.Column);
        }
    }
}