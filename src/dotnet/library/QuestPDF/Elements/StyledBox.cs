using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Drawing;
using QuestPDF.Drawing.DrawingCanvases;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Skia;

namespace QuestPDF.Elements
{
    internal sealed class StyledBoxExtendedConfiguration
    {
        public float BorderRadiusTopLeft { get; set; }
        public float BorderRadiusTopRight { get; set; }
        public float BorderRadiusBottomLeft { get; set; }
        public float BorderRadiusBottomRight { get; set; }

        public bool HasRoundedCorners =>
            BorderRadiusTopLeft > 0 ||
            BorderRadiusTopRight > 0 ||
            BorderRadiusBottomLeft > 0 ||
            BorderRadiusBottomRight > 0;
        
        public bool HasUniformRoundedCorners =>
            BorderRadiusTopLeft == BorderRadiusTopRight &&
            BorderRadiusBottomLeft == BorderRadiusBottomRight &&
            BorderRadiusTopLeft == BorderRadiusBottomLeft;

        public float? BorderAlignment { get; set; } // 0 = inside, 0.5 = middle, 1 = outside

        public float EffectiveBorderAlignment => BorderAlignment ?? (HasRoundedCorners ? 0f : 0.5f);

        public Color[] BackgroundGradientColors { get; set; } = [];
        public float? BackgroundGradientAngle { get; set; }

        public Color[] BorderGradientColors { get; set; } = [];
        public float? BorderGradientAngle { get; set; }

        public BoxShadowStyle? Shadow { get; set; }
    }

    internal sealed class StyledBox : ContainerElement
    {
        public float BorderLeft { get; set; }
        public float BorderTop { get; set; }
        public float BorderRight { get; set; }
        public float BorderBottom { get; set; }

        public Color BackgroundColor { get; set; } = Colors.Transparent;
        public Color BorderColor { get; set; } = Colors.Transparent;

        // optimization: the vast majority of styled boxes use only a solid background and/or a uniform border;
        // rarely used settings live in a separate object so that typical instances stay small
        public StyledBoxExtendedConfiguration? ExtendedConfiguration { get; set; }

        private static readonly StyledBoxExtendedConfiguration DefaultExtendedConfiguration = new();

        public StyledBoxExtendedConfiguration GetOrCreateExtendedConfiguration()
        {
            return ExtendedConfiguration ??= new StyledBoxExtendedConfiguration();
        }

        private bool HasBorder =>
            BorderLeft > 0 ||
            BorderTop > 0 ||
            BorderRight > 0 ||
            BorderBottom > 0;

        private bool HasUniformBorder =>
            BorderLeft == BorderRight &&
            BorderTop == BorderBottom &&
            BorderLeft == BorderTop;

        internal override void Draw(Size availableSpace)
        {
            // optimization: do not perform expensive calls
            if (Canvas is DiscardDrawingCanvas)
            {
                base.Draw(availableSpace);
                return;
            }

            var configuration = ExtendedConfiguration ?? DefaultExtendedConfiguration;

            var borderAlignment = configuration.EffectiveBorderAlignment;

            var contentRect = GetPrimaryBorderRect(availableSpace, configuration);
            var borderOuterRect = ExpandRoundedRectWithBorderThickness(contentRect, borderAlignment);
            var borderInnerRect = ExpandRoundedRectWithBorderThickness(contentRect, borderAlignment - 1f);

            // the border gradient covers the whole border, including the part drawn outside the box (middle and outside alignment)
            using var backgroundPaint = GetPaint(contentRect.Rect, BackgroundColor, configuration.BackgroundGradientColors, configuration.BackgroundGradientAngle);
            using var borderPaint = GetPaint(borderOuterRect.Rect, BorderColor, configuration.BorderGradientColors, configuration.BorderGradientAngle);

            if (configuration.Shadow != null)
            {
                var shadowRect = ExpandRoundedRect(contentRect, configuration.Shadow.Spread);

                var canvasShadow = new SkBoxShadow
                {
                    OffsetX = configuration.Shadow.OffsetX,
                    OffsetY = configuration.Shadow.OffsetY,
                    Blur = configuration.Shadow.Blur,
                    Color = configuration.Shadow.Color
                };
                
                using var semanticScope = Canvas.StartSemanticScopeWithNodeId(SkSemanticNodeSpecialId.BackgroundArtifact);
                Canvas.DrawShadow(shadowRect, canvasShadow);
            }

            if (configuration.HasRoundedCorners)
            {
                Canvas.Save();
                Canvas.ClipRoundedRectangle(contentRect);
            }

            if (backgroundPaint != null)
            {
                using var semanticScope = Canvas.StartSemanticScopeWithNodeId(SkSemanticNodeSpecialId.BackgroundArtifact);
                Canvas.DrawRectangle(new SkRect(0, 0, availableSpace.Width, availableSpace.Height), backgroundPaint);
            }
            
            base.Draw(availableSpace);
            
            if (configuration.HasRoundedCorners)
                Canvas.Restore();

            if (HasBorder && borderPaint != null)
            {
                using var semanticScope = Canvas.StartSemanticScopeWithNodeId(SkSemanticNodeSpecialId.LayoutArtifact);

                if (configuration.HasRoundedCorners)
                    Canvas.DrawComplexBorder(borderInnerRect, borderOuterRect, borderPaint);
                else
                    DrawBorderWithoutRoundedCorners(borderOuterRect.Rect, borderInnerRect.Rect, borderPaint);
            }
        }

