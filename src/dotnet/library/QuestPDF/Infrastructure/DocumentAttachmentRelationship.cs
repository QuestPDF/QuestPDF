namespace QuestPDF.Infrastructure;

/// <summary>
/// Specifies the relationship of an attached file to the PDF document, for PDF/A-3b compliance.
/// Used by the <see cref="DocumentAttachment.Relationship"/> property.
/// </summary>
public enum DocumentAttachmentRelationship
{
    /// <summary>
    /// Indicates data files relevant to the document (e.g., supporting datasets or data tables).
    /// </summary>
    Data,

    /// <summary>
    /// Represents a source file directly used to create the document.
    /// </summary>
    Source,

    /// <summary>
    /// An alternative representation of the document content (e.g., XML, HTML).
    /// </summary>
    Alternative,

    /// <summary>
    /// A file supplementing the content, like additional resources.
    /// </summary>
    Supplement,

    /// <summary>
    /// No specific relationship is defined.
    /// </summary>
    Unspecified
}
