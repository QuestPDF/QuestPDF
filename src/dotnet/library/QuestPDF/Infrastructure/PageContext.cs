using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Drawing.DrawingCanvases;
using QuestPDF.Helpers;

namespace QuestPDF.Infrastructure
{
    internal sealed class PageContext : IPageContext
    {
        public Size? CurrentPageSize { get; set; }

        public bool IsInitialRenderingPhase { get; private set; } = true;
        public int DocumentLength { get; private set; }
        private List<DocumentLocation> Locations { get; } = new();
        private Dictionary<(int? DocumentId, string Name), DocumentLocation> LocationsByName { get; } = new();
        
        public int? CurrentDocumentId { get; private set; }
        public int CurrentPage { get; private set; }

        internal void SetDocumentId(int id)
        {
            CurrentDocumentId = id;
        }
        
        internal void ProceedToNextRenderingPhase()
        {
            IsInitialRenderingPhase = false;
            CurrentPage = 0;
        }
        
        internal void DecrementPageNumber()
        {
            CurrentPage--;
        }
        
        internal void IncrementPageNumber()
        {
            CurrentPage++;
            DocumentLength = Math.Max(DocumentLength, CurrentPage);
        }

        public void SetSectionPage(string name)
        {
            var location = GetLocation(name);

            if (location == null)
            {
                location = new DocumentLocation
                {
                    DocumentId = CurrentDocumentId,
                    Name = name,
                    PageStart = CurrentPage,
                    PageEnd = CurrentPage
                };
                
                Locations.Add(location);
                LocationsByName.Add((CurrentDocumentId, name), location);
            }

            if (location.PageEnd < CurrentPage)
                location.PageEnd = CurrentPage;
        }

        public DocumentLocation? GetLocation(string name)
        {
            return LocationsByName.TryGetValue((CurrentDocumentId, name), out var location) ? location : null;
        }

        public IReadOnlyCollection<string> GetLocationNames()
        {
            return Locations
                .Where(x => x.DocumentId == CurrentDocumentId)
                .Select(x => x.Name)
                .ToList();
        }
        
        public string GetDocumentLocationName(string locationName)
        {
            return CurrentDocumentId.HasValue 
                ? $"{CurrentDocumentId}:{locationName}" 
                : locationName;
        }
        
        /// <summary>
        /// Sections that links refer to, collected in both rendering phases, because cached content is drawn only in the initial one.
        /// </summary>
        private HashSet<(int? DocumentId, string SectionName)> CapturedSectionLinks { get; } = new();

        public void CaptureSectionLink(string sectionName, IDrawingCanvas canvas)
        {
            // other canvases are used only to calculate the layout, so the link may not be a part of the final document
            if (canvas.Is<SkiaDrawingCanvas>())
                CapturedSectionLinks.Add((CurrentDocumentId, sectionName));
        }

        public IReadOnlyCollection<string> GetCapturedSectionLinks()
        {
            return CapturedSectionLinks
                .Where(x => x.DocumentId == CurrentDocumentId)
                .Select(x => x.SectionName)
                .ToList();
        }
        
        private List<PageElementLocation> ContentCapturedPositions { get; } = new();

        public void CaptureContentPosition(PageElementLocation location)
        {
            ContentCapturedPositions.Add(location);
        }

        public ICollection<PageElementLocation> GetContentCapturedPositions(string id)
        {
            return ContentCapturedPositions.Where(x => x.Id == id).ToList();
        }
    }
}