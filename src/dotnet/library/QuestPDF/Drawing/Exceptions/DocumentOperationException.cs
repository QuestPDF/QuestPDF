using System;

namespace QuestPDF.Drawing.Exceptions
{
    /// <summary>
    /// Thrown when a <see cref="Fluent.DocumentOperation"/> cannot be performed,
    /// e.g. when an input file is not a valid PDF document or its password is incorrect.
    /// </summary>
    public sealed class DocumentOperationException : Exception
    {
        internal DocumentOperationException(string message) : base(message)
        {

        }

        internal DocumentOperationException(string message, Exception innerException) : base(message, innerException)
        {

        }
    }
}
