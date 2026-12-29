using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuestPDF.Drawing;
using QuestPDF.Drawing.DrawingCanvases;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements.Text.Items;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;
using QuestPDF.Skia.Text;

namespace QuestPDF.Elements.Text
{
    internal sealed class TextBlock : Element, IStateful, IPageContextAware, IContentDirectionAware, ISemanticAware, IDisposable
    {
        // content
        public List<ITextBlockItem> Items { get; set; } = new();
        
        // configuration
        public TextHorizontalAlignment? Alignment { get; set; }
        public IPageContext PageContext { get; set; }
        public ContentDirection ContentDirection { get; set; }
        public SemanticTreeManager? SemanticTreeManager { get; set; }
        
        public int? LineClamp { get; set; }
        public string LineClampEllipsis { get; set; }

        public float ParagraphSpacing { get; set; }
        public float ParagraphFirstLineIndentation { get; set; }
        
        public TextStyle DefaultTextStyle { get; set; } = TextStyle.Default;
        
        // cache
        private bool RebuildParagraphForEveryPage { get; set; }
        private bool AreParagraphMetricsValid { get; set; }
        
        private int LineCount { get; set; }
        private SkLineExtent[] LineExtents { get; set; }
        private float WidthForLineMetricsCalculation { get; set; }
        private float TotalWidth { get; set; }
        private SkRect[] PlaceholderPositions { get; set; }
        private bool? ContainsOnlyWhiteSpace { get; set; }
        
        // native objects
        private SkParagraph Paragraph { get; set; }
        internal bool ClearInternalCacheAfterFullRender { get; set; } = true;

        public string Text => string.Join(" ", Items.OfType<TextBlockSpan>().Select(x => x.Text));

        ~TextBlock()
        {
            if (Paragraph == null)
                return;
            
            this.WarnThatFinalizerIsReached();
            Dispose();
        }

        public void Dispose()
        {
            Paragraph?.Dispose();
            
            foreach (var textBlockItem in Items)
            {
                if (textBlockItem is TextBlockElement textBlockElement)
                    textBlockElement.Element.ReleaseDisposableChildren();
            }
            
            GC.SuppressFinalize(this);
        }

        internal override SpacePlan Measure(Size availableSpace)
        {
            if (Items.Count == 0)
                return SpacePlan.Empty();
            
            if (IsRendered)
                return SpacePlan.Empty();
            
            if (availableSpace.IsNegative())
                return SpacePlan.Wrap("The available space is negative.");

            // if the text block does not contain any items, or all items are null, return SpacePlan.Empty
            // but if the text block contains only whitespace, return SpacePlan.FullRender with zero width and font-based height
            ContainsOnlyWhiteSpace ??= CheckIfContainsOnlyWhiteSpace();

            if (ContainsOnlyWhiteSpace == true)
            {
                var requiredHeight = MeasureHeightOfParagraphContainingOnlyWhiteSpace();
                
                return requiredHeight < availableSpace.Height + Size.Epsilon 
                    ? SpacePlan.FullRender(0, requiredHeight) 
                    : SpacePlan.Wrap("The available vertical space is not sufficient to render even a single line of text.");
            }

            if (availableSpace.Width < Size.Epsilon || availableSpace.Height < Size.Epsilon)
                return SpacePlan.Wrap("The available space is not sufficient to render even a single line of text.");
            
            Initialize();

            CalculateParagraphMetrics(availableSpace);
            
            if (LineCount == 0)
                return SpacePlan.FullRender(Size.Zero);

            if (availableSpace.Width < TotalWidth - Size.Epsilon)
                return SpacePlan.Wrap($"The available space is not sufficient to render even a single character.");

            if (TotalWidth == 0)
                return SpacePlan.FullRender(Size.Zero);
            
            var (linesToDraw, takenHeight) = DetermineLinesToDraw(availableSpace);

            if (linesToDraw == 0)
                return SpacePlan.Wrap("The available space is not sufficient to render even a single line of text.");

            var requiredArea = new Size(
                Math.Min(TotalWidth, availableSpace.Width),
                Math.Min(takenHeight, availableSpace.Height));
            
            if (CurrentLineIndex + linesToDraw < LineCount)
                return SpacePlan.PartialRender(requiredArea);

            return SpacePlan.FullRender(requiredArea);
        }