        /// <summary>
        /// Draws the border as up to four separate filled rectangles, one per side.
        /// </summary>
        /// <remarks>
        /// Chrome shows a filled rectangle sharp, but blurs strokes and paths, even a path made of rectangles (issue #1281).
        /// The sides must therefore stay separate calls. They touch but never overlap, so a semi-transparent color is not painted twice.
        /// </remarks>
        private void DrawBorderWithoutRoundedCorners(SkRect outer, SkRect inner, SkPaint paint)
        {
            // a box smaller than its border has no hole: the border fills the whole outer rectangle
            if (inner.Width <= 0 || inner.Height <= 0)
            {
                DrawSide(outer);
                return;
            }

            DrawSide(new SkRect(outer.Left, outer.Top, outer.Right, inner.Top)); // top, with corners
            DrawSide(new SkRect(outer.Left, inner.Bottom, outer.Right, outer.Bottom)); // bottom, with corners
            DrawSide(new SkRect(outer.Left, inner.Top, inner.Left, inner.Bottom)); // left
            DrawSide(new SkRect(inner.Right, inner.Top, outer.Right, inner.Bottom)); // right

            void DrawSide(SkRect side)
            {
                if (side.Width > 0 && side.Height > 0)
                    Canvas.DrawRectangle(side, paint);
            }
        }

        /// <remarks>
        /// The gradient runs along the direction (cos(angle), sin(angle)) in the y-down coordinate system:
        /// 0° goes left to right, 90° top to bottom, 180° right to left, and 270° bottom to top.
        /// It starts on the line through the corner that is reached first and ends on the line through the corner that is reached last,
        /// so that the full color range covers the area for any angle, including negative angles and angles above 360°.
        /// </remarks>
        internal static (Position start, Position end) GetLinearGradientPositions(SkRect area, float angle)
        {
            var angleInRadians = Math.PI * angle / 180.0;
            
            var directionX = Math.Cos(angleInRadians);
            var directionY = Math.Sin(angleInRadians);
            
            var centerX = (area.Left + area.Right) / 2.0;
            var centerY = (area.Top + area.Bottom) / 2.0;
            
            // the distance from the center to the furthest corner, measured along the gradient direction
            var halfLength = (Math.Abs(directionX) * area.Width + Math.Abs(directionY) * area.Height) / 2.0;
            
            var start = new Position((float)(centerX - directionX * halfLength), (float)(centerY - directionY * halfLength));
            var end = new Position((float)(centerX + directionX * halfLength), (float)(centerY + directionY * halfLength));

            return (start, end);
        }
        
        private static SkPaint? GetPaint(SkRect gradientArea, Color solidColor, Color[] gradientColors, float? gradientAngle)
        {
            if (gradientColors.Length > 0)
            {
                var paint = new SkPaint();
                var gradientPoints = GetLinearGradientPositions(gradientArea, gradientAngle ?? 0);
                paint.SetLinearGradient(gradientPoints.start, gradientPoints.end, gradientColors);
                return paint;
            }

            if (solidColor.Hex == Colors.Transparent.Hex)
                return null;

            return SkPaintCache.GetSolidColor(solidColor);
        }
        
