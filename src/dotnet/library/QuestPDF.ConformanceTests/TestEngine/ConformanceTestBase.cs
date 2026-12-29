using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuestPDF.ConformanceTests.TestEngine;

[TestFixture]
[Parallelizable(ParallelScope.All)]
internal abstract class ConformanceTestBase
{
    public static readonly IEnumerable<PDFA_Conformance> PDFA_ConformanceLevels = Enum.GetValues<PDFA_Conformance>().Skip(1);
    public static readonly IEnumerable<PDFUA_Conformance> PDFUA_ConformanceLevels = Enum.GetValues<PDFUA_Conformance>().Skip(1);
    
    [Test]
    [Explicit("Manual debugging only (override to enable)")]
    public void GenerateAndShow()
    {
        CreateDocument(PDFA_Conformance.PDFA_3A, PDFUA_Conformance.PDFUA_1)
            .GeneratePdfAndShow();
    }
    
    [Test, TestCaseSource(nameof(PDFA_ConformanceLevels))]
    public void Test_PDFA(PDFA_Conformance conformance)
    {
        CreateDocument(pdfaConformance: conformance)
            .TestConformanceWithVeraPdf();
    }
    
    [Test, TestCaseSource(nameof(PDFUA_ConformanceLevels))]
    public void Test_PDFUA(PDFUA_Conformance conformance)
    {
        CreateDocument(pdfuaConformance: conformance)
            .TestConformanceWithVeraPdf();
    }
    
    [Test]
    public void TestSemanticMeaning()
    {
        var expectedSemanticTree = GetExpectedSemanticTree();
            
        GetDocumentUnderTest()
            .TestSemanticTree(expectedSemanticTree);
    }

    /// <summary>
    /// Takes the content of the tested document, and adds the metadata and conformance settings required by the given test.
    /// </summary>
    private Document CreateDocument(PDFA_Conformance pdfaConformance = PDFA_Conformance.None, PDFUA_Conformance pdfuaConformance = PDFUA_Conformance.None)
    {
        return Document.Create(document =>
        {
            GetDocumentUnderTest().Compose(document);
            
            document.Language("en-US");
            document.Title("Conformance Test");
            document.Subject(GetType().Name.Replace("Tests", string.Empty).PrettifyName());
            
            document.PDFA_Conformance(pdfaConformance);
            document.PDFUA_Conformance(pdfuaConformance);
        });
    }

    protected abstract Document GetDocumentUnderTest();
    
    protected abstract SemanticTreeNode? GetExpectedSemanticTree();
}