using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class DocumentCompressionTests
{
    [Test]
    public void Test()
    {
        Document CreateDocument(bool compress) => Document.Create(document =>
        {
            document.CompressDocument(compress);
            
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                
                page.Content()
                    .Column(column =>
                    {
                        foreach (var i in Enumerable.Range(0, 10))
                        {
                            column.Item().Text($"{i}: {Placeholders.LoremIpsum()}");
                        }
                    });
            });
        });

        // A single generation takes only a few milliseconds, and can be easily disturbed by JIT, GC or other processes.
        // Alternate both variants and compare their fastest runs, as noise can only make a run slower.
        var runs = Enumerable
            .Range(0, 25)
            .Select(_ => (withoutCompression: Measure(compress: false), withCompression: Measure(compress: true)))
            .ToList();

        var withoutCompressionSize = runs[0].withoutCompression.size;
        var withCompressionSize = runs[0].withCompression.size;
        var sizeRatio = withoutCompressionSize / (float)withCompressionSize;
        Assert.That(sizeRatio, Is.GreaterThan(5));

        var withoutCompressionTime = runs.Min(x => x.withCompression.time);
        var withCompressionTime = runs.Min(x => x.withoutCompression.time);
        var generationTimeRatio = withoutCompressionTime / withCompressionTime;
        Assert.That(generationTimeRatio, Is.LessThan(1.25f));
        
        (int size, double time) Measure(bool compress)
        {
            var stopwatch = Stopwatch.StartNew();
            
            var size = CreateDocument(compress)
                .GeneratePdf()
                .Length;
            
            return (size, stopwatch.Elapsed.TotalMilliseconds);
        }
    }
}
