using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.DocumentationExamples;

public class AccessibilityExamples
{
    [Test]
    public void MinimalExample()
    {
        Document
            .Create(document =>
            {
                document.Language("en-US");
                document.Title("Accessibility Test");
                document.Subject("This document shows how easy it is to create accessible PDF documents with QuestPDF");
                
                document.PDFA_Conformance(PDFA_Conformance.PDFA_3A);
                document.PDFUA_Conformance(PDFUA_Conformance.PDFUA_1);
                
                document.Page(page =>
                {
                    page.Size(PageSizes.A5);
                    page.Margin(30);

                    page.Header()
                        .PaddingBottom(15)
                        .SemanticHeading1()
                        .Text("Accessibility Test Document")
                        .FontColor(Colors.Blue.Darken3)
                        .FontSize(24)
                        .Bold();
                    
                    page.Content()
                        .Column(column =>
                        {
                            column.Spacing(20);
                            
                            column.Item()
                                .SemanticSection()
                                .Column(column =>
                                {
                                    column.Item()
                                        .PaddingBottom(10)
                                        .SemanticHeading2()
                                        .Text("Section with text content")
                                        .FontColor(Colors.Blue.Darken1)
                                        .FontSize(16);
                                    
                                    column.Item()
                                        .Text(Placeholders.Paragraphs())
                                        .FontSize(12)
                                        .ParagraphSpacing(8);
                                });
                            
                            column.Item()
                                .KeepTogether()
                                .SemanticSection()
                                .Column(column =>
                                {
                                    column.Item()
                                        .PaddingBottom(10)
                                        .SemanticHeading2()
                                        .Text("Section with image")
                                        .FontColor(Colors.Blue.Darken1)
                                        .FontSize(16);
                                    
                                    column.Item()
                                        .Width(250)
                                        .SemanticImage("Image showing a laptop")
                                        .Image("Resources/product.jpg");
                                });
                        });
                });
            })
            .GeneratePdf("accessibility-minimal-example.pdf");
    }
}