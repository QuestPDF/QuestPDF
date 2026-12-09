using System;
using System.Linq;
using QuestPDF.Companion;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using DocumentHierarchyElement = QuestPDF.Companion.CompanionCommands.UpdateDocumentStructure.DocumentHierarchyElement;
using PageLocation = QuestPDF.Companion.CompanionCommands.UpdateDocumentStructure.PageLocation;

namespace QuestPDF.UnitTests;

/// <summary>
/// Generates small documents in tests and reads back facts about them.
/// </summary>
internal static class TestDocument
{
    /// <summary>
    /// Generates a single-page PDF with the given content and returns its size in bytes.
    /// </summary>
    public static int GetPdfSize(Action<IContainer> content)
    {
        return Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Content().Compose(content);
                });
            })
            .GeneratePdf()
            .Length;
    }

    /// <summary>
    /// Returns where the Companion app shows the first element of the given type.
    /// The element must be drawn exactly once.
    /// </summary>
    public static PageLocation GetCompanionLocation(IDocument document, string elementType)
    {
        using var snapshot = DocumentGenerator.GenerateCompanionContent(document);

        var element = FindElement(snapshot.Hierarchy, elementType)
            ?? throw new InvalidOperationException($"The document structure has no '{elementType}' element.");

        return element.PageLocations.Single();
    }

    private static DocumentHierarchyElement? FindElement(DocumentHierarchyElement element, string elementType)
    {
        if (element.ElementType == elementType)
            return element;

        return element.Children.Select(x => FindElement(x, elementType)).FirstOrDefault(x => x != null);
    }
}
