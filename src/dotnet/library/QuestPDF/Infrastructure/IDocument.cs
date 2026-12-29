namespace QuestPDF.Infrastructure
{
    /// <summary>
    /// Represents the document abstraction, including its content, metadata, and configuration settings.
    /// <a href="https://www.questpdf.com/invoice-tutorial.html">Learn more</a>
    /// </summary>
    /// <remarks>
    /// <para>Implement this interface to centralize your entire document's structure within a single class for easy management.</para>
    /// <para>For a different approach, consider the <a href="https://www.questpdf.com/quick-start.html">Minimal API</a> pathway.</para>
    /// </remarks>
    public interface IDocument
    {
#if NETCOREAPP3_0_OR_GREATER
        /// <summary>
        /// Provides metadata values like author and keywords used in PDF creation.
        /// </summary>
        /// <remarks>
        /// <para>The recommended way to set metadata is to call methods such as <c>container.Title("Report")</c> inside the <see cref="Compose"/> method. Then, this method does not need to be implemented.</para>
        /// <para>A value set inside the <see cref="Compose"/> method replaces the same value returned by this method.</para>
        /// </remarks>
        public DocumentMetadata GetMetadata() => DocumentMetadata.Default; 

        /// <summary>
        /// Provides document generation settings, such as default image DPI and compression rate.
        /// </summary>
        /// <remarks>
        /// <para>The recommended way to change settings is to call methods such as <c>container.CompressDocument(false)</c> inside the <see cref="Compose"/> method. Then, this method does not need to be implemented.</para>
        /// <para>A value set inside the <see cref="Compose"/> method replaces the same value returned by this method.</para>
        /// </remarks>
        public DocumentSettings GetSettings() => DocumentSettings.Default;
#else
        DocumentMetadata GetMetadata();
        DocumentSettings GetSettings();
#endif
        
        /// <summary>
        /// Configures the document by specifying its content (layout structure and visual elements), as well as its metadata and settings.
        /// </summary>
        /// <param name="container">The document container used for defining content via the FluentAPI.</param>
        void Compose(IDocumentContainer container);
    }
}