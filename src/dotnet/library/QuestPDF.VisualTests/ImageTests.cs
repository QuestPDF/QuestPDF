using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.VisualTests;

public class ImageTests
{
    // 2:1 landscape with a round sun and two mountains, so cropping (cut-off mountains or sun),
    // distortion (oval sun) and placement are easy to see; the PNG is rendered from the SVG
    private const string RasterImagePath = "Resources/image-fit.png";
    private const string SvgImagePath = "Resources/image-fit.svg";

    [Test]
    public void FitWidth()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(150)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .FitWidth();
        });
    }

    [Test]
    public void FitHeight()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Height(50)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .FitHeight();
        });
    }

    [Test]
    public void ContainLeftToRight()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(200)
                .Height(50)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .Contain();
        });
    }

    [Test]
    public void ContainRightToLeft()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .ContentDirectionFromRightToLeft()
                .Width(200)
                .Height(50)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .Contain();
        });
    }

    [Test]
    public void DefaultFitInsideAspectRatio()
    {
        // fitting the width would require 150x75, so the image is contained in the 150x50 box
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(150)
                .Background(Colors.Grey.Lighten2)
                .AspectRatio(3)
                .Image(RasterImagePath);
        });
    }

    [Test]
    public void CoverCropsLeftAndRightSides()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(150)
                .Height(150)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .Cover();
        });
    }

    [Test]
    public void CoverCropsTopAndBottomSides()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(200)
                .Height(50)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .Cover();
        });
    }

    [Test]
    public void Stretch()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(150)
                .Height(150)
                .Background(Colors.Grey.Lighten2)
                .Image(RasterImagePath)
                .Stretch();
        });
    }

    [Test]
    public void SvgContainLeftToRight()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(200)
                .Height(50)
                .Background(Colors.Grey.Lighten2)
                .Svg(SvgImagePath)
                .Contain();
        });
    }

    [Test]
    public void SvgContainRightToLeft()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .ContentDirectionFromRightToLeft()
                .Width(200)
                .Height(50)
                .Background(Colors.Grey.Lighten2)
                .Svg(SvgImagePath)
                .Contain();
        });
    }

    [Test]
    public void SvgCover()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(150)
                .Height(150)
                .Background(Colors.Grey.Lighten2)
                .Svg(SvgImagePath)
                .Cover();
        });
    }

    [Test]
    public void DynamicImageFillsItsArea()
    {
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(200)
                .Height(100)
                .Background(Colors.Grey.Lighten2)
                .Image((ImageSize _) => File.ReadAllBytes(RasterImagePath));
        });
    }

    [Test]
    public void DynamicSvgFillsItsArea()
    {
        // the generated image is 400x200, so it is scaled down to the area
        VisualTest.PerformWithDefaultPageSettings(container =>
        {
            container
                .Width(200)
                .Height(100)
                .Background(Colors.Grey.Lighten2)
                .Svg(_ => File.ReadAllText(SvgImagePath));
        });
    }
}
