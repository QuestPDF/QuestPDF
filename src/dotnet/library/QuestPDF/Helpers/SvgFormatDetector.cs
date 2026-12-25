using System;

namespace QuestPDF.Helpers;

internal static class SvgFormatDetector
{
    public static bool IsSvgFilePath(string? filePath)
    {
        return filePath != null && filePath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if the content is an XML document with the 'svg' root element.
    /// </summary>
    /// <remarks>
    /// Reads only the beginning of the content, up to the document type or the root element, and does not allocate memory.
    /// Other similar content, for example an HTML page with an embedded SVG image, is not recognized as SVG.
    /// </remarks>
    public static bool IsSvgContent(ReadOnlySpan<byte> content)
    {
        var byteOrderMark = "\uFEFF"u8;
        var documentType = "<!DOCTYPE"u8;

        if (content.StartsWith(byteOrderMark))
            content = content.Slice(byteOrderMark.Length);

        while (true)
        {
            content = SkipWhitespace(content);

            // XML declaration and processing instructions
            if (content.StartsWith("<?"u8))
                content = SkipPast(content, "?>"u8);

            else if (content.StartsWith("<!--"u8))
                content = SkipPast(content, "-->"u8);

            // the document type has the same name as the root element
            else if (content.StartsWith(documentType))
                return StartsWithSvgName(SkipWhitespace(content.Slice(documentType.Length)));

            else
                return content.StartsWith("<"u8) && StartsWithSvgName(content.Slice(1));
        }
    }

    private static ReadOnlySpan<byte> SkipWhitespace(ReadOnlySpan<byte> content)
    {
        var index = 0;

        while (index < content.Length && (content[index] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
            index++;

        return content.Slice(index);
    }

    private static ReadOnlySpan<byte> SkipPast(ReadOnlySpan<byte> content, ReadOnlySpan<byte> marker)
    {
        var index = content.IndexOf(marker);
        return index < 0 ? default : content.Slice(index + marker.Length);
    }

    private static bool StartsWithSvgName(ReadOnlySpan<byte> content)
    {
        var nameLength = content.IndexOfAny(" \t\r\n/>"u8);

        if (nameLength < 0)
            return false;

        // the name may contain a namespace prefix, for example 'svg:svg'
        var name = content.Slice(0, nameLength);
        return name.Slice(name.LastIndexOf((byte)':') + 1).SequenceEqual("svg"u8);
    }
}
