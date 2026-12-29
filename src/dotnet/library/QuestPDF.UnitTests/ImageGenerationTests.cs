using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;

namespace QuestPDF.UnitTests
{
    public class GenerateImageTests
    {
        [Test]
        [TestCaseSource(nameof(GeneratedImageResolutionCorrespondsToTargetDpi_TestCases))]
        public void GeneratedImageResolutionCorrespondsToTargetDpi(GeneratedImageResolutionCorrespondsToTargetDpi_TestCaseItem testCase)
        {
            // act
            var images = Document
                .Create(document => document.Page(page =>
                {
                    page.Size(testCase.PageSize);
                    page.Content().Text("Test");
                }))
                .GenerateImages(new ImageGenerationSettings { RasterDpi = testCase.TargetDpi })
                .ToList();
            
            // assert
            Assert.That(images, Has.Exactly(1).Items);

            var imageData = images.First();
            Assert.That(imageData, Is.Not.Null);
            
            using var image = SKImage.FromEncodedData(imageData);
            Assert.That(image, Is.Not.Null);
            
            Assert.That(image.Width, Is.EqualTo(testCase.ExpectedImageSize.Width));
            Assert.That(image.Height, Is.EqualTo(testCase.ExpectedImageSize.Height));
        }

        public record GeneratedImageResolutionCorrespondsToTargetDpi_TestCaseItem(PageSize PageSize, int TargetDpi, ImageSize ExpectedImageSize);
        
        public static GeneratedImageResolutionCorrespondsToTargetDpi_TestCaseItem[] GeneratedImageResolutionCorrespondsToTargetDpi_TestCases =
        {
            new(new PageSize(150, 250), 36, new ImageSize(75, 125)),
            new(new PageSize(200, 300), 72, new ImageSize(200, 300)),
            new(new PageSize(250, 350), 108, new ImageSize(375, 525)),
        };



        [Test]
        public void GeneratedImageSizeCorrespondsToImageQuality()
        {
            // arrange
            var document = Document.Create(document => document.Page(page =>
            {
                page.Content().Image("Resources/photo.jpg");
            }));
            
            // act
            var imageSizeWithLowQuality = CheckImageSize(ImageCompressionQuality.Low);
            var imageSizeWithMediumQuality = CheckImageSize(ImageCompressionQuality.Medium);
            var imageSizeWithHighQuality = CheckImageSize(ImageCompressionQuality.High);
            
            // assert
            Assert.That(imageSizeWithLowQuality, Is.LessThan(imageSizeWithMediumQuality));
            Assert.That(imageSizeWithMediumQuality, Is.LessThan(imageSizeWithHighQuality));

            int CheckImageSize(ImageCompressionQuality quality)
            {
                var images = document
                    .GenerateImages(new ImageGenerationSettings()
                    {
                        ImageFormat = ImageFormat.Jpeg, 
                        ImageCompressionQuality = quality,
                        RasterDpi = 72
                    })
                    .ToList();
                
                Assert.That(images, Has.Exactly(1).Items);

                var image = images.First();
                Assert.That(image, Is.Not.Null);

                return image.Length;
            }
        }
        
        [Test]
        public void GeneratingImagesDoesNotChangeDocumentSettings()
        {
            // the same settings object may be shared by many documents
            var settings = new DocumentSettings { ImageRasterDpi = 288 };
            
#pragma warning disable CS0618 // the obsolete method keeps working, and it is the way to share one settings object
            var document = Document
                .Create(document => document.Page(page =>
                {
                    page.Content().Image("Resources/photo.jpg");
                }))
                .WithSettings(settings);
#pragma warning restore CS0618

            var pdfSizeBefore = document.GeneratePdf().Length;
            document.GenerateImages(new ImageGenerationSettings { RasterDpi = 36 }).ToList();
            var pdfSizeAfter = document.GeneratePdf().Length;
            
            Assert.That(settings.ImageRasterDpi, Is.EqualTo(288));
            Assert.That(pdfSizeAfter, Is.EqualTo(pdfSizeBefore));
        }
        
        [TestCase(0)]
        [TestCase(-5)]
        public void RasterDpiMustBeGreaterThanZero(int dpi)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new ImageGenerationSettings { RasterDpi = dpi });
            Assert.That(exception.Message, Does.StartWith("The RasterDpi value must be greater than zero. (Parameter 'value')"));
        }
        
        [TestCase(0)]
        [TestCase(-5)]
        public void ImageRasterDpiOfDocumentMustBeGreaterThanZero(int dpi)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new DocumentSettings { ImageRasterDpi = dpi });
            Assert.That(exception.Message, Does.StartWith("The ImageRasterDpi value must be greater than zero. (Parameter 'value')"));
        }
        
        [TestCase(ImageFormat.Png)]
        [TestCase(ImageFormat.Jpeg)]
        [TestCase(ImageFormat.Webp)]
        public void ImageFormatIsRespected(ImageFormat imageFormat)
        {
            var images = Document
                .Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Size(100, 100);
                        page.Content().Padding(25).AspectRatio(2).Background(Colors.Red.Medium);
                    });
                })
                .GenerateImages(new ImageGenerationSettings()
                {
                    ImageFormat = imageFormat, 
                    RasterDpi = 72
                })
                .ToList();
            
            Assert.That(images, Has.Exactly(1).Items);

            var imageData = images.First();
            Assert.That(imageData, Is.Not.Null);

            using var imageStream = new MemoryStream(imageData);
            using var imageCodec = SKCodec.Create(imageStream);

            Assert.That(imageCodec, Is.Not.Null);
            Assert.That(imageCodec.EncodedFormat.ToString(), Is.EqualTo(imageFormat.ToString()));
        }
    }
}