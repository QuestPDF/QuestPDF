using System;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    /// <summary>
    /// Provides extension methods for adding a header and a footer that are repeated on every page occupied by the main content.
    /// </summary>
    public static class RepeatingHeaderFooterExtensions
    {
        /// <summary>
        /// <para>Draws a header above the main content. If the content spans multiple pages, the header is repeated on each of them.</para>
        /// <para>The Fluent API chain continues with the main content.</para>
        /// <a href="https://www.questpdf.com/api-reference/repeating-header-footer.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>The main content supports paging. The header does not: it must fit entirely on every page, otherwise the <see cref="QuestPDF.Drawing.Exceptions.DocumentLayoutException" /> is thrown.</para>
        /// <para>The header is drawn directly above the main content, not at the top of the page. To define a header of the entire page, use the <see cref="PageDescriptor.Header">page.Header()</see> method.</para>
        /// <para>The header and the main content share the same width. Elements placed in the chain before this method wrap both of them, e.g. <c>.Border(1).RepeatingHeader(...)</c>. Elements placed after it affect only the main content.</para>
        /// <para>When this method is chained multiple times, the first header is the outermost one: it is drawn at the very top, and each next header below the previous ones. It can also be chained with <see cref="RepeatingFooter">RepeatingFooter</see>.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// container
        ///     .RepeatingHeader(header => header.PaddingBottom(10).Text("Order details").Bold())
        ///     .Table(table =>
        ///     {
        ///         // rows that may span multiple pages
        ///     });
        /// </code>
        /// </example>
        /// <param name="handler">Handler for defining content of the header.</param>
        /// <returns>The container for the main content.</returns>
        public static IContainer RepeatingHeader(this IContainer element, Action<IContainer> handler)
        {
            var header = new Container();
            var content = new Container();

            element.Element(new RepeatingHeaderFooter
            {
                Header = header,
                Content = content
            });

            handler(header.DebugPointer(DebugPointerType.ElementStructure, "Header").RepeatAsHeader());
            return content.DebugPointer(DebugPointerType.ElementStructure, "Content");
        }

        /// <summary>
        /// <para>Draws a footer directly below the main content. If the content spans multiple pages, the footer is repeated on each of them.</para>
        /// <para>The Fluent API chain continues with the main content.</para>
        /// <a href="https://www.questpdf.com/api-reference/repeating-header-footer.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>The main content supports paging. The footer does not: it must fit entirely on every page, otherwise the <see cref="QuestPDF.Drawing.Exceptions.DocumentLayoutException" /> is thrown.</para>
        /// <para>The footer is drawn directly below the main content, it is not moved to the bottom of the page. To define a footer of the entire page, use the <see cref="PageDescriptor.Footer">page.Footer()</see> method.</para>
        /// <para>The footer and the main content share the same width. Elements placed in the chain before this method wrap both of them, e.g. <c>.Border(1).RepeatingFooter(...)</c>. Elements placed after it affect only the main content.</para>
        /// <para>When this method is chained multiple times, the first footer is the outermost one: it is drawn at the very bottom, and each next footer above the previous ones. It can also be chained with <see cref="RepeatingHeader">RepeatingHeader</see>.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// container
        ///     .RepeatingHeader(header => header.Text("Order details").Bold())
        ///     .RepeatingFooter(footer => footer.AlignRight().Text("Prices include tax").Italic())
        ///     .Table(table =>
        ///     {
        ///         // rows that may span multiple pages
        ///     });
        /// </code>
        /// </example>
        /// <param name="handler">Handler for defining content of the footer.</param>
        /// <returns>The container for the main content.</returns>
        public static IContainer RepeatingFooter(this IContainer element, Action<IContainer> handler)
        {
            var footer = new Container();
            var content = new Container();

            element.Element(new RepeatingHeaderFooter
            {
                Content = content,
                Footer = footer
            });

            handler(footer.DebugPointer(DebugPointerType.ElementStructure, "Footer").RepeatAsFooter());
            return content.DebugPointer(DebugPointerType.ElementStructure, "Content");
        }
    }
}
