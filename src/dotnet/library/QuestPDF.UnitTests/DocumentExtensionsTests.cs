using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace QuestPDF.UnitTests;

/// <summary>
/// Metadata and settings can be set where the document is composed, for example <c>document.Title("Report")</c>,
/// next to the Page method. These tests cover the methods themselves and the rules that come with them:
/// the last call is used, a value set inside replaces the same value provided from outside,
/// and the objects provided by the user are never modified.
/// </summary>
public class DocumentExtensionsTests
{
    private static readonly DateTimeOffset DefaultDate = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset OtherDate = new(2020, 5, 17, 12, 30, 0, TimeSpan.Zero);

    #region Methods and properties stay in step

    // The content direction is the only value that is not set with a method named like its property.
    // It is set with two methods, which have the same names as the methods of a page.
    private static readonly string[] ContentDirectionMethods =
    [
        nameof(DocumentExtensions.ContentDirectionFromLeftToRight),
        nameof(DocumentExtensions.ContentDirectionFromRightToLeft)
    ];

    [Test]
    public void EveryMetadataAndSettingsPropertyHasMethodWithTheSameNameAndType()
    {
        var properties = new[] { typeof(DocumentMetadata), typeof(DocumentSettings) }
            .SelectMany(x => x.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Where(x => x.CanWrite)
            .Where(x => x.GetCustomAttribute<ObsoleteAttribute>() == null)
            .Where(x => x.Name != nameof(DocumentSettings.ContentDirection))
            .ToDictionary(x => x.Name, x => x.PropertyType);

        var methods = typeof(DocumentExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(x => !ContentDirectionMethods.Contains(x.Name))
            .ToDictionary(x => x.Name, x => x.GetParameters());

        Assert.That(methods.Keys, Is.EquivalentTo(properties.Keys));

        foreach (var (name, parameters) in methods)
        {
            Assert.That(parameters, Has.Length.EqualTo(2), name);
            Assert.That(parameters[0].ParameterType, Is.EqualTo(typeof(IDocumentContainer)), name);

            // keywords are stored as a single text, and the method accepts them one by one
            var expectedType = name == nameof(DocumentMetadata.Keywords) ? typeof(string[]) : properties[name];
            Assert.That(parameters[1].ParameterType, Is.EqualTo(expectedType), name);
        }
    }

    [Test]
    public void ContentDirectionIsSetWithMethodsNamedLikeThoseOfPage()
    {
        foreach (var name in ContentDirectionMethods)
        {
            Assert.That(typeof(PageDescriptor).GetMethod(name), Is.Not.Null, name);

            var parameters = typeof(DocumentExtensions).GetMethod(name)!.GetParameters();
            Assert.That(parameters.Select(x => x.ParameterType), Is.EqualTo(new[] { typeof(IDocumentContainer) }), name);
        }
    }

    public static IEnumerable<TestCaseData> MethodsAndProperties()
    {
        yield return Case("Title", x => x.Title("Report"), (metadata, _) => metadata.Title = "Report");
        yield return Case("Author", x => x.Author("Jane Doe"), (metadata, _) => metadata.Author = "Jane Doe");
        yield return Case("Subject", x => x.Subject("Sales"), (metadata, _) => metadata.Subject = "Sales");
        yield return Case("Keywords", x => x.Keywords("invoice", "2026"), (metadata, _) => metadata.Keywords = "invoice, 2026");
        yield return Case("Creator", x => x.Creator("Reporting service"), (metadata, _) => metadata.Creator = "Reporting service");
        yield return Case("Producer", x => x.Producer("Custom producer"), (metadata, _) => metadata.Producer = "Custom producer");
        yield return Case("Language", x => x.Language("pl-PL"), (metadata, _) => metadata.Language = "pl-PL");
        yield return Case("CreationDate", x => x.CreationDate(OtherDate), (metadata, _) => metadata.CreationDate = OtherDate);
        yield return Case("ModifiedDate", x => x.ModifiedDate(OtherDate), (metadata, _) => metadata.ModifiedDate = OtherDate);

        yield return Case("PDFA_Conformance", x => x.PDFA_Conformance(PDFA_Conformance.PDFA_3B), (_, settings) => settings.PDFA_Conformance = PDFA_Conformance.PDFA_3B);
        yield return Case("PDFUA_Conformance", x => x.PDFUA_Conformance(PDFUA_Conformance.PDFUA_1), (_, settings) => settings.PDFUA_Conformance = PDFUA_Conformance.PDFUA_1);
        yield return Case("CompressDocument", x => x.CompressDocument(false), (_, settings) => settings.CompressDocument = false);
        yield return Case("ImageCompressionQuality", x => x.ImageCompressionQuality(ImageCompressionQuality.VeryLow), (_, settings) => settings.ImageCompressionQuality = ImageCompressionQuality.VeryLow);
        yield return Case("ImageRasterDpi", x => x.ImageRasterDpi(36), (_, settings) => settings.ImageRasterDpi = 36);
        yield return Case("ContentDirection", x => x.ContentDirectionFromRightToLeft(), (_, settings) => settings.ContentDirection = ContentDirection.RightToLeft);

        static TestCaseData Case(string name, Action<IDocumentContainer> method, Action<DocumentMetadata, DocumentSettings> property)
        {
            return new TestCaseData(method, property).SetName($"MethodGivesTheSameDocumentAsProperty({name})");
        }
    }

    [TestCaseSource(nameof(MethodsAndProperties))]
    public void MethodGivesTheSameDocumentAsProperty(Action<IDocumentContainer> method, Action<DocumentMetadata, DocumentSettings> property)
    {
        var withDefaults = Normalize(new SampleDocument().GeneratePdf());
        var withMethod = Normalize(new SampleDocument { Configure = method }.GeneratePdf());

        var documentWithProperty = new SampleDocument();
        property(documentWithProperty.Metadata, documentWithProperty.Settings);
        var withProperty = Normalize(documentWithProperty.GeneratePdf());

        Assert.That(withMethod == withProperty, Is.True, "The method and the property should give identical documents.");
        Assert.That(withMethod == withDefaults, Is.False, "The method should change the document.");

        // PDF/A and PDF/UA documents get a random identifier: in the XMP metadata, and in the trailer
        static string Normalize(byte[] pdf)
        {
            var text = Encoding.Latin1.GetString(pdf);
            
            text = Regex.Replace(text, "uuid:[0-9a-f-]{36}", "uuid:");
            text = Regex.Replace(text, @"/ID \[.*\]>>\nstartxref", "/ID []>>\nstartxref");
            
            return text;
        }
    }

    [Test]
    public void CompressDocumentIsEnabledWhenCalledWithoutArgument()
    {
        var compressed = new SampleDocument().GeneratePdf();

        var document = new SampleDocument { Configure = x => x.CompressDocument() };
        document.Settings.CompressDocument = false;

        Assert.That(document.GeneratePdf(), Is.EqualTo(compressed));
    }

    [Test]
    public void KeywordsAreJoinedWithCommas()
    {
        Assert.That(ReadInformation(x => x.Keywords("one", "two", "three")).Keywords, Is.EqualTo("one, two, three"));
        Assert.That(ReadInformation(x => x.Keywords("one, two")).Keywords, Is.EqualTo("one, two"));
        Assert.That(ReadInformation(x => x.Keywords()).Keywords, Is.Null);
    }

    [Test]
    public void EmptyKeywordsAreSkipped()
    {
        Assert.That(ReadInformation(x => x.Keywords("one", null!, "", "  ", "two")).Keywords, Is.EqualTo("one, two"));
        Assert.That(ReadInformation(x => x.Keywords(null!, "")).Keywords, Is.Null);
        Assert.That(ReadInformation(x => x.Keywords(null!)).Keywords, Is.Null);
    }

    #endregion

    #region Rules

    [Test]
    public void LastCallIsUsed()
    {
        var information = ReadInformation(document =>
        {
            document.Title("First");
            document.Title("Second");
        });

        Assert.That(information.Title, Is.EqualTo("Second"));
    }

    [Test]
    public void MethodCanBeCalledAfterPage()
    {
        var pdf = Document
            .Create(document =>
            {
                document.Page(page => page.Content().Text("Content"));
                document.Title("After page");
            })
            .GeneratePdf();

        Assert.That(ReadInformation(pdf).Title, Is.EqualTo("After page"));
    }

    [Test]
    public void MethodCalledDuringGenerationIsRejected()
    {
        // The content of the Lazy element is created during generation, when the document is already composed.
        // At that moment, metadata and settings are already in use, so a change could be applied only partially.
        var document = Document.Create(document =>
        {
            document.Page(page => page.Content().Lazy(content =>
            {
                document.PDFUA_Conformance(PDFUA_Conformance.PDFUA_1);
                content.Text("Content");
            }));
        });

        var exception = Assert.Catch(() => document.GeneratePdf());
        var message = exception!.Message + exception.InnerException?.Message;
        Assert.That(message, Does.Contain("can be set only while the document is being composed"));
    }

    [Test]
    public void ValueSetInsideReplacesOnlyTheSameValueReturnedByGetMetadata()
    {
        var document = new SampleDocument { Configure = x => x.Title("Inside") };
        document.Metadata.Title = "Outside";
        document.Metadata.Author = "Outside author";

        var information = ReadInformation(document.GeneratePdf());

        Assert.That(information.Title, Is.EqualTo("Inside"));
        Assert.That(information.Author, Is.EqualTo("Outside author"));
    }

    [Test]
    public void ValueSetInsideReplacesOnlyTheSameValueProvidedWithObsoleteWithMetadata()
    {
#pragma warning disable CS0618 // the obsolete method keeps working
        var pdf = Document
            .Create(document =>
            {
                document.Title("Inside");
                document.Page(page => page.Content().Text("Content"));
            })
            .WithMetadata(new DocumentMetadata { Title = "Outside", Author = "Outside author" })
            .GeneratePdf();
#pragma warning restore CS0618

        var information = ReadInformation(pdf);

        Assert.That(information.Title, Is.EqualTo("Inside"));
        Assert.That(information.Author, Is.EqualTo("Outside author"));
    }

    [Test]
    public void ObsoleteWithSettingsKeepsWorking()
    {
#pragma warning disable CS0618
        var withObsoleteMethod = Document
            .Create(document => document.Page(page => page.Content().Text("Content")))
            .WithMetadata(new DocumentMetadata { CreationDate = DefaultDate, ModifiedDate = DefaultDate })
            .WithSettings(new DocumentSettings { CompressDocument = false })
            .GeneratePdf();
#pragma warning restore CS0618

        var withNewMethods = Document
            .Create(document =>
            {
                document.CreationDate(DefaultDate);
                document.ModifiedDate(DefaultDate);
                document.CompressDocument(false);

                document.Page(page => page.Content().Text("Content"));
            })
            .GeneratePdf();

        Assert.That(withNewMethods, Is.EqualTo(withObsoleteMethod));
    }

    [Test]
    public void ValuesCanBeSetByMethodSharedBetweenDocuments()
    {
        // replaces a DocumentMetadata object shared between documents
        static void CompanyDefaults(IDocumentContainer document)
        {
            document.Author("ACME");
            document.Creator("Reporting service");
        }

        var information = ReadInformation(document =>
        {
            CompanyDefaults(document);
            document.Title("Report");
        });

        Assert.That(information.Author, Is.EqualTo("ACME"));
        Assert.That(information.Creator, Is.EqualTo("Reporting service"));
        Assert.That(information.Title, Is.EqualTo("Report"));
    }

    [Test]
    public void DocumentComposedInsideAnotherOneCanHaveItsValuesReplaced()
    {
        var inner = Document.Create(document =>
        {
            document.Title("Inner");
            document.Author("Inner author");
            document.Page(page => page.Content().Text("Content"));
        });

        // a caller that must force a value on a document it did not write: the later call is used
        var outer = Document.Create(document =>
        {
            inner.Compose(document);
            document.Title("Outer");
        });

        var pdf = outer.GeneratePdf();
        var information = ReadInformation(pdf);

        Assert.That(information.Title, Is.EqualTo("Outer"));
        Assert.That(information.Author, Is.EqualTo("Inner author"));

        using var result = PdfDocument.Open(pdf);
        Assert.That(result.NumberOfPages, Is.EqualTo(1));
    }

    #endregion

    #region Content direction

    // two boxes placed in a row: the red one is first, so it is on the left in the left-to-right direction, and on the right otherwise
    private static void ComposeBoxes(PageDescriptor page)
    {
        page.Size(200, 100);

        page.Content().Row(row =>
        {
            row.FixedItem(50).Height(50).Background(Colors.Red.Medium);
            row.FixedItem(50).Height(50).Background(Colors.Blue.Medium);
        });
    }

    private static byte[][] GenerateImages(IDocument document) => document.GenerateImages().ToArray();
    private static byte[] GenerateImage(IDocument document) => GenerateImages(document).Single();

    private static byte[] LeftToRightImage => GenerateImage(Document.Create(document => document.Page(ComposeBoxes)));

    private static byte[] RightToLeftImage => GenerateImage(Document.Create(document => document.Page(page =>
    {
        ComposeBoxes(page);
        page.ContentDirectionFromRightToLeft();
    })));

    [Test]
    public void ContentDirectionOfDocumentAppliesToPagesWithoutTheirOwn()
    {
        Assert.That(RightToLeftImage, Is.Not.EqualTo(LeftToRightImage));

        var image = GenerateImage(Document.Create(document =>
        {
            document.ContentDirectionFromRightToLeft();
            document.Page(ComposeBoxes);
        }));

        Assert.That(image, Is.EqualTo(RightToLeftImage));
    }

    [Test]
    public void ContentDirectionOfPageTakesPrecedenceOverDocument()
    {
        var images = GenerateImages(Document.Create(document =>
        {
            document.ContentDirectionFromRightToLeft();

            document.Page(page =>
            {
                ComposeBoxes(page);
                page.ContentDirectionFromLeftToRight();
            });

            document.Page(ComposeBoxes);
        }));

        Assert.That(images[0], Is.EqualTo(LeftToRightImage));
        Assert.That(images[1], Is.EqualTo(RightToLeftImage));
    }

    [Test]
    public void LastContentDirectionIsUsed()
    {
        var image = GenerateImage(Document.Create(document =>
        {
            document.ContentDirectionFromRightToLeft();
            document.Page(ComposeBoxes);
            document.ContentDirectionFromLeftToRight();
        }));

        Assert.That(image, Is.EqualTo(LeftToRightImage));
    }

    [Test]
    public void ContentDirectionSetInsideReplacesTheOneReturnedByGetSettings()
    {
        var reference = new SampleDocument().GeneratePdf();

        var document = new SampleDocument { Configure = x => x.ContentDirectionFromLeftToRight() };
        document.Settings.ContentDirection = ContentDirection.RightToLeft;

        Assert.That(document.GeneratePdf(), Is.EqualTo(reference));
    }

    [Test]
    public void ContentDirectionOfDocumentAppliesToContentCreatedDuringGeneration()
    {
        var image = GenerateImage(Document.Create(document =>
        {
            document.ContentDirectionFromRightToLeft();

            document.Page(page =>
            {
                page.Size(200, 100);

                page.Content().Lazy(content => content.Row(row =>
                {
                    row.FixedItem(50).Height(50).Background(Colors.Red.Medium);
                    row.FixedItem(50).Height(50).Background(Colors.Blue.Medium);
                }));
            });
        }));

        Assert.That(image, Is.EqualTo(RightToLeftImage));
    }

    [Test]
    public void ContentDirectionOfDocumentAppliesToSvgAndCompanionPreview()
    {
        var withDocumentDirection = Document.Create(document =>
        {
            document.ContentDirectionFromRightToLeft();
            document.Page(ComposeBoxes);
        });

        var withPageDirection = Document.Create(document => document.Page(page =>
        {
            ComposeBoxes(page);
            page.ContentDirectionFromRightToLeft();
        }));

        Assert.That(withDocumentDirection.GenerateSvg(), Is.EqualTo(withPageDirection.GenerateSvg()));

        // the row takes the entire width of the 200-wide page, and its first item is placed at the right edge
        var location = TestDocument.GetCompanionLocation(withDocumentDirection, "Background");
        Assert.That(location.Left, Is.EqualTo(150));
        Assert.That(location.Right, Is.EqualTo(200));
    }

    [Test]
    public void DocumentKeepsItsContentDirectionWhenMerged()
    {
        var rightToLeft = Document.Create(document =>
        {
            document.ContentDirectionFromRightToLeft();
            document.Page(ComposeBoxes);
        });

        var leftToRight = Document.Create(document =>
        {
            document.ContentDirectionFromLeftToRight();
            document.Page(ComposeBoxes);
        });

        var notSpecified = Document.Create(document => document.Page(ComposeBoxes));

        // each document keeps the direction set inside
        var images = GenerateImages(Document.Merge(rightToLeft, leftToRight, notSpecified));

        Assert.That(images[0], Is.EqualTo(RightToLeftImage));
        Assert.That(images[1], Is.EqualTo(LeftToRightImage));
        Assert.That(images[2], Is.EqualTo(LeftToRightImage));

        // the direction of the merged document applies to the documents that do not set their own
        var mergedDocument = Document
            .Merge(rightToLeft, leftToRight, notSpecified)
            .WithSettings(new DocumentSettings { ContentDirection = ContentDirection.RightToLeft });

        images = GenerateImages(mergedDocument);

        Assert.That(images[0], Is.EqualTo(RightToLeftImage));
        Assert.That(images[1], Is.EqualTo(LeftToRightImage));
        Assert.That(images[2], Is.EqualTo(RightToLeftImage));
    }

    #endregion

    #region Objects provided by the user are not modified

    [Test]
    public void GenerationDoesNotModifyMetadataAndSettingsObjects()
    {
        var document = new SampleDocument
        {
            Configure = x =>
            {
                x.Title("Inside");
                x.Producer("Inside producer");
                x.CompressDocument(false);
                x.ImageRasterDpi(36);
            }
        };

        document.Metadata.Title = "Outside";
        document.Settings.ImageRasterDpi = 144;

        document.GeneratePdf();
        document.GenerateImages(new ImageGenerationSettings { RasterDpi = 18 });
        document.GenerateSvg();

        Assert.That(document.Metadata.Title, Is.EqualTo("Outside"));
        Assert.That(document.Metadata.Producer, Is.Null);
        Assert.That(document.Settings.CompressDocument, Is.True);
        Assert.That(document.Settings.ImageRasterDpi, Is.EqualTo(144));
    }

    [Test]
    public void GeneratingImagesDoesNotChangeDocumentGeneratedLater()
    {
        // before, the image resolution was written to the settings object of the document,
        // so a PDF generated afterwards had its images scaled down to that resolution
        var document = Document.Create(document => document.Page(page =>
        {
            page.Content().Image("Resources/photo.jpg");
        }));

        var before = document.GeneratePdf();
        document.GenerateImages(new ImageGenerationSettings { RasterDpi = 18 });
        var after = document.GeneratePdf();

        Assert.That(after, Is.EqualTo(before));
    }

    [Test, NonParallelizable] // changes the global license setting
    public void EvaluationModeDoesNotModifyMetadataObject()
    {
        var license = QuestPDF.Settings.License;

        try
        {
            QuestPDF.Settings.License = LicenseType.Evaluation;

            var document = new SampleDocument();
            var information = ReadInformation(document.GeneratePdf());

            Assert.That(information.Producer, Is.EqualTo("QuestPDF (Evaluation Mode)"));
            Assert.That(document.Metadata.Producer, Is.Null);
        }
        finally
        {
            QuestPDF.Settings.License = license;
        }
    }

    #endregion

    #region Composing

    [Test]
    public void DocumentIsComposedOncePerGeneration()
    {
        var counter = 0;

        var document = Document.Create(document =>
        {
            counter++;
            document.Title("Report");
            document.Page(page => page.Content().Text("Content"));
        });

        document.GeneratePdf();
        Assert.That(counter, Is.EqualTo(1));

        document.GenerateImages();
        Assert.That(counter, Is.EqualTo(2));

        document.GenerateSvg();
        Assert.That(counter, Is.EqualTo(3));

        Document.Merge(document, document).GeneratePdf();
        Assert.That(counter, Is.EqualTo(5));
    }

    [Test]
    public void GetMetadataAndGetSettingsAreCalledBeforeCompose()
    {
        var document = new SampleDocument();
        document.GeneratePdf();

        Assert.That(document.Calls, Is.EqualTo(new[] { "GetMetadata", "GetSettings", "Compose" }));
    }

    [Test]
    public void DefaultValuesAreUsedWhenGetMetadataAndGetSettingsReturnNull()
    {
        var document = new DocumentWithoutMetadataAndSettings();

        Assert.That(ReadInformation(document.GeneratePdf()).Title, Is.EqualTo("Inside"));
        Assert.That(document.GenerateImages().Count(), Is.EqualTo(1));
        Assert.That(document.GenerateSvg().Count, Is.EqualTo(1));
    }

    private sealed class DocumentWithoutMetadataAndSettings : IDocument
    {
        public DocumentMetadata GetMetadata() => null!;
        public DocumentSettings GetSettings() => null!;

        public void Compose(IDocumentContainer container)
        {
            container.Title("Inside");
            container.Page(page => page.Content().Text("Content"));
        }
    }

    #endregion

    #region Merged documents

    [Test]
    public void MergedDocumentUsesOnlyItsOwnMetadata()
    {
        var first = Document.Create(document =>
        {
            document.Title("First");
            document.Page(page => page.Content().Text("First"));
        });

        var second = Document.Create(document =>
        {
            document.Title("Second");
            document.Page(page => page.Content().Text("Second"));
        });

        var withoutMetadata = Document.Merge(first, second).GeneratePdf();
        Assert.That(ReadInformation(withoutMetadata).Title, Is.Null);

        using var result = PdfDocument.Open(withoutMetadata);
        Assert.That(result.NumberOfPages, Is.EqualTo(2));

        var withMetadata = Document
            .Merge(first, second)
            .WithMetadata(new DocumentMetadata { Title = "Merged" })
            .GeneratePdf();

        Assert.That(ReadInformation(withMetadata).Title, Is.EqualTo("Merged"));
    }

    [Test]
    public void MergedDocumentUsesOnlyItsOwnSettings()
    {
        Document CreatePart(bool compress) => Document.Create(document =>
        {
            document.CreationDate(DefaultDate);
            document.CompressDocument(compress);
            document.Page(page => page.Content().Text(string.Join(" ", Enumerable.Repeat("Content", 500))));
        });

        MergedDocument Merge(bool compressParts) => Document
            .Merge(CreatePart(compressParts), CreatePart(compressParts))
            .WithMetadata(new DocumentMetadata { CreationDate = DefaultDate, ModifiedDate = DefaultDate });

        var compressedParts = Merge(compressParts: true).GeneratePdf();
        var uncompressedParts = Merge(compressParts: false).GeneratePdf();
        Assert.That(uncompressedParts, Is.EqualTo(compressedParts));

        var uncompressedResult = Merge(compressParts: true)
            .WithSettings(new DocumentSettings { CompressDocument = false })
            .GeneratePdf();

        Assert.That(uncompressedResult.Length, Is.GreaterThan(compressedParts.Length));
    }

    [Test]
    public void OnlyTheMethodsOfTheDocumentClassAreObsolete()
    {
        Assert.That(IsObsolete(typeof(Document), nameof(Document.WithMetadata)), Is.True);
        Assert.That(IsObsolete(typeof(Document), nameof(Document.WithSettings)), Is.True);

        // a merged document has no handler, so these methods are the only way to configure it
        Assert.That(IsObsolete(typeof(MergedDocument), nameof(MergedDocument.WithMetadata)), Is.False);
        Assert.That(IsObsolete(typeof(MergedDocument), nameof(MergedDocument.WithSettings)), Is.False);

        static bool IsObsolete(Type type, string methodName)
        {
            return type.GetMethod(methodName)!.GetCustomAttribute<ObsoleteAttribute>() != null;
        }
    }

    #endregion

    #region Invalid arguments

    private sealed class CustomDocumentContainer : IDocumentContainer;

    [Test]
    public void CustomDocumentContainerIsRejectedWithClearMessage()
    {
        var container = new CustomDocumentContainer();

        var pageException = Assert.Throws<ArgumentException>(() => container.Page(_ => { }));
        Assert.That(pageException!.Message, Does.Contain("Custom implementations of the IDocumentContainer interface are not supported."));

        var titleException = Assert.Throws<ArgumentException>(() => container.Title("Report"));
        Assert.That(titleException!.Message, Does.Contain("Custom implementations of the IDocumentContainer interface are not supported."));
    }

    [Test]
    public void MissingDocumentContainerIsRejected()
    {
        IDocumentContainer container = null!;

        Assert.Throws<ArgumentNullException>(() => container.Page(_ => { }));
        Assert.Throws<ArgumentNullException>(() => container.Title("Report"));
    }

    [Test]
    public void MissingPageHandlerIsRejected()
    {
        var document = Document.Create(document => document.Page(null!));

        var exception = Assert.Throws<ArgumentNullException>(() => document.GeneratePdf());
        Assert.That(exception!.ParamName, Is.EqualTo("handler"));
    }

    #endregion

    #region Helpers

    /// <summary>
    /// A document implemented as a class. Its metadata and settings objects can be changed by the test (the values provided "from outside"),
    /// and the <see cref="Configure"/> handler is called inside the Compose method (the values set "inside").
    /// The dates are fixed, so two documents with the same configuration are identical byte by byte.
    /// </summary>
    private sealed class SampleDocument : IDocument
    {
        public DocumentMetadata Metadata { get; } = new()
        {
            // the PDF/UA conformance requires a title and a language
            Title = "Sample",
            Language = "en-US",
            
            CreationDate = DefaultDate, 
            ModifiedDate = DefaultDate
        };
        
        public DocumentSettings Settings { get; } = new();
        public Action<IDocumentContainer> Configure { get; init; } = _ => { };
        public List<string> Calls { get; } = [];

        public DocumentMetadata GetMetadata()
        {
            Calls.Add(nameof(GetMetadata));
            return Metadata;
        }

        public DocumentSettings GetSettings()
        {
            Calls.Add(nameof(GetSettings));
            return Settings;
        }

        public void Compose(IDocumentContainer container)
        {
            Calls.Add(nameof(Compose));
            Configure(container);

            container.Page(page =>
            {
                page.Margin(50);

                page.Content().Column(column =>
                {
                    column.Item().Text(string.Join(" ", Enumerable.Repeat("Content", 200)));
                    column.Item().Width(200).Image("Resources/photo.jpg");
                });
            });
        }
    }

    private static DocumentInformation ReadInformation(Action<IDocumentContainer> configure)
    {
        return ReadInformation(new SampleDocument { Configure = configure }.GeneratePdf());
    }

    private static DocumentInformation ReadInformation(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return document.Information;
    }

    #endregion
}
