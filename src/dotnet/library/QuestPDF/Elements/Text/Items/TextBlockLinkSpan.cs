using QuestPDF.Drawing;

namespace QuestPDF.Elements.Text.Items
{
    internal abstract class TextBlockLinkSpan : TextBlockSpan
    {
        public int ParagraphBeginIndex { get; set; }
        public int ParagraphEndIndex { get; set; }
        
        public SemanticTreeNode? SemanticTreeNode { get; set; }
    }
}
