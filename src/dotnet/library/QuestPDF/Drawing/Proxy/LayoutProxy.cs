using System.Collections.Generic;
using QuestPDF.Companion;
using QuestPDF.Drawing.DrawingCanvases;
using QuestPDF.Elements;
using QuestPDF.Elements.Text;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.Drawing.Proxy;

internal sealed class LayoutProxy : ElementProxy, IPageContextAware
{
    public IPageContext PageContext { get; set; }
    
    public List<CompanionCommands.UpdateDocumentStructure.PageLocation> Snapshots { get; } = new();
    public List<CompanionCommands.UpdateDocumentStructure.LayoutErrorMeasurement> LayoutErrorMeasurements { get; } = new();

    public LayoutProxy(Element child)
    {
        Child = child;
    }
    
    internal override void Draw(Size availableSpace)
    {
        var size = ProvideIntrinsicSize() ? Child.Measure(availableSpace) : availableSpace;
        
        base.Draw(availableSpace);

        if (!Canvas.Is<SkiaDrawingCanvas>())
            return;
        
        var offset = GetContentOffset(availableSpace, size);

        Canvas.Translate(offset);
        var bounds = Canvas.GetCurrentMatrix().GetTransformedBoundingBox(size);
        Canvas.Translate(offset.Reverse());

        Snapshots.Add(new CompanionCommands.UpdateDocumentStructure.PageLocation
        {
            PageNumber = PageContext.CurrentPage,
            Left = bounds.Left,
            Top = bounds.Top,
            Right = bounds.Right,
            Bottom = bounds.Bottom
        });

        bool ProvideIntrinsicSize()
        {
            // DynamicImage and DynamicSvgImage take the entire available space, so they are excluded.
            // Images that keep their proportions measure their own size,
            // while Cover and Stretch images take the space provided by the container.
            
            return Child switch
            {
                TextBlock or AspectRatio or Unconstrained or SemanticTag or ArtifactTag => true,
                Elements.Image image => !image.ImageFit.TakesAvailableSpace(image.ImageAspectRatio),
                Elements.SvgImage svgImage => !svgImage.Fit.TakesAvailableSpace(svgImage.ImageAspectRatio),
                _ => false
            };
        }

        Position GetContentOffset(Size availableSpace, Size contentSize)
        {
            // in right-to-left content, aspect ratio containers and images are drawn at the right edge of the available space

            return Child switch
            {
                AspectRatio aspectRatio => ImageFitExtensions.GetImageAreaOffset(aspectRatio.ContentDirection, availableSpace, contentSize),
                Elements.Image image => ImageFitExtensions.GetImageAreaOffset(image.ContentDirection, availableSpace, contentSize),
                Elements.SvgImage svgImage => ImageFitExtensions.GetImageAreaOffset(svgImage.ContentDirection, availableSpace, contentSize),
                _ => Position.Zero
            };
        }
    }

    internal void CaptureLayoutErrorMeasurement()
    {
        var child = Child;
        
        while (true)
        {
            if (child is OverflowDebuggingProxy overflowDebuggingProxy)
            {
                if (overflowDebuggingProxy.AvailableSpace == null || overflowDebuggingProxy.SpacePlan == null)
                    break;
                
                LayoutErrorMeasurements.Add(new CompanionCommands.UpdateDocumentStructure.LayoutErrorMeasurement
                {
                    PageNumber = PageContext.CurrentPage,
                    AvailableSpace = new CompanionCommands.ElementSize
                    {
                        Width = overflowDebuggingProxy.AvailableSpace.Value.Width,
                        Height = overflowDebuggingProxy.AvailableSpace.Value.Height
                    },
                    MeasurementSize = new CompanionCommands.ElementSize
                    {
                        Width = overflowDebuggingProxy.SpacePlan.Value.Width,
                        Height = overflowDebuggingProxy.SpacePlan.Value.Height
                    },
                    SpacePlanType = overflowDebuggingProxy.SpacePlan?.Type,
                    WrapReason = overflowDebuggingProxy.SpacePlan?.WrapReason,
                    IsLayoutErrorRootCause = overflowDebuggingProxy.Child.GetType() == typeof(LayoutOverflowVisualization)
                });
            }

            if (child is not ElementProxy proxy)
                break;
            
            child = proxy.Child;
        }
    }
}