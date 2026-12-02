using System;

// The Unit enum is obsolete, yet the obsolete overloads that accept it still convert their values here.
#pragma warning disable CS0618

namespace QuestPDF.Infrastructure
{
    [Obsolete("The Unit enum is obsolete since version 2026.12. Lengths are provided as a single value in points. " +
              "Please convert values given in other units with the Mm, Cm and Inch methods, for example Padding(2.Cm()). " +
              "The remaining units have no method: 1 meter equals 100.Cm(), 1 foot equals 12.Inch(), and 1 mil equals 0.001.Inch().")]
    public enum Unit
    {
        /// <summary>
        /// Point is a standard unit for all PDF documents.
        /// 72 points equal 1 inch
        /// </summary>
        Point,

        Meter,

        Centimetre,
        Millimetre,

        Feet,
        Inch,

        /// <summary>
        /// 1/1000th of inch
        /// </summary>
        Mil
    }

    internal static class UnitExtensions
    {
        /// <summary>
        /// The shared beginning of the message shown by every obsolete overload that accepts the <see cref="Unit"/> enum.
        /// Each overload completes it with an example of the replacement call.
        /// </summary>
        internal const string ObsoleteOverloadMessage =
            "This overload is obsolete since version 2026.12. Lengths are provided as a single value in points. " +
            "Please remove the unit argument, and convert values given in other units with the Mm, Cm and Inch methods, for example: ";

        private const float InchToCentimetre = 2.54f;
        private const float InchToPoints = 72;

        public static float ToPoints(this float value, Unit unit)
        {
            return value * GetConversionFactor();

            float GetConversionFactor()
            {
                return unit switch
                {
                    Unit.Point => 1,
                    Unit.Meter => 100 / InchToCentimetre * InchToPoints,
                    Unit.Centimetre => Length.PointsPerCentimetre,
                    Unit.Millimetre => Length.PointsPerMillimetre,
                    Unit.Feet => 12 * InchToPoints,
                    Unit.Inch => Length.PointsPerInch,
                    Unit.Mil => InchToPoints / 1000f,
                    _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
                };
            }
        }
    }
}