        private (int linesToDraw, float takenHeight) DetermineLinesToDraw(Size availableSpace)
        {
            var firstLine = LineExtents[CurrentLineIndex];
            var totalLines = CountLinesFittingInAvailableHeight();
            
            if (totalLines == 0)
                return (0, 0);
            
            var lastLine = LineExtents[CurrentLineIndex + totalLines - 1];
            
            var takenHeight = lastLine.Bottom - firstLine.Top;

            return (totalLines, takenHeight);

            int CountLinesFittingInAvailableHeight()
            {
                var result = 0;
                var availableHeightLimit = availableSpace.Height + Size.Epsilon;

                for (var lineIndex = CurrentLineIndex; lineIndex < LineCount; lineIndex++)
                {
                    if (LineExtents[lineIndex].Bottom - firstLine.Top >= availableHeightLimit)
                        break;

                    result++;
                }

                return result;
            }
        }
        
        internal override void Draw(Size availableSpace)
        {
            if (Items.Count == 0)
                return;

            if (IsRendered)
                return;
            
            if (ContainsOnlyWhiteSpace == true)
                return;
            
            CalculateParagraphMetrics(availableSpace);

            if (LineCount == 0 || TotalWidth == 0)
                return;
            
            var pageStartTop = LineExtents[CurrentLineIndex].Top;
            var (linesToDraw, takenHeight) = DetermineLinesToDraw(availableSpace);
            
            if (linesToDraw == 0)
                return;
            
            DrawParagraph();
            
            CurrentLineIndex += linesToDraw;

            if (CurrentLineIndex == LineCount)
                IsRendered = true;
            
            if (IsRendered && ClearInternalCacheAfterFullRender)
            {
                Paragraph?.Dispose();
                Paragraph = null;
            }
            
            return;
            
            void DrawParagraph()
            {
                var takesMultiplePages = linesToDraw != LineCount;

                if (takesMultiplePages)
                {
                    Canvas.Save();
                    Canvas.Translate(new Position(0, -pageStartTop));
                }

                Canvas.DrawParagraph(Paragraph, CurrentLineIndex, CurrentLineIndex + linesToDraw - 1);
                
                if (takesMultiplePages)
                    Canvas.ClipRectangle(new SkRect(0, pageStartTop, availableSpace.Width, pageStartTop + takenHeight));

                foreach (var textBlockItem in Items)
                {
                    if (textBlockItem is TextBlockElement textBlockElement)
                        DrawInjectedElement(textBlockElement);

                    else if (textBlockItem is TextBlockLinkSpan textBlockLink)
                        DrawLink(textBlockLink);
                }
                
                if (takesMultiplePages)
                    Canvas.Restore();
            }

            void DrawInjectedElement(TextBlockElement textBlockElement)
            {
                var placeholder = PlaceholderPositions[textBlockElement.ParagraphBlockIndex];

                textBlockElement.ConfigureElement(PageContext, Canvas);

                var offset = new Position(placeholder.Left, placeholder.Top);

                if (!IsPositionVisible(placeholder))
                    return;

                Canvas.Translate(offset);
                textBlockElement.Element.Draw(new Size(placeholder.Width, placeholder.Height));
                Canvas.Translate(offset.Reverse());
            }

            void DrawLink(TextBlockLinkSpan link)
            {
                // consistent with the Hyperlink element: PDF/UA does not allow link annotations in artifacts
                if (SemanticTreeManager?.IsCurrentContentArtifact() ?? false)
                    return;

                var positions = Paragraph.GetTextRangePositions(link.ParagraphBeginIndex, link.ParagraphEndIndex);

                var sectionTargetName = link is TextBlockSectionLink sectionLink
                    ? PageContext.GetDocumentLocationName(sectionLink.SectionName)
                    : null;

                foreach (var position in positions)
                {
                    if (!IsPositionVisible(position))
                        continue;

                    var linkNode = GetLinkSemanticNode(link);

                    // without a dedicated Link node (e.g. in untagged documents), the annotation stays with the current node
                    if (linkNode == null)
                    {
                        DrawLinkArea(link, position, sectionTargetName, link.Text);
                        continue;
                    }

                    // the annotation description must match the alternate description of the Link owning it (PDF/UA-2, 8.9.4.2),
                    // which differs from the span text when the text is placed inside a Link tag with its own description
                    var description = string.IsNullOrWhiteSpace(linkNode.Alt) ? link.Text : linkNode.Alt;

                    using var semanticScope = Canvas.StartSemanticScopeWithNodeId(linkNode.NodeId);
                    DrawLinkArea(link, position, sectionTargetName, description);
                }
            }

            void DrawLinkArea(TextBlockLinkSpan link, SkRect position, string? sectionTargetName, string description)
            {
                var offset = new Position(position.Left, position.Top);
                var size = new Size(position.Width, position.Height);

                Canvas.Translate(offset);

                if (link is TextBlockHyperlink hyperlink)
                {
                    Canvas.DrawHyperlink(size, hyperlink.Url, description);
                }
                else if (link is TextBlockSectionLink sectionLink && sectionTargetName != null)
                {
                    Canvas.DrawSectionLink(size, sectionTargetName, description);
                    PageContext.CaptureSectionLink(sectionLink.SectionName, Canvas);
                }

                Canvas.Translate(offset.Reverse());
            }
            
            bool IsPositionVisible(SkRect rect)
            {
                return pageStartTop <= rect.Bottom && rect.Top <= pageStartTop + takenHeight;
            }
        }
        