        private static SkRoundedRect GetPrimaryBorderRect(Size availableSpace, StyledBoxExtendedConfiguration configuration)
        {
            return new SkRoundedRect
            {
                Rect = new SkRect
                {
                    Left = 0,
                    Top = 0,
                    Right = availableSpace.Width,
                    Bottom = availableSpace.Height
                },
                TopLeftRadius = new SkPoint(configuration.BorderRadiusTopLeft, configuration.BorderRadiusTopLeft),
                TopRightRadius = new SkPoint(configuration.BorderRadiusTopRight, configuration.BorderRadiusTopRight),
                BottomLeftRadius = new SkPoint(configuration.BorderRadiusBottomLeft, configuration.BorderRadiusBottomLeft),
                BottomRightRadius = new SkPoint(configuration.BorderRadiusBottomRight, configuration.BorderRadiusBottomRight)
            };
        }

        private SkRoundedRect ExpandRoundedRectWithBorderThickness(SkRoundedRect primaryRect, float borderThicknessExpansionFactor)
        {
            return ExpandRoundedRect(
                primaryRect,
                borderThicknessExpansionFactor * BorderLeft,
                borderThicknessExpansionFactor * BorderTop,
                borderThicknessExpansionFactor * BorderRight,
                borderThicknessExpansionFactor * BorderBottom);
        }

        private static SkRoundedRect ExpandRoundedRect(SkRoundedRect rect, float all)
        {
            return ExpandRoundedRect(rect, all, all, all, all);
        }
        
        private static SkRoundedRect ExpandRoundedRect(SkRoundedRect input, float left, float top, float right, float bottom)
        {
            var rect = new SkRect
            {
                Left = input.Rect.Left - left,
                Top = input.Rect.Top - top,
                Right = input.Rect.Right + right,
                Bottom = input.Rect.Bottom + bottom
            };
            
            var hasRoundedCorners = 
                input.TopLeftRadius.X > 0 || 
                input.TopRightRadius.X > 0 || 
                input.BottomLeftRadius.X > 0 || 
                input.BottomRightRadius.X > 0;
            
            if (!hasRoundedCorners)
                return new SkRoundedRect { Rect = rect };
            
            return new SkRoundedRect
            {
                Rect = rect,
                TopLeftRadius = new SkPoint
                {
                    X = Math.Max(0, input.TopLeftRadius.X + left),
                    Y = Math.Max(0, input.TopLeftRadius.Y + top)
                },
                TopRightRadius = new SkPoint
                {
                    X = Math.Max(0, input.TopRightRadius.X + right),
                    Y = Math.Max(0, input.TopRightRadius.Y + top)
                },
                BottomLeftRadius = new SkPoint
                {
                    X = Math.Max(0, input.BottomLeftRadius.X + left),
                    Y = Math.Max(0, input.BottomLeftRadius.Y + bottom)
                },
                BottomRightRadius = new SkPoint
                {
                    X = Math.Max(0, input.BottomRightRadius.X + right),
                    Y = Math.Max(0, input.BottomRightRadius.Y + bottom)
                }
            };
        }

        internal IEnumerable<(string Type, string? Hint)> GetCompanionCustomContent()
        {
            var configuration = ExtendedConfiguration ?? DefaultExtendedConfiguration;

            // shadow
            if (configuration.Shadow != null)
                yield return ("Shadow", null);

            // rounded corners
            if (configuration.HasRoundedCorners)
            {
                if (configuration.HasUniformRoundedCorners)
                    yield return ("Border", $"R={configuration.BorderRadiusTopLeft}");
                else
                    yield return ("Border", $"TL={configuration.BorderRadiusTopLeft}   TR={configuration.BorderRadiusTopRight}   BL={configuration.BorderRadiusBottomLeft}   BR={configuration.BorderRadiusBottomRight}");
            }

            // border
            if (HasBorder)
            {
                var color = configuration.BorderGradientColors.Any() ? "gradient" : BorderColor.ToString();

                if (HasUniformBorder)
                    yield return ("Border", $"A={BorderLeft}   C={color}");
                else
                    yield return ("Border", $"L={BorderLeft}   T={BorderTop}   R={BorderRight}   B={BorderBottom}   C={color}");
            }

            // background
            if (configuration.BackgroundGradientColors.Length > 0)
                yield return ("Background", $"Gradient with {configuration.BackgroundGradientColors.Length} colors");

            else if (BackgroundColor.Hex != Colors.Transparent.Hex)
                yield return ("Background", BackgroundColor);
        }
    }
}
