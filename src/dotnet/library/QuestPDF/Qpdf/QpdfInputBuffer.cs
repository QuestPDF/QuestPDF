using System;

namespace QuestPDF.Qpdf;

/// <summary>
/// An input file passed to qpdf from memory instead of a file path.
/// </summary>
sealed class QpdfInputBuffer(byte[] content, string description)
{
    /// <summary>
    /// Identifies the buffer in qpdf. It only needs to be unique.
    /// </summary>
    public string Name { get; } = Guid.NewGuid().ToString("N");

    public byte[] Content { get; } = content;

    /// <summary>
    /// Says where the content comes from. It is used only in error messages, in place of the <see cref="Reference"/>.
    /// </summary>
    public string Description { get; } = description;

    /// <summary>
    /// Replaces a file path in the job configuration.
    /// </summary>
    public string Reference => QpdfAPI.BufferReferencePrefix + Name;
}
