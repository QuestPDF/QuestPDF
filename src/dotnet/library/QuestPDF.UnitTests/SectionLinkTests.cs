using System;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

/// <summary>
/// Links that point to a section, for example in a table of contents.
/// </summary>
public class SectionLinkTests
{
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

    private static readonly (string Name, Action<IContainer, string> Append)[] Links =
    [
        // static content, which is normally drawn once and then taken from the cache
        ("Element", (container, section) => container.SectionLink(section).Text("link")),
        ("Text", (container, section) => container.Text(text => text.SectionLink("link", section))),

        // content with a page number is never cached
        ("ElementWithPageNumber", (container, section) => container.SectionLink(section).Text(text => text.CurrentPageNumber())),
        ("TextWithPageNumber", (container, section) => container.Text(text =>
        {
            text.CurrentPageNumber();
            text.SectionLink("link", section);
        })),

        // content created while the document is being drawn
        ("ElementInsideText", (container, section) => container.Text(text => text.Element().SectionLink(section).Text("link"))),
        ("ElementInsideMultiColumn", (container, section) => container.MultiColumn(columns => columns.Content().SectionLink(section).Text("link"))),
        ("ElementInsideLazy", (container, section) => container.Lazy(x => x.SectionLink(section).Text("link"))),
        ("ElementInsideDynamic", (container, section) => container.Dynamic(new DynamicContent((_, x) => x.SectionLink(section).Text("link"))))
    ];

    public static string[] LinkNames => Links.Select(x => x.Name).ToArray();

    private static Action<IContainer, string> GetLink(string name) => Links.Single(x => x.Name == name).Append;

    #region Existing Sections

