using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Companion;
using QuestPDF.Drawing.DocumentCanvases;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Drawing.Proxy;
using QuestPDF.Elements;
using QuestPDF.Elements.Text;
using QuestPDF.Elements.Text.Items;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;
using PDFA_Conformance = QuestPDF.Infrastructure.PDFA_Conformance;
using PDFUA_Conformance = QuestPDF.Infrastructure.PDFUA_Conformance;

namespace QuestPDF.Drawing
{
    static class DocumentGenerator
    {
        static DocumentGenerator()
        {
            SkNativeDependencyCompatibilityChecker.Test();
        }
        
        internal static void GeneratePdf(SkWriteStream stream, IDocument document)
        {
            LicenseChecker.ValidateLicense();
            
            var container = ComposeDocument(document);
            var metadata = container.Metadata;
            var settings = container.Settings;

            try
            {
                ValidateAccessibilityRequirements(metadata, settings);
            }
            catch
            {
                // the document is already composed, and its content will not reach the code that releases it after rendering
                container.ReleaseContent();
                throw;
            }
            
            if (Settings.License == LicenseType.Evaluation)
                metadata.Producer = "QuestPDF (Evaluation Mode)";

            using var canvas = new PdfDocumentCanvas(stream, metadata, settings);
            RenderDocument(canvas, document, settings, container);
        }
        
        internal static ICollection<byte[]> GenerateImages(IDocument document, ImageGenerationSettings imageGenerationSettings)
        {
            LicenseChecker.ValidateLicense();
            
            var container = ComposeDocument(document);
            var documentSettings = container.Settings;
            documentSettings.ImageRasterDpi = imageGenerationSettings.RasterDpi;
            
            using var canvas = new ImageDocumentCanvas(imageGenerationSettings);
            RenderDocument(canvas, document, documentSettings, container);

            return canvas.Images;
        }
        
        internal static ICollection<string> GenerateSvg(IDocument document)
        {
            LicenseChecker.ValidateLicense();
            
            var container = ComposeDocument(document);
            
            using var canvas = new SvgDocumentCanvas();
            RenderDocument(canvas, document, container.Settings, container);

            return canvas.Images;
        }

        internal static CompanionDocumentSnapshot GenerateCompanionContent(IDocument document)
        {
            using var canvas = new CompanionDocumentCanvas();
            RenderDocument(canvas, document, GetLayoutSettings(document));
            return canvas.GetSnapshot();
        }

        /// <summary>
        /// Returns settings for generation that does not produce a file, such as the Companion preview.
        /// These are the default settings, with one exception: the content direction of the document, as it changes the layout.
        /// </summary>
        internal static DocumentSettings GetLayoutSettings(IDocument document)
        {
            var settings = DocumentSettings.Default;
            settings.ContentDirection = document.GetSettings()?.ContentDirection ?? settings.ContentDirection;
            return settings;
        }

        /// <summary>
        /// The PDF/UA standard requires the title of the document (the dc:title entry of its metadata, shown by the viewer in place of the file name)
        /// and a way to determine the language of its content. Without them, the file is marked as PDF/UA but does not conform to it.
        /// </summary>
        private static void ValidateAccessibilityRequirements(DocumentMetadata metadata, DocumentSettings settings)
        {
            if (settings.PDFUA_Conformance == PDFUA_Conformance.None)
                return;

            var isTitleMissing = string.IsNullOrWhiteSpace(metadata.Title);
            var isLanguageMissing = string.IsNullOrWhiteSpace(metadata.Language);

            if (!isTitleMissing && !isLanguageMissing)
                return;

            var missingValues = (isTitleMissing, isLanguageMissing) switch
            {
                (true, true) => "a title and a language",
                (true, false) => "a title",
                _ => "a language"
            };

            var exampleCalls = new List<string>();
            
            if (isTitleMissing)
                exampleCalls.Add("document.Title(\"Annual report\");");
            
            if (isLanguageMissing)
                exampleCalls.Add("document.Language(\"en-US\");");

            throw new DocumentComposeException(
                $"The document requests the PDF/UA conformance, but it does not have {missingValues}. " +
                "The PDF/UA standard requires both the title of the document and the language of its content. " +
                "Please set them where the document is composed, inside the Document.Create handler or the IDocument.Compose method, " +
                $"for example: {string.Join(" ", exampleCalls)} " +
                "For a document created with the Document.Merge method, please provide them with its WithMetadata method.");
        }

