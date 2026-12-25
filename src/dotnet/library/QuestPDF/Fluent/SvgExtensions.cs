using System;
using System.IO;
using System.Linq;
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
    /// <para>
    /// Either the SVG content itself or a path to the SVG file.
    /// A text that starts with the <c>&lt;</c> character is treated as SVG content, and a text that ends with <c>.svg</c> as a file path.
    /// Any other text is rejected. To load an SVG image from a file with another extension, use the <see cref="Infrastructure.SvgImage.FromFile" /> method.
    /// </para>
    /// <para>
    /// A text that comes from an untrusted source, for example an image uploaded by a user, may be a file path instead of the expected SVG content.
    /// Load such a text with the <see cref="Infrastructure.SvgImage.FromText" /> method, which always treats it as SVG content.
    /// </para>
    /// </param>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="svg.descriptor"]/*' />
    public static SvgImageDescriptor Svg(this IContainer container, string svg)
    {
        if (string.IsNullOrWhiteSpace(svg))
            throw new ArgumentException("SVG content cannot be null or empty.", nameof(svg));

        var image = LoadSvg(svg);
        image.IsShared = false;
        return container.Svg(image);
    }

    /// <summary>
    /// A text is read from the file system only when it ends with .svg.
    /// Any other text that is not SVG content is rejected without checking if such a file exists:
    /// the text may come from an untrusted source, and opening it as a path could read any file, or block on a named pipe or a device.
    /// </summary>
    private static SvgImage LoadSvg(string svg)
    {
        if (LooksLikeMarkup(svg))
            return SvgImage.FromText(svg);

        if (SvgFormatDetector.IsSvgFilePath(svg))
            return SvgImage.FromFile(svg);

        // the text is not repeated in the message: it may be long, for example SVG content encoded as Base64
        throw new ArgumentException(
            "The provided text is neither SVG content nor a path to an SVG file. " +
            "To load an SVG file without the '.svg' extension, please use the SvgImage.FromFile method.",
            nameof(svg));
    }

    /// <summary>
    /// Distinguishes SVG content from a file path. Does not check if the text is a correct SVG image: this is verified during decoding.
    /// SVG content is an XML document, so its first character, other than whitespace, is always '&lt;'.
    /// A file path does not start with this character: it is not allowed in file names on Windows, and is not used in practice elsewhere.
    /// </summary>
    /// <remarks>
    /// Only the beginning of the text is inspected, so the check takes the same time for a short file path and for a large SVG document.
    /// </remarks>
    internal static bool LooksLikeMarkup(string text)
    {
        // the byte order mark may precede the content, and it is not a whitespace character
        return text.FirstOrDefault(x => !char.IsWhiteSpace(x) && x != '\uFEFF') == '<';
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