        /// <summary>
        /// Returns the Link structure element owning the annotations of the given span,
        /// registering it as a child of the current structure element on first use.
        /// When the text is already inside a Link tag, returns that Link instead.
        /// Returns null when the annotations should stay with the current structure element.
        /// </summary>
        private SemanticTreeNode? GetLinkSemanticNode(TextBlockLinkSpan link)
        {
            if (SemanticTreeManager == null || Canvas.Is<DiscardDrawingCanvas>() || SemanticTreeManager.IsCurrentContentArtifact())
                return null;

            if (link.SemanticTreeNode != null)
                return link.SemanticTreeNode;

            // the text is already (possibly indirectly) inside a Link tag:
            // Link elements must not be nested, so that Link owns the annotations
            if (SemanticTreeManager.TryFindAncestorOfType("Link") is { } ancestorLink)
                return ancestorLink;

            link.SemanticTreeNode = new SemanticTreeNode
            {
                NodeId = SemanticTreeManager.GetNextNodeId(),
                Type = "Link",
                Alt = link.Text
            };

            SemanticTreeManager.AddNode(link.SemanticTreeNode);
            return link.SemanticTreeNode;
        }

        private void Initialize()
        {
            if (Paragraph != null && !RebuildParagraphForEveryPage)
                return;

            RebuildParagraphForEveryPage = ContainsItemOfType<TextBlockPageNumber>();
            CheckFontFamilies();
            BuildParagraph();
            AreParagraphMetricsValid = false;
        }

        private bool ContainsItemOfType<T>()
        {
            foreach (var textBlockItem in Items)
            {
                if (textBlockItem is T)
                    return true;
            }

            return false;
        }

