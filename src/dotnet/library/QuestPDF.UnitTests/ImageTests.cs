using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Net.Mime;
using System.Threading;
using NUnit.Framework;
using QuestPDF.Drawing;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;
using DocumentImage = QuestPDF.Infrastructure.Image;

namespace QuestPDF.UnitTests
{
    [TestFixture]
    public class ImageTests
    {
        [Test]
        public void ImageObject_ThrowsEncodingException_WhenImageDataIsIncorrect()
        {
            Func<Infrastructure.Image> action = () => Infrastructure.Image.FromBinaryData(new byte[] { 1, 2, 3 });
            Assert.That(action, Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo("Cannot decode the provided image."));
        }
        
        [Test]
        public void ImageObject_ThrowsEncodingException_WhenStreamIsIncorrect()
        {
            Func<Infrastructure.Image> action = () =>
            {
                using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
                return Infrastructure.Image.FromStream(stream);
            };

            Assert.That(action, Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo("Cannot decode the provided image."));
        }
        
        [Test]
        public void DamagedImageIsReported()
        {
            // the header is correct, so the image is loaded; its pixels are decoded when the document is drawn
            var photo = File.ReadAllBytes("Resources/photo.jpg");

            foreach (var i in Enumerable.Range(photo.Length / 2, 200))
                photo[i] ^= 0x5A;

            Action action = () => TestDocument.GetPdfSize(container => container.Image(photo));
            Assert.That(action, Throws.Exception.TypeOf<DocumentDrawingException>().With.Message.EqualTo("Cannot process the provided image. It may be damaged, or there is not enough memory."));
        }

        // both files are correct PNG images without pixel data: only the declared size decides if they are loaded
        private const string PngWith150Megapixels = "iVBORw0KGgoAAAANSUhEUgAAOpgAACcQAQAAAAAChZ+zAAAACElEQVR4nAMAAAAAAUgGidIAAAAASUVORK5CYII=";
        private const string PngAbove150Megapixels = "iVBORw0KGgoAAAANSUhEUgAAOpgAACcRAQAAAADJ2UwWAAAACElEQVR4nAMAAAAAAUgGidIAAAAASUVORK5CYII=";

        [Test]
        public void ImageAbove150MegapixelsIsRejected()
        {
            using var image = DocumentImage.FromBinaryData(Convert.FromBase64String(PngWith150Megapixels));
            Assert.That(image.SkImage.Width, Is.EqualTo(15_000));

            Action action = () => DocumentImage.FromBinaryData(Convert.FromBase64String(PngAbove150Megapixels));
            Assert.That(action, Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo("Cannot decode the provided image."));
        }

        [Test]
        public void ImageObject_ThrowsFileNotFoundException_FileIsNotFound()
        {
            var action = () => Infrastructure.Image.FromFile("non-existing-file.jpg");

            Assert.That(action, Throws.Exception.TypeOf<FileNotFoundException>()
                .With.Message.StartsWith("File not found under the provided relative path: non-existing-file.jpg")
                .And.Message.Contains("CopyToOutputDirectory")
                .And.Property(nameof(FileNotFoundException.FileName)).EqualTo("non-existing-file.jpg"));
        }

        [Test]
        public void UsingSharedImageShouldNotDrasticallyIncreaseDocumentSize()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");

            var documentWithSingleImageSize = TestDocument.GetPdfSize(container =>
            {
                container.Image(photo);
            });

            var documentWithMultipleImagesSize = TestDocument.GetPdfSize(container =>
            {
                container.Column(column =>
                {
                    foreach (var i in Enumerable.Range(0, 10))
                        column.Item().Image(photo);
                });
            });

            using var sharedImage = DocumentImage.FromBinaryData(photo);
            
            var documentWithSingleImageUsedMultipleTimesSize = TestDocument.GetPdfSize(container =>
            {
                container.Column(column =>
                {
                    foreach (var i in Enumerable.Range(0, 10))
                        column.Item().Image(sharedImage);
                });
            });

