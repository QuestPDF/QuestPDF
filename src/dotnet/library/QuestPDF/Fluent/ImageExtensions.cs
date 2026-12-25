using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace QuestPDF.Fluent
{
    public sealed class DynamicImageDescriptor
    {
        private Elements.DynamicImage ImageElement { get; }
        
        internal DynamicImageDescriptor(Elements.DynamicImage imageElement)
        {
            ImageElement = imageElement;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.useOriginalImage"]/*' />
        public DynamicImageDescriptor UseOriginalImage(bool value = true)
        {
            ImageElement.UseOriginalImage = value;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.rasterDPI"]/*' />
        public DynamicImageDescriptor WithRasterDpi(int dpi)
        {
            if (dpi <= 0)
                throw new DocumentComposeException("DPI value must be greater than 0.");
            
            ImageElement.TargetDpi = dpi;
            return this;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.compressionQuality"]/*' />
        public DynamicImageDescriptor WithCompressionQuality(ImageCompressionQuality quality)
        {
            ImageElement.CompressionQuality = quality;
            return this;
        }
    }
    
    public sealed class ImageDescriptor
    {
        private Elements.Image ImageElement { get; }

        internal ImageDescriptor(Elements.Image imageElement)
        {
            ImageElement = imageElement;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.useOriginalImage"]/*' />
        public ImageDescriptor UseOriginalImage(bool value = true)
        {
            ImageElement.UseOriginalImage = value;
            return this;
        }
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.rasterDPI"]/*' />
        public ImageDescriptor WithRasterDpi(int dpi)
        {
            if (dpi <= 0)
                throw new DocumentComposeException("DPI value must be greater than 0.");
            
            ImageElement.TargetDpi = dpi;
            return this;
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.compressionQuality"]/*' />
        public ImageDescriptor WithCompressionQuality(ImageCompressionQuality quality)
        {
            ImageElement.CompressionQuality = quality;
            return this;
        }

        #region Aspect Ratio
        
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.fitWidth"]/*' />
        public ImageDescriptor FitWidth()
        {
            return SetFit(ImageFit.FitWidth);
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.fitHeight"]/*' />
        public ImageDescriptor FitHeight()
        {
            return SetFit(ImageFit.FitHeight);
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.contain"]/*' />
        public ImageDescriptor Contain()
        {
            return SetFit(ImageFit.Contain);
        }

        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.cover"]/*' />
        public ImageDescriptor Cover()
        {
            return SetFit(ImageFit.Cover);
        }
        
        /// <summary>
        /// Stretches the image to fill the entire area given by its container, ignoring the image proportions, so the image may look distorted.
        /// To fill the area without distortion, use the <see cref="Cover">Cover</see> method instead.
        /// </summary>
        /// <remarks>
        /// The image takes exactly the space its container provides and does not request any space by itself.
        /// Set the area size first, for example with the <see cref="ConstrainedExtensions.Width">Width</see> and <see cref="ConstrainedExtensions.Height">Height</see> methods; without a size, the image may take no space at all.
        /// </remarks>
        public ImageDescriptor Stretch()
        {
            return SetFit(ImageFit.Stretch);
        }
        
        private ImageDescriptor SetFit(ImageFit fit)
        {
            ImageElement.ImageFit = fit;
            return this;
        }
        
        #endregion

        #region Obsolete

        [Obsolete("This method has been renamed since version 2026.12. Please use the Contain method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public ImageDescriptor FitArea()
        {
            return Contain();
        }

        [Obsolete("This method has been renamed since version 2026.12. Please use the Stretch method.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public ImageDescriptor FitUnproportionally()
        {
            return Stretch();
        }
        
        #endregion
    }
    
    public static class ImageExtensions
    {
        /// <summary>
        /// Draws an image by decoding it from a provided byte array.
        /// <a href="https://www.questpdf.com/api-reference/image/basics.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.remarks"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.descriptor"]/*' />
        public static ImageDescriptor Image(this IContainer parent, byte[] imageData)
        {
            var image = Infrastructure.Image.FromBinaryData(imageData);
            image.IsShared = false;
            return parent.Image(image);
        }
        
        /// <summary>
        /// <para>
        /// Draws the image loaded from a file located at the provided path.
        /// <a href="https://www.questpdf.com/api-reference/image/basics.html">Learn more</a>
        /// </para>
        /// <para>The file is treated as a static resource: it may be read only once and kept in memory for as long as the application runs, so later changes to the file may not be visible. For an image that is different in each document, use the overload that takes a byte array or a stream.</para>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.remarks"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.descriptor"]/*' />
        public static ImageDescriptor Image(this IContainer parent, string filePath)
        {
            var image = StaticImageCache.LoadFromCache(filePath);
            return parent.Image(image);
        }
        
        /// <summary>
        /// Draws the image loaded from a stream.
        /// <a href="https://www.questpdf.com/api-reference/image/basics.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.remarks"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.descriptor"]/*' />
        public static ImageDescriptor Image(this IContainer parent, Stream fileStream)
        {
            var image = Infrastructure.Image.FromStream(fileStream);
            image.IsShared = false;
            return parent.Image(image);
        }
        
        /// <summary>
        /// Draws the <see cref="Infrastructure.Image" /> object. Allows to optimize the generation process.
        /// <a href="https://www.questpdf.com/api-reference/image/basics.html">Learn more</a>
        /// </summary>
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.remarks"]/*' />
        /// <include file='../Resources/Documentation.xml' path='documentation/doc[@for="image.descriptor"]/*' />
        public static ImageDescriptor Image(this IContainer parent, Infrastructure.Image image)
        {
            if (image == null)
                throw new DocumentComposeException("Cannot load or decode provided image.");
            
            var imageElement = new QuestPDF.Elements.Image
            {
                DocumentImage = image,
                ImageFit = GetDefaultImageFit(parent)
            };

            parent.Element(imageElement);
            return new ImageDescriptor(imageElement);
        }
        
        internal static ImageFit GetDefaultImageFit(IContainer container)
        {
            // the aspect ratio container determines both the width and the height
            if (container is Elements.AspectRatio)
                return ImageFit.Contain;

            if (container is not Constrained constrained)
                return ImageFit.FitWidth;

            var hasWidthConstraint = constrained.HasWidthConstraint;
            var hasHeightConstraint = constrained.HasHeightConstraint;
                
            if (hasWidthConstraint && hasHeightConstraint)
                return ImageFit.Contain;
                
            if (hasWidthConstraint)
                return ImageFit.FitWidth;
                
            if (hasHeightConstraint)
                return ImageFit.FitHeight;
                
            return ImageFit.FitWidth;
        }
        
        /// <summary>
        /// Renders an image of dynamic size dictated by the document layout constraints.
        /// </summary>
        /// <remarks>
        /// Ideal for generating pixel-perfect images that might lose quality upon scaling, such as maps or charts.
        /// </remarks>
        /// <param name="dynamicImageSource">
        /// A delegate that requests an image of desired resolution calculated based on target physical image size and provided DPI.
        /// </param>
        /// <returns>A descriptor for adjusting image attributes like scaling behavior, compression quality, and resolution.</returns>
        public static DynamicImageDescriptor Image(this IContainer element, GenerateDynamicImageDelegate dynamicImageSource)
        {
            var dynamicImage = new DynamicImage
            {
                Source = dynamicImageSource
            };
            
            element.Element(dynamicImage);
            return new DynamicImageDescriptor(dynamicImage);
        }
        
        /// <summary>
        /// Renders an image of dynamic size dictated by the document layout constraints.
        /// </summary>
        /// <remarks>
        /// Ideal for generating pixel-perfect images that might lose quality upon scaling, such as maps or charts.
        /// </remarks>
        /// <param name="dynamicImageSource">
        /// A delegate that requests an image of desired resolution calculated based on target physical image size and provided DPI.
        /// </param>
        /// <returns>A descriptor for adjusting image attributes like scaling behavior, compression quality, and resolution.</returns>
        public static DynamicImageDescriptor Image(this IContainer element, Func<ImageSize, byte[]> dynamicImageSource)
        {
            var dynamicImage = new DynamicImage
            {
                Source = payload => dynamicImageSource(payload.ImageSize)
            };
            
            element.Element(dynamicImage);
            return new DynamicImageDescriptor(dynamicImage);
        }
        
        #region Obsolete
        
        [Obsolete("This element has been changed since version 2023.5. Please use the Image method overload that takes the GenerateDynamicImageDelegate as an argument.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Image(this IContainer element, Func<Size, byte[]> imageSource)
        {
            element.Image((ImageSize x) => imageSource(new Size(x.Width, x.Height)));
        }
        
        [Obsolete("This element has been changed since version 2023.5. Please use the Image method overload that returns the ImageDescriptor object.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Image(this IContainer parent, byte[] imageData, ImageScaling scaling)
        {
            parent.Image(imageData).ApplyScaling(scaling);
        }
        
        [Obsolete("This element has been changed since version 2023.5. Please use the Image method overload that returns the ImageDescriptor object.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Image(this IContainer parent, string filePath, ImageScaling scaling)
        {
            parent.Image(filePath).ApplyScaling(scaling);
        }
        
        [Obsolete("This element has been changed since version 2023.5. Please use the Image method overload that returns the ImageDescriptor object.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        [ExcludeFromCodeCoverage]
        public static void Image(this IContainer parent, Stream fileStream, ImageScaling scaling)
        {
            parent.Image(fileStream).ApplyScaling(scaling);
        }
        
        [Obsolete("Only used by the obsolete Image method overloads that take the ImageScaling enum.")]
        [ExcludeFromCodeCoverage]
        internal static void ApplyScaling(this ImageDescriptor descriptor, ImageScaling scaling)
        {
            if (scaling == ImageScaling.Resize)
                descriptor.Stretch();

            else if (scaling == ImageScaling.FitWidth)
                descriptor.FitWidth();
            
            else if (scaling == ImageScaling.FitHeight)
                descriptor.FitHeight();
            
            else if (scaling == ImageScaling.FitArea)
                descriptor.Contain();
        }
        
        #endregion
    }
}