        private void BuildParagraph()
        {
            Alignment ??= TextHorizontalAlignment.Start;
            
            var paragraphStyle = new ParagraphStyle
            {
                Alignment = MapAlignment(Alignment.Value),
                Direction = MapDirection(ContentDirection),
                MaxLinesVisible = LineClamp ?? 1_000_000,
                LineClampEllipsis = LineClampEllipsis
            };

            if (Paragraph != null)
            {
                Paragraph.Dispose();
                Paragraph = null;
            }
            
            var builder = SkParagraphBuilderPoolManager.Get(paragraphStyle);

            try
            {
                Paragraph = CreateParagraph(builder);
            }
            finally
            {
                SkParagraphBuilderPoolManager.Return(builder);
            }

            static ParagraphStyleConfiguration.TextAlign MapAlignment(TextHorizontalAlignment alignment)
            {
                return alignment switch
                {
                    TextHorizontalAlignment.Left => ParagraphStyleConfiguration.TextAlign.Left,
                    TextHorizontalAlignment.Center => ParagraphStyleConfiguration.TextAlign.Center,
                    TextHorizontalAlignment.Right => ParagraphStyleConfiguration.TextAlign.Right,
                    TextHorizontalAlignment.Justify => ParagraphStyleConfiguration.TextAlign.Justify,
                    TextHorizontalAlignment.Start => ParagraphStyleConfiguration.TextAlign.Start,
                    TextHorizontalAlignment.End => ParagraphStyleConfiguration.TextAlign.End,
                    _ => throw new Exception()
                };
            }

            static ParagraphStyleConfiguration.TextDirection MapDirection(ContentDirection direction)
            {
                return direction switch
                {
                    ContentDirection.LeftToRight => ParagraphStyleConfiguration.TextDirection.Ltr,
                    ContentDirection.RightToLeft => ParagraphStyleConfiguration.TextDirection.Rtl,
                    _ => throw new Exception()
                };
            }
            
            static SkPlaceholderStyle.PlaceholderAlignment MapInjectedTextAlignment(TextInjectedElementAlignment alignment)
            {
                return alignment switch
                {
                    TextInjectedElementAlignment.AboveBaseline => SkPlaceholderStyle.PlaceholderAlignment.AboveBaseline,
                    TextInjectedElementAlignment.BelowBaseline => SkPlaceholderStyle.PlaceholderAlignment.BelowBaseline,
                    TextInjectedElementAlignment.Top => SkPlaceholderStyle.PlaceholderAlignment.Top,
                    TextInjectedElementAlignment.Bottom => SkPlaceholderStyle.PlaceholderAlignment.Bottom,
                    TextInjectedElementAlignment.Middle => SkPlaceholderStyle.PlaceholderAlignment.Middle,
                    _ => throw new Exception()
                };
            }

            SkParagraph CreateParagraph(SkParagraphBuilder builder)
            {
                var applyParagraphStyling = ParagraphSpacing > Size.Epsilon || ParagraphFirstLineIndentation > Size.Epsilon;

                var currentTextIndex = 0;
                var currentBlockIndex = 0;
            
                UpdatePageNumberTextItems();

                if (ContainsAnyVisibleContent())
                    AddParagraphFirstLineIndentation();

                foreach (var textBlockItem in Items)
                {
                    if (textBlockItem is TextBlockSpan textBlockSpan)
                    {
                        var spanBeginIndex = currentTextIndex;
                        AddSpanText(textBlockSpan);

                        if (textBlockItem is TextBlockLinkSpan textBlockLink)
                        {
                            textBlockLink.ParagraphBeginIndex = spanBeginIndex;
                            textBlockLink.ParagraphEndIndex = currentTextIndex;
                        }
                    }
                    else if (textBlockItem is TextBlockElement textBlockElement)
                    {
                        textBlockElement.ConfigureElement(PageContext, Canvas);
                        textBlockElement.UpdateElementSize();
                        textBlockElement.ParagraphBlockIndex = currentBlockIndex;
                    
                        builder.AddPlaceholder(new SkPlaceholderStyle
                        {
                            Width = textBlockElement.ElementSize.Width,
                            Height = textBlockElement.ElementSize.Height,
                            Alignment = MapInjectedTextAlignment(textBlockElement.Alignment),
                            Baseline = SkPlaceholderStyle.PlaceholderBaseline.Alphabetic,
                            BaselineOffset = 0
                        });

                        currentTextIndex++;
                        currentBlockIndex++;
                    }
                }
                
                if (ContainsAnyVisibleContent() && !ContainsItemOfType<TextBlockSpan>())
                    builder.AddText("\u200B", DefaultTextStyle.GetSkTextStyle());

                return builder.CreateParagraph();

                void UpdatePageNumberTextItems()
                {
                    foreach (var textBlockItem in Items)
                    {
                        if (textBlockItem is TextBlockPageNumber textBlockPageNumber)
                            textBlockPageNumber.UpdatePageNumberText(PageContext);
                    }
                }
                
                bool ContainsAnyVisibleContent()
                {
                    foreach (var textBlockItem in Items)
                    {
                        if (textBlockItem is TextBlockElement)
                            return true;

                        if (textBlockItem is TextBlockSpan textBlockSpan && !string.IsNullOrEmpty(textBlockSpan.Text))
                            return true;
                    }

                    return false;
                }

                void AddSpanText(TextBlockSpan textBlockSpan)
                {
                    if (string.IsNullOrEmpty(textBlockSpan.Text))
                        return;

                    var textStyle = textBlockSpan.Style.GetSkTextStyle();
                    var isFirstLineOfSpan = true;

                    foreach (var line in textBlockSpan.Text.AsSpan().SplitLines())
                    {
                        if (!isFirstLineOfSpan)
                            AddLineBreak(textStyle);

                        isFirstLineOfSpan = false;

                        builder.AddText(line, textStyle);
                        currentTextIndex += line.Length;
                    }
                }
                
                void AddLineBreak(SkTextStyle textStyle)
                {
                    if (applyParagraphStyling)
                    {
                        AddParagraphSpacing();
                        AddParagraphFirstLineIndentation();
                        return;
                    }

                    builder.AddText("\n", textStyle);
                    currentTextIndex++;
                }
                
                void AddParagraphSpacing()
                {
                    if (ParagraphSpacing <= Size.Epsilon)
                    {
                        AddMarkerText("\n");
                        return;
                    }

                    // the surrounding space characters ensure proper line spacing of the placeholder line
                    AddMarkerText("\n ");
                    AddMarkerPlaceholder(width: 0, height: ParagraphSpacing);
                    AddMarkerText(" \n");
                }

                void AddParagraphFirstLineIndentation()
                {
                    if (ParagraphFirstLineIndentation <= Size.Epsilon)
                        return;

                    AddMarkerText("\u200B");
                    AddMarkerPlaceholder(width: ParagraphFirstLineIndentation, height: 0);
                }

                void AddMarkerText(string text)
                {
                    builder.AddText(text, TextStyle.ParagraphSpacing.GetSkTextStyle());
                    currentTextIndex += text.Length;
                }

                void AddMarkerPlaceholder(float width, float height)
                {
                    builder.AddPlaceholder(new SkPlaceholderStyle
                    {
                        Width = width,
                        Height = height,
                        Alignment = SkPlaceholderStyle.PlaceholderAlignment.Middle,
                        Baseline = SkPlaceholderStyle.PlaceholderBaseline.Alphabetic,
                        BaselineOffset = 0
                    });

                    currentTextIndex++;
                    currentBlockIndex++;
                }
            }
        }
        
