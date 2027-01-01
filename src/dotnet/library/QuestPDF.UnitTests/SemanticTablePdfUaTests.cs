using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

/// <summary>
/// Regression tests for https://github.com/QuestPDF/QuestPDF/issues/1511
///
/// A semantic table cell that draws nothing must still emit a TD (or TH) structure element.
/// Otherwise PDF/UA-1 clause 7.2 tests 42 and 43 fail because table rows have unequal column counts.
/// </summary>
public class SemanticTablePdfUaTests
{
    [Test]
    public void BlankBodyCellEmitsTd()
    {
        var pdf = GenerateTable(table =>
        {
            table.Columns(columns =>
            {
                columns.Flex();
                columns.Flex();
            });

            table.Cell().Text("a");
            table.Cell().Text("b");
            table.Cell().Text("c");
            table.Cell().Text("");
        });

        AssertRowCellCounts(pdf, expectedRows: 2, expectedCellsPerRow: 2, cellType: "/TD");
    }

    [Test]
    public void EmptyBodyCellEmitsTd()
    {
        var pdf = GenerateTable(table =>
        {
            table.Columns(columns =>
            {
                columns.Flex();
                columns.Flex();
            });

            table.Cell().Text("a");
            table.Cell().Text("b");
            table.Cell().Text("c");
            table.Cell();
        });

        AssertRowCellCounts(pdf, expectedRows: 2, expectedCellsPerRow: 2, cellType: "/TD");
    }

    [Test]
    public void WhitespaceBodyCellEmitsTd()
    {
        var pdf = GenerateTable(table =>
        {
            table.Columns(columns =>
            {
                columns.Flex();
                columns.Flex();
            });

            table.Cell().Text("a");
            table.Cell().Text("b");
            table.Cell().Text("c");
            table.Cell().Text(" ");
        });

        AssertRowCellCounts(pdf, expectedRows: 2, expectedCellsPerRow: 2, cellType: "/TD");
    }

    [Test]
    public void EmptyHeaderCellEmitsTh()
    {
        var pdf = GenerateTable(table =>
        {
            table.Columns(columns =>
            {
                columns.Flex();
                columns.Flex();
            });

            table.Header(header =>
            {
                header.Cell().Text("Name");
                header.Cell();
            });

            table.Cell().Text("Ada");
            table.Cell().Text("Lovelace");
        });

        using var inspector = PdfInspector.Load(pdf);
        var rows = CollectRows(inspector);

        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(CountChildrenOfType(inspector, rows[0], "/TH"), Is.EqualTo(2));
        Assert.That(CountChildrenOfType(inspector, rows[1], "/TD"), Is.EqualTo(2));
    }

    private static byte[] GenerateTable(Action<TableDescriptor> configure)
    {
        return Document
            .Create(document => document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.Content().SemanticTable().Table(configure);
            }))
            .WithSettings(new DocumentSettings
            {
                PDFUA_Conformance = PDFUA_Conformance.PDFUA_1
            })
            .GeneratePdf();
    }

    private static void AssertRowCellCounts(byte[] pdf, int expectedRows, int expectedCellsPerRow, string cellType)
    {
        using var inspector = PdfInspector.Load(pdf);
        var rows = CollectRows(inspector);

        Assert.That(rows, Has.Count.EqualTo(expectedRows));

        foreach (var row in rows)
            Assert.That(CountChildrenOfType(inspector, row, cellType), Is.EqualTo(expectedCellsPerRow));

        var totalCells = rows.Sum(row => CountChildrenOfType(inspector, row, cellType));
        Assert.That(totalCells, Is.EqualTo(expectedRows * expectedCellsPerRow));
    }

    private static List<JsonElement> CollectRows(PdfInspector inspector)
    {
        var catalog = inspector.Resolve(inspector.Trailer.GetProperty("/Root"));
        var structTreeRoot = inspector.Resolve(catalog.GetProperty("/StructTreeRoot"));
        var rows = new List<JsonElement>();
        CollectRows(inspector, structTreeRoot, rows);
        return rows;
    }

    private static void CollectRows(PdfInspector inspector, JsonElement node, List<JsonElement> rows)
    {
        node = UnwrapStructureNode(inspector, node);

        if (node.ValueKind != JsonValueKind.Object)
            return;

        if (node.TryGetProperty("/S", out var type) && type.GetString() == "/TR")
            rows.Add(node);

        if (!node.TryGetProperty("/K", out var kids))
            return;

        foreach (var kid in EnumerateKids(kids))
            CollectRows(inspector, kid, rows);
    }

    private static int CountChildrenOfType(PdfInspector inspector, JsonElement node, string type)
    {
        if (!node.TryGetProperty("/K", out var kids))
            return 0;

        var count = 0;

        foreach (var kid in EnumerateKids(kids))
        {
            var child = UnwrapStructureNode(inspector, kid);

            if (child.ValueKind == JsonValueKind.Object &&
                child.TryGetProperty("/S", out var childType) &&
                childType.GetString() == type)
            {
                count++;
            }
        }

        return count;
    }

    private static JsonElement UnwrapStructureNode(PdfInspector inspector, JsonElement node)
    {
        node = inspector.Resolve(node);

        // stream objects are represented as { "dict": ..., "data": ... }
        if (node.ValueKind == JsonValueKind.Object && node.TryGetProperty("dict", out var dictionary))
            return dictionary;

        return node;
    }

    private static IEnumerable<JsonElement> EnumerateKids(JsonElement kids)
    {
        if (kids.ValueKind == JsonValueKind.Array)
        {
            foreach (var kid in kids.EnumerateArray())
                yield return kid;
        }
        else
        {
            yield return kids;
        }
    }
}
