using System;
using System.Linq;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public sealed class LayersDescriptor
    {
        internal Layers Layers { get; } = new Layers();

        internal LayersDescriptor()
        {
            
        }
        
        private IContainer Layer(bool isPrimary)
        {
            var container = new Container();
            
            var element = new Layer
            {
                IsPrimary = isPrimary,
                Child = container
            };
            
            Layers.Children.Add(element);
            return container;
        }

        /// <summary>
        /// Specifies an additional layer for the container.
        /// </summary>
        /// <remarks>
        /// <para>The order of code execution determines the drawing order:</para>
        /// <para>If the layer is defined before the primary layer, it's drawn underneath the primary content (as a background).</para>
        /// <para>If defined after the primary layer, it's drawn in front of the primary content (as a watermark).</para>
        /// <para>If the primary layer spans multiple pages, this layer is repeated on each of them. To draw it only on the first page, apply the <see cref="ElementExtensions.ShowOnlyFirstOccurrence">ShowOnlyFirstOccurrence</see> element.</para>
        /// <para>If the layer is purely decorative, apply the <see cref="SemanticExtensions.SemanticIgnore">SemanticIgnore</see> element so that screen readers skip it.</para>
        /// </remarks>
        public IContainer Layer() => Layer(false).Repeat();
        
        /// <summary>
        /// Sets the primary content for the container. 
        /// </summary>
        /// <remarks>
        /// Exactly one primary layer should be defined.
        /// </remarks>
        public IContainer PrimaryLayer() => Layer(true);

        internal void Validate()
        {
            var primaryLayers = Layers.Children.Count(x => x.IsPrimary);

            if (primaryLayers == 0)
                throw new DocumentComposeException("The Layers component needs to have exactly one primary layer. It has none.");
            
            if (primaryLayers != 1)
                throw new DocumentComposeException($"The Layers component needs to have exactly one primary layer. It has {primaryLayers}.");
        }
    }
    
    public static class LayerExtensions
    {
        /// <summary>
        /// <para>Adds content either underneath (as a background) or on top of (as a watermark) the main content.</para>
        /// <para>The main layer supports paging, can span multiple pages, and determines the container's target length.</para>
        /// <para>Additional layers can also span multiple pages and are repeated on each one.</para>
        /// <a href="https://www.questpdf.com/api-reference/layers.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>To draw an additional layer only on the first page, apply the <see cref="ElementExtensions.ShowOnlyFirstOccurrence">ShowOnlyFirstOccurrence</see> element to it.</para>
        /// <para>For a simple background or foreground, consider the <see cref="BackgroundLayer">BackgroundLayer</see> and <see cref="ForegroundLayer">ForegroundLayer</see> methods.</para>
        /// </remarks>
        /// <param name="handler">Handler for defining content of the container, including exactly one primary layer and any additional layers in a specified order.</param>
        public static void Layers(this IContainer element, Action<LayersDescriptor> handler)
        {
            var descriptor = new LayersDescriptor();

            handler(descriptor);
            descriptor.Validate();
            
            element.Element(descriptor.Layers);
        }

        /// <summary>
        /// Draws additional content underneath the main content, e.g. a background image or a decorative shape.
        /// <a href="https://www.questpdf.com/api-reference/layers.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>The background is given the same space as the main content and does not influence its size. It is not drawn if it does not fit in that space.</para>
        /// <para>If the main content spans multiple pages, the background is repeated on each of them.</para>
        /// <para>When chained multiple times, each next background is drawn on top of the previous ones.</para>
        /// <para>If the background is purely decorative, apply the <see cref="SemanticExtensions.SemanticIgnore">SemanticIgnore</see> element so that screen readers skip it.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// .BackgroundLayer(layer => layer.Image("background.jpg").Stretch())
        /// .Padding(25)
        /// .Text("Main content");
        /// </code>
        /// </example>
        /// <param name="handler">Handler to define the content drawn underneath the main content.</param>
        /// <returns>The container for the main content.</returns>
        public static IContainer BackgroundLayer(this IContainer element, Action<IContainer> handler)
        {
            IContainer content = null!;

            element.Layers(layers =>
            {
                handler(layers.Layer());
                content = layers.PrimaryLayer();
            });

            return content;
        }

        /// <summary>
        /// Draws additional content on top of the main content, e.g. a watermark, a stamp or a badge.
        /// <a href="https://www.questpdf.com/api-reference/layers.html">Learn more</a>
        /// </summary>
        /// <remarks>
        /// <para>The foreground is given the same space as the main content and does not influence its size. It is not drawn if it does not fit in that space.</para>
        /// <para>If the main content spans multiple pages, the foreground is repeated on each of them.</para>
        /// <para>When chained multiple times, each next foreground is drawn underneath the previous ones.</para>
        /// <para>If the foreground is purely decorative, apply the <see cref="SemanticExtensions.SemanticIgnore">SemanticIgnore</see> element so that screen readers skip it.</para>
        /// </remarks>
        /// <example>
        /// <code>
        /// .ForegroundLayer(layer => layer.AlignCenter().AlignMiddle().Text("DRAFT").FontSize(64))
        /// .Text("Main content");
        /// </code>
        /// </example>
        /// <param name="handler">Handler to define the content drawn on top of the main content.</param>
        /// <returns>The container for the main content.</returns>
        public static IContainer ForegroundLayer(this IContainer element, Action<IContainer> handler)
        {
            IContainer content = null!;

            element.Layers(layers =>
            {
                content = layers.PrimaryLayer();
                handler(layers.Layer());
            });

            return content;
        }
    }
}