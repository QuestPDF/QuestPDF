using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;

namespace QuestPDF.UnitTests;

/// <summary>
/// An SVG image can draw other image files, for example &lt;image href="photo.png" /&gt;.
/// SVG content may come from an untrusted source, so it must not read files from outside the application directory.
/// </summary>
public class SvgExternalFileTests
{
    private const string PhotoPath = "Resources/photo.jpg";

    private string OutsideFileName { get; set; }
    private string OutsideFilePath => Path.Combine(PathHelpers.ApplicationFilesPath, "..", OutsideFileName);

    [SetUp]
    public void CreateFileOutsideApplicationDirectory()
    {
        OutsideFileName = $"questpdf-test-{Guid.NewGuid():N}.jpg";
        File.Copy(Path.Combine(PathHelpers.ApplicationFilesPath, PhotoPath), OutsideFilePath);
    }

    [TearDown]
    public void DeleteFileOutsideApplicationDirectory()
    {
        File.Delete(OutsideFilePath);
    }

    [Test]
    public void FileInsideApplicationDirectoryIsDrawn([Values] bool isDynamic)
    {
        Assert.That(CountDrawnImages(PhotoPath, isDynamic), Is.EqualTo(1));
    }

    [Test]
    public void FileOutsideApplicationDirectoryIsNotDrawn(
        [Values("../{0}", "Resources/../../{0}", "..\\{0}")] string pathFormat,
        [Values] bool isDynamic)
    {
        var path = string.Format(pathFormat, OutsideFileName);

        Assert.That(CountDrawnImages(path, isDynamic), Is.Zero);
    }

    private static int CountDrawnImages(string imagePath, bool isDynamic)
    {
        var svg =
            $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="100" height="100">
                <image width="100" height="100" href="{imagePath}" />
            </svg>
            """;

        var pdf = Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    if (isDynamic)
                        page.Content().Width(100).Height(100).Svg(_ => svg);
                    else
                        page.Content().Width(100).Height(100).Svg(svg);
                });
            })
            .GeneratePdf();

        using var pdfDocument = PdfDocument.Open(pdf);
        return pdfDocument.GetPage(1).GetImages().Count();
    }
}
