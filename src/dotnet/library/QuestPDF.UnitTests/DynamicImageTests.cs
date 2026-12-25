using System;
using System.IO;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests
{
    [TestFixture]
    public class DynamicImageTests
    {
        [Test]
        public void SourceReceivesAvailableSpaceAndResolutionForRequestedDpi()
        {
            GenerateDynamicImageDelegatePayload? receivedPayload = null;

            TestDocument.GetPdfSize(container =>
            {
                container
                    .Width(40)
                    .Height(60)
                    .Image(payload =>
                    {
                        receivedPayload = payload;
                        return Placeholders.Image(payload.ImageSize);
                    })
                    .WithRasterDpi(216);
            });

            // 216 DPI is three times the PDF resolution of 72 points per inch
            Assert.That(receivedPayload!.AvailableSpace.Width, Is.EqualTo(40));
            Assert.That(receivedPayload.AvailableSpace.Height, Is.EqualTo(60));
            Assert.That(receivedPayload.ImageSize.Width, Is.EqualTo(120));
            Assert.That(receivedPayload.ImageSize.Height, Is.EqualTo(180));
            Assert.That(receivedPayload.Dpi, Is.EqualTo(216));
        }

        [Test]
        public void SimplifiedSourceReceivesImageResolution()
        {
            ImageSize receivedSize = default;

            TestDocument.GetPdfSize(container =>
            {
                container
                    .Width(40)
                    .Height(60)
                    .Image((ImageSize size) =>
                    {
                        receivedSize = size;
                        return Placeholders.Image(size);
                    });
            });

            // images use 288 DPI by default, which is four times the PDF resolution of 72 points per inch
            Assert.That(receivedSize.Width, Is.EqualTo(160));
            Assert.That(receivedSize.Height, Is.EqualTo(240));
        }

        [Test]
        public void SourceReturningNullLeavesTheAreaEmpty()
        {
            Assert.DoesNotThrow(() =>
            {
                TestDocument.GetPdfSize(container =>
                {
                    container
                        .Width(40)
                        .Height(60)
                        .Image((GenerateDynamicImageDelegatePayload _) => null);
                });
            });
        }

        [Test]
        public void SourceIsInvokedOnceWhenImageRepeatsOnEveryPage()
        {
            var invocationCount = 0;

            Document
                .Create(document =>
                {
                    document.Page(page =>
                    {
                        page.Header()
                            .Height(50)
                            .Image(payload =>
                            {
                                invocationCount++;
                                return Placeholders.Image(payload.ImageSize);
                            });

                        page.Content().Column(column =>
                        {
                            column.Item().Text("First page");
                            column.Item().PageBreak();
                            column.Item().Text("Second page");
                        });
                    });
                })
                .GeneratePdf();

            Assert.That(invocationCount, Is.EqualTo(1));
        }

        [Test]
        public void CompressionQualityHasImpactOnDocumentSize()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");

            var veryLowQualitySize = TestDocument.GetPdfSize(container =>
            {
                container
                    .Image((GenerateDynamicImageDelegatePayload _) => photo)
                    .WithCompressionQuality(ImageCompressionQuality.VeryLow);
            });

            var bestQualitySize = TestDocument.GetPdfSize(container =>
            {
                container
                    .Image((GenerateDynamicImageDelegatePayload _) => photo)
                    .WithCompressionQuality(ImageCompressionQuality.Best);
            });

            Assert.That(bestQualitySize / (float)veryLowQualitySize, Is.InRange(8f, 10f));
        }

        [Test]
        public void UseOriginalImageSkipsCompression()
        {
            var photo = File.ReadAllBytes("Resources/photo.jpg");

            var compressedSize = TestDocument.GetPdfSize(container =>
            {
                container
                    .Image((GenerateDynamicImageDelegatePayload _) => photo)
                    .WithCompressionQuality(ImageCompressionQuality.VeryLow);
            });

            var originalSize = TestDocument.GetPdfSize(container =>
            {
                container
                    .Image((GenerateDynamicImageDelegatePayload _) => photo)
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

        [TestCase(0)]
        [TestCase(-72)]
        public void RasterDpiMustBeGreaterThanZero(int dpi)
        {
            var container = EmptyContainer.Create();
            var descriptor = container.Image((GenerateDynamicImageDelegatePayload _) => null);

            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => descriptor.WithRasterDpi(dpi));
            Assert.That(exception!.Message, Does.StartWith("The WithRasterDpi value must be greater than zero. (Parameter 'dpi')"));

            // the image is not part of any generated document, so it is released manually
            ((Element)container).ReleaseDisposableChildren();
        }
    }
}
