using System;
using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

/// <summary>
/// Detailed layout errors list the methods that lead to the problematic content.
/// They should point only to the code of the library user, never to the code of the library.
/// </summary>
public class LayoutErrorSourceLocationTests
{
    private static readonly (string Name, Action<IContainer> Compose)[] ContentThatDoesNotFit =
    [
        ("Page", container => container.Width(500).Height(10)),
        ("Placeholder", container => container.Width(20).Height(20).Placeholder()),
        ("PlaceholderWithText", container => container.Width(20).Height(20).Placeholder("Long text that does not fit")),
        ("MultiColumn", container => container.MultiColumn(column => column.Content().Width(500).Text("Too wide"))),
        ("MultiColumnWithBalancedHeight", container => container.MultiColumn(column =>
        {
            column.BalanceHeight();
            column.Content().Width(500).Text("Too wide");
        }))
    ];

    private static TestCaseData[] ContentThatDoesNotFitCases => Array.ConvertAll(ContentThatDoesNotFit, x => new TestCaseData(x.Compose).SetArgDisplayNames(x.Name));

    [TestCaseSource(nameof(ContentThatDoesNotFitCases))]
    public void LibraryCodeIsNotListed(Action<IContainer> content)
    {
        var message = GetLayoutError(content);

        Assert.That(message, Does.Contain("The layout issue is likely present in the following part of the document"));
        Assert.That(message, Does.Not.Contain("Source path"));
    }

    [TestCaseSource(nameof(ContentThatDoesNotFitCases))]
    public void UserCodeIsListed(Action<IContainer> content)
    {
        var message = GetLayoutError(container => container.Compose(content));

        Assert.That(message, Does.Contain("-> In method:   content"));
        Assert.That(message, Does.Contain($"{nameof(LayoutErrorSourceLocationTests)}.cs"));
        Assert.That(message.Split("Source path"), Has.Length.EqualTo(2));
    }

    private static string GetLayoutError(Action<IContainer> content)
    {
        var enableDetailedLayoutErrors = Settings.EnableDetailedLayoutErrors;

        try
        {
            Settings.EnableDetailedLayoutErrors = true;

            var document = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(200, 200);
                    content(page.Content());
                });
            });

            return Assert.Throws<DocumentLayoutException>(() => document.GeneratePdf())!.Message;
        }
        finally
        {
            Settings.EnableDetailedLayoutErrors = enableDetailedLayoutErrors;
        }
    }
}