        /// <summary>
        /// Composes the document and determines its final metadata and settings.
        /// </summary>
        /// <remarks>
        /// <para>The returned container holds copies of the objects returned by the GetMetadata and GetSettings methods, so the generator never modifies objects that belong to the user.</para>
        /// <para>When any of those methods returns null, the default values are used.</para>
        /// <para>The values set inside the Compose method (Title, Author, CompressDocument, etc.) are written to those copies, so they take precedence.</para>
        /// </remarks>
        private static DocumentContainer ComposeDocument(IDocument document)
        {
            FontManager.Initialize();
            
            var container = new DocumentContainer
            {
                Metadata = document.GetMetadata()?.Clone() ?? DocumentMetadata.Default,
                Settings = document.GetSettings()?.Clone() ?? DocumentSettings.Default
            };

            // Each part of a merged document is composed separately, into its own container (see the RenderMergedDocument method).
            // Only the metadata and settings of the merged document itself are used.
            if (document is not MergedDocument)
                document.Compose(container);

            container.IsComposed = true;
            return container;
        }

        // settings: the final settings. Settings defined inside the Compose method are not taken into account, unless they are already included in this object.
        // composedDocument: the result of the ComposeDocument method, if the document has already been composed. Otherwise, the document is composed here.
        internal static void RenderDocument(IDocumentCanvas canvas, IDocument document, DocumentSettings settings, DocumentContainer? composedDocument = null)
        {
            FontManager.Initialize();
            
            if (document is MergedDocument mergedDocument)
            {
                RenderMergedDocument(canvas, mergedDocument, settings);
                return;
            }
            
            var semanticTreeManager = CreateSemanticTreeManager(settings);
            var useOriginalImages = canvas is ImageDocumentCanvas;
            var content = ConfigureContent(composedDocument ?? ComposeContent(document), settings, semanticTreeManager, useOriginalImages);
            
            if (canvas is CompanionDocumentCanvas)
                content.VisitChildren(x => x.CreateProxy(y => new LayoutProxy(y)));
            
            try
            {
                var pageContext = new PageContext();
                RenderPass(pageContext, new SemanticDocumentCanvas(), content);
                pageContext.ProceedToNextRenderingPhase();

                canvas.ConfigureWithSemanticTree(semanticTreeManager);
                
                canvas.BeginDocument();
                RenderPass(pageContext, canvas, content);
                canvas.EndDocument();
            
                if (canvas is CompanionDocumentCanvas companionCanvas)
                    companionCanvas.Hierarchy = content.ExtractHierarchy();
            }
            finally
            {
                content.ReleaseDisposableChildren();
            }
        }
        
        private static void RenderMergedDocument(IDocumentCanvas canvas, MergedDocument document, DocumentSettings settings)
        {
            var useOriginalImages = canvas is ImageDocumentCanvas;
            
            var sharedPageContent = new PageContext();
            var useSharedPageContext = document.PageNumberStrategy == MergedDocumentPageNumberStrategy.Continuous;

            var semanticTreeManager = CreateSemanticTreeManager(settings);
            var semanticDocumentCanvas = new SemanticDocumentCanvas();
            
            var documentParts = new List<(int DocumentId, Container Content, PageContext PageContext)>();

            try
            {
                // The documents are composed inside the try block:
                // when one of them fails, the content of the documents composed before it is still released.
                for (var index = 0; index < document.Documents.Count; index++)
                {
                    var content = ConfigureContent(ComposeContent(document.Documents[index]), settings, semanticTreeManager, useOriginalImages);
                    var pageContext = useSharedPageContext ? sharedPageContent : new PageContext();
                    documentParts.Add((index, content, pageContext));
                }

                foreach (var documentPart in documentParts)
                {
                    documentPart.PageContext.SetDocumentId(documentPart.DocumentId);
                    RenderPass(documentPart.PageContext, semanticDocumentCanvas, documentPart.Content);
                }

                foreach (var documentPart in documentParts)
                    documentPart.PageContext.ProceedToNextRenderingPhase();
                
                canvas.ConfigureWithSemanticTree(semanticTreeManager);
                
                canvas.BeginDocument();

                foreach (var documentPart in documentParts)
                {
                    documentPart.PageContext.SetDocumentId(documentPart.DocumentId);
                    RenderPass(documentPart.PageContext, canvas, documentPart.Content);
                    documentPart.Content.ReleaseDisposableChildren();
                }
                
                canvas.EndDocument();
            }
            finally
            {
                documentParts.ForEach(x => x.Content.ReleaseDisposableChildren());
            }
        }

