using System;
using System.Runtime.CompilerServices;

namespace QuestPDF.Helpers
{
    /// <summary>
    /// Checks numbers provided by the user, before they become part of the document.
    /// Without these checks, a value such as NaN can silently remove content from the generated document.
    /// </summary>
    /// <remarks>
    /// Call these methods directly in the public method that takes the number, and do not provide the optional names.
    /// Then, the compiler fills them in, and the exception refers to the method called by the user, for example "The MinWidth value cannot be negative".
    /// </remarks>
#if NET6_0_OR_GREATER
    [System.Diagnostics.StackTraceHidden]
#endif
    internal static class Guard
    {
        public static void Finite(float value, [CallerMemberName] string subject = "", [CallerArgumentExpression("value")] string parameterName = "")
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(parameterName, value, $"The {subject} value must be a finite number. NaN and infinity are usually results of a division by zero.");
        }

        /// <param name="allowInfinity">Set to true when infinity has a meaning, for example when it stands for no limit.</param>
        public static void NotNegative(float value, [CallerMemberName] string subject = "", bool allowInfinity = false, [CallerArgumentExpression("value")] string parameterName = "")
        {
            if (!allowInfinity)
                Finite(value, subject, parameterName);

            if (float.IsNaN(value))
                throw new ArgumentOutOfRangeException(parameterName, value, $"The {subject} value must be a number. NaN is usually a result of a division of zero by zero.");

            if (value < 0)
                throw new ArgumentOutOfRangeException(parameterName, value, $"The {subject} value cannot be negative.");
        }

        public static void Positive(float value, [CallerMemberName] string subject = "", [CallerArgumentExpression("value")] string parameterName = "")
        {
            Finite(value, subject, parameterName);

            if (value <= 0)
                throw new ArgumentOutOfRangeException(parameterName, value, $"The {subject} value must be greater than zero.");
        }
        
        public static void NotZero(float value, [CallerMemberName] string subject = "", [CallerArgumentExpression("value")] string parameterName = "")
        {
            Finite(value, subject, parameterName);
            
            if (value == 0)
                throw new ArgumentOutOfRangeException(parameterName, value, $"The {subject} value cannot be zero.");
        }
    }
}
