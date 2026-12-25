using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Elements;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public static class ConstrainedExtensions
    {
        #region Width
        
        private static IContainer ConstrainedWidth(this IContainer element, float? min = null, float? max = null)
        {
            var constrained = element as Constrained ?? new Constrained();

            if (min.HasValue)
                constrained.MinWidth = min.Value;

            if (max.HasValue)
                constrained.MaxWidth = max.Value;
            
            return element.Element(constrained);
        }
        
        /// <summary>
        /// Sets the exact width of its content.
        /// <a href="https://www.questpdf.com/api-reference/width.html">Learn more</a>
        /// </summary>
        /// <returns>The container with the specified exact width.</returns>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer Width(this IContainer element, float value)
        {
            Guard.NotNegative(value);
            return element.ConstrainedWidth(min: value, max: value);
        }
        
        /// <summary>
        /// Sets the minimum width of its content.
        /// <a href="https://www.questpdf.com/api-reference/width.html">Learn more</a>
        /// </summary>
        /// <returns>The container with the specified minimum width.</returns>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer MinWidth(this IContainer element, float value)
        {
            Guard.NotNegative(value);
            return element.ConstrainedWidth(min: value);
        }
        
        /// <summary>
        /// Sets the maximum width of its content.
        /// <a href="https://www.questpdf.com/api-reference/width.html">Learn more</a>
        /// </summary>
        /// <returns>The container with the specified maximum width.</returns>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer MaxWidth(this IContainer element, float value)
        {
            Guard.NotNegative(value, allowInfinity: true);
            return element.ConstrainedWidth(max: value);
        }
        
        #endregion
        
        #region Height
        
        private static IContainer ConstrainedHeight(this IContainer element, float? min = null, float? max = null)
        {
            var constrained = element as Constrained ?? new Constrained();

            if (min.HasValue)
                constrained.MinHeight = min.Value;

            if (max.HasValue)
                constrained.MaxHeight = max.Value;
            
            return element.Element(constrained);
        }
        
        /// <summary>
        /// Sets the exact height of its content.
        /// <a href="https://www.questpdf.com/api-reference/height.html">Learn more</a>
        /// </summary>
        /// <returns>The container with the specified exact height.</returns>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer Height(this IContainer element, float value)
        {
            Guard.NotNegative(value);
            return element.ConstrainedHeight(min: value, max: value);
        }
        
        /// <summary>
        /// Sets the minimum height of its content.
        /// <a href="https://www.questpdf.com/api-reference/height.html">Learn more</a>
        /// </summary>
        /// <returns>The container with the specified minimum height.</returns>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer MinHeight(this IContainer element, float value)
        {
            Guard.NotNegative(value);
            return element.ConstrainedHeight(min: value);
        }
        
        /// <summary>
        /// Sets the maximum height of its content.
        /// <a href="https://www.questpdf.com/api-reference/height.html">Learn more</a>
        /// </summary>
        /// <returns>The container with the specified maximum height.</returns>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer MaxHeight(this IContainer element, float value)
        {
            Guard.NotNegative(value, allowInfinity: true);
            return element.ConstrainedHeight(max: value);
        }
        
        #endregion
        
        #region Obsolete
        
        /// <inheritdoc cref="Width(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Width(5.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer Width(this IContainer element, float value, Unit unit)
        {
            return element.Width(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MinWidth(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MinWidth(5.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer MinWidth(this IContainer element, float value, Unit unit)
        {
            return element.MinWidth(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MaxWidth(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MaxWidth(5.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer MaxWidth(this IContainer element, float value, Unit unit)
        {
            return element.MaxWidth(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="Height(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Height(5.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer Height(this IContainer element, float value, Unit unit)
        {
            return element.Height(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MinHeight(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MinHeight(5.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer MinHeight(this IContainer element, float value, Unit unit)
        {
            return element.MinHeight(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MaxHeight(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MaxHeight(5.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer MaxHeight(this IContainer element, float value, Unit unit)
        {
            return element.MaxHeight(value.ToPoints(unit));
        }
        
        #endregion
        
        internal static IContainer EnforceSizeWhenEmpty(this IContainer element)
        {
            (element as Constrained).EnforceSizeWhenEmpty = true;
            return element;
        }
    }
}