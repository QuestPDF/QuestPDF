using System;
using System.IO;
using QuestPDF.Elements;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SvgImage = QuestPDF.Infrastructure.SvgImage;

namespace QuestPDF.Fluent;

/// <summary>
/// Generates an SVG image based on the given resolution.
/// </summary>
/// <param name="size">Desired resolution of the image in pixels.</param>
/// <returns>An SVG format compatible text.</returns>
public delegate string? GenerateDynamicSvgDelegate(Size size);

public sealed class SvgImageDescriptor
{
    private Elements.SvgImage ImageElement { get; }

    internal SvgImageDescriptor(Elements.SvgImage imageElement)
    {
        ImageElement = imageElement;
    }
    
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.fitWidth"]/*' />
    public SvgImageDescriptor FitWidth()
    {
        return SetFit(ImageFit.FitWidth);
    }
    
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.fitHeight"]/*' />
    public SvgImageDescriptor FitHeight()
    {
        return SetFit(ImageFit.FitHeight);
    }
    
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.contain"]/*' />
    public SvgImageDescriptor Contain()
    {
        return SetFit(ImageFit.Contain);
    }

    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.cover"]/*' />
    public SvgImageDescriptor Cover()
    {
        return SetFit(ImageFit.Cover);
    }

    private SvgImageDescriptor SetFit(ImageFit fit)
    {
        ImageElement.Fit = fit;
        return this;
    }

    [Obsolete("This method has been renamed since version 2026.12. Please use the Contain method.")]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public SvgImageDescriptor FitArea()
    {
        return Contain();
    }
}

public static class SvgExtensions
{
    internal static void SvgPath(this IContainer container, string svgPath, Color color)
    {
        container.Element(new SvgPath
        {
            Path = svgPath,
            FillColor = color
        });
    }
    
    /// <summary>
    /// Draws the SVG image loaded from a text.
    /// <a href="https://www.questpdf.com/api-reference/image/svg.html">Learn more</a>
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="svg.remarks"]/*' />
    /// <param name="svg">
    /// Either a path to the SVG file or the SVG content itself.
    /// </param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="svg.descriptor"]/*' />
    public static SvgImageDescriptor Svg(this IContainer container, string svg)
    {
        if (string.IsNullOrEmpty(svg))
            throw new ArgumentException("SVG content cannot be null or empty.", nameof(svg));
        
        var isFile = svg.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);
        
        var image = isFile ? SvgImage.FromFile(svg) : SvgImage.FromText(svg);
        image.IsShared = false;
        return container.Svg(image);
    }
    
    /// <summary>
    /// Draws the <see cref="Infrastructure.SvgImage" /> object. Allows to optimize the generation process.
    /// <a href="https://www.questpdf.com/api-reference/image/svg.html">Learn more</a>
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="svg.remarks"]/*' />
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="svg.descriptor"]/*' />
    public static SvgImageDescriptor Svg(this IContainer parent, SvgImage image)
    {
        var imageElement = new QuestPDF.Elements.SvgImage
        {
            Image = image,
            Fit = ImageExtensions.GetDefaultImageFit(parent)
        };

        parent.Element(imageElement);
        return new SvgImageDescriptor(imageElement);
    }
    
    /// <summary>
    /// Renders an SVG image of dynamic size dictated by the document layout constraints.
    /// </summary>
    /// <remarks>
    /// Ideal for integrating with other libraries, e.g. SkiaSharp or ScottPlot.
    /// </remarks>
    /// <param name="dynamicSvgSource">
    /// A delegate that requests an image of desired size.
    /// </param>
    public static void Svg(this IContainer element, GenerateDynamicSvgDelegate dynamicSvgSource)
    {
        var dynamicImage = new DynamicSvgImage
        {
            SvgSource = dynamicSvgSource
        };
            
        element.Element(dynamicImage);
    }
}