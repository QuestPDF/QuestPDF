namespace QuestPDF.Infrastructure
{
    /// <summary>
    /// Converts lengths given in physical units to points.
    /// </summary>
    /// <remarks>
    /// <para>All sizes and distances in the Fluent API are expressed in points, where 72 points equal 1 inch. A plain number always means points and needs no conversion.</para>
    /// <para>Use this class to provide a value in millimetres, centimetres or inches.</para>
    /// <para>The same conversions are available as methods on numbers, see <see cref="QuestPDF.Fluent.LengthExtensions"/>: <c>2.Cm()</c> gives the same result as <c>Length.Cm(2)</c>.</para>
    /// </remarks>
    /// <example>
    /// <c>container.Padding(Length.Cm(2))</c> adds 2 centimetres of empty space, while <c>container.Padding(20)</c> adds 20 points.
    /// </example>
    public static class Length
    {
        private const float CentimetresPerInch = 2.54f;

        internal const float PointsPerInch = 72;
        internal const float PointsPerCentimetre = 1 / CentimetresPerInch * PointsPerInch;
        internal const float PointsPerMillimetre = 0.1f / CentimetresPerInch * PointsPerInch;

        /// <summary>
        /// Converts a length given in millimetres to points.
        /// </summary>
        /// <example>
        /// <c>container.Padding(Length.Mm(5))</c>
        /// </example>
        /// <param name="value">The length in millimetres.</param>
        /// <returns>The same length in points.</returns>
        public static float Mm(double value)
        {
            return (float)value * PointsPerMillimetre;
        }

        /// <summary>
        /// Converts a length given in centimetres to points.
        /// </summary>
        /// <example>
        /// <c>container.Padding(Length.Cm(2))</c>
        /// </example>
        /// <param name="value">The length in centimetres.</param>
        /// <returns>The same length in points.</returns>
        public static float Cm(double value)
        {
            return (float)value * PointsPerCentimetre;
        }

        /// <summary>
        /// Converts a length given in inches to points.
        /// </summary>
        /// <example>
        /// <c>container.Padding(Length.Inch(0.5))</c>
        /// </example>
        /// <param name="value">The length in inches.</param>
        /// <returns>The same length in points.</returns>
        public static float Inch(double value)
        {
            return (float)value * PointsPerInch;
        }
    }
}
