using System.Collections.Generic;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace QuestPDF.Elements
{
    internal sealed class SectionLink : ContainerElement, IPageContextAware, ISemanticAware
    {
        public IPageContext PageContext { get; set; }
        public SemanticTreeManager? SemanticTreeManager { get; set; }
        
        public string SectionName { get; set; }
        public string? Description { get; set; }
        
        internal override void Draw(Size availableSpace)
        {
            // consistent with the Hyperlink element: PDF/UA does not allow link annotations in artifacts
            if (SemanticTreeManager?.IsCurrentContentArtifact() ?? false)
            {
                base.Draw(availableSpace);
                return;
            }
            
            var targetSize = base.Measure(availableSpace);

            if (targetSize.Type is SpacePlanType.Empty or SpacePlanType.Wrap)
                return;

            var targetName = PageContext.GetDocumentLocationName(SectionName);
            Canvas.DrawSectionLink(targetSize, targetName, Description);
            
            // a link without any area, for example when its content is hidden, does not become a part of the generated document
            if (targetSize.Width > 0 && targetSize.Height > 0)
                PageContext.CaptureSectionLink(SectionName, Canvas);
            
            base.Draw(availableSpace);
        }

        internal override string? GetCompanionHint() => SectionName;
        internal override string? GetCompanionSearchableContent() => SectionName;
        
        internal override IEnumerable<KeyValuePair<string, string>>? GetCompanionProperties()
        {
            yield return new("SectionName", SectionName);
        }
    }
}