namespace QuestPDF.Infrastructure;

/// <summary>
/// Represents the encryption of a PDF document: the algorithm, the passwords and the permissions.
/// Used by the Encrypt method of the <see cref="QuestPDF.Fluent.DocumentOperation"/> class.
/// </summary>
public sealed class DocumentEncryption
{
    /// <summary>
    /// The algorithm used to encrypt the document.
    /// Defaults to <see cref="DocumentEncryptionAlgorithm.Aes256"/>, which is recommended unless the document must open in software that does not support it.
    /// </summary>
    public DocumentEncryptionAlgorithm Algorithm { get; set; } = DocumentEncryptionAlgorithm.Aes256;

    /// <summary>
    /// The user password for the PDF, allowing restricted access based on encryption settings.
    /// May be left null to enable opening the PDF without a password, though this may restrict certain operations.
    /// With <see cref="DocumentEncryptionAlgorithm.Aes256"/>, it may take at most 127 bytes in the UTF-8 encoding, which is 127 characters of plain English text.
    /// </summary>
    public string? UserPassword { get; set; }

    /// <summary>
    /// The owner password for the PDF, granting full access to all document features: whoever opens the document with it is not bound by the permissions.
    /// When left null or empty, a random owner password is generated, so nobody can lift the permissions or change the protection of the document.
    /// With <see cref="DocumentEncryptionAlgorithm.Aes256"/>, it may take at most 127 bytes in the UTF-8 encoding, which is 127 characters of plain English text.
    /// </summary>
    /// <remarks>
    /// <para>The owner password opens the document just like the user password does, so it should be equally hard to guess.</para>
    /// <para>It must differ from the user password when any permission is denied. PDF readers cannot tell two equal passwords apart, and many of them then ignore the permissions.</para>
    /// <para>With <see cref="DocumentEncryptionAlgorithm.Aes128"/>, only the first 32 bytes of each password are used, so the two passwords must differ within them.</para>
    /// </remarks>
    public string? OwnerPassword { get; set; }

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.annotation"]/*' />
    public bool AllowAnnotation { get; set; } = true;

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.assembly"]/*' />
    public bool AllowAssembly { get; set; } = true;

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.contentExtraction"]/*' />
    public bool AllowContentExtraction { get; set; } = true;

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.fillingForms"]/*' />
    public bool AllowFillingForms { get; set; } = true;

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.modification"]/*' />
    public bool AllowModification { get; set; } = true;

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.allow.printing"]/*' />
    public bool AllowPrinting { get; set; } = true;

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.encryption.encryptMetadata"]/*' />
    public bool EncryptMetadata { get; set; } = true;
}
