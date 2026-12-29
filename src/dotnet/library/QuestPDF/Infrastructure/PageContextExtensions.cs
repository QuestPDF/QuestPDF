using System.Linq;
using QuestPDF.Drawing.Exceptions;

namespace QuestPDF.Infrastructure
{
    internal static class PageContextExtensions
    {
        /// <summary>
        /// Throws an exception when any of the captured links refers to a section that does not exist.
        /// Call it once the entire document is drawn, because sections placed after a link are not known earlier.
        /// </summary>
        internal static void ValidateCapturedSectionLinks(this IPageContext context)
        {
            foreach (var sectionName in context.GetCapturedSectionLinks())
            {
                if (context.GetLocation(sectionName) != null)
                    continue;
                
                throw new DocumentDrawingException(
                    $"A link created with the SectionLink method refers to the section '{sectionName}', but {context.DescribeMissingSection()}");
            }
        }
        
        /// <summary>
        /// Explains that a section cannot be found, lists the sections available in the document, and suggests how to fix the problem.
        /// The text continues a sentence that contains the name of the missing section.
        /// </summary>
        internal static string DescribeMissingSection(this IPageContext context)
        {
            const int maxListedSections = 20;
            
            var availableSections = context.GetLocationNames();
            var listedSections = string.Join(", ", availableSections.Take(maxListedSections).Select(x => $"'{x}'"));
            
            if (availableSections.Count > maxListedSections)
                listedSections += $" and {availableSections.Count - maxListedSections} more";
            
            var availableSectionsDescription = availableSections.Count == 0 
                ? "The document does not contain any sections." 
                : $"Sections available in the document: {listedSections}.";
            
            return 
                "the document does not contain a section with this name. " +
                $"{availableSectionsDescription} " +
                "Please check the spelling (section names are case-sensitive) and make sure that the content marked with the Section method is placed in the document.";
        }
    }
}
