using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;

namespace QuestPDF.Fluent
{
    /// <summary>
    /// Provides extension methods for manipulating and enhancing elements within a container.
    /// </summary>
    public static class ElementExtensions
    {
        static ElementExtensions()
        {
            SkNativeDependencyCompatibilityChecker.Test();
        }
        
        internal static T Element<T>(this IContainer element, T child) where T : IElement
        {
            if (element?.Child != null && element.Child is Empty == false)
            {
                var message = "You should not assign multiple child elements to a single-child container. " +
                              "This may happen when a container variable is used outside of its scope/closure OR the container is used in multiple fluent API chains OR the container is used incorrectly in a loop. " +
                              "This exception is thrown to help you detect that some part of the code is overriding fragments of the document layout with a new content - essentially destroying existing content.";

                throw new DocumentComposeException(message);
            }

            if (element != child as Element)
                element.Child = child as Element;
            
            if (child is Element childElement)
                childElement.CodeLocation = SourceCodePath.CreateFromCurrentStackTrace();

            return child;
        }
        
        /// <summary>
        /// Places content produced by the provided method inside the current container.
        /// <a href="https://www.questpdf.com/concepts/code-patterns/document-structure.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>Use it to divide a document into smaller, well-named parts and to reuse them in many places.</para>
        /// <para>If the content requires its own state or configuration, implement the <see cref="IComponent"/> interface and use the <see cref="ComponentExtensions.Component{T}(IContainer, T)">Component</see> method instead.</para>
        /// <para>This method ends the Fluent API chain. To apply a reusable style and continue the chain, use the <see cref="Style">Style</see> method.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// page.Header().Compose(ComposeHeader);
        ///
        /// void ComposeHeader(IContainer container)
        /// {
        ///     container.Text("Invoice").FontSize(20).Bold();
        /// }
        /// </code>
        /// To pass additional data to the method, use a lambda expression:
        /// <code>
        /// container.Compose(c => ComposeAddress(c, "From", invoice.Seller));
        /// container.Compose(c => ComposeAddress(c, "For", invoice.Customer));
        ///
        /// void ComposeAddress(IContainer container, string title, Address address)
        /// {
        ///     container.Column(column =>
        ///     {
        ///         column.Item().Text(title).Bold();
        ///         column.Item().Text(address.Street);
        ///         column.Item().Text(address.City);
        ///     });
        /// }
        /// </code>
        /// </example>
        /// <param name="handler">Handler that populates the provided container with content.</param>
        public static void Compose(
            this IContainer element, 
            Action<IContainer> handler,
            [CallerArgumentExpression("handler")] string handlerName = null,
            [CallerMemberName] string parentName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            var contentContainer = element
                .Container()
                .Element(new SourceCodePointer
                {
                    MethodName = handlerName,
                    CalledFrom = parentName,
                    FilePath = sourceFilePath,
                    LineNumber = sourceLineNumber
                });
            
            handler(contentContainer);
        }

        /// <summary>
        /// Applies a reusable style to the current container.
        /// <a href="https://www.questpdf.com/concepts/code-patterns/content-styling.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>Use it to define a style once (e.g. a border, background and padding) and share it across many elements, such as table cells.</para>
        /// <para>To place content produced by a method, use the <see cref="Compose">Compose</see> method.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// table.Cell().Style(CellStyle).Text("Product");
        /// table.Cell().Style(CellStyle).Text("Price");
        ///
        /// static IContainer CellStyle(IContainer container)
        /// {
        ///     return container.BorderBottom(1).PaddingVertical(5);
        /// }
        /// </code>
        /// </example>
        /// <param name="handler">Handler that applies the style to the provided container and returns the styled container.</param>
        /// <returns>The container with the applied style.</returns>
        public static IContainer Style(
            this IContainer element, 
            Func<IContainer, IContainer> handler,
            [CallerArgumentExpression("handler")] string handlerName = null,
            [CallerMemberName] string parentName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            var styleContainer = element
                .Element(new SourceCodePointer
                {
                    MethodName = handlerName,
                    CalledFrom = parentName,
                    FilePath = sourceFilePath,
                    LineNumber = sourceLineNumber
                });
            
            return handler(styleContainer);
        }