            var documentWithMultipleImagesSizeRatio = (documentWithMultipleImagesSize / (float)documentWithSingleImageSize);
            Assert.That(documentWithMultipleImagesSizeRatio, Is.InRange(9.5f, 10));
            
            var documentWithSingleImageUsedMultipleTimesSizeRatio = (documentWithSingleImageUsedMultipleTimesSize / (float)documentWithSingleImageSize);
            Assert.That(documentWithSingleImageUsedMultipleTimesSizeRatio, Is.InRange(1f, 1.05f));
        }
        
        [Test]
        public void ImageCompressionHasImpactOnDocumentSize()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");

            var veryLowCompressionSize = TestDocument.GetPdfSize(container => container.Image(photo).WithCompressionQuality(ImageCompressionQuality.VeryLow));
            var bestCompressionSize = TestDocument.GetPdfSize(container => container.Image(photo).WithCompressionQuality(ImageCompressionQuality.Best));

            var compressionSizeRatio = (bestCompressionSize / (float)veryLowCompressionSize);
            Assert.That(compressionSizeRatio, Is.InRange(8f, 10f));
        }
        
        [Test]
        public void TargetDpiHasImpactOnDocumentSize()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");
            
            var lowDpiSize = TestDocument.GetPdfSize(container => container.Image(photo).WithRasterDpi(12));
            var highDpiSize = TestDocument.GetPdfSize(container => container.Image(photo).WithRasterDpi(144));

            var dpiSizeRatio = (highDpiSize / (float)lowDpiSize);
            Assert.That(dpiSizeRatio, Is.InRange(10f, 20f));
        }
        
        [Test]
        public void UseOriginalImageSkipsCompression()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");

            var compressedSize = TestDocument.GetPdfSize(container =>
            {
                container
                    .Image(photo)
                    .WithCompressionQuality(ImageCompressionQuality.VeryLow);
            });

            var originalSize = TestDocument.GetPdfSize(container =>
            {
                container
                    .Image(photo)
                    .WithCompressionQuality(ImageCompressionQuality.VeryLow)
                    .UseOriginalImage();
            });

            // very low quality shrinks the photo to about a tenth of its size
            var compressedSizeRatio = compressedSize / (float)photo.Length;
            Assert.That(compressedSizeRatio, Is.InRange(0.05f, 0.2f));

            // the document contains the photo exactly as provided, plus a small PDF overhead
            var originalSizeRatio = originalSize / (float)photo.Length;
            Assert.That(originalSizeRatio, Is.InRange(1f, 1.1f));
        }

        [Test]
        public void ImageFromStreamGivesTheSameDocumentAsImageFromBinaryData()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");
            using var stream = new MemoryStream(photo);

            var binaryDataSize = TestDocument.GetPdfSize(container => container.Image(photo));
            var streamSize = TestDocument.GetPdfSize(container => container.Image(stream));

            Assert.That(streamSize, Is.EqualTo(binaryDataSize));
        }

        [Test]
        public void ImageLoadedFromTheSameFilePathIsEmbeddedOnce()
        {
            var documentWithSingleImageSize = TestDocument.GetPdfSize(container =>
            {
                container.Image("Resources/photo.jpg");
            });

            var documentWithMultipleImagesSize = TestDocument.GetPdfSize(container =>
            {
                container.Column(column =>
                {
                    foreach (var i in Enumerable.Range(0, 10))
                        column.Item().Image("Resources/photo.jpg");
                });
            });

            Assert.That(documentWithMultipleImagesSize / (float)documentWithSingleImageSize, Is.InRange(1f, 1.05f));
        }

        #region Image object

        [Test]
        public void ImageObjectReportsItsResolution()
        {
            using var image = DocumentImage.FromFile("Resources/photo.jpg");

            Assert.That(image.Size.Width, Is.EqualTo(640));
            Assert.That(image.Size.Height, Is.EqualTo(425));
        }

        [Test]
        public void ImageObjectLoadedFromFileCanBeUsedInMultipleDocuments()
        {
            using var image = DocumentImage.FromFile("Resources/photo.jpg");

            var firstDocumentSize = TestDocument.GetPdfSize(container => container.Image(image));
            var secondDocumentSize = TestDocument.GetPdfSize(container => container.Image(image));

            Assert.That(secondDocumentSize, Is.EqualTo(firstDocumentSize));
        }

        [Test]
        public void ImageObjectLoadedFromBinaryDataCanBeUsedInMultipleDocuments()
        {
            using var image = DocumentImage.FromBinaryData(File.ReadAllBytes("Resources/photo.jpg"));

            var firstDocumentSize = TestDocument.GetPdfSize(container => container.Image(image));
            var secondDocumentSize = TestDocument.GetPdfSize(container => container.Image(image));

            Assert.That(secondDocumentSize, Is.EqualTo(firstDocumentSize));
        }

        [Test]
        public void ImageObjectLoadedFromStreamCanBeUsedInMultipleDocuments()
        {
            using var stream = File.OpenRead("Resources/photo.jpg");
            using var image = DocumentImage.FromStream(stream);

            var firstDocumentSize = TestDocument.GetPdfSize(container => container.Image(image));
            var secondDocumentSize = TestDocument.GetPdfSize(container => container.Image(image));

            Assert.That(secondDocumentSize, Is.EqualTo(firstDocumentSize));
        }

        #endregion

        #region Validation

        [Test]
        public void NullImageObjectIsRejected()
        {
            var exception = Assert.Throws<DocumentComposeException>(() =>
            {
                EmptyContainer.Create().Image((DocumentImage)null);
            });

            Assert.That(exception.Message, Is.EqualTo("Cannot load or decode provided image."));
        }

        [TestCase(0)]
        [TestCase(-72)]
        public void RasterDpiMustBeGreaterThanZero(int dpi)
        {
            var container = EmptyContainer.Create();
            var descriptor = container.Image(File.ReadAllBytes("Resources/photo.jpg"));

            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.WithRasterDpi(dpi));
            Assert.That(exception.Message, Does.StartWith("The WithRasterDpi value must be greater than zero. (Parameter 'dpi')"));

            // the image is not part of any generated document, so it is released manually
            ((Element)container).ReleaseDisposableChildren();
        }

        #endregion

        [Test]
        public void CompanionHintStartsWithFitMode()
        {
            var container = EmptyContainer.Create();
            container.Image(File.ReadAllBytes("Resources/photo.jpg")).Contain();

            var image = container.Child as Elements.Image;
            Assert.That(image?.GetCompanionHint(), Does.StartWith("Contain, "));

            // the image is not part of any generated document, so it is released manually
            ((Element)container).ReleaseDisposableChildren();
        }

        [Test]
        public void CompanionLocatesImageFromRightToLeftWhereItIsDrawn()
        {
            // the 100x50 image is drawn at the right edge of the 300-wide page
            var document = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(300, 200);
                    page.Content().ContentDirectionFromRightToLeft().Height(50).Image(Placeholders.Image(200, 100));
                });
            });

            var location = TestDocument.GetCompanionLocation(document, "Image");

            Assert.That(location.Left, Is.EqualTo(200));
            Assert.That(location.Top, Is.EqualTo(0));
            Assert.That(location.Right, Is.EqualTo(300));
            Assert.That(location.Bottom, Is.EqualTo(50));
        }

        [Test]
        public void CompanionLocatesContentAfterImageFromRightToLeftWhereItIsDrawn()
        {
            // the image is drawn at the right edge, while the line below it spans the entire width
            var document = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(300, 200);

                    page.Content().ContentDirectionFromRightToLeft().Column(column =>
                    {
                        column.Item().Height(50).Image(Placeholders.Image(200, 100));
                        column.Item().LineHorizontal(2);
                    });
                });
            });

            var location = TestDocument.GetCompanionLocation(document, "Line");

            Assert.That(location.Left, Is.EqualTo(0));
            Assert.That(location.Top, Is.EqualTo(50));
            Assert.That(location.Right, Is.EqualTo(300));
            Assert.That(location.Bottom, Is.EqualTo(52));
        }

        #region File Cache

        private static string CreateTemporaryFilePath(string extension)
        {
            return Path.Combine(Path.GetTempPath(), $"questpdf-test-{Guid.NewGuid():N}{extension}");
        }

        [Test]
        public void ImageFileIsReadOnceAndKeptInMemory()
        {
            var filePath = CreateTemporaryFilePath(".jpg");
            File.WriteAllBytes(filePath, Placeholders.Image(20, 10));

            try
            {
                var first = StaticImageCache.LoadFromCache(filePath);
                var second = StaticImageCache.LoadFromCache(filePath);
                
                Assert.That(second, Is.SameAs(first));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        #endregion

        #region SVG Files

        private const string SvgCircle =
            """
            <svg xmlns="http://www.w3.org/2000/svg" width="200" height="100" viewBox="0 0 200 100">
                <circle cx="100" cy="50" r="40" fill="#2196F3" />
            </svg>
            """;

        private const string SvgContentMessage = "The provided image data is SVG content, but the Image method supports only raster images, such as PNG, JPEG or WebP. Please use the Svg method instead and pass the content as text, for example container.Svg(Encoding.UTF8.GetString(imageData)).";

        // the format is recognized by the file name or by the content
        [TestCase(".svg", SvgCircle)]
        [TestCase(".SVG", SvgCircle)]
        [TestCase(".svg", "incorrect content")]
        [TestCase(".svg", "")]
        [TestCase(".png", SvgCircle)]
        [TestCase("", SvgCircle)]
        public void SvgFileIsReportedWithGuidance(string extension, string content)
        {
            var filePath = CreateTemporaryFilePath(extension);
            File.WriteAllText(filePath, content);

            try
            {
                var expectedMessage = $"The image '{filePath}' is an SVG file, but the Image method supports only raster images, such as PNG, JPEG or WebP. Please use the Svg method instead, for example container.Svg(\"logo.svg\").";
                
                Assert.That(() => EmptyContainer.Create().Image(filePath), Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo(expectedMessage));
                Assert.That(() => Infrastructure.Image.FromFile(filePath), Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo(expectedMessage));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        [Test]
        public void SvgContentIsReportedWithGuidance()
        {
            var content = Encoding.UTF8.GetBytes(SvgCircle);
            const string expectedMessage = SvgContentMessage;
            
            Assert.That(() => EmptyContainer.Create().Image(content), Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo(expectedMessage));
            Assert.That(() => EmptyContainer.Create().Image(new MemoryStream(content)), Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo(expectedMessage));
            Assert.That(() => Infrastructure.Image.FromBinaryData(content), Throws.Exception.TypeOf<DocumentComposeException>().With.Message.EqualTo(expectedMessage));
        }

        // the exception recommends this conversion, so it has to work also for files saved with the byte order mark
        [TestCase(false)]
        [TestCase(true)]
        public void SvgContentConvertedToTextIsAcceptedBySvgMethod(bool withByteOrderMark)
        {
            var filePath = CreateTemporaryFilePath(".svg");
            File.WriteAllText(filePath, SvgCircle, new UTF8Encoding(withByteOrderMark));

            try
            {
                var imageData = File.ReadAllBytes(filePath);
                Assert.That(() => EmptyContainer.Create().Image(imageData), Throws.Exception.With.Message.EqualTo(SvgContentMessage));
                
                var size = TestDocument.GetPdfSize(container => container.Svg(Encoding.UTF8.GetString(imageData)));
                var expectedSize = TestDocument.GetPdfSize(container => container.Svg(filePath));
                Assert.That(size, Is.EqualTo(expectedSize));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        [Test]
        public void SvgContentReturnedByDynamicImageIsReportedWithGuidance()
        {
            var document = Document.Create(document =>
            {
                document.Page(page => page.Content().Image((GenerateDynamicImageDelegate)(_ => Encoding.UTF8.GetBytes(SvgCircle))));
            });

            var exception = Assert.Catch(() => document.GeneratePdf());
            Assert.That(exception?.ToString(), Does.Contain(SvgContentMessage));
        }

        [Test]
        public void RasterImageWithSvgFileExtensionIsLoaded()
        {
            var filePath = CreateTemporaryFilePath(".svg");
            File.WriteAllBytes(filePath, Placeholders.Image(20, 10));

            try
            {
                using var image = Infrastructure.Image.FromFile(filePath);
                Assert.That(image.Size.Width, Is.EqualTo(20));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        [TestCase("<svg>", true)]
        [TestCase("<svg/>", true)]
        [TestCase("<svg\nwidth='10'>", true)]
        [TestCase("<svg:svg xmlns:svg='http://www.w3.org/2000/svg'>", true)]
        [TestCase("\uFEFF  \r\n\t<svg>", true)]
        [TestCase("<?xml version='1.0'?><svg>", true)]
        [TestCase("<?xml version='1.0'?>\n<!-- <html> -->\n<!-- Generator -->\n<svg>", true)]
        [TestCase("<!DOCTYPE svg PUBLIC '-//W3C//DTD SVG 1.1//EN' [ <!ENTITY ns 'http://www.w3.org/'> ]><svg>", true)]
        [TestCase("", false)]
        [TestCase("   ", false)]
        [TestCase("<", false)]
        [TestCase("<svg", false)]
        [TestCase("svg", false)]
        [TestCase("<svgfoo>", false)]
        [TestCase("<svg:rect>", false)]
        [TestCase("<?xml version='1.0'", false)]
        [TestCase("<!-- <svg>", false)]
        [TestCase("<html><svg></svg></html>", false)]
        [TestCase("<!DOCTYPE html><svg>", false)]
        [TestCase("<?xml version='1.0'?><feed><svg></svg></feed>", false)]
        public void SvgContentIsRecognizedByRootElement(string content, bool expected)
        {
            Assert.That(SvgFormatDetector.IsSvgContent(Encoding.UTF8.GetBytes(content)), Is.EqualTo(expected));
        }

        [Test]
        public void MissingSvgFileIsReported()
        {
            var action = () => EmptyContainer.Create().Image("non-existing-file.svg");

            Assert.That(action, Throws.Exception.TypeOf<FileNotFoundException>()
                .With.Message.StartsWith("File not found under the provided relative path: non-existing-file.svg"));
        }

        #endregion

        #region Obsolete methods

        [Test]
        public void ObsoleteFitAreaMethodConfiguresContain()
        {
            var container = EmptyContainer.Create();
#pragma warning disable CS0618
            container.Image(File.ReadAllBytes("Resources/photo.jpg")).FitArea();
#pragma warning restore CS0618

            var image = container.Child as Elements.Image;
            Assert.That(image?.ImageFit, Is.EqualTo(ImageFit.Contain));

            // the image is not part of any generated document, so it is released manually
            ((Element)container).ReleaseDisposableChildren();
        }

        [Test]
        public void ObsoleteFitUnproportionallyMethodConfiguresStretch()
        {
            var container = EmptyContainer.Create();
#pragma warning disable CS0618
            container.Image(File.ReadAllBytes("Resources/photo.jpg")).FitUnproportionally();
#pragma warning restore CS0618

            var image = container.Child as Elements.Image;
            Assert.That(image?.ImageFit, Is.EqualTo(ImageFit.Stretch));

            // the image is not part of any generated document, so it is released manually
            ((Element)container).ReleaseDisposableChildren();
        }

#pragma warning disable CS0618
        [TestCase(ImageScaling.FitWidth, "FitWidth")]
        [TestCase(ImageScaling.FitHeight, "FitHeight")]
        [TestCase(ImageScaling.FitArea, "Contain")]
        [TestCase(ImageScaling.Resize, "Stretch")]
        public void ObsoleteImageScalingOverloadConfiguresMatchingFit(ImageScaling scaling, string expectedFit)
        {
            var container = EmptyContainer.Create();
            container.Image(File.ReadAllBytes("Resources/photo.jpg"), scaling);

            var image = container.Child as Elements.Image;
            Assert.That(image?.ImageFit.ToString(), Is.EqualTo(expectedFit));

            // the image is not part of any generated document, so it is released manually
            ((Element)container).ReleaseDisposableChildren();
        }
#pragma warning restore CS0618

        #endregion
    }
}