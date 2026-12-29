using System;

namespace QuestPDF.Infrastructure;

/// <summary>
/// Represents a file attached to a PDF document, together with its name, dates, type and description.
/// Used by the AddAttachment method of the <see cref="QuestPDF.Fluent.DocumentOperation"/> class.
/// </summary>
public sealed class DocumentAttachment
{
    /// <summary>
    /// Sets the key for the attachment, specific to the PDF format.
    /// Defaults to the file name without its path, or to <see cref="AttachmentName"/> when <see cref="FileContent"/> is used.
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// The file path of the attachment. Ensure that the specified file exists.
    /// To pass the file from memory, use <see cref="FileContent"/> instead.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public string? FilePath { get; set; }

    /// <summary>
    /// The attachment, passed from memory instead of <see cref="FilePath"/>.
    /// Requires <see cref="AttachmentName"/>. The creation and modification dates default to the current time.
    /// The array is read only when the operation is saved, so don't change it before then.
    /// </summary>
    public byte[]? FileContent { get; set; }

    /// <summary>
    /// Specifies the display name for the attachment.
    /// This name is typically shown to the user and used by most graphical PDF viewers when saving the file.
    /// Defaults to the file name without its path. Required, and must not be empty, when <see cref="FileContent"/> is used.
    /// </summary>
    public string? AttachmentName { get; set; }

    /// <summary>
    /// Specifies the creation date of the attachment.
    /// Defaults to the file's creation time.
    /// </summary>
    public DateTime? CreationDate { get; set; }

    /// <summary>
    /// Specifies the modification date of the attachment.
    /// Defaults to the file's last modified time.
    /// </summary>
    public DateTime? ModificationDate { get; set; }

    /// <summary>
    /// Specifies the MIME type of the attachment, such as "text/plain", "application/pdf", "image/png", etc.
    /// Defaults to the type matching the extension of the <see cref="AttachmentName"/>, or of the file path when the name has no known extension.
    /// When neither extension is known, it defaults to "application/octet-stream".
    /// </summary>
    public string? MimeType { get; set; }

    /// <summary>
    /// Sets a description for the attachment, which may be displayed by some PDF viewers.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Indicates whether to replace an existing attachment with the same key.
    /// If false, an exception is thrown if an attachment with the same key already exists.
    /// </summary>
    public bool Replace { get; set; } = true;

    /// <summary>
    /// Specifies the relationship of the embedded file to the document for PDF/A-3b compliance.
    /// </summary>
    public DocumentAttachmentRelationship? Relationship { get; set; } = null;
}
