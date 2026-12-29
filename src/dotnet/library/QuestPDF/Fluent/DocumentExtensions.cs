using System;
using System.Linq;
using QuestPDF.Drawing;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    /// <summary>
    /// Sets the metadata and the generation settings of a document.
    /// Call these methods where the document is composed, next to the <see cref="PageExtensions.Page">Page</see> method:
    /// inside the <see cref="Document.Create">Document.Create</see> handler, or inside the <see cref="IDocument.Compose">Compose</see> method of a class that implements the <see cref="IDocument"/> interface.
    /// </summary>
    /// <example>
    /// <code>
    /// Document.Create(document =>
    /// {
    ///     document.Title("Quarterly report");
    ///     document.Author("Jane Doe");
    ///     document.PDFA_Conformance(PDFA_Conformance.PDFA_3B);
    ///
    ///     document.Page(page =>
    ///     {
    ///         page.Content().Text("Hello");
    ///     });
    /// });
    /// </code>
    /// </example>
    /// <remarks>
    /// <para>Every method has the same name as the corresponding property of the <see cref="DocumentMetadata"/> or <see cref="DocumentSettings"/> class.</para>
    /// <para>The exception is the content direction. It is set with the <see cref="ContentDirectionFromLeftToRight">ContentDirectionFromLeftToRight</see> and <see cref="ContentDirectionFromRightToLeft">ContentDirectionFromRightToLeft</see> methods, which have the same names as the methods of a page.</para>
    /// <para>A document that combines other documents with the <see cref="Document.Merge(IDocument[])">Document.Merge</see> method uses only its own metadata and settings. Values set inside the combined documents are not used, except for the content direction, which each combined document keeps.</para>
    /// <para>When a method is called more than once, the last call is used.</para>
    /// <para>A value set with these methods replaces the same value returned by the <see cref="IDocument.GetMetadata">GetMetadata</see> or <see cref="IDocument.GetSettings">GetSettings</see> method. Other values returned by those methods are kept.</para>
    /// </remarks>
    public static class DocumentExtensions
    {
        private static DocumentContainer GetContainer(IDocumentContainer document)
        {
            var container = DocumentContainer.From(document);

            if (container.IsComposed)
            {
                throw new DocumentComposeException(
                    "The metadata and settings of the document can be set only while the document is being composed, " +
                    "that is directly inside the Document.Create handler or the IDocument.Compose method. " +
                    "This call was made later, during the document generation, for example from the content of the Lazy or Dynamic element.");
            }

            return container;
        }

        #region Metadata

        /// <summary>
        /// Sets the title of the document: its main heading or name, stored in the PDF metadata.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Title(this IDocumentContainer document, string? value)
        {
            GetContainer(document).Metadata.Title = value;
        }

        /// <summary>
        /// Sets the author of the document: the person or organization responsible for creating it.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Author(this IDocumentContainer document, string? value)
        {
            GetContainer(document).Metadata.Author = value;
        }

        /// <summary>
        /// Sets the subject of the document: a brief description of its content or its main topic.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Subject(this IDocumentContainer document, string? value)
        {
            GetContainer(document).Metadata.Subject = value;
        }

        /// <summary>
        /// Sets the keywords of the document: terms or phrases that describe its content or purpose.
        /// They improve categorization and searchability of the document.
        /// Provide one or more keywords, for example <c>document.Keywords("invoice", "2026")</c>. They are stored as a single text, separated with commas.
        /// Empty keywords are skipped.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Keywords(this IDocumentContainer document, params string[] values)
        {
            var keywords = (values ?? [])
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();
            
            GetContainer(document).Metadata.Keywords = keywords.Count > 0 ? string.Join(", ", keywords) : null;
        }

        /// <summary>
        /// Sets the creator of the document: the software or system that generated the original content.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Creator(this IDocumentContainer document, string? value)
        {
            GetContainer(document).Metadata.Creator = value;
        }

        /// <summary>
        /// Sets the producer of the document: the name of the application or library that generated the PDF file.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Producer(this IDocumentContainer document, string? value)
        {
            GetContainer(document).Metadata.Producer = value;
        }

        /// <summary>
        /// Sets the language of the document content, using a language tag such as "en-US" for American English.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void Language(this IDocumentContainer document, string? value)
        {
            GetContainer(document).Metadata.Language = value;
        }

        /// <summary>
        /// Sets the date and time when the document was created. By default, the current date and time is used.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void CreationDate(this IDocumentContainer document, DateTimeOffset value)
        {
            GetContainer(document).Metadata.CreationDate = value;
        }

        /// <summary>
        /// Sets the date and time when the document was last modified. By default, the current date and time is used.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void ModifiedDate(this IDocumentContainer document, DateTimeOffset value)
        {
            GetContainer(document).Metadata.ModifiedDate = value;
        }

        #endregion

        #region Settings

        /// <summary>
        /// Sets the PDF/A conformance level of the document.
        /// It determines the adherence of the generated PDF file to the given archival standard.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void PDFA_Conformance(this IDocumentContainer document, PDFA_Conformance value)
        {
            GetContainer(document).Settings.PDFA_Conformance = value;
        }

        /// <summary>
        /// Sets the PDF/UA (Universal Accessibility) conformance level of the document.
        /// Warning: this setting makes the document non-reproducible.
        /// </summary>
        /// <remarks>
        /// <para>The PDF/UA standard requires the title of the document and the language of its content. Set them with the <see cref="Title">Title</see> and <see cref="Language">Language</see> methods. When any of them is missing, generating a PDF file throws an exception.</para>
        /// <para>Call this method where the document is composed, next to the <see cref="PageExtensions.Page">Page</see> method. When it is called more than once, the last call is used.</para>
        /// <para>The value set with this method replaces the same value returned by the <see cref="IDocument.GetSettings">GetSettings</see> method.</para>
        /// </remarks>
        public static void PDFUA_Conformance(this IDocumentContainer document, PDFUA_Conformance value)
        {
            GetContainer(document).Settings.PDFUA_Conformance = value;
        }

        /// <summary>
        /// Sets whether the generated document should be additionally compressed.
        /// Compression may greatly reduce the file size with a small increase in generation time. It is enabled by default.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void CompressDocument(this IDocumentContainer document, bool value = true)
        {
            GetContainer(document).Settings.CompressDocument = value;
        }

        /// <summary>
        /// Sets the default encoding quality of images, which controls the trade-off between size and quality.
        /// When the image is opaque, it is encoded using the JPEG format with the selected quality setting.
        /// When the image contains an alpha channel, it is always encoded using the PNG format and this option is ignored.
        /// The default value is "high quality".
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="document.configuration.remarks"]/*' />
        public static void ImageCompressionQuality(this IDocumentContainer document, ImageCompressionQuality value)
        {
            GetContainer(document).Settings.ImageCompressionQuality = value;
        }

        /// <summary>
        /// Sets the DPI (pixels-per-inch) at which images and features without native PDF support are rasterized.
        /// A larger DPI creates a PDF that reflects the original intent with better fidelity, but it also makes the file larger and slower to process.
        /// The default value is 288.
        /// </summary>
        /// <remarks>
        /// <para>When generating images with the GenerateImages method, the resolution is taken from the <see cref="ImageGenerationSettings.RasterDpi"/> property and this value is ignored.</para>
        /// <para>When called more than once, the last call is used.</para>
        /// <para>The value set with this method replaces the same value returned by the <see cref="IDocument.GetSettings">GetSettings</see> method.</para>
        /// </remarks>
        public static void ImageRasterDpi(this IDocumentContainer document, int value)
        {
            GetContainer(document).Settings.ImageRasterDpi = value;
        }

        #endregion

        #region Content direction

        /// <summary>
        /// Applies a left-to-right (LTR) content direction to all pages of the document. This is the default direction.
        /// <a href="https://www.questpdf.com/api-reference/page/settings.html#content-direction">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>This writing system is used by most of modern languages.</para>
        /// <para>The direction applies to every page that does not set its own with the <see cref="PageDescriptor.ContentDirectionFromLeftToRight">page.ContentDirectionFromLeftToRight</see> or <see cref="PageDescriptor.ContentDirectionFromRightToLeft">page.ContentDirectionFromRightToLeft</see> method.</para>
        /// <para>Call this method where the document is composed, next to the <see cref="PageExtensions.Page">Page</see> method. When the direction is set more than once, the last call is used.</para>
        /// <para>The direction set with this method replaces the <see cref="DocumentSettings.ContentDirection"/> value returned by the <see cref="IDocument.GetSettings">GetSettings</see> method.</para>
        /// <para>When the document is combined with others with the <see cref="Document.Merge(IDocument[])">Document.Merge</see> method, the direction applies only to this document.</para>
        /// </remarks>
        public static void ContentDirectionFromLeftToRight(this IDocumentContainer document)
        {
            GetContainer(document).ContentDirection = ContentDirection.LeftToRight;
        }

        /// <summary>
        /// Applies a right-to-left (RTL) content direction to all pages of the document.
        /// <a href="https://www.questpdf.com/api-reference/page/settings.html#content-direction">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>This writing system is used by languages such as Hebrew, Arabic, and Persian.</para>
        /// <para>The direction applies to every page that does not set its own with the <see cref="PageDescriptor.ContentDirectionFromLeftToRight">page.ContentDirectionFromLeftToRight</see> or <see cref="PageDescriptor.ContentDirectionFromRightToLeft">page.ContentDirectionFromRightToLeft</see> method.</para>
        /// <para>Call this method where the document is composed, next to the <see cref="PageExtensions.Page">Page</see> method. When the direction is set more than once, the last call is used.</para>
        /// <para>The direction set with this method replaces the <see cref="DocumentSettings.ContentDirection"/> value returned by the <see cref="IDocument.GetSettings">GetSettings</see> method.</para>
        /// <para>When the document is combined with others with the <see cref="Document.Merge(IDocument[])">Document.Merge</see> method, the direction applies only to this document.</para>
        /// </remarks>
        public static void ContentDirectionFromRightToLeft(this IDocumentContainer document)
        {
            GetContainer(document).ContentDirection = ContentDirection.RightToLeft;
        }

        #endregion
    }
}
