using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;

namespace QuestPDF.UnitTests;

/// <summary>
/// Page numbers that refer to a section, for example in a table of contents.
/// </summary>
public class SectionPageNumberTests
{
    private const string MissingSectionAdvice = "Please check the spelling (section names are case-sensitive) and make sure that the content marked with the Section method is placed in the document.";
    
    private static string[] GenerateAndReadPages(Action<ColumnDescriptor> content)
    {
        var pdf = CreateDocument(content).GeneratePdf();

        using var document = PdfDocument.Open(pdf);
        return document.GetPages().Select(x => x.Text).ToArray();
    }

    private static Document CreateDocument(Action<ColumnDescriptor> content)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(300, 200);
                page.Content().Column(content);
            });
        });
    }

    #region Existing Sections

    [Test]
    public void PageNumbersReferToSectionPlacedLaterInDocument()
    {
        var pages = GenerateAndReadPages(column =>
        {
            // the table of contents is placed before the chapter it refers to
            column.Item().Text(text =>
            {
                text.Span("begin=");
                text.BeginPageNumberOfSection("chapter");
                text.Span(";end=");
                text.EndPageNumberOfSection("chapter");
                text.Span(";total=");
                text.TotalPagesWithinSection("chapter");
            });

            column.Item().PageBreak();

            column.Item().Section("chapter").Column(chapter =>
            {
                foreach (var _ in Enumerable.Range(0, 3))
                {
                    chapter.Item().Height(200).Text(text =>
                    {
                        text.Span("within=");
                        text.PageNumberWithinSection("chapter");
                    });
                }
            });
        });

        Assert.That(pages, Is.EqualTo(new[] { "begin=2;end=4;total=3", "within=1", "within=2", "within=3" }));
    }

    [Test]
    public void SectionWithoutContentCanBeReferredTo()
    {
        var pages = GenerateAndReadPages(column =>
        {
            column.Item().Text(text =>
            {
                text.Span("begin=");
                text.BeginPageNumberOfSection("empty");
            });
            
            column.Item().Section("empty");
        });

        Assert.That(pages, Is.EqualTo(new[] { "begin=1" }));
    }

    [Test]
    public void EachMergedDocumentRefersToItsOwnSections()
    {
        Document CreatePart() => CreateDocument(column =>
        {
            column.Item().PageBreak();
            
            column.Item().Section("content").Text(text =>
            {
                text.Span("begin=");
                text.BeginPageNumberOfSection("content");
            });
        });

        var pdf = Document
            .Merge(CreatePart(), CreatePart())
            .UseContinuousPageNumbers()
            .GeneratePdf();

        using var document = PdfDocument.Open(pdf);
        var pages = document.GetPages().Select(x => x.Text).ToArray();
        
        Assert.That(pages, Is.EqualTo(new[] { "", "begin=2", "", "begin=4" }));
    }

    #endregion

    #region Missing Sections

    private static readonly (string Name, Func<TextDescriptor, string, TextPageNumberDescriptor> Append)[] SectionPageNumbers =
    {
        (nameof(TextDescriptor.BeginPageNumberOfSection), (text, section) => text.BeginPageNumberOfSection(section)),
        (nameof(TextDescriptor.EndPageNumberOfSection), (text, section) => text.EndPageNumberOfSection(section)),
        (nameof(TextDescriptor.PageNumberWithinSection), (text, section) => text.PageNumberWithinSection(section)),
        (nameof(TextDescriptor.TotalPagesWithinSection), (text, section) => text.TotalPagesWithinSection(section))
    };

    public static string[] SectionPageNumberNames => SectionPageNumbers.Select(x => x.Name).ToArray();
    
    [TestCaseSource(nameof(SectionPageNumberNames))]
    public void PageNumberOfMissingSectionIsReported(string methodName)
    {
        var appendPageNumber = SectionPageNumbers.Single(x => x.Name == methodName).Append;
        
        var exception = Assert.Throws<DocumentDrawingException>(() =>
        {
            CreateDocument(column =>
            {
                column.Item().Text(text => appendPageNumber(text, "chapter"));
            })
            .GeneratePdf();
        });

        Assert.That(exception.Message, Is.EqualTo(
            "A page number in the text refers to the section 'chapter', but the document does not contain a section with this name. " +
            "The document does not contain any sections. " +
            MissingSectionAdvice));
    }

    [Test]
    public void MissingSectionReportListsSectionsAvailableInDocument()
    {
        var exception = Assert.Throws<DocumentDrawingException>(() =>
        {
            CreateDocument(column =>
            {
                column.Item().Section("introduction").Text("Introduction");
                column.Item().Section("summary").Text("Summary");

                // the name is misspelled
                column.Item().Text(text => text.BeginPageNumberOfSection("sumary"));
            })
            .GeneratePdf();
        });

        Assert.That(exception.Message, Is.EqualTo(
            "A page number in the text refers to the section 'sumary', but the document does not contain a section with this name. " +
            "Sections available in the document: 'introduction', 'summary'. " +
            MissingSectionAdvice));
    }

    [Test]
    public void MissingSectionReportListsAtMostTwentySections()
    {
        var exception = Assert.Throws<DocumentDrawingException>(() =>
        {
            CreateDocument(column =>
            {
                foreach (var i in Enumerable.Range(1, 25))
                    column.Item().Section($"s{i}");

                column.Item().Text(text => text.BeginPageNumberOfSection("missing"));
            })
            .GeneratePdf();
        });

        Assert.That(exception.Message, Does.Contain("'s19', 's20' and 5 more. "));
        Assert.That(exception.Message, Does.Not.Contain("'s21'"));
    }

    [Test]
    public void SectionNamesAreCaseSensitive()
    {
        Assert.Throws<DocumentDrawingException>(() =>
        {
            CreateDocument(column =>
            {
                column.Item().Section("Chapter").Text("Chapter");
                column.Item().Text(text => text.BeginPageNumberOfSection("chapter"));
            })
            .GeneratePdf();
        });
    }

    #endregion
}
