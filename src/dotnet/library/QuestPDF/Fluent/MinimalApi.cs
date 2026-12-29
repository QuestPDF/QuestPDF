using System;
using System.Collections.Generic;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;

namespace QuestPDF.Fluent
{
    public sealed class Document : IDocument
    {
        static Document()
        {
            SkNativeDependencyCompatibilityChecker.Test();
        }
        
        private Action<IDocumentContainer> ContentSource { get; }
        private DocumentMetadata Metadata { get; set; } = DocumentMetadata.Default;
        private DocumentSettings Settings { get; set; } = DocumentSettings.Default;

        private Document(Action<IDocumentContainer> contentSource)
        {
            ContentSource = contentSource;
        }
        
        private const string WithMetadataObsoleteMessage = 
            "This method has been replaced since version 2026.12. " +
            "Please set the metadata inside the Document.Create handler, next to the Page method, for example: document.Title(\"Report\"); document.Author(\"Jane Doe\"); " +
            "Each method has the same name as the corresponding DocumentMetadata property.";
        
        private const string WithSettingsObsoleteMessage = 
            "This method has been replaced since version 2026.12. " +
            "Please set the settings inside the Document.Create handler, next to the Page method, for example: document.PDFA_Conformance(PDFA_Conformance.PDFA_3B); document.CompressDocument(false); " +
            "Each method has the same name as the corresponding DocumentSettings property.";
        
        /// <summary>
        /// Creates a new empty document and provides handler to specify its content, metadata and settings.
        /// </summary>
        /// <example>
        /// <code>
        /// Document.Create(document =>
        /// {
        ///     document.Title("Quarterly report");
        ///     document.Author("Jane Doe");
        /// 
        ///     document.Page(page =>
        ///     {
        ///         page.Margin(50);
        ///         page.Content().Text("Hello");
        ///     });
        /// })
        /// .GeneratePdf("report.pdf");
        /// </code>
        /// </example>
        /// <returns>A Document object with the specified content. This object allows to produce output files such as PDF or images.</returns>
        public static Document Create(Action<IDocumentContainer> handler)
        {
            return new Document(handler);
        }

        /// <summary>
        /// Configures the metadata of the PDF document, such as title, author, keywords, etc.
        /// </summary>
        /// <remarks>
        /// A value set inside the Document.Create handler, for example <c>document.Title("Report")</c>, replaces the same value of the provided object.
        /// </remarks>
        [Obsolete(WithMetadataObsoleteMessage)]
        public Document WithMetadata(DocumentMetadata metadata)
        {
            Metadata = metadata ?? Metadata;
            return this;
        }
        
        /// <summary>
        /// Enables fine-tuning of the document generation process, influencing attributes of the resulting PDF such as target DPI, image compression, compliance with the PDF/A standard, etc.
        /// </summary>
        /// <remarks>
        /// A value set inside the Document.Create handler, for example <c>document.CompressDocument(false)</c>, replaces the same value of the provided object.
        /// </remarks>
        [Obsolete(WithSettingsObsoleteMessage)]
        public Document WithSettings(DocumentSettings settings)
        {
            Settings = settings ?? Settings;
            return this;
        }
        
        /// <summary>
        /// Combines multiple documents together into a single one.
        /// </summary>
        /// <returns>A MergedDocument object that allows to set metadata, configure generation parameters, adjust merging strategy, and produce output files such as PDF, XPS, or images.</returns>
        public static MergedDocument Merge(IEnumerable<IDocument> documents)
        {
            return new MergedDocument(documents);
        }

        /// <summary>
        /// Combines multiple documents together into a single one.
        /// </summary>
        /// <returns>A MergedDocument object that allows to set metadata, configure generation parameters, adjust merging strategy, and produce output files such as PDF, XPS, or images.</returns>
        public static MergedDocument Merge(params IDocument[] documents)
        {
            return new MergedDocument(documents);
        }
        
        #region IDocument

        /// <summary>
        /// Implements the IDocument interface. Don't use within the Fluent API chain.
        /// </summary>
        public DocumentMetadata GetMetadata() => Metadata;
        
        /// <summary>
        /// Implements the IDocument interface. Don't use within the Fluent API chain.
        /// </summary>
        public DocumentSettings GetSettings() => Settings;
        
        /// <summary>
        /// Implements the IDocument interface. Don't use within the Fluent API chain.
        /// </summary>
        public void Compose(IDocumentContainer container) => ContentSource(container);

        #endregion
    }
}