using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using QuestPDF.Drawing;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests;

public class DocumentGenerationFailureTests
{
    [TestCase(0, TestName = "ExceptionThrownByOutputStreamIsPropagated(AtFirstWrite)")]
    [TestCase(20_000, TestName = "ExceptionThrownByOutputStreamIsPropagated(DuringGeneration)")]
    public void ExceptionThrownByOutputStreamIsPropagated(int failAfterBytes)
    {
        var document = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Content().Column(column =>
                {
                    column.Spacing(50);
                    
                    foreach (var _ in Enumerable.Range(0, 1_000))
                        column.Item().Width(10).Height(10).Background(Placeholders.BackgroundColor());
                });
            });
        });
        
        var exception = Assert.Throws<IOException>(() => document.GeneratePdf(new FailingStream(failAfterBytes)));
        Assert.That(exception.Message, Is.EqualTo(FailingStream.ErrorMessage));
    }

    private sealed class FailingStream(int failAfterBytes) : Stream
    {
        public const string ErrorMessage = "[QuestPDF] Stream writing failed.";

        private long WrittenBytes { get; set; }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (WrittenBytes + count > failAfterBytes)
                throw new IOException(ErrorMessage);

            WrittenBytes += count;
        }

        public override void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => WrittenBytes;
        public override long Position { get => WrittenBytes; set => throw new NotSupportedException(); }

        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }

    #region Releasing content

    // Content that holds resources, such as images, must be released also when the generation fails.
    // Otherwise, the resources stay in memory until the garbage collector runs.

    [Test]
    public void MergedDocumentReleasesItsDocumentsWhenAnotherOneFails()
    {
        var content = new DisposableContent();

        var composed = Document.Create(document => document.Page(page => page.Content().Element(content)));
        var failing = Document.Create(_ => throw new InvalidOperationException());

        Assert.Throws<InvalidOperationException>(() => Document.Merge(composed, failing).GeneratePdf());

        Assert.That(content.IsDisposed, Is.True);
    }

    [Test]
    public void DocumentRejectedForMissingPdfUaTitleReleasesItsContent()
    {
        // the document is composed before its title and language are known, so its content already exists when it is rejected
        var background = new DisposableContent();
        var content = new DisposableContent();

        var document = Document.Create(document =>
        {
            document.PDFUA_Conformance(PDFUA_Conformance.PDFUA_1);

            document.Page(page =>
            {
                page.Background().Element(background);
                page.Content().Element(content);
            });
        });

        Assert.Throws<DocumentComposeException>(() => document.GeneratePdf());

        Assert.That(background.IsDisposed, Is.True);
        Assert.That(content.IsDisposed, Is.True);
    }

    private sealed class DisposableContent : Element, IDisposable
    {
        public bool IsDisposed { get; private set; }

        internal override SpacePlan Measure(Size availableSpace) => SpacePlan.FullRender(0, 0);

        internal override void Draw(Size availableSpace)
        {
        }

        public void Dispose() => IsDisposed = true;
    }

    #endregion
}
