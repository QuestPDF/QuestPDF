using System;
using QuestPDF.Drawing;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;

namespace QuestPDF.Elements
{
    internal sealed class Image : Element, IStateful, IContentDirectionAware, IDisposable
    {
        public ContentDirection ContentDirection { get; set; }

        public Infrastructure.Image? DocumentImage { get; set; }

        internal ImageFit ImageFit { get; set; } = ImageFit.FitWidth;
        internal bool UseOriginalImage { get; set; }
        internal int? TargetDpi { get; set; }
        internal ImageCompressionQuality? CompressionQuality { get; set; }

        private int DrawnImageFileSize { get; set; }
        
        internal float ImageAspectRatio => DocumentImage.Size.Width / (float)DocumentImage.Size.Height;

        ~Image()
        {
            this.WarnThatFinalizerIsReached();
            Dispose();
        }
        
        public void Dispose()
        {
            if (DocumentImage != null && !DocumentImage.IsShared) 
                DocumentImage?.Dispose();
            
            GC.SuppressFinalize(this);
        }
        
        internal override SpacePlan Measure(Size availableSpace)
        {
            return ImageFit.MeasureImage(availableSpace, ImageAspectRatio, IsRendered);
        }

        internal override void Draw(Size availableSpace)
        {
            if (DocumentImage == null)
                return;
            
            if (IsRendered)
                return;

            var areaSize = ImageFitExtensions.GetImageAreaSize(ImageFit, availableSpace, ImageAspectRatio);
            var areaOffset = ImageFitExtensions.GetImageAreaOffset(ContentDirection, availableSpace, areaSize);

            Canvas.Translate(areaOffset);

            if (ImageFit == ImageFit.Cover)
                DrawCoveringArea(areaSize);
            else
                DrawImage(areaSize);

            Canvas.Translate(areaOffset.Reverse());

            IsRendered = true;
        }

        private void DrawCoveringArea(Size areaSize)
        {
            var imageSize = ImageFitExtensions.GetCoveringSize(areaSize, ImageAspectRatio);

            Canvas.Save();
            Canvas.ClipRectangle(new SkRect(0, 0, areaSize.Width, areaSize.Height));
            Canvas.Translate(ImageFitExtensions.GetImageCenteredOffset(areaSize, imageSize));
            DrawImage(imageSize);
            Canvas.Restore();
        }

        private void DrawImage(Size size)
        {
            var image = GetImageToDraw(size);
            Canvas.DrawImage(image, size);

            DrawnImageFileSize = Math.Max(DrawnImageFileSize, image.EncodedDataSize);
        }

        private SkImage GetImageToDraw(Size availableSpace)
        {
            var originalImage = DocumentImage.SkImage;
            
            if (UseOriginalImage)
                return originalImage;
            
            var request = new GetImageVersionRequest
            {
                Resolution = GetTargetResolution(DocumentImage.Size, availableSpace, TargetDpi.Value),
                CompressionQuality = CompressionQuality.Value
            };
            
            var targetImage = DocumentImage.GetVersionOfSize(request);
            return Helpers.Helpers.GetImageWithSmallerSize(originalImage, targetImage);
        }
        
        private static ImageSize GetTargetResolution(ImageSize imageResolution, Size availableAreaSize, int targetDpi)
        {
            var scalingFactor = targetDpi / (float)DocumentSettings.DefaultRasterDpi;
            
            var targetResolution = new ImageSize(
                (int)(availableAreaSize.Width * scalingFactor), 
                (int)(availableAreaSize.Height * scalingFactor));
            
            var isImageResolutionSmallerThanTarget = imageResolution.Width < targetResolution.Width || imageResolution.Height < targetResolution.Height;

            if (isImageResolutionSmallerThanTarget)
                return imageResolution;

            return targetResolution;
        }
        
        #region IStateful
        
        private bool IsRendered { get; set; }
    
        public void ResetState(bool hardReset = false) => IsRendered = false;
        public object GetState() => IsRendered;
        public void SetState(object state) => IsRendered = (bool) state;
    
        #endregion

        internal override string? GetCompanionHint()
        {
            var sizeKB = Math.Max(1, DrawnImageFileSize / 1024);
            return $"{ImageFit}, {sizeKB}KB";
        }
    }
}