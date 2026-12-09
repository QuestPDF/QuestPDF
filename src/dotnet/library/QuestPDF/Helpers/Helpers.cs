using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using QuestPDF.Drawing;
using QuestPDF.Drawing.DrawingCanvases;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;
using static QuestPDF.Skia.SkSvgImageSize.Unit;

namespace QuestPDF.Helpers
{
    internal static class Helpers
    {
        static Helpers()
        {
            SkNativeDependencyCompatibilityChecker.Test();
        }
        
        internal static string PrettifyName(this string text)
        {
            return Regex.Replace(text, @"([a-z])([A-Z])", "$1 $2", RegexOptions.Compiled);
        }

        internal static void VisitChildren(this Element? root, Action<Element?> handler)
        {
            Traverse(root);

            void Traverse(Element? element)
            {
                if (element == null)
                    return;
                
                if (element is ContainerElement containerElement)
                {
                    Traverse(containerElement.Child);
                }
                else
                {
                    var children = element.GetChildren();

                    // indexed loop avoids boxing the enumerator behind IReadOnlyList
                    for (var i = 0; i < children.Count; i++)
                        Traverse(children[i]);
                }
            
                handler(element);
            }
        }

        internal static void ReleaseDisposableChildren(this Element? element)
        {
            element.VisitChildren(x => (x as IDisposable)?.Dispose());
        }
        
        internal static bool IsGreaterThan(this float first, float second)
        {
            return first > second + Size.Epsilon;
        }
        
        internal static bool IsLessThan(this float first, float second)
        {
            return first < second - Size.Epsilon;
        }
        
        public static bool AreClose(double a, double b)
        {
            return Math.Abs(a - b) <= Size.Epsilon;
        }

        internal static bool IsNegative(this Size size)
        {
            return size.Width < -Size.Epsilon || size.Height < -Size.Epsilon;
        }
        
        internal static bool IsCloseToZero(this Size size)
        {
            return Math.Abs(size.Width) < Size.Epsilon && Math.Abs(size.Height) < Size.Epsilon;
        }

        internal static bool HasZeroWidthOrHeight(this Size size)
        {
            return Math.Abs(size.Width) < Size.Epsilon || Math.Abs(size.Height) < Size.Epsilon;
        }

        internal static bool IsEmpty(this Element element)
        {
            return element.Measure(Size.Zero).Type == SpacePlanType.Empty;
        }
        
        internal static int ToQualityValue(this ImageCompressionQuality quality)
        {
            return quality switch
            {
                ImageCompressionQuality.Best => 100,
                ImageCompressionQuality.VeryHigh => 90,
                ImageCompressionQuality.High => 75,
                ImageCompressionQuality.Medium => 50,
                ImageCompressionQuality.Low => 25,
                ImageCompressionQuality.VeryLow => 10,
                _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, null)
            };
        }
        
