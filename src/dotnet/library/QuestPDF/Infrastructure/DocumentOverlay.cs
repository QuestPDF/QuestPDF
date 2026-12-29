namespace QuestPDF.Infrastructure;

/// <summary>
/// Represents an overlay or underlay of a PDF document: the PDF file whose pages are drawn on top of or beneath the document pages, and the pages involved.
/// Used by the AddOverlay and AddUnderlay methods of the <see cref="QuestPDF.Fluent.DocumentOperation"/> class.
/// </summary>
public sealed class DocumentOverlay
{
    /// <summary>
    /// The file path of the overlay or underlay PDF file to be used.
    /// To pass the file from memory, use <see cref="FileContent"/> instead.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="filePath.remarks"]/*' />
    public string? FilePath { get; set; }

    /// <summary>
    /// The overlay or underlay PDF file, passed from memory instead of <see cref="FilePath"/>.
    /// Don't change the array before the operation is saved.
    /// </summary>
    public byte[]? FileContent { get; set; }

    /// <summary>
    /// Specifies the range of pages in the output document where the overlay or underlay will be applied.
    /// If not specified or empty, the overlay or underlay is applied to all output pages.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public string? TargetPages { get; set; }

    /// <summary>
    /// Specifies the range of pages in the overlay or underlay file to be used initially, each page once.
    /// When neither this property nor <see cref="RepeatingSourcePages"/> is set, all pages of the overlay or underlay file are used in sequence, each once,
    /// except that a one-page file repeats on every target page, so for example a one-page watermark covers every page.
    /// When only <see cref="RepeatingSourcePages"/> is set, no pages are used initially.
    /// An empty value means the same as a value that is not set.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public string? SourcePages { get; set; }

    /// <summary>
    /// Specifies an optional range of pages in the overlay or underlay file that will repeat after the initial source pages are exhausted.
    /// Useful for repeating certain pages of the overlay or underlay file across multiple pages of the output.
    /// When <see cref="SourcePages"/> is not set, only these pages are used, for example to draw a single page of the overlay or underlay file on every target page.
    /// An empty value means the same as a value that is not set.
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="documentOperation.pageSelector"]/*' />
    public string? RepeatingSourcePages { get; set; }

    /// <summary>
    /// The password for the overlay or underlay PDF file, if it is password-protected. Optional.
    /// </summary>
    public string? Password { get; set; }
}
