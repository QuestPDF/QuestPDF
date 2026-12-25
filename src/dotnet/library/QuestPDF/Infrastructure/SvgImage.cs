using System;
using System.IO;
using QuestPDF.Drawing;
using QuestPDF.Helpers;
using QuestPDF.Skia;

namespace QuestPDF.Infrastructure;

/// <summary>
/// Caches the SVG image in local memory for efficient reuse.
/// </summary>
/// <remarks>
/// This class is thread safe.
/// </remarks>
public sealed class SvgImage : IDisposable
{
    internal SkSvgImage SkSvgImage { get; }
    internal bool IsShared { get; set; } = true;
    
    private SvgImage(SkSvgImage skSvgImage)
    {
        SkSvgImage = skSvgImage;
    }

    // decodes the content before the SvgImage object is created, so a failed decoding leaves no object for the finalizer
    private static SvgImage Decode(string content)
    {
        var skSvgImage = SkSvgImage.Create(content, SkResourceProvider.Local, FontManager.TypefaceProvider, FontManager.SystemFontManager);
        return new SvgImage(skSvgImage);
    }

    ~SvgImage()
    {
        this.WarnThatFinalizerIsReached();
        Dispose();
    }
        
    public void Dispose()
    {
        SkSvgImage?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Loads the SVG image from a file with specified path.
    /// <a href="https://www.questpdf.com/api-reference/image/svg.html">Learn more</a>
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.remarks"]/*' />
    public static SvgImage FromFile(string filePath)
    {
        filePath = PathHelpers.ResolveResourceFilePath(filePath);

        var svg = File.ReadAllText(filePath);
        return Decode(svg);
    }

    /// <summary>
    /// Loads the SVG image from a text that contains the SVG content.
    /// <a href="https://www.questpdf.com/api-reference/image/svg.html">Learn more</a>
    /// </summary>
    /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.remarks"]/*' />
    public static SvgImage FromText(string svg)
    {
        return Decode(svg);
    }
}