using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    /// <summary>
    /// Converts numbers given in millimetres, centimetres or inches to points, for example <c>2.Cm()</c>.
    /// </summary>
    /// <remarks>
    /// <para>All sizes and distances in the Fluent API are expressed in points, where 72 points equal 1 inch. A plain number always means points and needs no conversion.</para>
    /// <para>These methods are a shorter way of calling the <see cref="Length"/> class: <c>2.Cm()</c> gives the same result as <c>Length.Cm(2)</c>.</para>
    /// </remarks>
    /// <example>
    /// <c>container.Padding(2.Cm())</c> adds 2 centimetres of empty space, while <c>container.Padding(20)</c> adds 20 points.
    /// </example>
    public static class LengthExtensions
    {
        #region Millimetres

        /// <inheritdoc cref="Mm(double)" />
        public static float Mm(this int value)
        {
            return Length.Mm(value);
        }

        /// <inheritdoc cref="Mm(double)" />
        public static float Mm(this float value)
        {
            return Length.Mm(value);
        }

        /// <summary>
        /// Converts a length given in millimetres to points.
        /// </summary>
        /// <example>
        /// <c>container.Padding(5.Mm())</c>
        /// </example>
        /// <param name="value">The length in millimetres.</param>
        /// <returns>The same length in points.</returns>
        public static float Mm(this double value)
        {
            return Length.Mm(value);
        }

        #endregion

        #region Centimetres

        /// <inheritdoc cref="Cm(double)" />
        public static float Cm(this int value)
        {
            return Length.Cm(value);
        }

        /// <inheritdoc cref="Cm(double)" />
        public static float Cm(this float value)
        {
            return Length.Cm(value);
        }

        /// <summary>
        /// Converts a length given in centimetres to points.
        /// </summary>
        /// <example>
        /// <c>container.Padding(2.Cm())</c>
        /// </example>
        /// <param name="value">The length in centimetres.</param>
        /// <returns>The same length in points.</returns>
        public static float Cm(this double value)
        {
            return Length.Cm(value);
        }

        #endregion

        #region Inches

        /// <inheritdoc cref="Inch(double)" />
        public static float Inch(this int value)
        {
            return Length.Inch(value);
        }

        /// <inheritdoc cref="Inch(double)" />
        public static float Inch(this float value)
        {
            return Length.Inch(value);
        }

        /// <summary>
        /// Converts a length given in inches to points.
        /// </summary>
        /// <example>
        /// <c>container.Padding(0.5.Inch())</c>
        /// </example>
        /// <param name="value">The length in inches.</param>
        /// <returns>The same length in points.</returns>
        public static float Inch(this double value)
        {
            return Length.Inch(value);
        }

        #endregion
    }
}