        private void CalculateParagraphMetrics(Size availableSpace)
        {
            if (Math.Abs(WidthForLineMetricsCalculation - availableSpace.Width) > Size.Epsilon)
                AreParagraphMetricsValid = false;
            
            if (AreParagraphMetricsValid) 
                return;
            
            WidthForLineMetricsCalculation = availableSpace.Width;

            Paragraph.PlanLayout(availableSpace.Width);

            CheckUnresolvedGlyphs();

            LineExtents = Paragraph.GetLineExtents();
            LineCount = LineExtents.Length;
            TotalWidth = Paragraph.GetSize().width;
            
            if (ContainsItemOfType<TextBlockElement>())
                PlaceholderPositions = Paragraph.GetPlaceholderPositions();

            AreParagraphMetricsValid = true;
        }
        
        #region Missing Font Families Check
        
        private void CheckFontFamilies()
        {
            if (!Settings.ThrowOnMissingFontFamilies)
                return;
            
            List<string>? missingFontFamilies = null;
            
            foreach (var textBlockItem in Items)
            {
                if (textBlockItem is not TextBlockSpan textBlockSpan)
                    continue;
                
                foreach (var fontFamily in textBlockSpan.Style.FontFamilies ?? [])
                {
                    if (FontManager.IsFontFamilyAvailable(fontFamily))
                        continue;
                    
                    missingFontFamilies ??= new List<string>();
                    
                    if (!missingFontFamilies.Contains(fontFamily, StringComparer.OrdinalIgnoreCase))
                        missingFontFamilies.Add(fontFamily);
                }
            }
            
            if (missingFontFamilies != null)
                throw new DocumentDrawingException(CreateMissingFontFamiliesReport(missingFontFamilies));
        }
        
