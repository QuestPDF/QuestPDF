using NUnit.Framework;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class PageLayoutErrorTests
{
    /// <summary>
    /// Detailed layout errors list the methods that lead to the problematic content.
    /// The page itself must not add any method of the library to this list.
    /// </summary>
    [Test]
    public void LibraryCodeIsNotListedInLayoutError([Values] bool pageHasContentDirection)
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

                    if (pageHasContentDirection)
                        page.ContentDirectionFromRightToLeft();

                    page.Content().Width(500).Text("Too wide");
                });
            });

            var message = Assert.Throws<DocumentLayoutException>(() => document.GeneratePdf())!.Message;

            Assert.That(message, Does.Contain("The layout issue is likely present in the following part of the document"));
            Assert.That(message, Does.Not.Contain("Source path"));
        }
        finally
        {
            Settings.EnableDetailedLayoutErrors = enableDetailedLayoutErrors;
        }
    }
}