        private static SemanticTreeManager? CreateSemanticTreeManager(DocumentSettings settings)
        {
            return IsDocumentSemanticAware() ? new SemanticTreeManager() : null;

            bool IsDocumentSemanticAware()
            {
                if (settings.PDFUA_Conformance is not PDFUA_Conformance.None)
                    return true;

                //if (settings.PDFA_Conformance is PDFA_Conformance.PDFA_1A or PDFA_Conformance.PDFA_2A or PDFA_Conformance.PDFA_3A)
                if (settings.PDFA_Conformance is PDFA_Conformance.PDFA_2A or PDFA_Conformance.PDFA_3A)
                    return true;

                return false;
            }
        }

        private static void ConfigureWithSemanticTree(this IDocumentCanvas canvas, SemanticTreeManager? semanticTreeManager)
        {
            if (semanticTreeManager == null) 
                return;
            
            var semanticTree = semanticTreeManager.GetSemanticTree();
            semanticTreeManager.Reset();
            canvas.SetSemanticTree(semanticTree);
        }

        /// <summary>
        /// Composes only the content of the document. Metadata and settings defined inside the Compose method are not used.
        /// </summary>
        private static DocumentContainer ComposeContent(IDocument document)
        {
            var container = new DocumentContainer();
            document.Compose(container);
            container.IsComposed = true;
            return container;
        }

        private static Container ConfigureContent(DocumentContainer container, DocumentSettings settings, SemanticTreeManager? semanticTreeManager, bool useOriginalImages)
        {
            var content = container.Compose();
            
            content.ApplyInheritedAndGlobalTexStyle(TextStyle.Default);
            // a direction set inside the Compose method takes precedence, also when the document is a part of a merged document
            content.ApplyContentDirection(container.ContentDirection ?? settings.ContentDirection);
            content.ApplyDefaultImageConfiguration(settings.ImageRasterDpi, settings.ImageCompressionQuality, useOriginalImages);

            if (Settings.EnableCaching)
                content.ApplyCaching();
            
            if (semanticTreeManager != null)
            {
                content.ApplySemanticParagraphs();
                content.InjectSemanticTreeManager(semanticTreeManager);
            }
            
            return content;
        }

