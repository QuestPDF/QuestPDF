using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.ZUGFeRD;

public class Tests
{
    [Test]
    public void ZUGFeRD_Test()
    {
        // TODO: Please make sure that you are eligible to use the Community license.
        // To learn more about the QuestPDF licensing, please visit:
        // https://www.questpdf.com/pricing.html
        QuestPDF.Settings.License = LicenseType.Community;

        var invoice = Document
            .Create(document =>
            {
                document.Title("Conformance Test: ZUGFeRD");
                document.Author("SampleCompany");
                document.Subject("ZUGFeRD Test Document");
                document.Language("en-US");
                
                document.PDFA_Conformance(PDFA_Conformance.PDFA_3B);
                
                document.Page(page =>
                {
                    page.Content().Text("Your invoice content");
                });
            });

        // the invoice is generated in memory, with no intermediate file
        DocumentOperation
            .Load(invoice.GeneratePdf())
            .AddAttachment(new DocumentAttachment
            {
                Key = "factur-zugferd",
                FilePath = "resource-factur-x.xml",
                AttachmentName = "factur-x.xml",
                MimeType = "text/xml",
                Description = "Factur-X Invoice",
                Relationship = DocumentAttachmentRelationship.Source,
                CreationDate = DateTime.UtcNow,
                ModificationDate = DateTime.UtcNow
            })
            .ExtendMetadata(File.ReadAllText("resource-zugferd-metadata.xml"))
            .Save("zugferd-invoice.pdf");
    }
}