    [TestCaseSource(nameof(LinkNames))]
    public void LinkCanPointToSectionPlacedLaterInDocument(string linkName)
    {
        var document = CreateDocument(column =>
        {
            GetLink(linkName)(column.Item(), "chapter");
            column.Item().PageBreak();
            column.Item().Section("chapter").Text("Chapter");
        });

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    [Test]
    public void LinkThatIsNotPartOfFinalDocumentIsNotReported()
    {
        // during the initial rendering phase, every page seems to have a following one
        var document = CreateDocument(column =>
        {
            column.Item().Section("page-1").Dynamic(new DynamicContent((context, container) =>
            {
                if (context.PageNumber < context.TotalPages)
                    container.SectionLink($"page-{context.PageNumber + 1}").Text("Next page");
            }));
        });

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    [Test]
    public void LinkInsideMultiColumnThatIsNotPartOfFinalDocumentIsNotReported()
    {
        // the MultiColumn element draws its content on a canvas of its own
        var document = CreateDocument(column =>
        {
            column.Item().MultiColumn(columns => columns.Content().Dynamic(new DynamicContent((context, container) =>
            {
                if (context.PageNumber < context.TotalPages)
                    container.SectionLink("missing").Text("Next page");
            })));
        });

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    [Test]
    public void ConditionalLinkThatIsNotPartOfFinalDocumentIsNotReported()
    {
        // the total number of pages is not known during the initial rendering phase, so the condition is met only then
        var document = CreateDocument(column =>
        {
            column.Item()
                .ShowIf(x => x.PageNumber != x.TotalPages)
                .SectionLink("missing")
                .Text(text => text.CurrentPageNumber()); // content with a page number is never cached
        });

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    [Test]
    public void LinkWithoutContentIsNotReported()
    {
        var document = CreateDocument(column =>
        {
            column.Item().Text("Content");
            column.Item().SectionLink("missing").ShowIf(false).Text("link");
            column.Item().SectionLink("missing").Text("");
            column.Item().Text(text =>
            {
                text.Span("text");
                text.SectionLink("", "missing");
            });
        });

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    #endregion

    #region Missing Sections

    [TestCaseSource(nameof(LinkNames))]
    public void LinkToMissingSectionIsReported(string linkName)
    {
        var document = CreateDocument(column =>
        {
            column.Item().Section("introduction").Text("Introduction");
            column.Item().Section("summary").Text("Summary");

            // the name is misspelled (static content must not skip this check because of caching)
            GetLink(linkName)(column.Item(), "sumary");
        });

        var exception = Assert.Throws<DocumentDrawingException>(() => document.GeneratePdf());

        Assert.That(exception.Message, Is.EqualTo(
            "A link created with the SectionLink method refers to the section 'sumary', but the document does not contain a section with this name. " +
            "Sections available in the document: 'introduction', 'summary'. " +
            "Please check the spelling (section names are case-sensitive) and make sure that the content marked with the Section method is placed in the document."));
    }

    [Test]
    public void LinkToMissingSectionIsReportedForEveryOutputFormat()
    {
        var document = CreateDocument(column => column.Item().SectionLink("missing").Text("link"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => document.GeneratePdf(), Throws.TypeOf<DocumentDrawingException>());
            Assert.That(() => document.GenerateImages().ToList(), Throws.TypeOf<DocumentDrawingException>());
            Assert.That(() => document.GenerateSvg(), Throws.TypeOf<DocumentDrawingException>());
        }
    }

    #endregion

    #region Sections That Appear Only In Final Rendering Phase

    private static Document CreateDocumentWithSectionOnLastPage(Action<IContainer> contentOfFirstPage)
    {
        return CreateDocument(column =>
        {
            contentOfFirstPage(column.Item());
            column.Item().PageBreak();

            // the total number of pages is known only in the final rendering phase
            column.Item().Dynamic(new DynamicContent((context, container) =>
            {
                if (context.PageNumber == context.TotalPages)
                    container.Section("last-page").Text("Last page");
            }));
        });
    }

    [Test]
    public void LinkCanPointToSectionThatAppearsOnlyInFinalRenderingPhase()
    {
        // links are compared with sections once the entire document is drawn
        var document = CreateDocumentWithSectionOnLastPage(container => container.SectionLink("last-page").Text("link"));

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    [Test]
    public void PageNumberCannotReferToSectionThatAppearsOnlyInFinalRenderingPhase()
    {
        // unlike a link, a page number needs the section at the moment it is drawn
        var document = CreateDocumentWithSectionOnLastPage(container => container.Text(text => text.BeginPageNumberOfSection("last-page")));

        var exception = Assert.Throws<DocumentDrawingException>(() => document.GeneratePdf());
        Assert.That(exception.Message, Does.Contain("refers to the section 'last-page', but the document does not contain a section with this name."));
    }

    #endregion

    #region Merged Documents

    private static MergedDocument Merge(bool useContinuousPageNumbers, params Document[] documents)
    {
        var mergedDocument = Document.Merge(documents);

        return useContinuousPageNumbers
            ? mergedDocument.UseContinuousPageNumbers()
            : mergedDocument.UseOriginalPageNumbers();
    }

    [Test]
    public void EachMergedDocumentLinksToItsOwnSections([Values] bool useContinuousPageNumbers)
    {
        Document CreatePart(string section) => CreateDocument(column =>
        {
            column.Item().SectionLink(section).Text("link");
            column.Item().Section(section).Text("Section");
        });

        var document = Merge(useContinuousPageNumbers, CreatePart("first"), CreatePart("second"));

        Assert.That(() => document.GeneratePdf(), Throws.Nothing);
    }

    [Test]
    public void LinkToSectionOfAnotherMergedDocumentIsReported([Values] bool useContinuousPageNumbers)
    {
        var document = Merge(
            useContinuousPageNumbers,
            CreateDocument(column => column.Item().Section("first").Text("Section")),
            CreateDocument(column => column.Item().SectionLink("first").Text("link")));

        var exception = Assert.Throws<DocumentDrawingException>(() => document.GeneratePdf());

        Assert.That(exception.Message, Does.StartWith("A link created with the SectionLink method refers to the section 'first', but"));
        Assert.That(exception.Message, Does.Contain("The document does not contain any sections."));
    }

    #endregion

    private sealed class DynamicContent(Action<DynamicContext, IContainer> content) : IDynamicComponent
    {
        public DynamicComponentComposeResult Compose(DynamicContext context)
        {
            return new DynamicComponentComposeResult
            {
                Content = context.CreateElement(container => content(context, container)),
                HasMoreContent = false
            };
        }
    }
}
