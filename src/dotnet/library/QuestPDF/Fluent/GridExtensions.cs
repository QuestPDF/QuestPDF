using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public sealed class GridDescriptor
    {
        internal Grid Grid { get; } = new Grid();

        internal GridDescriptor()
        {
            
        }
        
        /// <summary>
        /// Sets the vertical and horizontal gaps between items.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void Spacing(float value)
        {
            VerticalSpacing(value);
            HorizontalSpacing(value);
        }
        
        /// <summary>
        /// Sets the vertical gaps between items.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void VerticalSpacing(float value)
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "The Grid vertical spacing cannot be negative.");
            
            Grid.VerticalSpacing = value;
        }
         
        /// <summary>
        /// Sets the horizontal gaps between items.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void HorizontalSpacing(float value)
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "The Grid horizontal spacing cannot be negative.");
            
            Grid.HorizontalSpacing = value;
        }
        
        public void Columns(int value = Grid.DefaultColumnsCount)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(nameof(value), "The Grid columns count cannot be less than 1.");
            
            Grid.ColumnsCount = value;
        }
        
        public void Alignment(HorizontalAlignment alignment)
        {
            Grid.Alignment = alignment;
        }

        public void AlignLeft() => Alignment(HorizontalAlignment.Left);
        public void AlignCenter() => Alignment(HorizontalAlignment.Center);
        public void AlignRight() => Alignment(HorizontalAlignment.Right);
        
        public IContainer Item(int columns = 1)
        {
            if (columns < 1)
                throw new ArgumentOutOfRangeException(nameof(columns), "The Grid item cannot span less than 1 column.");
            
            var container = new Container();
            
            var element = new GridElement
            {
                Columns = columns,
                Child = container
            };
            
            Grid.Children.Add(element);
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
        
        /// <inheritdoc cref="VerticalSpacing(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "VerticalSpacing(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void VerticalSpacing(float value, Unit unit)
        {
            VerticalSpacing(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="HorizontalSpacing(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "HorizontalSpacing(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void HorizontalSpacing(float value, Unit unit)
        {
            HorizontalSpacing(value.ToPoints(unit));
        }
        
        #endregion
    }
    
    public static class GridExtensions
    {
        [Obsolete("This element has been deprecated since version 2022.11. Please use the Table element, or the combination of the Row and Column elements.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Grid(this IContainer element, Action<GridDescriptor> handler)
        {
            var descriptor = new GridDescriptor();
            
            if (element is Alignment alignment && alignment.Horizontal.HasValue)
                descriptor.Alignment(alignment.Horizontal.Value);
            
            handler(descriptor);
            element.Component(descriptor.Grid);
        }
    }
}