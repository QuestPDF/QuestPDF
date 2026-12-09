using System;
using QuestPDF.Drawing;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.Elements;

/// <summary>
/// Describes how an image is sized within the space provided by its container.
/// </summary>
internal enum ImageFit
{
    /// <summary>Keeps the image proportions and takes the entire available width.</summary>
    FitWidth,

    /// <summary>Keeps the image proportions and takes the entire available height.</summary>
    FitHeight,

    /// <summary>Keeps the image proportions and takes the largest size that fits within the available space.</summary>
    Contain,

    /// <summary>Keeps the image proportions, covers the entire available space, and crops the image evenly on both sides.</summary>
    Cover,

    /// <summary>Ignores the image proportions and takes exactly the available space.</summary>
    Stretch
}

/// <summary>
/// The sizing algorithm shared by the raster and SVG image elements.
/// </summary>
internal static class ImageFitExtensions
{
    /// <summary>
    /// Cover and Stretch do not request any space by themselves; they are drawn in the space provided by the container.
    /// An image of unknown proportions (e.g. an SVG with a percentage size and without a viewBox) behaves the same way.
    /// </summary>
    internal static bool TakesAvailableSpace(this ImageFit fit, float imageAspectRatio)
    {
        return fit is ImageFit.Cover or ImageFit.Stretch || !IsKnownAspectRatio(imageAspectRatio);
    }

    internal static SpacePlan MeasureImage(this ImageFit fit, Size availableSpace, float imageAspectRatio, bool isRendered)
    {
        // a drawn image is finished, so its container (e.g. a sized table cell) does not keep its size on the next pages
        if (isRendered)
            return SpacePlan.Empty();

        // an image without width or height would be drawn invisibly and considered finished, so it would never appear on the next page
        if (availableSpace.HasZeroWidthOrHeight())
            return SpacePlan.Wrap("The available space is zero.");
        
        if (fit.TakesAvailableSpace(imageAspectRatio))
            return SpacePlan.FullRender(Size.Zero);

        var imageSize = GetImageAreaSize(fit, availableSpace, imageAspectRatio);

        if (imageSize.Height > availableSpace.Height + Size.Epsilon)
            return SpacePlan.Wrap("To preserve the target aspect ratio, the content requires more vertical space than available.");

        if (imageSize.Width > availableSpace.Width + Size.Epsilon)
            return SpacePlan.Wrap("To preserve the target aspect ratio, the content requires more horizontal space than available.");

        if (imageSize.IsNegative())
            return SpacePlan.Wrap("The available space is negative.");

        return SpacePlan.FullRender(imageSize);
    }

    /// <summary>
    /// Returns the part of the available space that the image occupies.
    /// </summary>
    internal static Size GetImageAreaSize(ImageFit fit, Size availableSpace, float imageAspectRatio)
    {
        if (fit.TakesAvailableSpace(imageAspectRatio))
            return availableSpace;

        var fitWidth = new Size(availableSpace.Width, availableSpace.Width / imageAspectRatio);
        var fitHeight = new Size(availableSpace.Height * imageAspectRatio, availableSpace.Height);

        return fit switch
        {
            ImageFit.FitWidth => fitWidth,
            ImageFit.FitHeight => fitHeight,
            ImageFit.Contain => imageAspectRatio < availableSpace.Width / availableSpace.Height ? fitHeight : fitWidth,
            _ => throw new ArgumentOutOfRangeException(nameof(fit))
        };
    }

    /// <summary>
    /// Returns the smallest size of the given aspect ratio that covers the entire area.
    /// When the aspect ratio is unknown, returns the area itself.
    /// </summary>
    internal static Size GetCoveringSize(Size area, float imageAspectRatio)
    {
        if (!IsKnownAspectRatio(imageAspectRatio))
            return area;

        var areaAspectRatio = area.Width / area.Height;

        return imageAspectRatio > areaAspectRatio
            ? new Size(area.Height * imageAspectRatio, area.Height)
            : new Size(area.Width, area.Width / imageAspectRatio);
    }

    /// <summary>
    /// Returns the image offset, relative to its area, that crops the image evenly on both sides.
    /// </summary>
    internal static Position GetImageCenteredOffset(Size area, Size imageSize)
    {
        return new Position(
            (area.Width - imageSize.Width) / 2,
            (area.Height - imageSize.Height) / 2);
    }

    /// <summary>
    /// Returns the offset of the image area within the available space, depending on the content direction.
    /// </summary>
    internal static Position GetImageAreaOffset(ContentDirection contentDirection, Size availableSpace, Size imageAreaSize)
    {
        return contentDirection == ContentDirection.LeftToRight
            ? Position.Zero
            : new Position(availableSpace.Width - imageAreaSize.Width, 0);
    }

    private static bool IsKnownAspectRatio(float aspectRatio)
    {
        return aspectRatio > 0 && !float.IsInfinity(aspectRatio) && !float.IsNaN(aspectRatio);
    }
}