        private string CreateMissingFontFamiliesReport(IReadOnlyCollection<string> missingFontFamilies)
        {
            var fontFamilies = missingFontFamilies.Select(x => $"'{x}'");
            
            return $"""
                The text "{GetTextForExceptionReport()}" uses font families that are not available: {string.Join(", ", fontFamilies)}.

                Since version 2026.9.0, system fonts are not used by default, and an unavailable font family stops document generation instead of being silently replaced with another font. More info: https://www.questpdf.com/api-reference/text/font-management.html
                
                {DescribeFontConfiguration()}
                
                Possible solutions:
                1) (Recommended) Deploy the required font files with your application. QuestPDF scans the application directory and registers every font file it finds.
                2) Register fonts with the 'FontManager.RegisterFontFrom*' methods, then select them by family name with 'TextStyle.FontFamily'.
                3) Use 'FontManager.GetRegisteredFonts' and 'FontManager.GetSystemFonts' to inspect the fonts visible to the library. Font family names are matched ignoring case.
                4) (NOT Recommended) Enable 'Settings.UseSystemFonts' to also use fonts installed on the system where the application runs. This restores the default behavior from before version 2026.9.0, but the output then depends on the fonts installed in each deployment environment.
                
                'Settings.ThrowOnMissingFontFamilies' controls this check: when enabled, document generation stops with this exception; when disabled, generation continues and the text is rendered with the first available font family from the list, or with another registered font when none is available.
                """;
        }
        
        #endregion
        
        #region Unresolved Glyphs Check
        
        private void CheckUnresolvedGlyphs()
        {
            if (!Settings.ThrowOnMissingTextGlyphs)
                return;
            
            var unresolvedCodepoints = Paragraph.GetUnresolvedCodepoints();
                   
            if (unresolvedCodepoints.Length == 0)
                return;

            var report = CreateUnresolvedGlyphsReport(unresolvedCodepoints);
            throw new DocumentDrawingException(report);
        }

        private string CreateUnresolvedGlyphsReport(int[] unresolvedCodepoints)
        {
            const int maxGlyphs = 50;
            
            var glyphs = unresolvedCodepoints
                .OrderBy(x => x)
                .Take(maxGlyphs)
                .Select(x => $"U+{x:X4} '{char.ConvertFromUtf32(x)}'");
            
            return $"""
                The text "{GetTextForExceptionReport()}" contains {unresolvedCodepoints.Length} glyph(s) that are not available in the configured fonts or their fallbacks.
                
                Missing glyphs: {string.Join(", ", glyphs)}

                Since version 2026.9.0, this check is always performed (previously only with a debugger attached), and system fonts are not used as glyph fallbacks by default. More info: https://www.questpdf.com/api-reference/text/font-management.html
                
                {DescribeFontConfiguration()}
                
                Possible solutions:
                1) (Recommended) Deploy fonts that contain the missing glyphs with your application. QuestPDF scans the application directory and registers every font file it finds.
                2) Register fonts with the 'FontManager.RegisterFontFrom*' methods, then select them with 'TextStyle.FontFamily' or add them as fallbacks by passing several family names to 'TextStyle.FontFamily'.
                3) Use 'FontManager.GetRegisteredFonts' and 'FontManager.GetSystemFonts' to inspect the fonts visible to the library.
                4) (NOT Recommended) Enable 'Settings.UseSystemFonts' to also use fonts installed on the system where the application runs. This restores the default behavior from before version 2026.9.0, but the output then depends on the fonts installed in each deployment environment.
                
                'Settings.ThrowOnMissingTextGlyphs' controls this check: when enabled, document generation stops with this exception; when disabled, generation continues and missing glyphs are rendered as replacement characters or empty areas.
                """;
        }
        
        #endregion
        
        #region Font Report Helpers
        
        private string GetTextForExceptionReport()
        {
            const int maxTextLength = 100;
            
            var text = Text;
            
            return text.Length > maxTextLength 
                ? text.Substring(0, maxTextLength) + "..." 
                : text;
        }
        
