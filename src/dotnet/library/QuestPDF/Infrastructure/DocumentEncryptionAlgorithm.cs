namespace QuestPDF.Infrastructure;

/// <summary>
/// Specifies the algorithm used to encrypt a PDF document.
/// Used by the <see cref="DocumentEncryption.Algorithm"/> property.
/// </summary>
public enum DocumentEncryptionAlgorithm
{
    /// <summary>
    /// AES encryption with a 256-bit key, as defined in the PDF 2.0 standard. This is the default and the recommended algorithm.
    /// It is supported by Adobe Acrobat X (released in 2010) and later.
    /// </summary>
    Aes256,

    /// <summary>
    /// AES encryption with a 128-bit key, introduced in PDF 1.6 and supported by Adobe Acrobat 7 and later.
    /// Use it only when the document must open in software or on a device that cannot read 256-bit encryption, e.g. some office printers that print PDF files directly.
    /// </summary>
    /// <remarks>
    /// The PDF 2.0 standard deprecates this algorithm. Passwords can be guessed much faster than with 256-bit encryption, and only the first 32 bytes of each password are used.
    /// </remarks>
    Aes128
}
