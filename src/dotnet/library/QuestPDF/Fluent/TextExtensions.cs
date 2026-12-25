using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Elements.Text;
using QuestPDF.Elements.Text.Items;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public class TextSpanDescriptor
    {
        internal readonly TextBlockSpan TextBlockSpan;

        internal TextSpanDescriptor(TextBlockSpan textBlockSpan)
        {
            TextBlockSpan = textBlockSpan;
        }

        internal void MutateTextStyle<T>(Func<TextStyle, T, TextStyle> handler, T argument)
        {
            TextBlockSpan.Style = handler(TextBlockSpan.Style, argument);
        }
        
        internal void MutateTextStyle(Func<TextStyle, TextStyle> handler)
        {
            TextBlockSpan.Style = handler(TextBlockSpan.Style);
        }
    }

    /// <summary>
    /// Transforms a page number into a custom text format (e.g., roman numerals).
    /// </summary>
    /// <remarks>
    /// When <paramref name="pageNumber"/> is null, the delegate should return a default placeholder text of a typical length.
    /// </remarks>
    public delegate string PageNumberFormatter(int? pageNumber);
    
    public sealed class TextPageNumberDescriptor : TextSpanDescriptor
    {
        internal Action<PageNumberFormatter> AssignFormatFunction { get; }
        
        internal TextPageNumberDescriptor(TextBlockSpan textBlockSpan, Action<PageNumberFormatter> assignFormatFunction) : base(textBlockSpan)
        {
            AssignFormatFunction = assignFormatFunction;
            AssignFormatFunction(x => x?.ToString());
        }

        /// <summary>
        /// Provides the capability to render the page number in a custom text format (e.g., roman numerals).
        /// <a href="https://www.questpdf.com/api-reference/text/page-numbers.html">Learn more</a>
        /// </summary>
        /// <param name="formatter">The function designated to modify the number into text. When given a null input, a typical-sized placeholder text must be produced.</param>
        public TextPageNumberDescriptor Format(PageNumberFormatter formatter)
        {
            AssignFormatFunction(formatter);
            return this;
        }
    }
    
    public sealed class TextBlockDescriptor : TextSpanDescriptor
    {
        private TextBlock TextBlock;

        internal TextBlockDescriptor(TextBlock textBlock, TextBlockSpan textBlockSpan) : base(textBlockSpan)
        {
            TextBlock = textBlock;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.left"]/*' />
        public TextBlockDescriptor AlignLeft()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Left;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.center"]/*' />
        public TextBlockDescriptor AlignCenter()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Center;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.right"]/*' />
        public TextBlockDescriptor AlignRight()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Right;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.justify"]/*' />
        public TextBlockDescriptor Justify()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Justify;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.start"]/*' />
        public TextBlockDescriptor AlignStart()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Start;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.end"]/*' />
        public TextBlockDescriptor AlignEnd()
        {
            TextBlock.Alignment = TextHorizontalAlignment.End;
            return this;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.clampLines"]/*' />
        public TextBlockDescriptor ClampLines(int maxLines, string ellipsis = TextDescriptor.DefaultLineClampEllipsis)
        {
            if (maxLines < 0)
                throw new ArgumentException("Line clamp must be greater or equal to zero", nameof(maxLines));
            
            TextBlock.LineClamp = maxLines;
            TextBlock.LineClampEllipsis = ellipsis ?? TextDescriptor.DefaultLineClampEllipsis;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.paragraph.spacing"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public TextBlockDescriptor ParagraphSpacing(float value)
        {
            if (value < 0)
                throw new ArgumentException("Paragraph spacing must be greater or equal to zero", nameof(value));
            
            TextBlock.ParagraphSpacing = value;
            return this;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.paragraph.firstLineIndentation"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public TextBlockDescriptor ParagraphFirstLineIndentation(float value)
        {
            if (value < 0)
                throw new ArgumentException("Paragraph indentation must be greater or equal to zero", nameof(value));
            
            TextBlock.ParagraphFirstLineIndentation = value;
            return this;
        }
        
        #region Obsolete
        
        /// <inheritdoc cref="ParagraphSpacing(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "ParagraphSpacing(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public TextBlockDescriptor ParagraphSpacing(float value, Unit unit)
        {
            return ParagraphSpacing(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="ParagraphFirstLineIndentation(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "ParagraphFirstLineIndentation(1.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public TextBlockDescriptor ParagraphFirstLineIndentation(float value, Unit unit)
        {
            return ParagraphFirstLineIndentation(value.ToPoints(unit));
        }
        
        #endregion
    }
    
    public sealed class TextDescriptor
    {
        internal TextBlock TextBlock { get; } = new();
        private TextStyle? DefaultStyle { get; set; }

        internal const string DefaultLineClampEllipsis = "…";

        internal TextDescriptor()
        {
            
        }
        
        /// <summary>
        /// Applies a consistent text style for the whole content within this <see cref="TextExtensions.Text">Text</see> element.
        /// </summary>
        /// <param name="style">The TextStyle object to override the default inherited text style.</param>
        public void DefaultTextStyle(TextStyle style)
        {
            DefaultStyle = style;
        }
        
        /// <summary>
        /// Applies a consistent text style for the whole content within this <see cref="TextExtensions.Text">Text</see> element.
        /// </summary>
        /// <param name="handler">Handler to modify the default inherited text style.</param>
        public void DefaultTextStyle(Func<TextStyle, TextStyle> style)
        {
            DefaultStyle = style(TextStyle.Default);
        }
  
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.left"]/*' />
        public void AlignLeft()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Left;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.center"]/*' />
        public void AlignCenter()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Center;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.right"]/*' />
        public void AlignRight()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Right;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.justify"]/*' />
        public void Justify()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Justify;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.start"]/*' />
        public void AlignStart()
        {
            TextBlock.Alignment = TextHorizontalAlignment.Start;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.alignment.end"]/*' />
        public void AlignEnd()
        {
            TextBlock.Alignment = TextHorizontalAlignment.End;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.clampLines"]/*' />
        public void ClampLines(int maxLines, string ellipsis = DefaultLineClampEllipsis)
        {
            TextBlock.LineClamp = maxLines;
            TextBlock.LineClampEllipsis = ellipsis;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.paragraph.spacing"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void ParagraphSpacing(float value)
        {
            if (value < 0)
                throw new ArgumentException("Paragraph spacing must be greater or equal to zero", nameof(value));
            
            TextBlock.ParagraphSpacing = value;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.paragraph.firstLineIndentation"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void ParagraphFirstLineIndentation(float value)
        {
            if (value < 0)
                throw new ArgumentException("Paragraph indentation must be greater or equal to zero", nameof(value));
            
            TextBlock.ParagraphFirstLineIndentation = value;
        }

        #region Obsolete
        
        /// <inheritdoc cref="ParagraphSpacing(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "ParagraphSpacing(5.Mm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ParagraphSpacing(float value, Unit unit)
        {
            ParagraphSpacing(value.ToPoints(unit));
        }

        /// <inheritdoc cref="ParagraphFirstLineIndentation(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "ParagraphFirstLineIndentation(1.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ParagraphFirstLineIndentation(float value, Unit unit)
        {
            ParagraphFirstLineIndentation(value.ToPoints(unit));
        }
        
        #endregion

        [Obsolete("This element has been renamed since version 2022.3. Please use the overload that returns a TextSpanDescriptor object which allows to specify text style.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void Span(string? text, TextStyle style)
        {
            Span(text).Style(style);
        }
        
        /// <summary>
        /// Appends the given text to the current paragraph.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.spanDescriptor"]/*' />
        public TextSpanDescriptor Span(string? text)
        {
            if (text == null)
                return new TextSpanDescriptor(new TextBlockSpan());

            var textSpan = new TextBlockSpan() { Text = text };
            TextBlock.Items.Add(textSpan);
            return new TextSpanDescriptor(textSpan);
        }

        /// <summary>
        /// Appends the provided text followed by a line break.
        /// </summary>
        /// <remarks>
        /// When this is the last item, the text ends with an empty line.
        /// </remarks>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.spanDescriptor"]/*' />
        [Obsolete("This method has been deprecated since version 2026.12. It adds a line break after the text, so when it is the last item, the text ends with an empty line. Please use the Span method and put the line break character between lines, for example: text.Span(\"First line\\nSecond line\"). To get exactly the same result as before, use Span(text + \"\\n\").")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public TextSpanDescriptor Line(string? text)
        {
            text ??= string.Empty;
            return Span(text + "\n");
        }

        /// <summary>
        /// Appends a line break.
        /// </summary>
        /// <remarks>
        /// An empty line appears only when the preceding text already ends with a line break.
        /// </remarks>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.spanDescriptor"]/*' />
        [Obsolete("This method has been deprecated since version 2026.12. It adds a line break, which produces an empty line only when the preceding text already ends with a line break. Please use the Span method with the line break character, for example: text.Span(\"\\n\"). To add space between paragraphs, use the ParagraphSpacing method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public TextSpanDescriptor EmptyLine()
        {
            return Span("\n");
        }
        
        private TextPageNumberDescriptor PageNumber(Func<IPageContext, int?> pageNumber)
        {
            var textBlockItem = new TextBlockPageNumber();
            TextBlock.Items.Add(textBlockItem);
            
            return new TextPageNumberDescriptor(textBlockItem, x => textBlockItem.Source = context => x(pageNumber(context)));
        }

        /// <summary>
        /// Finds the section with the given name.
        /// Returns null only during the initial rendering phase, when sections placed further in the document are not known yet,
        /// so the text shows a placeholder of a typical length.
        /// In the final rendering phase all sections are known, and a missing one means that the name is wrong.
        /// </summary>
        private static DocumentLocation? FindSection(IPageContext context, string sectionName)
        {
            var section = context.GetLocation(sectionName);

            if (section != null || context.IsInitialRenderingPhase)
                return section;

            const int maxListedSections = 20;
            
            var availableSections = context.GetLocationNames();
            var listedSections = string.Join(", ", availableSections.Take(maxListedSections).Select(x => $"'{x}'"));
            
            if (availableSections.Count > maxListedSections)
                listedSections += $" and {availableSections.Count - maxListedSections} more";
            
            var availableSectionsDescription = availableSections.Count == 0 
                ? "The document does not contain any sections." 
                : $"Sections available in the document: {listedSections}.";
            
            throw new DocumentDrawingException(
                $"A page number in the text refers to the section '{sectionName}', but the document does not contain a section with this name. " +
                $"{availableSectionsDescription} " +
                $"Please check the spelling (section names are case-sensitive) and make sure that the content marked with the Section method is placed in the document.");
        }
        
        /// <summary>
        /// Appends text showing the current page number.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.pageNumberDescriptor"]/*' />
        public TextPageNumberDescriptor CurrentPageNumber()
        {
            return PageNumber(x => x.CurrentPage);
        }
        
        /// <summary>
        /// Appends text showing the total number of pages in the document.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.pageNumberDescriptor"]/*' />
        public TextPageNumberDescriptor TotalPages()
        {
            return PageNumber(x => x.DocumentLength);
        }

        [Obsolete("This element has been renamed since version 2022.3. Please use the BeginPageNumberOfSection method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void PageNumberOfLocation(string sectionName, TextStyle? style = null)
        {
            BeginPageNumberOfSection(sectionName).Style(style);
        }
        
        /// <summary>
        /// Appends text showing the number of the first page of the specified <see cref="ElementExtensions.Section">Section</see>.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.sectionName"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.pageNumberDescriptor"]/*' />
        public TextPageNumberDescriptor BeginPageNumberOfSection(string sectionName)
        {
            return PageNumber(x => FindSection(x, sectionName)?.PageStart);
        }
        
        /// <summary>
        /// Appends text showing the number of the last page of the specified <see cref="ElementExtensions.Section">Section</see>.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.sectionName"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.pageNumberDescriptor"]/*' />
        public TextPageNumberDescriptor EndPageNumberOfSection(string sectionName)
        {
            return PageNumber(x => FindSection(x, sectionName)?.PageEnd);
        }
        
        /// <summary>
        /// Appends text showing the page number relative to the beginning of the given <see cref="ElementExtensions.Section">Section</see>.
        /// </summary>
        /// <example>
        /// For a section spanning pages 20 to 50, page 35 will show as 15.
        /// </example>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.sectionName"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.pageNumberDescriptor"]/*' />
        public TextPageNumberDescriptor PageNumberWithinSection(string sectionName)
        {
            return PageNumber(x => x.CurrentPage + 1 - FindSection(x, sectionName)?.PageStart);
        }
        
        /// <summary>
        /// Appends text showing the total number of pages within the given <see cref="ElementExtensions.Section">Section</see>.
        /// </summary>
        /// <example>
        /// For a section spanning pages 20 to 50, the total is 30 pages.
        /// </example>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.sectionName"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.pageNumberDescriptor"]/*' />
        public TextPageNumberDescriptor TotalPagesWithinSection(string sectionName)
        {
            return PageNumber(x => FindSection(x, sectionName)?.Length);
        }
        
        /// <summary>
        /// Creates a clickable text that navigates the user to a specified <see cref="ElementExtensions.Section">Section</see>.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.sectionName"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.spanDescriptor"]/*' />
        public TextSpanDescriptor SectionLink(string? text, string sectionName)
        {
            if (string.IsNullOrWhiteSpace(sectionName))
                throw new ArgumentException("Section name cannot be null or whitespace.", nameof(sectionName));

            if (text == null)
                return new TextSpanDescriptor(new TextBlockSpan());

            var textBlockItem = new TextBlockSectionLink
            {
                Text = text,
                SectionName = sectionName
            };

            TextBlock.Items.Add(textBlockItem);
            return new TextSpanDescriptor(textBlockItem);
        }
        
        [Obsolete("This element has been renamed since version 2022.3. Please use the SectionLink method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void InternalLocation(string? text, string locationName, TextStyle? style = null)
        {
            SectionLink(text, locationName).Style(style);
        }
        
        /// <summary>
        /// Creates a clickable text that redirects the user to a specific webpage.
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.url"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.spanDescriptor"]/*' />
        public TextSpanDescriptor Hyperlink(string? text, string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("Url cannot be null or whitespace.", nameof(url));

            if (text == null)
                return new TextSpanDescriptor(new TextBlockSpan());
            
            var textBlockItem = new TextBlockHyperlink
            {
                Text = text,
                Url = url
            };

            TextBlock.Items.Add(textBlockItem);
            return new TextSpanDescriptor(textBlockItem);
        }
        
        [Obsolete("This element has been renamed since version 2022.3. Please use the Hyperlink method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ExternalLocation(string? text, string url, TextStyle? style = null)
        {
            Hyperlink(text, url).Style(style);
        }
        
        /// <summary>
        /// Embeds custom content within the text.
        /// </summary>
        /// <remarks>
        /// The container must fit within one line and can not span multiple pages.
        /// </remarks>
        /// <param name="alignment">Defines the position of the injected element in relation to text typography features (baseline, top/bottom edge).</param>
        /// <returns>A container for the embedded content. Populate using the Fluent API.</returns>
        public IContainer Element(TextInjectedElementAlignment alignment = TextInjectedElementAlignment.AboveBaseline)
        {
            var container = new Container();
                
            TextBlock.Items.Add(new TextBlockElement
            {
                Element = container,
                Alignment = alignment
            });
            
            return container.AlignBottom().MinimalBox();
        }
        
        /// <summary>
        /// Embeds custom content within the text.
        /// </summary>
        /// <remarks>
        /// The container must fit within one line and can not span multiple pages.
        /// </remarks>
        /// <param name="alignment">Defines the position of the injected element in relation to text typography features (baseline, top/bottom edge).</param>
        /// <param name="handler">Delegate to populate the embedded container with custom content.</param>
        public void Element(Action<IContainer> handler, TextInjectedElementAlignment alignment = TextInjectedElementAlignment.AboveBaseline)
        {
            handler(Element(alignment));
        }
        
        internal void Compose(IContainer container)
        {
            if (DefaultStyle != null)
                container = container.DefaultTextStyle(DefaultStyle);

            container.Element(TextBlock);
        }
    }
    
    public static class TextExtensions
    {
        /// <summary>
        /// Draws rich formatted text.
        /// </summary>
        /// <param name="content">Handler to define the content of the text elements (e.g.: paragraphs, spans, hyperlinks, page numbers).</param>
        public static void Text(this IContainer element, Action<TextDescriptor> content)
        {
            var descriptor = new TextDescriptor();
            
            if (element is Alignment alignment)
                descriptor.TextBlock.Alignment = MapAlignment(alignment.Horizontal);
            
            content?.Invoke(descriptor);
            descriptor.Compose(element);
        }
        
        [Obsolete("This method has been deprecated since version 2022.3. Please use the overload that returns a TextSpanDescriptor object which allows to specify text style.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Text(this IContainer element, object? text, TextStyle style)
        {
            element.Text(text).Style(style);
        }

        [Obsolete("This method has been deprecated since version 2022.12. Please use an overload where the text parameter is passed explicitly as a string.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static TextSpanDescriptor Text(this IContainer element, object? text)
        {
            return element.Text(text?.ToString());
        }

        /// <summary>
        /// Draws the provided text on the page
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="text.returns.spanDescriptor"]/*' />
        public static TextBlockDescriptor Text(this IContainer container, string? text)
        {
            if (text == null)
                return new TextBlockDescriptor(new TextBlock(), new TextBlockSpan());
            
            var textBlock = new TextBlock();
            container.Element(textBlock);
            
            if (container is Alignment alignment)
                textBlock.Alignment = MapAlignment(alignment.Horizontal);
            
            var textSpan = new TextBlockSpan { Text = text };
            textBlock.Items.Add(textSpan);
            
            return new TextBlockDescriptor(textBlock, textSpan);
        }
        
        private static TextHorizontalAlignment? MapAlignment(HorizontalAlignment? alignment)
        {
            return alignment switch
            {
                HorizontalAlignment.Left => TextHorizontalAlignment.Left,
                HorizontalAlignment.Center => TextHorizontalAlignment.Center,
                HorizontalAlignment.Right => TextHorizontalAlignment.Right,
                _ => null
            };
        }
    }
}