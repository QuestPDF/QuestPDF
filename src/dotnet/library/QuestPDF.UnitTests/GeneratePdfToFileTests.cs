using System;
using System.IO;
using NUnit.Framework;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;

namespace QuestPDF.UnitTests;

public class GeneratePdfToFileTests
{
    private const string ExistingContent = "existing content";

    private string OutputDirectory { get; set; }
    private string FilePath => Path.Combine(OutputDirectory, "document.pdf");

    [SetUp]
    public void CreateOutputDirectory()
    {
        OutputDirectory = Path.Combine(Path.GetTempPath(), $"questpdf-generate-pdf-{Guid.NewGuid():N}");
        Directory.CreateDirectory(OutputDirectory);
    }

    [TearDown]
    public void DeleteOutputDirectory()
    {
        Directory.Delete(OutputDirectory, recursive: true);
    }

    private static Document CreateDocument(Action<IContainer> content)
    {
        return Document.Create(document => document.Page(page => page.Content().Compose(content)));
    }

    private static Document ValidDocument => CreateDocument(container => container.Text("new content"));

    private static void AssertThatFileContainsNewDocument(string filePath)
    {
        using var document = PdfDocument.Open(File.ReadAllBytes(filePath));
        Assert.That(document.GetPage(1).Text, Is.EqualTo("new content"));
    }

    [Test]
    public void NewFileIsCreated()
    {
        ValidDocument.GeneratePdf(FilePath);

        AssertThatFileContainsNewDocument(FilePath);
        Assert.That(Directory.GetFileSystemEntries(OutputDirectory), Is.EqualTo(new[] { FilePath }));
    }

    [Test]
    public void ExistingFileIsReplaced()
    {
        // longer than the new document, so any remains of the previous content would be visible
        File.WriteAllBytes(FilePath, new byte[1_000_000]);

        ValidDocument.GeneratePdf(FilePath);

        AssertThatFileContainsNewDocument(FilePath);
        Assert.That(new FileInfo(FilePath).Length, Is.LessThan(1_000_000));
        Assert.That(Directory.GetFileSystemEntries(OutputDirectory), Is.EqualTo(new[] { FilePath }));
    }

    private static readonly Document[] FailingDocuments =
    [
        // fails before anything is written
        CreateDocument(_ => throw new InvalidOperationException("Composing failed.")),

        // fails when the first pages are already written
        CreateDocument(container => container.Column(column =>
        {
            for (var i = 0; i < 10; i++)
                column.Item().Height(500).Text("page");

            column.Item().Text(text => text.BeginPageNumberOfSection("missing"));
        }))
    ];

    [Test]
    public void FailedGenerationKeepsExistingFile([Values(0, 1)] int documentIndex)
    {
        File.WriteAllText(FilePath, ExistingContent);

        Assert.Catch(() => FailingDocuments[documentIndex].GeneratePdf(FilePath));

        Assert.That(File.ReadAllText(FilePath), Is.EqualTo(ExistingContent));
        Assert.That(Directory.GetFileSystemEntries(OutputDirectory), Is.EqualTo(new[] { FilePath }));
    }

    [Test]
    public void FailedGenerationDoesNotCreateNewFile([Values(0, 1)] int documentIndex)
    {
        Assert.Catch(() => FailingDocuments[documentIndex].GeneratePdf(FilePath));

        Assert.That(Directory.GetFileSystemEntries(OutputDirectory), Is.Empty);
    }

    [Test]
    public void DocumentCanReadTheFileItReplaces()
    {
        File.WriteAllText(FilePath, "new content");

        CreateDocument(container => container.Text(File.ReadAllText(FilePath))).GeneratePdf(FilePath);

        AssertThatFileContainsNewDocument(FilePath);
    }

    [Test]
    public void LongFileNameIsSupported()
    {
        // file systems limit a file name to 255 characters
        var filePath = Path.Combine(OutputDirectory, new string('a', 246) + ".pdf");

        ValidDocument.GeneratePdf(filePath);

        AssertThatFileContainsNewDocument(filePath);
    }

    [Test]
    public void MissingDirectoryIsReported()
    {
        var filePath = Path.Combine(OutputDirectory, "missing", "document.pdf");

        var exception = Assert.Throws<DirectoryNotFoundException>(() => ValidDocument.GeneratePdf(filePath));
        Assert.That(exception.Message, Does.Contain(filePath));
    }

    [Test]
    public void PathOfDirectoryIsRejected()
    {
        var directoryPath = Path.Combine(OutputDirectory, "directory");
        Directory.CreateDirectory(directoryPath);

        Assert.Catch<SystemException>(() => ValidDocument.GeneratePdf(directoryPath));
        Assert.That(Directory.GetFileSystemEntries(OutputDirectory), Is.EqualTo(new[] { directoryPath }));
    }

    [Test]
    public void ReadOnlyDirectoryIsReportedWithOutputPath()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Ignore("A read-only directory still accepts new files on Windows, and from a privileged process such as root in a container.");
            return;
        }

        File.SetUnixFileMode(OutputDirectory, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        try
        {
            // the message contains the path passed to the method, and not the path of the temporary file
            var exception = Assert.Throws<UnauthorizedAccessException>(() => ValidDocument.GeneratePdf(FilePath));
            Assert.That(exception.Message, Does.Contain(FilePath));
            Assert.That(exception.InnerException, Is.Not.Null);
        }
        finally
        {
            // otherwise the directory could not be deleted
            File.SetUnixFileMode(OutputDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
