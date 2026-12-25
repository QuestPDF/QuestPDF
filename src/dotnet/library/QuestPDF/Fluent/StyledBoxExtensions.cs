using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Elements;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public static class StyledBoxExtensions
    {
        /// <summary>
        /// Sets a uniform border around the container with the specified thickness and color.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="colorParam"]/*' />
        public static IContainer Border(this IContainer element, float thickness, Color color)
        {
            return element.Border(left: thickness, top: thickness, right: thickness, bottom: thickness).BorderColor(color);
        }
        
        /// <summary>
        /// Sets a solid background color behind its content.
        /// <a href="https://www.questpdf.com/api-reference/background.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="colorParam"]/*' />
        public static IContainer Background(this IContainer element, Color color)
        {
            var styledBox = element as StyledBox ?? new StyledBox();
            styledBox.BackgroundColor = color;
            
            return element.Element(styledBox);
        }

        /// <summary>
        /// Applies a linear gradient background to the container with the specified angle and colors.
        /// </summary>
        /// <param name="angle">The angle in degrees of the gradient direction, measured clockwise: 0° runs left to right, 90° top to bottom, 180° right to left, and 270° bottom to top.</param>
        /// <param name="colors">An array of <see cref="Color"/> representing the gradient colors.</param>
        public static IContainer BackgroundLinearGradient(this IContainer element, float angle, Color[] colors)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle))
                throw new ArgumentOutOfRangeException(nameof(angle), angle, "The background linear-gradient angle must be a finite number.");
            
            if (colors == null || colors.Length == 0)
                throw new ArgumentException("The background linear-gradient colors cannot be empty.", nameof(colors));
            
            var styledBox = element as StyledBox ?? new StyledBox();

            var configuration = styledBox.GetOrCreateExtendedConfiguration();
            configuration.BackgroundGradientAngle = angle;
            configuration.BackgroundGradientColors = colors;

            return element.Element(styledBox);
        }
        
        #region Thickness
        
        private static IContainer Border(this IContainer element, float? top = null, float? bottom = null, float? left = null, float? right = null)
        {
            var styledBox = element as StyledBox ?? new StyledBox();

            if (top < 0)
                throw new ArgumentOutOfRangeException(nameof(top), "The top border cannot be negative.");
            
            if (bottom < 0)
                throw new ArgumentOutOfRangeException(nameof(bottom), "The bottom border cannot be negative.");
            
            if (left < 0)
                throw new ArgumentOutOfRangeException(nameof(left), "The left border cannot be negative.");
            
            if (right < 0)
                throw new ArgumentOutOfRangeException(nameof(right), "The right border cannot be negative.");

            if (styledBox.BorderColor == Colors.Transparent.Hex)
                styledBox.BorderColor = Colors.Black;
            
            if (top.HasValue)
                styledBox.BorderTop = top.Value;
            
            if (bottom.HasValue)
                styledBox.BorderBottom = bottom.Value;
            
            if (left.HasValue)
                styledBox.BorderLeft = left.Value;
            
            if (right.HasValue)
                styledBox.BorderRight = right.Value;

            return element.Element(styledBox);
        }
        
        /// <summary>
        /// Sets a uniform border (all edges) for its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer Border(this IContainer element, float thickness)
        {
            return element.Border(top: thickness, bottom: thickness, left: thickness, right: thickness);
        }
        
        /// <summary>
        /// Sets a vertical border (left and right) for its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer BorderVertical(this IContainer element, float thickness)
        {
            return element.Border(left: thickness, right: thickness);
        }
        
        /// <summary>
        /// Sets a horizontal border (top and bottom) for its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer BorderHorizontal(this IContainer element, float thickness)
        {
            return element.Border(top: thickness, bottom: thickness);
        }
        
        /// <summary>
        /// Sets a border on the left side of its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer BorderLeft(this IContainer element, float thickness)
        {
            return element.Border(left: thickness);
        }
        
        /// <summary>
        /// Sets a border on the right side of its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer BorderRight(this IContainer element, float thickness)
        {
            return element.Border(right: thickness);
        }
        
        /// <summary>
        /// Sets a border on the top side of its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer BorderTop(this IContainer element, float thickness)
        {
            return element.Border(top: thickness);
        }
        
        /// <summary>
        /// Sets a border on the bottom side of its content.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="border.thickness"]/*' />
        public static IContainer BorderBottom(this IContainer element, float thickness)
        {
            return element.Border(bottom: thickness);
        }
        
        #region Obsolete
        
        // These overloads keep their original argument names and the optional unit, so that calls such as Border(value: 5) still compile.
        
        /// <inheritdoc cref="Border(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Border(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer Border(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.Border(thickness: value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="BorderVertical(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "BorderVertical(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer BorderVertical(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.BorderVertical(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="BorderHorizontal(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "BorderHorizontal(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer BorderHorizontal(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.BorderHorizontal(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="BorderLeft(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "BorderLeft(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer BorderLeft(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.BorderLeft(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="BorderRight(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "BorderRight(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer BorderRight(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.BorderRight(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="BorderTop(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "BorderTop(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer BorderTop(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.BorderTop(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="BorderBottom(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "BorderBottom(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer BorderBottom(this IContainer element, float value, Unit unit = Unit.Point)
        {
            return element.BorderBottom(value.ToPoints(unit));
        }
        
        #endregion
        
        #endregion
        
        #region Corner Radius
        
        private static IContainer CornerRadius(this IContainer element, float? topLeft = null, float? topRight = null, float? bottomRight = null, float? bottomLeft = null)
        {
            var styledBox = element as StyledBox ?? new StyledBox();
            
            if (topLeft < 0)
                throw new ArgumentOutOfRangeException(nameof(topLeft), "The top-left corner radius cannot be negative.");
            
            if (topRight < 0)
                throw new ArgumentOutOfRangeException(nameof(topRight), "The top-right corner radius cannot be negative.");
            
            if (bottomRight < 0)
                throw new ArgumentOutOfRangeException(nameof(bottomRight), "The bottom-right corner radius cannot be negative.");
            
            if (bottomLeft < 0)
                throw new ArgumentOutOfRangeException(nameof(bottomLeft), "The bottom-left corner radius cannot be negative.");
            
            var configuration = styledBox.GetOrCreateExtendedConfiguration();

            if (topLeft.HasValue)
                configuration.BorderRadiusTopLeft = topLeft.Value;
            
            if (topRight.HasValue)
                configuration.BorderRadiusTopRight = topRight.Value;
            
            if (bottomRight.HasValue)
                configuration.BorderRadiusBottomRight = bottomRight.Value;
            
            if (bottomLeft.HasValue)
                configuration.BorderRadiusBottomLeft = bottomLeft.Value;
            
            return element.Element(styledBox);
        }

        /// <summary>
        /// Applies a uniform corner radius to all corners of the container.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer CornerRadius(this IContainer element, float value)
        {
            return element.CornerRadius(topLeft: value, topRight: value, bottomRight: value, bottomLeft: value);
        }

        /// <summary>
        /// Applies a corner radius to the top-left corner of the container.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer CornerRadiusTopLeft(this IContainer element, float value)
        {
            return element.CornerRadius(topLeft: value);
        }
        
        /// <summary>
        /// Applies a corner radius to the top-right corner of the container.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer CornerRadiusTopRight(this IContainer element, float value)
        {
            return element.CornerRadius(topRight: value);
        }
        
        /// <summary>
        /// Applies a corner radius to the bottom-left corner of the container.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer CornerRadiusBottomLeft(this IContainer element, float value)
        {
            return element.CornerRadius(bottomLeft: value);
        }
        
        /// <summary>
        /// Applies a corner radius to the bottom-right corner of the container.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value.container"]/*' />
        public static IContainer CornerRadiusBottomRight(this IContainer element, float value)
        {
            return element.CornerRadius(bottomRight: value);
        }
        
        #region Obsolete
        
        // These overloads keep their original optional arguments, so that calls such as CornerRadius() still compile.
        
        /// <inheritdoc cref="CornerRadius(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "CornerRadius(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer CornerRadius(this IContainer element, float value = 0, Unit unit = Unit.Point)
        {
            return element.CornerRadius(value: value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="CornerRadiusTopLeft(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "CornerRadiusTopLeft(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer CornerRadiusTopLeft(this IContainer element, float value = 0, Unit unit = Unit.Point)
        {
            return element.CornerRadiusTopLeft(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="CornerRadiusTopRight(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "CornerRadiusTopRight(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer CornerRadiusTopRight(this IContainer element, float value = 0, Unit unit = Unit.Point)
        {
            return element.CornerRadiusTopRight(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="CornerRadiusBottomLeft(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "CornerRadiusBottomLeft(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer CornerRadiusBottomLeft(this IContainer element, float value = 0, Unit unit = Unit.Point)
        {
            return element.CornerRadiusBottomLeft(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="CornerRadiusBottomRight(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "CornerRadiusBottomRight(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer CornerRadiusBottomRight(this IContainer element, float value = 0, Unit unit = Unit.Point)
        {
            return element.CornerRadiusBottomRight(value.ToPoints(unit));
        }
        
        #endregion
        
        #endregion
        
        #region Border Style
        
        /// <summary>
        /// Adjusts color of the border element.
        /// <a href="https://www.questpdf.com/api-reference/border.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="colorParam"]/*' />
        public static IContainer BorderColor(this IContainer element, Color color)
        {
            var border = element as StyledBox ?? new StyledBox();
            border.BorderColor = color;
            return element.Element(border);
        }

        /// <summary>
        /// Sets a linear gradient for the border with the specified angle and colors.
        /// </summary>
        /// <param name="angle">The angle in degrees of the gradient direction, measured clockwise: 0° runs left to right, 90° top to bottom, 180° right to left, and 270° bottom to top.</param>
        /// <param name="colors">An array of <see cref="Color"/> objects representing the gradient colors.</param>
        public static IContainer BorderLinearGradient(this IContainer element, float angle, Color[] colors)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle))
                throw new ArgumentOutOfRangeException(nameof(angle), angle, "The border linear-gradient angle must be a finite number.");
            
            if (colors == null || colors.Length == 0)
                throw new ArgumentException("The border linear-gradient colors cannot be empty.", nameof(colors));
            
            var styledBox = element as StyledBox ?? new StyledBox();

            var configuration = styledBox.GetOrCreateExtendedConfiguration();
            configuration.BorderGradientAngle = angle;
            configuration.BorderGradientColors = colors;
            
            return element.Element(styledBox);
        }
        
        #endregion

        #region Alignment

        private static IContainer BorderAlignment(this IContainer element, float value)
        {
            var styledBox = element as StyledBox ?? new StyledBox();
            styledBox.GetOrCreateExtendedConfiguration().BorderAlignment = value;
            return element.Element(styledBox);
        }

        /// <summary>
        /// Aligns the container's border to the outer edge of the element.
        /// </summary>
        public static IContainer BorderAlignmentOutside(this IContainer element)
        {
            return element.BorderAlignment(1);
        }

        /// <summary>
        /// Aligns the border in the middle of the specified container boundaries.
        /// This option is used by default when no alignment is specified.
        /// </summary>
        public static IContainer BorderAlignmentMiddle(this IContainer element)
        {
            return element.BorderAlignment(0.5f);
        }

        /// <summary>
        /// Aligns the border to the inside of the container.
        /// </summary>
        public static IContainer BorderAlignmentInside(this IContainer element)
        {
            return element.BorderAlignment(0);
        }

        #endregion
        
        #region Shadow

        /// <summary>
        /// Applies a shadow to the container using the specified shadow style.
        /// Shadows can enhance the visual depth and separation of elements in a document.
        /// </summary>
        public static IContainer Shadow(this IContainer element, BoxShadowStyle style)
        {
            if (style == null)
                throw new ArgumentNullException(nameof(style), "The box shadow style cannot be null.");
            
            style.Validate();
            
            var styledBox = element as StyledBox ?? new StyledBox();
            styledBox.GetOrCreateExtendedConfiguration().Shadow = style;
            return element.Element(styledBox);
        }

        #endregion
    }
}