        internal static bool ToDownsamplingStrategy(this ImageCompressionQuality quality)
        {
            return quality switch
            {
                ImageCompressionQuality.Best => false,
                ImageCompressionQuality.VeryHigh => false,
                ImageCompressionQuality.High => true,
                ImageCompressionQuality.Medium => true,
                ImageCompressionQuality.Low => true,
                ImageCompressionQuality.VeryLow => true,
                _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, null)
            };
        }
        
        internal static SkImage CompressImage(this SkImage image, ImageCompressionQuality compressionQuality)
        {
            return image.ResizeAndCompress(image.Width, image.Height, compressionQuality.ToQualityValue(), compressionQuality.ToDownsamplingStrategy());
        }

        internal static SkImage ResizeAndCompressImage(this SkImage image, ImageSize targetResolution, ImageCompressionQuality compressionQuality)
        {
            if (targetResolution.Width == 0 || targetResolution.Height == 0)
                targetResolution = new ImageSize(1, 1);
            
            return image.ResizeAndCompress(targetResolution.Width, targetResolution.Height, compressionQuality.ToQualityValue(), compressionQuality.ToDownsamplingStrategy());
        }

        internal static SkImage GetImageWithSmallerSize(SkImage one, SkImage second)
        {
            return one.EncodedDataSize < second.EncodedDataSize
                ? one
                : second;
        }
        
        internal static void OpenFileUsingDefaultProgram(string filePath)
        {
            var fullPath = Path.GetFullPath(filePath);
            
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Cannot open file because it does not exist.", fullPath);
            
            var processInfo = new ProcessStartInfo(GetCommandName(), $"\"{fullPath}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
     
            using var process = Process.Start(processInfo);

            static string GetCommandName()
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    return "explorer.exe";
                
                if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                    return "open";

                if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                    return "xdg-open";
                
                throw new NotSupportedException($"Unsupported platform: {RuntimeInformation.OSDescription}");
            }
        }

        internal static (float widthScale, float heightScale) CalculateSpaceScale(this SkSvgImage image, Size availableSpace)
        {
            var widthScale = CalculateDimensionScale(availableSpace.Width, image.Size.Width, image.Size.WidthUnit);
            var heightScale = CalculateDimensionScale(availableSpace.Height, image.Size.Height, image.Size.HeightUnit);

            return (widthScale, heightScale);
        
            float CalculateDimensionScale(float availableSize, float imageSize, SkSvgImageSize.Unit unit)
            {
                if (unit == Percentage)
                    return 1;

                if (unit is Centimeters or Millimeters or Inches or Points or Picas)
                    return availableSize / ConvertToPoints(imageSize, unit);   
            
                return availableSize / imageSize;
            }
        
            float ConvertToPoints(float value, SkSvgImageSize.Unit unit)
            {
                const float inchToCentimetre = 2.54f;
                const float inchToPoints = 72;
        
                var points =  unit switch
                {
                    Centimeters => value / inchToCentimetre * inchToPoints,
                    Millimeters => value / 10 / inchToCentimetre * inchToPoints,
                    Inches => value * inchToPoints,
                    Points => value,
                    Picas => value * 12,
                    _ => throw new ArgumentOutOfRangeException()
                };
        
                // different naming schema: SVG pixel = PDF point
                return points * GetScalingFactor();
            }

            float GetScalingFactor()
            {
                // in CSS dpi is set to 96, but Skia uses more traditional 90
                // when the SVG ViewBox attribute is present, Skia uses legacy/traditional 90 DPI
                // otherwise, we should assume modern CSS-based 96 DPI for better compatibility
                var targetDpi = HasViewBox() ? 90f : 96f;
                return targetDpi / 72;
            }

            bool HasViewBox()
            {
                return image.ViewBox is not
                {
                    Left : 0f, 
                    Top : 0f, 
                    Width : 0f, 
                    Height : 0f
                };
            }
        }

        public static string FormatAsCompanionNumber(this float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Shows a width-to-height ratio as a fraction of small numbers, e.g. 16:9, when one matches it.
        /// The fraction is always reduced (16f / 10f shows as 8:5), and ratios without a close match, such as the A4 page (0.707), keep the decimal form.
        /// </summary>
        public static string FormatAsCompanionRatio(this float ratio)
        {
            // the cap keeps accidental matches out, e.g. the A4 page in points is 70:99 within 0.0002%
            const int maxTerm = 32;

            // tight enough to keep a 1000x667 photo (1.499) from showing as 3:2
            const double relativeTolerance = 1e-5;

            // the smallest matching height is tried first, so the fraction is always reduced
            for (var height = 1; height <= maxTerm; height++)
            {
                var width = Math.Round(ratio * height);

                if (width <= maxTerm && Math.Abs(width / height - ratio) <= ratio * relativeTolerance)
                    return $"{(int)width}:{height}";
            }

            return ratio.ToString("0.###", CultureInfo.InvariantCulture);
        }

        public static bool Is<T>(this IDrawingCanvas canvas) where T : IDrawingCanvas
        {
            var canvasUnderTest = canvas;

            while (canvasUnderTest is ProxyDrawingCanvas proxy)
                canvasUnderTest = proxy.Target;

            return canvasUnderTest is T;
        }
    }
}