        private string DescribeFontConfiguration()
        {
            var usedFonts = Items
                .OfType<TextBlockSpan>()
                .SelectMany(x => x.Style.FontFamilies ?? [])
                .Distinct()
                .Select(x => $"'{x}'");
            
            var registeredFonts = FontManager
                .GetRegisteredFonts()
                .Select(x => x.FamilyName)
                .Distinct()
                .OrderBy(x => x)
                .Select(x => $"'{x}'");

            var latoFontAvailability = File.Exists(FontManager.DefaultFontsArchivePath)
                ? "found"
                : "NOT FOUND, the default font family is unavailable; make sure the file is deployed next to the application";
            
            return $"""
                    Font families used in this text block: {string.Join(", ", usedFonts)}
                    Registered fonts: {string.Join(", ", registeredFonts)}
                    Discovery font path: {Settings.FontDiscoveryPath}
                    Default fonts archive (Lato): {FontManager.DefaultFontsArchivePath} ({latoFontAvailability})
                    System fonts (Settings.UseSystemFonts): {(Settings.UseSystemFonts ? "enabled" : "disabled")}
                    """;
        }
        
        #endregion
        
        #region Handling Of Text Blocks With Only With Space
        
        private static ConcurrentDictionary<int, float> ParagraphContainingOnlyWhiteSpaceHeightCache { get; } = new(); // key: TextStyle.Id
        
        private bool CheckIfContainsOnlyWhiteSpace()
        {
            foreach (var textBlockItem in Items)
            {
                // TextBlockPageNumber needs to be checked first, as it derives from TextBlockSpan,
                // and before the generation starts, its Text property is empty 
                if (textBlockItem is TextBlockPageNumber)
                    return false;
                
                if (textBlockItem is TextBlockSpan textBlockSpan && !string.IsNullOrWhiteSpace(textBlockSpan.Text))
                    return false;

                if (textBlockItem is TextBlockElement)
                    return false;
            }
            
            return true;
        }
        
        private float MeasureHeightOfParagraphContainingOnlyWhiteSpace()
        {
            return Items
                .OfType<TextBlockSpan>()
                .Select(x => ParagraphContainingOnlyWhiteSpaceHeightCache.GetOrAdd(x.Style.Id, Measure))
                .DefaultIfEmpty(0)
                .Max();
            
            static float Measure(int textStyleId)
            {
                var paragraphStyle = new ParagraphStyle
                {
                    Alignment = ParagraphStyleConfiguration.TextAlign.Start,
                    Direction = ParagraphStyleConfiguration.TextDirection.Ltr,
                    MaxLinesVisible = 1_000_000,
                    LineClampEllipsis = string.Empty
                };
            
                var builder = SkParagraphBuilderPoolManager.Get(paragraphStyle);

                try
                {
                    var textStyle = TextStyleManager.GetTextStyle(textStyleId).GetSkTextStyle();
                    builder.AddText("\u00A0", textStyle); // non-breaking space

                    using var paragraph = builder.CreateParagraph();
                    paragraph.PlanLayout(1000);
                    
                    var lineExtent = paragraph.GetLineExtents().First();
                    return lineExtent.Bottom - lineExtent.Top;
                }
                finally
                {
                    SkParagraphBuilderPoolManager.Return(builder);
                }
            }
        }
        
        #endregion
        
        #region IStateful
        
        private bool IsRendered { get; set; }
        private int CurrentLineIndex { get; set; }
    
        public struct TextBlockState
        {
            public bool IsRendered;
            public int CurrentLineIndex;
        }
        
        public void ResetState(bool hardReset = false)
        {
            IsRendered = false;
            CurrentLineIndex = 0;
        }

        public object GetState()
        {
            return new TextBlockState
            {
                IsRendered = IsRendered,
                CurrentLineIndex = CurrentLineIndex
            };
        }

        public void SetState(object state)
        {
            var textBlockState = (TextBlockState) state;
            
            IsRendered = textBlockState.IsRendered;
            CurrentLineIndex = textBlockState.CurrentLineIndex;
        }
    
        #endregion

        internal override string? GetCompanionHint() => Text.Substring(0, Math.Min(Text.Length, 50));
        internal override string? GetCompanionSearchableContent() => Text;
    }
}
