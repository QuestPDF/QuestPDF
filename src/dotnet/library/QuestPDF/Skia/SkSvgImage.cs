using System;
using System.Runtime.InteropServices;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Skia.Text;

namespace QuestPDF.Skia;

[StructLayout(LayoutKind.Sequential)]
internal struct SkSvgImageSize
{
    public float Width;
    public float Height;
    
    public Unit WidthUnit;
    public Unit HeightUnit;
    
    public enum Unit
    {
        Unknown,
        Number,
        Percentage,
        Pixels,
        Centimeters,
        Millimeters,
        Inches,
        Points,
        Picas, // 1 Pica = 12 points
    }
}

internal sealed class SkSvgImage : IDisposable
{
    public IntPtr Instance { get; private set; }
    public SkSvgImageSize Size;
    public SkRect ViewBox;
    
    public static SkSvgImage Create(string svgString, SkResourceProvider resourceProvider, SkTypefaceProvider typefaceProvider, SkFontManager? fontManager)
    {
        using var data = SkData.FromBinary(System.Text.Encoding.UTF8.GetBytes(svgString));

        var instance = API.questpdf_skia_svg_create(data.Instance, resourceProvider.Instance, typefaceProvider.Instance, fontManager?.Instance ?? IntPtr.Zero);

        // checked before the object is created, so a failed decoding leaves no object for the finalizer
        if (instance == IntPtr.Zero)
            throw new DocumentComposeException("Cannot decode the provided SVG image.");

        return new SkSvgImage(instance);
    }

    private SkSvgImage(IntPtr instance)
    {
        Instance = instance;
        API.questpdf_skia_svg_get_size(Instance, out Size, out ViewBox);
    }

    internal float AspectRatio
    {
        get
        {
            var hasPercentageSize = Size.WidthUnit is SkSvgImageSize.Unit.Percentage || Size.HeightUnit is SkSvgImageSize.Unit.Percentage;
            
            var ratio = hasPercentageSize
                ? ViewBox.Width / ViewBox.Height
                : Size.Width / Size.Height;

            if (float.IsNaN(ratio) || float.IsInfinity(ratio) || ratio <= 0)
                return 0;

            return ratio;
        }
    }
    
    ~SkSvgImage()
    {
        this.WarnThatFinalizerIsReached();
        Dispose();
    }
    
    public void Dispose()
    {
        if (Instance == IntPtr.Zero)
            return;
        
        API.questpdf_skia_svg_unref(Instance);
        Instance = IntPtr.Zero;
        GC.SuppressFinalize(this);
    }
    
    private static class API
    {
        [DllImport(SkiaAPI.LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr questpdf_skia_svg_create(IntPtr data, IntPtr resourceProvider, IntPtr typefaceProvider, IntPtr fontManager);
        
        [DllImport(SkiaAPI.LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void questpdf_skia_svg_unref(IntPtr svg);
        
        [DllImport(SkiaAPI.LibraryName, CallingConvention = CallingConvention.Cdecl)]
        public static extern void questpdf_skia_svg_get_size(IntPtr svg, out SkSvgImageSize size, out SkRect viewBox);
    }
}