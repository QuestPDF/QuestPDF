using System;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Skia;

namespace QuestPDF.Helpers;

internal static class ImageDecoder
{
    /// <summary>
    /// Decodes a raster image. When the image cannot be decoded, the exception explains the reason, if it is known.
    /// </summary>
    /// <param name="imageData">Encoded image.</param>
    /// <param name="filePath">Path to the file that the data comes from, if any. Used only to describe a failure.</param>
    public static SkImage Decode(SkData imageData, string? filePath = null)
    {
        try
        {
            return SkImage.FromData(imageData);
        }
        catch
        {
            throw CreateDecodingException(imageData, filePath);
        }
    }

    // the format is checked only after a failed decoding, so it does not slow down loading of correct images
    private static DocumentComposeException CreateDecodingException(SkData imageData, string? filePath)
    {
        var isSvg = SvgFormatDetector.IsSvgFilePath(filePath) || SvgFormatDetector.IsSvgContent(imageData.AsSpan());
        GC.KeepAlive(imageData);

        if (!isSvg)
            return new DocumentComposeException("Cannot decode the provided image.");

        const string supportedFormats = "but the Image method supports only raster images, such as PNG, JPEG or WebP.";

        // the Svg method does not accept binary data, so the advice depends on what the caller has: a file or its content
        return filePath != null
            ? new DocumentComposeException($"The image '{filePath}' is an SVG file, {supportedFormats} Please use the Svg method instead, for example container.Svg(\"logo.svg\").")
            : new DocumentComposeException($"The provided image data is SVG content, {supportedFormats} Please use the Svg method instead and pass the content as text, for example container.Svg(Encoding.UTF8.GetString(imageData)).");
    }
}
