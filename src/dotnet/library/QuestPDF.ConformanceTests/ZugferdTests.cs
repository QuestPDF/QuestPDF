using QuestPDF.ConformanceTests.TestEngine;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.ConformanceTests;

internal class ZugferdTests
{
    [TestCase(PDFA_Conformance.PDFA_3B, PDFUA_Conformance.None)]
    [TestCase(PDFA_Conformance.PDFA_3B, PDFUA_Conformance.PDFUA_1)]
    [TestCase(PDFA_Conformance.PDFA_3A, PDFUA_Conformance.PDFUA_1)]
    public void ZugferdValidation_WithMustang(PDFA_Conformance pdfaConformance, PDFUA_Conformance pdfuaConformance)
    {
        var guid = Guid.NewGuid();
        var invoicePath = Path.Combine(Path.GetTempPath(), $"{guid}.pdf");

        Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Margin(60);

                    page.Content()
                        .Text("Conformance Test: ZUGFeRD")
                        .FontSize(24)
                        .FontColor(Colors.Blue.Darken2)
                        .Bold();
                });
            })
            .WithMetadata(new DocumentMetadata
            {
                Title = "Conformance Test: ZUGFeRD",
                Author = "SampleCompany",
                Subject = "ZUGFeRD Test Document",
                Language = "en-US"
            })
            .WithSettings(new DocumentSettings
            {
                PDFA_Conformance = pdfaConformance,
                PDFUA_Conformance = pdfuaConformance
            })
            .GeneratePdf(invoicePath);
        
        VeraPdfConformanceTestRunner.TestConformance(invoicePath);
        
        var zugferdInvoicePath = Path.Combine(Path.GetTempPath(), $"zugferd-{guid}.pdf");

        var facturPath = Path.Combine("Resources", "zugferd-factur-x.xml");
        var metadataPath = Path.Combine("Resources", "zugferd-xmp-metadata.xml");

        DocumentOperation
            .LoadFile(invoicePath)
            .AddAttachment(new DocumentOperation.DocumentAttachment
            {
                Key = "factur-zugferd",
                FilePath = facturPath,
                AttachmentName = "factur-x.xml",
                MimeType = "text/xml",
                Description = "Factur-X Invoice",
                Relationship = DocumentOperation.DocumentAttachmentRelationship.Source,
                CreationDate = DateTime.UtcNow,
                ModificationDate = DateTime.UtcNow
            })
            .ExtendMetadata(File.ReadAllText(metadataPath))
            .Save(zugferdInvoicePath);
        
        VeraPdfConformanceTestRunner.TestConformance(zugferdInvoicePath);
        MustangConformanceTestRunner.TestConformance(zugferdInvoicePath);
    }

    [TestCase(PDFA_Conformance.PDFA_3B, PDFUA_Conformance.None)]
    [TestCase(PDFA_Conformance.PDFA_3B, PDFUA_Conformance.PDFUA_1)]
    [TestCase(PDFA_Conformance.PDFA_3A, PDFUA_Conformance.PDFUA_1)]
    public void ZugferdValidation_InMemory_WithMustang(PDFA_Conformance pdfaConformance, PDFUA_Conformance pdfuaConformance)
    {
        var invoice = Document
            .Create(document =>
            {
                document.Page(page =>
                {
                    page.Margin(60);

                    page.Content()
                        .Text("Conformance Test: ZUGFeRD")
                        .FontSize(24)
                        .FontColor(Colors.Blue.Darken2)
                        .Bold();
                });
            })
            .WithMetadata(new DocumentMetadata
            {
                Title = "Conformance Test: ZUGFeRD",
                Author = "SampleCompany",
                Subject = "ZUGFeRD Test Document",
                Language = "en-US"
            })
            .WithSettings(new DocumentSettings
            {
                PDFA_Conformance = pdfaConformance,
                PDFUA_Conformance = pdfuaConformance
            });

        var facturContent = File.ReadAllBytes(Path.Combine("Resources", "zugferd-factur-x.xml"));
        var metadata = File.ReadAllText(Path.Combine("Resources", "zugferd-xmp-metadata.xml"));

        // the document, the attachment and the result stay in memory
        var zugferdInvoice = DocumentOperation
            .LoadFile(invoice.GeneratePdf())
            .AddAttachment(new DocumentOperation.DocumentAttachment
            {
                Key = "factur-zugferd",
                FileContent = facturContent,
                AttachmentName = "factur-x.xml",
                MimeType = "text/xml",
                Description = "Factur-X Invoice",
                Relationship = DocumentOperation.DocumentAttachmentRelationship.Source,
                CreationDate = DateTime.UtcNow,
                ModificationDate = DateTime.UtcNow
            })
            .ExtendMetadata(metadata)
            .Save();

        // the validators need a file
        var zugferdInvoicePath = Path.Combine(Path.GetTempPath(), $"zugferd-in-memory-{Guid.NewGuid()}.pdf");
        File.WriteAllBytes(zugferdInvoicePath, zugferdInvoice);

        VeraPdfConformanceTestRunner.TestConformance(zugferdInvoicePath);
        MustangConformanceTestRunner.TestConformance(zugferdInvoicePath);
    }
}