        /// <summary>
        /// Applies a style to the current container only when the condition is met.
        /// <a href="https://www.questpdf.com/concepts/code-patterns/content-styling.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>Use it when a part of the style depends on the data, e.g. to highlight every second row of a table, without breaking the Fluent API chain.</para>
        /// <para>To choose between two styles, use the <see cref="Style">Style</see> method with a conditional expression, e.g. <c>.Style(x => invoice.IsPaid ? PaidStyle(x) : UnpaidStyle(x))</c>.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// table.Cell()
        ///     .StyleIf(isEvenRow, x => x.Background(Colors.Grey.Lighten4))
        ///     .Style(CellStyle)
        ///     .Text(product.Name);
        /// </code>
        /// </example>
        /// <param name="condition">If the value is <see langword="true"/>, the style is applied. Otherwise, the container is left unchanged.</param>
        /// <param name="handler">Handler that applies the style to the provided container and returns the styled container. It is invoked only when the condition is met.</param>
        /// <returns>The container with the applied style, or the unchanged container when the condition is not met.</returns>
        public static IContainer StyleIf(
            this IContainer element,
            bool condition,
            Func<IContainer, IContainer> handler,
            [CallerArgumentExpression("handler")] string handlerName = null,
            [CallerMemberName] string parentName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            if (!condition)
                return element;

            return element.Style(handler, handlerName, parentName, sourceFilePath, sourceLineNumber);
        }

        /// <summary>
        /// Places content that was created in advance inside the current container.
        /// <a href="https://www.questpdf.com/concepts/code-patterns/components.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>Use it when the content is defined before its final position in the document is known, e.g. when a component collects content from its caller and arranges it later.</para>
        /// <para>Create the container with the <see cref="EmptyContainer.Create">EmptyContainer.Create</see> method. Each container should be placed in only one position of the document.</para>
        /// <para>To place content produced by a method, use the <see cref="Compose">Compose</see> method.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var content = EmptyContainer.Create();
        /// content.Padding(10).Text("Sample text");
        ///
        /// page.Content().Element(content);
        /// </code>
        /// </example>
        /// <param name="child">The container with the content, created with the <see cref="EmptyContainer.Create">EmptyContainer.Create</see> method.</param>
        public static void Element(this IContainer parent, IContainer child)
        {
            if (child == null)
                throw new ArgumentNullException(nameof(child));

            if (child is not Element childElement)
                throw new ArgumentException("The provided container cannot be placed in the document. Please create it with the EmptyContainer.Create method.", nameof(child));

            // the Companion app should still point to the code that has created the content, not to the code that places it
            var contentCodeLocation = childElement.CodeLocation;

            parent.Element(childElement);

            if (contentCodeLocation != null)
                childElement.CodeLocation = contentCodeLocation;
        }
        
        #region Element [Obsolete]

