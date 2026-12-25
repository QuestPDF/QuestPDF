using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using QuestPDF.Elements;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public class LineDescriptor
    {
        internal Line Line { get; } = new Line();

        internal LineDescriptor()
        {
            
        }
        
        /// <summary>
        /// Specifies the color for the line.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="colorParam"]/*' />
        public LineDescriptor LineColor(Color color)
        {
            Line.Color = color;
            return this;
        }

        /// <summary>
        /// Configures a dashed pattern for the line.
        /// For example, a pattern of [2, 3] creates a dash of 2 points followed by a gap of 3 points.
        /// </summary>
        /// <param name="dashPattern">The lengths of the dashes and gaps, in points. The number of items must be even. To use another unit, convert each number, for example <c>[2.Mm(), 1.Mm()]</c>.</param>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks"]/*' />
        public LineDescriptor LineDashPattern(float[] dashPattern)
        {
            if (dashPattern == null)
                throw new ArgumentNullException(nameof(dashPattern), "The dash pattern cannot be null.");
            
            if (dashPattern.Length == 0)
                throw new ArgumentException("The dash pattern cannot be empty.", nameof(dashPattern));
            
            if (dashPattern.Length % 2 != 0)
                throw new ArgumentException("The dash pattern must contain an even number of elements.", nameof(dashPattern));
            
            foreach (var length in dashPattern)
                Guard.NotNegative(length, parameterName: nameof(dashPattern));
            
            Line.DashPattern = dashPattern.ToArray();
            return this;
        }

        /// <summary>
        /// Applies a linear gradient to a line using the specified colors.
        /// </summary>
        public LineDescriptor LineGradient(Color[] colors)
        {
            if (colors == null)
                throw new ArgumentNullException(nameof(colors), "The gradient colors cannot be null.");

            if (colors.Length == 0)
                throw new ArgumentException("The gradient colors cannot be empty.", nameof(colors));

            Line.GradientColors = colors;
            return this;
        }
        
        #region Obsolete
        
        /// <inheritdoc cref="LineDashPattern(float[])" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "LineDashPattern([2.Mm(), 1.Mm()]).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public LineDescriptor LineDashPattern(float[] dashPattern, Unit unit)
        {
            // a missing pattern is passed on, so that the replacement reports it
            return LineDashPattern(dashPattern?.Select(x => x.ToPoints(unit)).ToArray()!);
        }
        
        #endregion
    }
    
    public static class LineExtensions
    {
        private static LineDescriptor Line(this IContainer element, LineType type, float thickness)
        {
            var descriptor = new LineDescriptor();
            descriptor.Line.Thickness = thickness;
            descriptor.Line.Type = type;
            
            element.Element(descriptor.Line);
            return descriptor;
        }
        
        /// <summary>
        /// Renders a vertical line with a specified thickness.
        /// <a href="https://www.questpdf.com/api-reference/line.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>The line is not just a visual element; it occupies actual space within the document.</para>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks.para"]/*' />
        /// </remarks>
        /// <param name="element">The container that the line is placed in.</param>
        /// <param name="thickness">The line thickness in points. To use another unit, convert the number, for example <c>1.Mm()</c>.</param>
        /// <returns>A descriptor to modify line attributes.</returns>
        public static LineDescriptor LineVertical(this IContainer element, float thickness)
        {
            Guard.NotNegative(thickness);
            return element.Line(LineType.Vertical, thickness);
        }
        
        /// <summary>
        /// Renders a horizontal line with a specified thickness.
        /// <a href="https://www.questpdf.com/api-reference/line.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>The line is not just a visual element; it occupies actual space within the document.</para>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks.para"]/*' />
        /// </remarks>
        /// <param name="element">The container that the line is placed in.</param>
        /// <param name="thickness">The line thickness in points. To use another unit, convert the number, for example <c>1.Mm()</c>.</param>
        /// <returns>A descriptor to modify line attributes.</returns>
        public static LineDescriptor LineHorizontal(this IContainer element, float thickness)
        {
            Guard.NotNegative(thickness);
            return element.Line(LineType.Horizontal, thickness);
        }
        
        #region Obsolete
        
        /// <inheritdoc cref="LineVertical(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "LineVertical(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static LineDescriptor LineVertical(this IContainer element, float thickness, Unit unit)
        {
            return element.LineVertical(thickness.ToPoints(unit));
        }
        
        /// <inheritdoc cref="LineHorizontal(IContainer, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "LineHorizontal(1.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static LineDescriptor LineHorizontal(this IContainer element, float thickness, Unit unit)
        {
            return element.LineHorizontal(thickness.ToPoints(unit));
        }
        
        #endregion
    }
}