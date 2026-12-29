using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.Drawing
{
    internal sealed class DocumentContainer : IDocumentContainer
    {
        internal List<IComponent> Pages { get; set; } = [];
        
        // The Fluent API methods called inside the Compose method (Title, Author, CompressDocument, etc.) write to these objects.
        // The generator fills them with copies of the values returned by the GetMetadata and GetSettings methods before it calls Compose.
        // Therefore, a value set inside the Compose method replaces the value provided from outside, and other values are kept.
        internal DocumentMetadata Metadata { get; set; } = DocumentMetadata.Default;
        internal DocumentSettings Settings { get; set; } = DocumentSettings.Default;
        
        // Set by the ContentDirectionFromLeftToRight and ContentDirectionFromRightToLeft methods called inside the Compose method.
        // It is kept apart from the settings, because it describes the content of this document:
        // when the document becomes a part of a merged document, its settings are not used, but its content direction is.
        internal ContentDirection? ContentDirection { get; set; }
        
        // Set by the generator when the Compose method has returned.
        // From that moment, metadata and settings are in use, and changing them could be applied only partially.
        internal bool IsComposed { get; set; }
        
        // True while the handler of the Page method is running. It is used to detect a Page method called inside another one.
        internal bool IsComposingPage { get; set; }
        
        internal static DocumentContainer From(IDocumentContainer document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));
            
            if (document is not DocumentContainer container)
            {
                throw new ArgumentException(
                    "The document container must be the object provided by the library, for example as the argument of the Document.Create handler or of the IDocument.Compose method. " +
                    $"Custom implementations of the {nameof(IDocumentContainer)} interface are not supported.", 
                    nameof(document));
            }
            
            return container;
        }
        
        /// <summary>
        /// Releases the resources held by the content of the pages, such as images.
        /// Call it when the document has been composed but will not be rendered: rendering releases the content itself.
        /// </summary>
        internal void ReleaseContent()
        {
            foreach (var page in Pages.OfType<Page>())
                page.ReleaseContent();
        }
        
        internal Container Compose()
        {
            var container = new Container();
            ComposeContainer(container);
            return container;

            void ComposeContainer(IContainer container)
            {
                if (Pages.Count == 0)
                {
                    throw new DocumentComposeException(
                        "The document does not contain any pages. " +
                        "Please call the Page method at least once, directly inside the Document.Create handler or the IDocument.Compose method, " +
                        "for example: document.Page(page => page.Content().Text(\"Hello\")); " +
                        "When pages are added in a loop or under a condition, please make sure that at least one of them is added. " +
                        "The same applies to every document provided to the Document.Merge method.");
                }

                container = container.DebugPointer(DebugPointerType.DocumentStructure, DocumentStructureTypes.Document.ToString());
                
                if (Pages.Count == 1)
                {
                    container.Component(Pages.First());
                    return;
                }

                container
                    .Column(column =>
                    {
                        Pages
                            .SelectMany(x => new List<Action>()
                            {
                                () => column.Item().PageBreak(),
                                () => column.Item().SemanticTag("Part").Component(x)
                            })
                            .Skip(1)
                            .ToList()
                            .ForEach(x => x());
                    });
            }
        }
    }
}