        private static void RenderPass(PageContext pageContext, IDocumentCanvas canvas, ContainerElement content)
        {
            content.InjectDependencies(pageContext, canvas.GetDrawingCanvas());
            content.VisitChildren(x => (x as IStateful)?.ResetState(hardReset: true));

            var layoutOverflowDebugger = new LayoutOverflowDebugger(pageContext, canvas, content);

            while(true)
            {
                pageContext.IncrementPageNumber();
                pageContext.CurrentPageSize = null;
                
                var spacePlan = content.Measure(Size.Max);

                if (spacePlan.Type == SpacePlanType.Wrap)
                {
                    pageContext.DecrementPageNumber();
                    canvas.EndDocument();

                    if (Settings.EnableDetailedLayoutErrors)
                        layoutOverflowDebugger.DebugLayoutAndFix();

                    if (!CompanionService.IsCompanionAttached)
                        ThrowLayoutException();
                }

                try
                {
                    var pageSize = (Size)spacePlan;
                    
                    pageContext.CurrentPageSize = pageSize;
                    canvas.BeginPage(pageSize);
                    content.Draw(pageSize);
                }
                catch (DocumentDrawingException)
                {
                    canvas.EndDocument();
                    throw;
                }
                catch (Exception exception)
                {
                    canvas.EndDocument();
                    throw new DocumentDrawingException("An exception occurred during document drawing.", exception);
                }

                canvas.EndPage();

                if (spacePlan.Type == SpacePlanType.FullRender)
                    break;
            }
            
            // all sections are known only when the entire document is drawn
            if (!pageContext.IsInitialRenderingPhase)
                ValidateSectionLinks();
            
            void ValidateSectionLinks()
            {
                try
                {
                    pageContext.ValidateCapturedSectionLinks();
                }
                catch (DocumentDrawingException)
                {
                    canvas.EndDocument();
                    throw;
                }
            }
            
            void ThrowLayoutException()
            {
                var newLine = "\n";
                var newParagraph = newLine + newLine;
                
                const string detailedLayoutErrorsSettingName = $"{nameof(QuestPDF)}.{nameof(Settings)}.{nameof(Settings.EnableDetailedLayoutErrors)}";

                var message =
                    $"The provided document content contains conflicting size constraints. " +
                    $"For example, some elements may require more space than is available. {newParagraph}";
                
                var rootCause = layoutOverflowDebugger.TryFindRootCause();
                
                if (Settings.EnableDetailedLayoutErrors && rootCause != null)
                {
                    var ancestorsText = rootCause.Ancestors.FormatAncestors();
                    var layoutText = rootCause.Layout.FormatLayoutSubtree();

                    message +=
                        $"The layout issue is likely present in the following part of the document: {newParagraph}{ancestorsText}{newParagraph}" +
                        $"To learn more, please analyse the document measurement of the problematic location: {newParagraph}{layoutText}" +
                        $"{LayoutDebugging.LayoutVisualizationLegend}{newParagraph}" +
                        $"This detailed information is generated because the {detailedLayoutErrorsSettingName} flag is enabled. ";
                }
                else if (Settings.EnableDetailedLayoutErrors && rootCause == null)
                {
                    message += "The library was unable to find the root cause of the layout overflow.";
                }
                else
                {
                    message +=
                        $"To further investigate the location of the root cause, please set the {detailedLayoutErrorsSettingName} flag to true. " +
                        $"The library will generate additional debugging information such as probable code problem location and detailed layout measurement overview.";
                }
                
                throw new DocumentLayoutException(message);
            }
        }

        internal static void InjectSemanticTreeManager(this Element content, SemanticTreeManager semanticTreeManager)
        {
            content.VisitChildren(x =>
            {
                if (x is ISemanticAware semanticAware)
                    semanticAware.SemanticTreeManager = semanticTreeManager;

                if (x is TextBlock textBlock)
                {
                    foreach (var textBlockItem in textBlock.Items)
                    {
                        if (textBlockItem is TextBlockElement textBlockElement)
                            textBlockElement.Element.InjectSemanticTreeManager(semanticTreeManager);
                    }
                }
            });
        }
        
        internal static void InjectDependencies(this Element content, IPageContext pageContext, IDrawingCanvas canvas)
        {
            content.VisitChildren(x =>
            {
                if (x == null)
                    return;
                
                if (x is IPageContextAware pageContextAware)
                    pageContextAware.PageContext = pageContext;

                x.Canvas = canvas;
            });
        }
        
