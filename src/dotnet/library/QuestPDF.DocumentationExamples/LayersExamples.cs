using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.DocumentationExamples;

public class LayersExamples
{
    [Test]
    public void Example()
    {
        Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.ContinuousSize(450);
                    page.DefaultTextStyle(x => x.FontSize(20));
                    page.Margin(25);
                    
                    page.Content()
                        .Column(column =>
                        {
                            column.Item().PaddingBottom(15).Text("Proposed Business Card Design:").Bold();
                            
                            column.Item()
                                .AspectRatio(4 / 3f)
                                .Layers(layers =>
                                {
                                    layers.Layer().Image("Resources/card-background.jpg").FitUnproportionally();

                                    layers.PrimaryLayer()
                                        .OffsetY(75)
                                        .Column(innerColumn =>
                                        {
                                            innerColumn.Item()
                                                .AlignCenter()
                                                .Text("Horizon Ventures")
                                                .Bold().FontSize(32).FontColor(Colors.Blue.Darken2);

                                            innerColumn.Item().AlignCenter().Text("Your journey begins here");
                                        });
                                });
                        });
                });
            })
            .GenerateImages(x => "layers.webp", new ImageGenerationSettings() { ImageFormat = ImageFormat.Webp, ImageCompressionQuality = ImageCompressionQuality.VeryHigh, RasterDpi = 144 });
    }
    
    [Test]
    public void BackgroundLayerExample()
    {
        Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.ContinuousSize(450);
                    page.DefaultTextStyle(x => x.FontSize(20));
                    page.Margin(25);
                    
                    page.Content()
                        .Column(column =>
                        {
                            column.Item().PaddingBottom(15).Text("Proposed Business Card Design:").Bold();
                            
                            column.Item()
                                .AspectRatio(4 / 3f)
                                .BackgroundLayer(layer => layer.Image("Resources/card-background.jpg").FitUnproportionally())
                                .OffsetY(75)
                                .Column(innerColumn =>
                                {
                                    innerColumn.Item()
                                        .AlignCenter()
                                        .Text("Horizon Ventures")
                                        .Bold().FontSize(32).FontColor(Colors.Blue.Darken2);

                                    innerColumn.Item().AlignCenter().Text("Your journey begins here");
                                });
                        });
                });
            })
            .GenerateImages(x => "layers-background.webp", new ImageGenerationSettings() { ImageFormat = ImageFormat.Webp, ImageCompressionQuality = ImageCompressionQuality.VeryHigh, RasterDpi = 144 });
    }
    
    [Test]
    public void ForegroundLayerExample()
    {
        Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.ContinuousSize(450);
                    page.DefaultTextStyle(x => x.FontSize(20));
                    page.Margin(25);
                    
                    page.Content()
                        .ForegroundLayer(layer => layer
                            .AlignCenter()
                            .AlignMiddle()
                            .Text("DRAFT")
                            .FontSize(96).ExtraBold().FontColor(Colors.Red.Medium.WithAlpha(64)))
                        .Column(column =>
                        {
                            column.Spacing(15);
                            
                            column.Item().Text("Meeting notes").Bold();
                            column.Item().Text("The team reviewed the first version of the quarterly report and agreed on the remaining tasks.");
                            column.Item().Text("The final version will be shared after all comments are addressed.");
                        });
                });
            })
            .GenerateImages(x => "layers-foreground.webp", new ImageGenerationSettings() { ImageFormat = ImageFormat.Webp, ImageCompressionQuality = ImageCompressionQuality.VeryHigh, RasterDpi = 144 });
    }
}