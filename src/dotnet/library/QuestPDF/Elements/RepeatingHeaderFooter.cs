using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace QuestPDF.Elements
{
    internal ref struct RepeatingHeaderFooterLayout
    {
        public ItemCommand Header { get; set; }
        public ItemCommand Content { get; set; }
        public ItemCommand Footer { get; set; }
        
        public struct ItemCommand
        {
            public Element Element;
            public SpacePlan Measurement;
            public Position Offset;
        }
        
        public float TotalWidth => Math.Max(Header.Measurement.Width, Math.Max(Content.Measurement.Width, Footer.Measurement.Width));
        public float TotalHeight => Header.Measurement.Height + Content.Measurement.Height + Footer.Measurement.Height;
    }

    internal sealed class RepeatingHeaderFooter : Element, IContentDirectionAware
    {
        public ContentDirection ContentDirection { get; set; }
        
        internal Element Header { get; set; } = new DebugPointer(DebugPointerType.ElementStructure, "Header");
        internal Element Content { get; set; } = new DebugPointer(DebugPointerType.ElementStructure, "Content");
        internal Element Footer { get; set; } = new DebugPointer(DebugPointerType.ElementStructure, "Footer");

        internal override IReadOnlyList<Element?> GetChildren()
        {
            return [Header, Content, Footer];
        }
        
        internal override void CreateProxy(Func<Element?, Element?> create)
        {
            Header = create(Header);
            Content = create(Content);
            Footer = create(Footer);
        }

        internal override SpacePlan Measure(Size availableSpace)
        {
            var layout = PlanLayout(availableSpace);

            if (layout.Content.Measurement.Type == SpacePlanType.Empty)
                return SpacePlan.Empty();
            
            if (layout.Content.Measurement.Type == SpacePlanType.Wrap)
                return SpacePlan.Wrap("The main content does not fit on the page.");

            if (layout.Header.Measurement.Type == SpacePlanType.Wrap)
                return SpacePlan.Wrap("The repeating header does not fit fully on the page.");
            
            if (layout.Footer.Measurement.Type == SpacePlanType.Wrap)
                return SpacePlan.Wrap("The repeating footer does not fit fully on the page.");
            
            var size = new Size(layout.TotalWidth, layout.TotalHeight);
            
            if (size.Width > availableSpace.Width + Size.Epsilon)
                return SpacePlan.Wrap("The header, the content and the footer together require more horizontal space than available.");
            
            if (size.Height > availableSpace.Height + Size.Epsilon)
                return SpacePlan.Wrap("The header, the content and the footer together require more vertical space than available.");
            
            var willBeFullyRendered = layout.Content.Measurement.Type is SpacePlanType.Empty or SpacePlanType.FullRender;

            return willBeFullyRendered
                ? SpacePlan.FullRender(size)
                : SpacePlan.PartialRender(size);
        }

        internal override void Draw(Size availableSpace)
        {
            var layout = PlanLayout(availableSpace);
            var contentWidth = layout.TotalWidth;

            DrawCommand(layout.Header);
            DrawCommand(layout.Content);
            DrawCommand(layout.Footer);
            
            void DrawCommand(RepeatingHeaderFooterLayout.ItemCommand command)
            {
                var elementSize = new Size(contentWidth, command.Measurement.Height);
                
                var offset = ContentDirection == ContentDirection.LeftToRight
                    ? command.Offset
                    : new Position(availableSpace.Width - contentWidth, command.Offset.Y);
                
                Canvas.Translate(offset);
                command.Element.Draw(elementSize);
                Canvas.Translate(offset.Reverse());
            }
        }

        private RepeatingHeaderFooterLayout PlanLayout(Size availableSpace)
        {
            SpacePlan MeasureNonPagingPart(Element element)
            {
                var measurement = element.Measure(availableSpace);

                if (measurement.Type is SpacePlanType.PartialRender or SpacePlanType.Wrap)
                    return SpacePlan.Wrap("Either repeating header or footer does not fit fully on the page.");

                return measurement;
            }

            var headerMeasurement = MeasureNonPagingPart(Header);
            var footerMeasurement = MeasureNonPagingPart(Footer);
            
            var contentSpace = new Size(availableSpace.Width, availableSpace.Height - headerMeasurement.Height - footerMeasurement.Height);
            var contentMeasurement = Content.Measure(contentSpace);

            return new RepeatingHeaderFooterLayout
            {
                Header = new RepeatingHeaderFooterLayout.ItemCommand
                {
                    Element = Header,
                    Measurement = headerMeasurement,
                    Offset = Position.Zero
                },
                Content = new RepeatingHeaderFooterLayout.ItemCommand
                {
                    Element = Content,
                    Measurement = contentMeasurement,
                    Offset = new Position(0, headerMeasurement.Height)
                },
                Footer = new RepeatingHeaderFooterLayout.ItemCommand
                {
                    Element = Footer,
                    Measurement = footerMeasurement,
                    Offset = new Position(0, headerMeasurement.Height + contentMeasurement.Height)
                },
            };
        }
    }
}