        internal static void ApplyCaching(this Element? content)
        {
            var canApplyCaching = Traverse(content);
            
            if (canApplyCaching)
                content?.CreateProxy(x => new SnapshotCacheRecorderProxy(x));

            // returns true if can apply caching
            static bool Traverse(Element? content)
            {
                if (content is TextBlock textBlock)
                {
                    foreach (var textBlockItem in textBlock.Items)
                    {
                        if (textBlockItem is TextBlockPageNumber)
                            return false;
                        
                        if (textBlockItem is TextBlockElement textBlockElement && !Traverse(textBlockElement.Element))
                            return false;
                    }

                    return true;
                }

                if (content is Lazy lazy)
                    return lazy.IsCacheable;

                if (content is DynamicHost)
                    return false;
                
                if (content is ContainerElement containerElement)
                    return Traverse(containerElement.Child);

                if (content is MultiColumn multiColumn)
                {
                    var multiColumnSupportsCaching = Traverse(multiColumn.Content) && Traverse(multiColumn.Spacer);
                    
                    multiColumn.Content.RemoveExistingProxies();
                    multiColumn.Spacer.RemoveExistingProxies();
                    
                    return multiColumnSupportsCaching;
                }

                var childrenList = content.GetChildren();

                bool[]? canApplyCachingPerChild = null;

                // indexed loop avoids boxing the enumerator behind IReadOnlyList
                for (var i = 0; i < childrenList.Count; i++)
                {
                    // every child must be visited, as the traversal also applies caching to nested elements
                    var canApplyCachingToChild = Traverse(childrenList[i]);

                    if (canApplyCachingPerChild == null)
                    {
                        if (canApplyCachingToChild)
                            continue;

                        canApplyCachingPerChild = new bool[childrenList.Count];

                        for (var previousChildIndex = 0; previousChildIndex < i; previousChildIndex++)
                            canApplyCachingPerChild[previousChildIndex] = true;
                    }

                    canApplyCachingPerChild[i] = canApplyCachingToChild;
                }

                if (canApplyCachingPerChild == null)
                    return true;
                
                // the non-cacheable Row.AutoItem invalidates size of other items, and entire row should not be cached
                if (content is Row row && row.Items.Exists(x => x.Type == RowItemType.Auto))
                {
                    content.RemoveExistingProxiesOfType<SnapshotCacheRecorderProxy>();
                    return false;
                }

                ApplyCachingToSelectedChildren(content, canApplyCachingPerChild);
                return false;
            }
            
            static void ApplyCachingToSelectedChildren(Element content, bool[] canApplyCachingPerChild)
            {
                var childIndex = 0;
                
                content.CreateProxy(x =>
                {
                    var canApplyCaching = canApplyCachingPerChild[childIndex];
                    childIndex++;

                    return canApplyCaching ? new SnapshotCacheRecorderProxy(x) : x;
                });
            }
        }
        
        internal static void ApplyContentDirection(this Element? content, ContentDirection? direction = null)
        {
            if (content == null)
                return;

            if (content is ContentDirectionSetter contentDirectionSetter)
            {
                ApplyContentDirection(contentDirectionSetter.Child, contentDirectionSetter.ContentDirection);
                return;
            }

            if (content is IContentDirectionAware contentDirectionAware)
                contentDirectionAware.ContentDirection = direction ?? contentDirectionAware.ContentDirection;
            
            if (content is ContainerElement containerElement)
            {
                ApplyContentDirection(containerElement.Child, direction);
            }
            else
            {
                var children = content.GetChildren();

                for (var i = 0; i < children.Count; i++)
                    ApplyContentDirection(children[i], direction);
            }
        }
        
        internal static void ApplyDefaultImageConfiguration(this Element? content, int imageRasterDpi, ImageCompressionQuality imageCompressionQuality, bool useOriginalImages)
        {
            content.VisitChildren(x =>
            {
                if (x is QuestPDF.Elements.Image image)
                {
                    image.TargetDpi ??= imageRasterDpi;
                    image.CompressionQuality ??= imageCompressionQuality;
                    image.UseOriginalImage |= useOriginalImages;
                }

                if (x is QuestPDF.Elements.DynamicImage dynamicImage)
                {
                    dynamicImage.TargetDpi ??= imageRasterDpi;
                    dynamicImage.CompressionQuality ??= imageCompressionQuality;
                    dynamicImage.UseOriginalImage |= useOriginalImages;
                }

                if (x is DynamicHost dynamicHost)
                {
                    dynamicHost.ImageTargetDpi ??= imageRasterDpi;
                    dynamicHost.ImageCompressionQuality ??= imageCompressionQuality;
                    dynamicHost.UseOriginalImage |= useOriginalImages;
                }
                
                if (x is Lazy lazy)
                {
                    lazy.ImageTargetDpi ??= imageRasterDpi;
                    lazy.ImageCompressionQuality ??= imageCompressionQuality;
                    lazy.UseOriginalImage |= useOriginalImages;
                }

                if (x is TextBlock textBlock)
                {
                    foreach (var textBlockItem in textBlock.Items)
                    {
                        if (textBlockItem is TextBlockElement textBlockElement)
                            textBlockElement.Element.ApplyDefaultImageConfiguration(imageRasterDpi, imageCompressionQuality, useOriginalImages);
                    }
                }
            });
        }

