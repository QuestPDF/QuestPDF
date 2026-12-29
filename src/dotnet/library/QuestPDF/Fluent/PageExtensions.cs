using System;
using System.Diagnostics.CodeAnalysis;
using QuestPDF.Drawing;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public sealed class PageDescriptor
    {
        internal Page Page { get; } = new Page();

        internal PageDescriptor()
        {
            
        }
        
        #region Size
        
        /// <summary>
        /// Configures the dimensions of every page within the set.
        /// </summary>
        /// <param name="width">The page width in points. To use another unit, convert the number, for example <c>21.Cm()</c> or <c>8.5.Inch()</c>.</param>
        /// <param name="height">The page height in points. To use another unit, convert the number, for example <c>29.7.Cm()</c> or <c>11.Inch()</c>.</param>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks"]/*' />
        public void Size(float width, float height)
        {
            Size(new PageSize(width, height));
        }
        
        /// <summary>
        /// Configures the dimensions of every page within the set.
        /// </summary>
        public void Size(PageSize pageSize)
        {
            MinSize(pageSize);
            MaxSize(pageSize);
        }
        
        /// <summary>
        /// Enables the continuous page size mode, allowing the page's height to adjust according to content while retaining a constant specified <paramref name="width" />.
        /// </summary>
        /// <example>
        /// This configuration is suitable for producing PDFs intended for printing on the paper roll.
        /// </example>
        /// <param name="width">The length in points. To use another unit, convert the number, for example <c>2.Cm()</c>, <c>5.Mm()</c> or <c>0.5.Inch()</c>.</param>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.remarks"]/*' />
        public void ContinuousSize(float width)
        {
            MinSize(new PageSize(width, 0));
            MaxSize(new PageSize(width, Infrastructure.Size.Max.Height));
        }

        /// <summary>
        /// Enables the flexible page size mode, where the output page's dimensions can vary based on its content.
        /// Specifies the smallest possible page size.
        /// </summary>
        /// <remarks>
        /// Note that with this setting, individual pages within the document may have different sizes.
        /// </remarks>
        public void MinSize(PageSize pageSize)
        {
            Page.MinSize = pageSize;
        }
        
        /// <summary>
        /// Enables the flexible page size mode, where the output page's dimensions can vary based on its content.
        /// Specifies the largest possible page size.
        /// </summary>
        /// <remarks>
        /// Note that with this setting, individual pages within the document may have different sizes.
        /// </remarks>
        public void MaxSize(PageSize pageSize)
        {
            Page.MaxSize = pageSize;
        }
        
        #endregion
        
        #region Margin

        /// <summary>
        /// Adds empty space to the left of the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void MarginLeft(float value)
        {
            Guard.Finite(value);
            Page.MarginLeft = value;
        }
        
        /// <summary>
        /// Adds empty space to the right of the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void MarginRight(float value)
        {
            Guard.Finite(value);
            Page.MarginRight = value;
        }
        
        /// <summary>
        /// Adds empty space above the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void MarginTop(float value)
        {
            Guard.Finite(value);
            Page.MarginTop = value;
        }
        
        /// <summary>
        /// Adds empty space below the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void MarginBottom(float value)
        {
            Guard.Finite(value);
            Page.MarginBottom = value;
        }
        
        /// <summary>
        /// Adds empty space vertically (top and bottom) around the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void MarginVertical(float value)
        {
            Guard.Finite(value);
            
            MarginTop(value);
            MarginBottom(value);
        }
        
        /// <summary>
        /// Adds empty space horizontally (left and right) around the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void MarginHorizontal(float value)
        {
            Guard.Finite(value);
            
            MarginLeft(value);
            MarginRight(value);
        }
        
        /// <summary>
        /// Adds empty space around the primary layer (header + content + footer).
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="length.value"]/*' />
        public void Margin(float value)
        {
            Guard.Finite(value);
            
            MarginVertical(value);
            MarginHorizontal(value);
        }
        
        #endregion
        
        #region Obsolete
        
        /// <inheritdoc cref="Size(float, float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Size(21.Cm(), 29.7.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void Size(float width, float height, Unit unit)
        {
            Size(width.ToPoints(unit), height.ToPoints(unit));
        }
        
        /// <inheritdoc cref="ContinuousSize(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "ContinuousSize(8.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ContinuousSize(float width, Unit unit)
        {
            ContinuousSize(width.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MarginLeft(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MarginLeft(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void MarginLeft(float value, Unit unit)
        {
            MarginLeft(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MarginRight(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MarginRight(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void MarginRight(float value, Unit unit)
        {
            MarginRight(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MarginTop(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MarginTop(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void MarginTop(float value, Unit unit)
        {
            MarginTop(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MarginBottom(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MarginBottom(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void MarginBottom(float value, Unit unit)
        {
            MarginBottom(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MarginVertical(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MarginVertical(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void MarginVertical(float value, Unit unit)
        {
            MarginVertical(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="MarginHorizontal(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "MarginHorizontal(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void MarginHorizontal(float value, Unit unit)
        {
            MarginHorizontal(value.ToPoints(unit));
        }
        
        /// <inheritdoc cref="Margin(float)" />
        [Obsolete(UnitExtensions.ObsoleteOverloadMessage + "Margin(2.Cm()).")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void Margin(float value, Unit unit)
        {
            Margin(value.ToPoints(unit));
        }
        
        #endregion
        
        #region Properties

        /// <summary>
        /// Applies a default text style to all <see cref="TextExtensions.Text">Text</see> elements within the page set.
        /// </summary>
        /// <remarks>
        /// <para>Use this method to achieve consistent text styling across entire document.</para>
        /// <para>When called more than once, the styles are combined. If they set the same attribute, the last call takes precedence.</para>
        /// </remarks>
        /// <param name="textStyle">The global text style attributes.</param>
        public void DefaultTextStyle(TextStyle textStyle)
        {
            Page.DefaultTextStyle = textStyle.ApplyInheritedStyle(Page.DefaultTextStyle);
        }
        
        /// <summary>
        /// Applies a default text style to all <see cref="TextExtensions.Text(IContainer, string)">Text</see> elements within the page set.
        /// </summary>
        /// <remarks>
        /// <para>Use this method to achieve consistent text styling across entire document.</para>
        /// <para>When called more than once, the styles are combined. If they set the same attribute, the last call takes precedence.</para>
        /// </remarks>
        /// <param name="handler">A handler to adjust the global text style attributes.</param>
        public void DefaultTextStyle(Func<TextStyle, TextStyle> handler)
        {
            DefaultTextStyle(handler(TextStyle.Default));
        }
        
        /// <summary>
        /// Applies a left-to-right (LTR) content direction to all elements within the page set.
        /// It takes precedence over the content direction of the document.
        /// <a href="https://www.questpdf.com/api-reference/page/settings.html#content-direction">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="contentDirection.ltr.remarks"]/*' />
        public void ContentDirectionFromLeftToRight()
        {
            Page.ContentDirection = ContentDirection.LeftToRight;
        }
        
        /// <summary>
        /// Applies a right-to-left (RTL) content direction to all elements within the page set.
        /// It takes precedence over the content direction of the document.
        /// <a href="https://www.questpdf.com/api-reference/page/settings.html#content-direction">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="contentDirection.rtl.remarks"]/*' />
        public void ContentDirectionFromRightToLeft()
        {
            Page.ContentDirection = ContentDirection.RightToLeft;
        }

        [Obsolete("This method has been renamed since version 2026.12. Please use the ContentDirectionFromLeftToRight method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ContentFromLeftToRight()
        {
            ContentDirectionFromLeftToRight();
        }

        [Obsolete("This method has been renamed since version 2026.12. Please use the ContentDirectionFromRightToLeft method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void ContentFromRightToLeft()
        {
            ContentDirectionFromRightToLeft();
        }

        /// <summary>
        /// Sets a background color of the page. By default, the page has no background color.
        /// </summary>
        /// <remarks>
        /// <para>A page without a background color looks white in PDF documents.</para>
        /// <para>Generated images also get a white background, unless the <see cref="ImageGenerationSettings.UseTransparentBackground"/> setting is enabled.</para>
        /// <para>Generated SVG images do not get any background.</para>
        /// </remarks>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="colorParam"]/*' />
        public void PageColor(Color color)
        {
            Page.BackgroundColor = color;
        }
        
        [Obsolete("This element has been renamed since version 2022.3. Please use the PageColor method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public void Background(Color color)
        {
            PageColor(color);
        }
        
        #endregion
        
        #region Slots
        
        /// <summary>
        /// Represents a layer drawn behind the primary layer (header + content + footer), serving as a background.
        /// </summary>
        /// <remarks>
        /// Unaffected by the Margin configuration, it always occupies entire page.
        /// </remarks>
        public IContainer Background()
        {
            if (Page.Background is not Empty)
                throw new DocumentComposeException("The 'Page.Background' layer has already been defined. Please call this method only once.");
            
            var container = new Container();
            Page.Background = container;
            return container;
        }
        
        /// <summary>
        /// Represents a layer drawn in front of the primary layer (header + content + footer), serving as a watermark.
        /// </summary>
        /// <remarks>
        /// Unaffected by the Margin configuration, it always occupies entire page.
        /// </remarks>
        public IContainer Foreground()
        {
            if (Page.Foreground is not Empty)
                throw new DocumentComposeException("The 'Page.Foreground' layer has already been defined. Please call this method only once.");
            
            var container = new Container();
            Page.Foreground = container;
            return container;
        }
        
        /// <summary>
        /// Represents the segment at the very top of the page, just above the main content.
        /// </summary>
        /// <remarks>
        /// This container does not support paging capability. It's expected to be fully displayed on every page.
        /// </remarks>
        public IContainer Header()
        {
            if (Page.Header is not Empty)
                throw new DocumentComposeException("The 'Page.Header' layer has already been defined. Please call this method only once.");
            
            var container = new Container();
            Page.Header = container;
            return container;
        }
        
        /// <summary>
        /// Represents the primary content, located in-between the header and footer.
        /// </summary>
        /// <remarks>
        /// This container does support paging capability and determines the final length of the document.
        /// </remarks>
        public IContainer Content()
        {
            if (Page.Content is not Empty)
                throw new DocumentComposeException("The 'Page.Content' layer has already been defined. Please call this method only once.");
            
            var container = new Container();
            Page.Content = container;
            return container;
        }
        
        /// <summary>
        /// Represents the section at the very bottom of the page, just below the main content.
        /// </summary>
        /// <remarks>
        /// This container does not support paging capability. It's expected to be fully displayed on every page.
        /// </remarks>
        public IContainer Footer()
        {
            if (Page.Footer is not Empty)
                throw new DocumentComposeException("The 'Page.Footer' layer has already been defined. Please call this method only once.");
            
            var container = new Container();
            Page.Footer = container;
            return container;
        }
        
        #endregion
    }
    
    public static class PageExtensions
    {
        /// <summary>
        /// Creates a new page set with consistent attributes, such as margin, color, and watermark.
        /// The length of each set depends on its content.
        /// </summary>
        /// <remarks>
        /// <para>By leveraging multiple page sets, you can produce documents containing pages of distinct sizes and characteristics.</para>
        /// <para>Call this method directly inside the <see cref="Document.Create">Document.Create</see> handler or the <see cref="IDocument.Compose">Compose</see> method of a class, at least once: a document without pages cannot be generated.</para>
        /// <para>This method cannot be called inside the handler of another Page method. To start a new page inside the same page set, use the <see cref="ElementExtensions.PageBreak">PageBreak</see> element.</para>
        /// </remarks>
        /// <param name="document">The document to which the page set is added.</param>
        /// <param name="handler">Delegate to define page content (layout and visual elements).</param>
        /// <returns>Continuation of the Document API chain, permitting the definition of other page sets.</returns>
        public static IDocumentContainer Page(this IDocumentContainer document, Action<PageDescriptor> handler)
        {
            var container = DocumentContainer.From(document);

            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (container.IsComposingPage)
            {
                throw new DocumentComposeException(
                    "The Page method was called inside the handler of another Page method. " +
                    "Each Page call creates a separate set of pages, so it cannot be placed inside another one. " +
                    "Please call the Page method directly inside the Document.Create handler or the IDocument.Compose method. " +
                    "To start a new page inside the same set of pages, please use the PageBreak element.");
            }

            if (container.IsComposed)
            {
                throw new DocumentComposeException(
                    "Pages can be added only while the document is being composed, " +
                    "that is directly inside the Document.Create handler or the IDocument.Compose method. " +
                    "This call was made later, during the document generation, for example from the content of the Lazy or Dynamic element.");
            }
            
            var descriptor = new PageDescriptor();
            container.IsComposingPage = true;

            try
            {
                handler(descriptor);
            }
            finally
            {
                container.IsComposingPage = false;
            }
            
            container.Pages.Add(descriptor.Page);
            
            return document;
        }
    }
}