        [Obsolete("This method has been renamed since version 2026.12. Please use the Compose method to place content produced by a method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Element(
            this IContainer parent, 
            Action<IContainer> handler,
            [CallerArgumentExpression("handler")] string handlerName = null,
            [CallerMemberName] string parentName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            parent.Compose(handler, handlerName, parentName, sourceFilePath, sourceLineNumber);
        }
        
        [Obsolete("This method has been renamed since version 2026.12. Please use the Style method to apply a reusable style and continue the Fluent API chain.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer Element(
            this IContainer parent, 
            Func<IContainer, IContainer> handler,
            [CallerArgumentExpression("handler")] string handlerName = null,
            [CallerMemberName] string parentName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            return parent.Style(handler, handlerName, parentName, sourceFilePath, sourceLineNumber);
        }
        
        #endregion
        
        internal static IContainer NonTrackingElement(this IContainer parent, Func<IContainer, IContainer> handler)
        {
            return handler(parent.Container());
        }
        
        /// <summary>
        /// Constrains its content to maintain a given width-to-height ratio.
        /// <a href="https://www.questpdf.com/api-reference/aspect-ratio.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>
        /// This container enforces strict space constraints. The <see cref="DocumentLayoutException" /> may be thrown if these constraints can't be satisfied.
        /// For example, with the default <see cref="AspectRatioOption.FitWidth" /> option, a container of fixed height (such as <see cref="ConstrainedExtensions.Height">Height</see>) fails when the full width requires more height.
        /// In such cases, use the <see cref="AspectRatioOption.FitHeight" /> or <see cref="AspectRatioOption.Contain" /> option.
        /// </para>
        /// <para>
        /// The container is placed in the top-left corner of the available space (top-right for right-to-left content).
        /// To center it, use <see cref="AlignmentExtensions.AlignCenter">AlignCenter</see> and <see cref="AlignmentExtensions.AlignMiddle">AlignMiddle</see>.
        /// </para>
        /// </remarks>
        /// <param name="ratio">
        /// Represents the aspect ratio as a width-to-height division. For instance, a container with a width of 250 points and a height of 200 points has an aspect ratio of 1.25.
        /// Use floating-point division, for example <c>16f / 9f</c>, as <c>16 / 9</c> is an integer division equal to 1.
        /// </param>
        /// <param name="option">Determines the approach the component should adopt when maintaining the specified aspect ratio.</param>
        public static IContainer AspectRatio(this IContainer element, float ratio, AspectRatioOption option = AspectRatioOption.FitWidth)
        {
            if (float.IsNaN(ratio) || float.IsInfinity(ratio))
                throw new ArgumentOutOfRangeException(nameof(ratio), "The aspect ratio must be a finite number.");

            if (ratio <= 0)
                throw new ArgumentOutOfRangeException(nameof(ratio), "The aspect ratio must be greater than zero.");
            
            return element.Element(new AspectRatio
            {
                Ratio = ratio,
                Option = option
            });
        }

        /// <summary>
        /// Draws a basic placeholder useful for prototyping.
        /// <a href="https://www.questpdf.com/api-reference/placeholder.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// You can control the size of the Placeholder by chaining other elements before its invocation, e.g.:
        /// <code>
        /// .Width(200)
        /// .Height(100)
        /// .Placeholder("Sample text");
        /// </code>
        /// </remarks>
        /// <param name="text">When provided, the placeholder displays this text. If omitted, a simple image icon is shown instead.</param>
        public static void Placeholder(this IContainer element, string? text = null)
        {
            element.Component(new Placeholder
            {
                Text = text ?? string.Empty
            });
        }

        /// <summary>
        /// Shows its content only on the first page where it appears (its first occurrence), and hides it on all following pages.
        /// <a href="https://www.questpdf.com/api-reference/show-only-first-occurrence.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>
        /// Most content is drawn only once, yet some elements repeat their content on every page: page headers and footers, the page background and foreground, table headers and footers, the headers and footers added with the <see cref="RepeatingHeaderFooterExtensions.RepeatingHeader">RepeatingHeader</see> and <see cref="RepeatingHeaderFooterExtensions.RepeatingFooter">RepeatingFooter</see> methods, items of the Row element, additional layers of the Layers element, and the <see cref="ElementExtensions.Repeat">Repeat</see> element.
        /// Use this element to prevent that repetition, e.g. to display a title only at the top of the first page.
        /// </para>
        /// <para>The first occurrence is not necessarily the first page of the document. For example, when a table starts on the third page, the first occurrence of its header is on the third page.</para>
        /// <para>If the content does not fit on a single page, it continues on the following pages until it is fully drawn.</para>
        /// <para>Hidden content does not take any space. To display something else on the following pages, use the <see cref="ElementExtensions.SkipFirstOccurrence">SkipFirstOccurrence</see> element.</para>
        /// <para>Inside the MultiColumn element, every column counts as a separate occurrence.</para>
        /// </remarks>
        public static IContainer ShowOnlyFirstOccurrence(this IContainer element)
        {
            return element.Element(new ShowOnlyFirstOccurrence());
        }

        [Obsolete("This element has been renamed since version 2026.12. Please use the ShowOnlyFirstOccurrence method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer ShowOnce(this IContainer element)
        {
            return element.ShowOnlyFirstOccurrence();
        }

        /// <summary>
        /// Hides its content on the first page where it would appear (its first occurrence), and shows it on all following pages.
        /// <a href="https://www.questpdf.com/api-reference/skip-first-occurrence.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>
        /// This element is useful for content that is repeated on every page: page headers and footers, the page background and foreground, table headers and footers, the headers and footers added with the <see cref="RepeatingHeaderFooterExtensions.RepeatingHeader">RepeatingHeader</see> and <see cref="RepeatingHeaderFooterExtensions.RepeatingFooter">RepeatingFooter</see> methods, items of the Row element, additional layers of the Layers element, and the <see cref="ElementExtensions.Repeat">Repeat</see> element.
        /// A common use case is a table header that displays an additional "continued" label on every page except the first one.
        /// </para>
        /// <para>The first occurrence is not necessarily the first page of the document. For example, when a table starts on the third page, the first occurrence of its header is on the third page.</para>
        /// <para>Content that is not repeated has only one occurrence, so it is never shown.</para>
        /// <para>Hidden content does not take any space. To display something else on the first page, use the <see cref="ElementExtensions.ShowOnlyFirstOccurrence">ShowOnlyFirstOccurrence</see> element.</para>
        /// <para>Inside the MultiColumn element, every column counts as a separate occurrence.</para>
        /// </remarks>
        public static IContainer SkipFirstOccurrence(this IContainer element)
        {
            return element.Element(new SkipFirstOccurrence());
        }

        [Obsolete("This element has been renamed since version 2026.12. Please use the SkipFirstOccurrence method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer SkipOnce(this IContainer element)
        {
            return element.SkipFirstOccurrence();
        }

        /// <summary>
        /// Ensures its content is displayed entirely on a single page by disabling the default paging capability.
        /// <a href="https://www.questpdf.com/api-reference/show-entire.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>While many library elements inherently support paging, allowing content to span multiple pages, this element restricts that behavior.</para>
        /// <para>Employ this when a single-page display is crucial.</para>
        /// <para>Be cautious: its strict space constraints can trigger the <see cref="DocumentLayoutException" /> if content exceeds the page's capacity.</para>
        /// </remarks>
        public static IContainer ShowEntire(this IContainer element)
        {
            return element.Element(new ShowEntire());
        }

        /// <summary>
        /// <para>
        /// Ensures that the container's content occupies at least a specified minimum height on its first page of occurrence.
        /// If there is enough space, the content is rendered as usual. However, if a page break is required,
        /// this method ensures that a minimum amount of space is available before rendering the content.
        /// If the required space is not available, the content is moved to the next page.
        /// </para>
        /// <para>
        /// This rule applies only to the first page where the content appears. If the content spans multiple pages,
        /// all subsequent pages are rendered without this restriction. 
        /// </para>
        /// <para>
        /// This method is particularly useful for structured elements like tables, where rendering only a small fragment 
        /// at the bottom of a page could negatively impact readability. By ensuring a minimum height, 
        /// you can prevent undesired content fragmentation.
        /// </para>
        /// <br />
        /// <a href="https://www.questpdf.com/api-reference/ensure-space.html">Learn more</a>
        /// </summary>
        /// <param name="minHeight">The minimum height, in points, that the element should occupy before a page break.</param>
        public static IContainer EnsureSpace(this IContainer element, float minHeight = Elements.EnsureSpace.DefaultMinHeight)
        {
            if (minHeight < 0)
                throw new ArgumentOutOfRangeException(nameof(minHeight), "The EnsureSpace minimum height cannot be negative.");
            
            return element.Element(new EnsureSpace
            {
                MinHeight = minHeight
            });
        }
        
        /// <summary>
        /// Keeps its content together: when the content does not fit in the space left on the current page, it is moved to the next page instead of being split by a page break.
        /// <a href="https://www.questpdf.com/api-reference/keep-together.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>This element is useful for content that should not be divided between two pages, e.g. a heading with the paragraph that follows it, an image with its caption, a summary of totals, or a signature block.</para>
        /// <para>The content is moved only once. If it is taller than an entire page, it starts at the top of the next page and continues on the following pages as usual. No exception is thrown.</para>
        /// <para>Content that fits in the available space is not affected.</para>
        /// <para>To require that the content is never split, use the <see cref="ElementExtensions.ShowEntire">ShowEntire</see> element. To allow a page break only when a minimum part of the content fits on the current page, use the <see cref="ElementExtensions.EnsureSpace">EnsureSpace</see> element.</para>
        /// </remarks>
        public static IContainer KeepTogether(this IContainer element)
        {
            return element.Element(new KeepTogether());
        }

        [Obsolete("This element has been renamed since version 2026.12. Please use the KeepTogether method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer PreventPageBreak(this IContainer element)
        {
            return element.KeepTogether();
        }

        /// <summary>
        /// Inserts a break that pushes the subsequent content to start on a new page.
        /// <a href="https://www.questpdf.com/api-reference/page-break.html">Learn more</a>
        /// </summary>
        public static void PageBreak(this IContainer element)
        {
            element.Element(new PageBreak());
        }
        
        /// <summary>
        /// A neutral layout structure that neither contributes to nor alters its content.
        /// </summary>
        /// <remarks>
        /// By default, certain FluentAPI calls may be batched together for optimized performance. Introduce this element if you wish to separate and prevent such optimizations.
        /// </remarks>
        public static IContainer Container(this IContainer element)
        {
            return element.Element(new Container());
        }
        
        [Obsolete("This element has been renamed since version 2022.3. Please use the Hyperlink method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer ExternalLink(this IContainer element, string url)
        {
            return element.Hyperlink(url);
        }
        
        /// <summary>
        /// Creates a clickable area that redirects the user to a designated webpage.
        /// <a href="https://www.questpdf.com/api-reference/hyperlink.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.url"]/*' />
        public static IContainer Hyperlink(this IContainer element, string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("The URL cannot be null or whitespace.", nameof(url));
            
            return element.Element(new Hyperlink
            {
                Url = url
            });
        }
        
        [Obsolete("This element has been renamed since version 2022.3. Please use the Section method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer Location(this IContainer element, string locationName)
        {
            return element.Section(locationName);
        }
        
        /// <summary>
        /// Defines a named fragment of the document that can span multiple pages.
        /// <a href="https://www.questpdf.com/api-reference/section.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>Several other elements interact with sections:</para>
        /// <para>Use <see cref="ElementExtensions.SectionLink">SectionLink</see> to create a clickable area redirecting user to the first page of the associated section.</para>
        /// <para>The <see cref="TextExtensions.Text(IContainer, Action&lt;TextDescriptor&gt;)">Text</see> element can display section properties, such as the starting page, ending page, and length.</para>
        /// </remarks>
        /// <param name="sectionName">An internal text key representing the section. It should be unique and won't appear in the final document.</param>
        public static IContainer Section(this IContainer element, string sectionName)
        {
            if (string.IsNullOrWhiteSpace(sectionName))
                throw new ArgumentException("The section name cannot be null or whitespace.", nameof(sectionName));
            
            return element
                .DebugPointer(DebugPointerType.Section, sectionName)
                .Element(new Section
                {
                    SectionName = sectionName
                });
        }
        
        [Obsolete("This element has been renamed since version 2022.3. Please use the SectionLink method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static IContainer InternalLink(this IContainer element, string locationName)
        {
            return element.SectionLink(locationName);
        }
        
        /// <summary>
        /// Creates a clickable area that navigates the user to a designated section.
        /// <a href="https://www.questpdf.com/api-reference/section.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="param.sectionName"]/*' />
        public static IContainer SectionLink(this IContainer element, string sectionName)
        {
            if (string.IsNullOrWhiteSpace(sectionName))
                throw new ArgumentException("The section name cannot be null or whitespace.", nameof(sectionName));
            
            return element.Element(new SectionLink
            {
                SectionName = sectionName
            });
        }
        
        /// <summary>
        /// Conditionally draws or hides its inner content.
        /// <a href="https://www.questpdf.com/api-reference/show-if.html">Learn more</a>
        /// </summary>
        /// <param name="condition">If the value is <see langword="true"/>, its content is visible. Otherwise, it's hidden.</param>
        public static IContainer ShowIf(this IContainer element, bool condition)
        {
            return condition ? element : new Container();
        }
        
        /// <summary>
        /// Conditionally draws or hides its inner content depending on drawing context.
        /// Please use carefully as certain predicates may produce unstable layouts resulting with unexpected content or exceptions.
        /// <a href="https://www.questpdf.com/api-reference/show-if.html">Learn more</a>
        /// </summary>
        /// <param name="predicate">If the predicate returns <see langword="true"/>, its content is visible. Otherwise, it's hidden.</param>
        public static IContainer ShowIf(this IContainer element, Predicate<ShowIfContext> predicate)
        {
            return element.Element(new ShowIf
            {
                VisibilityPredicate = predicate
            });
        }
        
        /// <summary>
        /// Removes size constraints and grants its content virtually unlimited space.
        /// <a href="https://www.questpdf.com/api-reference/unconstrained.html">Learn more</a>
        /// </summary>
        public static IContainer Unconstrained(this IContainer element)
        {
            return element.Element(new Unconstrained());
        }
        
        /// <summary>
        /// Applies a default text style to all nested <see cref="TextExtensions.Text(IContainer, string)">Text</see> elements.
        /// <a href="https://www.questpdf.com/api-reference/default-text-style.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// If multiple text elements have a similar style, using this element can help simplify your code.
        /// </remarks>
        /// <param name="textStyle">A TextStyle object used to override specific properties.</param>
        public static IContainer DefaultTextStyle(this IContainer element, TextStyle textStyle)
        {
            return element.Element(new DefaultTextStyle
            {
                TextStyle = textStyle
            });
        }
        
        /// <summary>
        /// Applies a default text style to all nested <see cref="TextExtensions.Text(IContainer, string)">Text</see> elements.
        /// <a href="https://www.questpdf.com/api-reference/default-text-style.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// If multiple text elements have a similar style, using this element can help simplify your code.
        /// </remarks>
        /// <param name="handler">A handler to modify the default text style.</param>
        public static IContainer DefaultTextStyle(this IContainer element, Func<TextStyle, TextStyle> handler)
        {
            return element.Element(new DefaultTextStyle
            {
                TextStyle = handler(TextStyle.Default)
            });
        }
        
        /// <summary>
        /// Renders the element exclusively on the first page. Any portion of the element that doesn't fit is omitted.
        /// <a href="https://www.questpdf.com/api-reference/stop-paging.html">Learn more</a>
        /// </summary>
        public static IContainer StopPaging(this IContainer element)
        {
            return element.Element(new StopPaging());
        }
        
        /// <summary>
        /// Adjusts its content to fit within the available space by scaling it down proportionally if necessary.
        /// <a href="https://www.questpdf.com/api-reference/scale-to-fit.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>This container determines the best scale value through multiple scaling operations. With complex content, this may impact performance.</para>
        /// <para>Pairing with certain elements, such as <see cref="ElementExtensions.AspectRatio">AspectRatio</see>, might still lead to a <see cref="DocumentLayoutException" />.</para>
        /// </remarks>
        public static IContainer ScaleToFit(this IContainer element)
        {
            return element.Element(new ScaleToFit());
        }

        /// <summary>
        /// Repeats its content across multiple pages.
        /// <a href="https://www.questpdf.com/api-reference/repeat.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// In certain layout structures, the content visibility may depend on other elements.
        /// By default, most elements are rendered only once.
        /// Use this element to repeat the content across multiple pages.
        /// </remarks>
        public static IContainer Repeat(this IContainer element)
        {
            return element.Element(new RepeatContent());
        }
        
        internal static IContainer RepeatAsHeader(this IContainer element)
        {
            return element.Element(new RepeatContent
            {
                RepeatContext = RepeatContent.RepeatContextType.PageHeader
            });
        }
        
        internal static IContainer RepeatAsFooter(this IContainer element)
        {
            return element.Element(new RepeatContent
            {
                RepeatContext = RepeatContent.RepeatContextType.PageFooter
            });
        }
        
        /// <summary>
        /// <para>
        /// Delays the creation of document content and reduces its lifetime, significantly lowering memory usage in large documents containing thousands of pages. 
        /// This approach also enhances garbage collection efficiency in memory-constrained environments.
        /// </para>
        /// <para>
        /// The provided <paramref name="contentBuilder"/> delegate is invoked later in the document generation process.
        /// For optimal performance, divide your document into smaller sections, each encapsulated within its own Lazy element.
        /// Further optimizations can be achieved by nesting Lazy elements within each other. 
        /// However, note that this technique may increase the overall document generation time due to deferred content processing.
        /// </para>
        /// <a href="https://www.questpdf.com/api-reference/lazy.html">Learn more</a>
        /// </summary>
        public static void Lazy(this IContainer element, Action<IContainer> contentBuilder)
        {
            element.Element(new Lazy
            {
                ContentSource = contentBuilder,
                IsCacheable = false
            });
        }
        
        /// <summary>
        /// Functions similarly to the Lazy element but enables the library to use caching mechanisms for the content.
        /// This can help optimize managed memory usage, although native memory usage may remain high.
        /// Use LazyWithCache only when the increased generation time associated with the Lazy element is unacceptable.
        /// <a href="https://www.questpdf.com/api-reference/lazy.html">Learn more</a>
        /// </summary>
        public static void LazyWithCache(this IContainer element, Action<IContainer> contentBuilder)
        {
            element.Element(new Lazy
            {
                ContentSource = contentBuilder,
                IsCacheable = true
            });
        }
        
        /// <summary>
        /// By default, the library draws content in the order it is defined, which may not always be the desired behavior.
        /// This element allows you to alter the rendering order, ensuring that the content is displayed in the correct sequence.
        /// The default z-index is 0, unless a different value is inherited from a parent container.
        /// <a href="https://www.questpdf.com/api-reference/zindex.html">Learn more</a>
        /// </summary>
        /// <param name="indexValue">The z-index value. Higher values are rendered above lower values.</param>
        public static IContainer ZIndex(this IContainer element, int indexValue)
        {
            return element.Element(new ZIndex
            {
                Depth = indexValue
            });
        }
        
        /// <summary>
        /// Observes the rendering process of its content and captures its position and size on each page.
        /// The captured data can be then used in the Dynamic component to build and position other elements.
        /// <a href="https://www.questpdf.com/concepts/code-patterns/capture-content-position.html">Learn more</a>
        /// </summary>
        public static IContainer CaptureContentPosition(this IContainer element, string id)
        {
            return element.Element(new ElementPositionLocator
            {
                Id = id
            });
        }
        
        #region Canvas [Obsolete]

        private const string CanvasDeprecatedMessage = "The Canvas API has been deprecated since version 2024.3.0. Please use the .Svg(stringContent) API to provide custom content, and consult documentation webpage regarding integrating SkiaSharp with QuestPDF: https://www.questpdf.com/api-reference/skiasharp-integration.html";
        
        [Obsolete(CanvasDeprecatedMessage)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public delegate void DrawOnCanvas(object canvas, Size availableSpace);
        
        [Obsolete(CanvasDeprecatedMessage)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Canvas(this IContainer element, DrawOnCanvas handler)
        {
            throw new NotImplementedException(CanvasDeprecatedMessage);
        }

        #endregion
    }
}
