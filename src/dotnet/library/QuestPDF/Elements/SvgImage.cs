using System;
using QuestPDF.Drawing;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;

namespace QuestPDF.Elements;

internal sealed class SvgImage : Element, IStateful, IContentDirectionAware, IDisposable
{
    public ContentDirection ContentDirection { get; set; }

    public Infrastructure.SvgImage Image { get; set; }

    internal ImageFit Fit { get; set; } = ImageFit.FitWidth;

    internal float ImageAspectRatio => Image.SkSvgImage.AspectRatio;
    
    ~SvgImage()
    {
        this.WarnThatFinalizerIsReached();
        Dispose();
    }
    
    public void Dispose()
    {
        if (Image != null && !Image.IsShared)
            Image?.Dispose();
        
        GC.SuppressFinalize(this);
    }
    
    internal override SpacePlan Measure(Size availableSpace)
    {
        return Fit.MeasureImage(availableSpace, ImageAspectRatio, IsRendered);
    }

    internal override void Draw(Size availableSpace)
    {
        if (IsRendered)
            return;
        
        var areaSize = ImageFitExtensions.GetImageAreaSize(Fit, availableSpace, ImageAspectRatio);
        var areaOffset = ImageFitExtensions.GetImageAreaOffset(ContentDirection, availableSpace, areaSize);
        
        Canvas.Save();
        Canvas.Translate(areaOffset);

        var imageSize = areaSize;

        if (Fit == ImageFit.Cover)
        {
            imageSize = ImageFitExtensions.GetCoveringSize(areaSize, ImageAspectRatio);

            Canvas.ClipRectangle(new SkRect(0, 0, areaSize.Width, areaSize.Height));
            Canvas.Translate(ImageFitExtensions.GetImageCenteredOffset(areaSize, imageSize));
        }

        var (widthScale, heightScale) = Image.SkSvgImage.CalculateSpaceScale(imageSize);
        Canvas.Scale(widthScale,  heightScale);
        Canvas.DrawSvg(Image.SkSvgImage, imageSize);

        Canvas.Restore();
        
        IsRendered = true;
    }

    internal override string? GetCompanionHint() => Fit.ToString();
    
    #region IStateful
    
    private bool IsRendered { get; set; }
    
    public void ResetState(bool hardReset = false) => IsRendered = false;
    public object GetState() => IsRendered;
    public void SetState(object state) => IsRendered = (bool) state;
    
    #endregion
}