        internal static void ApplyInheritedAndGlobalTexStyle(this Element? content, TextStyle documentDefaultTextStyle)
        {
            if (content == null)
                return;
            
            if (content is TextBlock textBlock)
            {
                textBlock.DefaultTextStyle = textBlock.DefaultTextStyle.ApplyInheritedStyle(documentDefaultTextStyle).ApplyGlobalStyle();
                
                foreach (var textBlockItem in textBlock.Items)
                {
                    if (textBlockItem is TextBlockSpan textSpan)
                        textSpan.Style = textSpan.Style.ApplyInheritedStyle(documentDefaultTextStyle).ApplyGlobalStyle();
                    
                    if (textBlockItem is TextBlockElement textElement)
                        ApplyInheritedAndGlobalTexStyle(textElement.Element, documentDefaultTextStyle);
                }
                
                return;
            }

            if (content is DynamicHost dynamicHost)
                dynamicHost.TextStyle = dynamicHost.TextStyle.ApplyInheritedStyle(documentDefaultTextStyle);
            
            if (content is Lazy lazy)
                lazy.TextStyle = lazy.TextStyle.ApplyInheritedStyle(documentDefaultTextStyle);
            
            if (content is DefaultTextStyle defaultTextStyleElement)
               documentDefaultTextStyle = defaultTextStyleElement.TextStyle.ApplyInheritedStyle(documentDefaultTextStyle);

            if (content is ContainerElement containerElement)
            {
                ApplyInheritedAndGlobalTexStyle(containerElement.Child, documentDefaultTextStyle);
            }
            else
            {
                var children = content.GetChildren();

                for (var i = 0; i < children.Count; i++)
                    ApplyInheritedAndGlobalTexStyle(children[i], documentDefaultTextStyle);
            }
        }

        internal static void ApplySemanticParagraphs(this Element root)
        {
            var isFooterContext = false;
            var isInsideLink = false;
            
            Traverse(root);
            
            void Traverse(Element element)
            {
                if (element is SemanticTag { TagType: "H" or "H1" or "H2" or "H3" or "H4" or "H5" or "H6" or "P" or "Lbl" })
                {
                    // the text inside already has a tag that holds text directly, so it must not get a paragraph of its own
                }
                else if (element is SemanticTag { TagType: "Link" } linkTag && !isInsideLink)
                {
                    // all text inside is the link content itself (Link is an inline element, so it holds no paragraphs),
                    // and the annotations of inline text links must stay owned by the Link
                    isInsideLink = true;
                    TraverseContainer(linkTag);
                    isInsideLink = false;
                }
                else if (element is ArtifactTag)
                {
                    // ignore all Text elements that are marked as artifacts
                }
                else if (element is DebugPointer { Type: DebugPointerType.DocumentStructure, Label: nameof(DocumentStructureTypes.Footer) } debugPointer)
                {
                    isFooterContext = true;
                    Traverse(debugPointer.Child);
                    isFooterContext = false;
                }
                else if (element is ContainerElement container)
                {
                    TraverseContainer(container);
                }
                else
                {
                    var children = element.GetChildren();

                    for (var i = 0; i < children.Count; i++)
                        Traverse(children[i]);
                }
            }

            void TraverseContainer(ContainerElement container)
            {
                if (container.Child is not TextBlock textBlock)
                {
                    Traverse(container.Child);
                    return;
                }
                
                var textBlockContainsPageNumber = textBlock.Items.Any(x => x is TextBlockPageNumber);

                if (isFooterContext && textBlockContainsPageNumber)
                {
                    container.CreateProxy(x => new ArtifactTag
                    {
                        Child = x,
                        Id = SkSemanticNodeSpecialId.PaginationArtifact
                    });
                }
                else if (!isInsideLink)
                {
                    container.CreateProxy(x => new SemanticTag
                    {
                        Child = x,
                        TagType = "P"
                    });
                }
            }
        }
    }
}
