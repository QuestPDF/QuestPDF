using NUnit.Framework;
using QuestPDF.Drawing;
using QuestPDF.Elements;
using QuestPDF.Infrastructure;
using QuestPDF.UnitTests.TestEngine;

namespace QuestPDF.UnitTests
{
    [TestFixture]
    public class RepeatingHeaderFooterTests
    {
        private RepeatingHeaderFooter CreateRepeatingHeaderFooter(TestPlan testPlan)
        {
            return new RepeatingHeaderFooter
            {
                Header = testPlan.CreateChild("header"),
                Content = testPlan.CreateChild("content"),
                Footer = testPlan.CreateChild("footer"),
            };
        }
        
        #region Measure

        [Test]
        public void Measure_ReturnsWrap_WhenHeaderReturnsWrap()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.Wrap("Mock"))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("content", new Size(400, 250), SpacePlan.FullRender(100, 100))
                .CheckMeasureResult(SpacePlan.Wrap("The repeating header does not fit fully on the page."));
        }
        
        [Test]
        public void Measure_ReturnsWrap_WhenContentReturnsWrap()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("content", new Size(400, 200), SpacePlan.Wrap("Mock"))
                .CheckMeasureResult(SpacePlan.Wrap("The main content does not fit on the page."));
        }
        
        [Test]
        public void Measure_ReturnsWrap_WhenFooterReturnsWrap()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.Wrap("Mock"))
                .ExpectChildMeasure("content", new Size(400, 250), SpacePlan.FullRender(100, 100))
                .CheckMeasureResult(SpacePlan.Wrap("The repeating footer does not fit fully on the page."));
        }
        
        [Test]
        public void Measure_ReturnsWrap_WhenHeaderReturnsPartialRender()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.PartialRender(100, 50))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("content", new Size(400, 250), SpacePlan.FullRender(100, 100))
                .CheckMeasureResult(SpacePlan.Wrap("The repeating header does not fit fully on the page."));
        }
        
        [Test]
        public void Measure_ReturnsWrap_WhenFooterReturnsPartialRender()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.PartialRender(100, 50))
                .ExpectChildMeasure("content", new Size(400, 250), SpacePlan.FullRender(100, 100))
                .CheckMeasureResult(SpacePlan.Wrap("The repeating footer does not fit fully on the page."));
        }
        
        [Test]
        public void Measure_ReturnsWrap_WhenContentReturnsPartialRender()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("content", new Size(400, 200), SpacePlan.PartialRender(150, 100))
                .CheckMeasureResult(SpacePlan.PartialRender(150, 200));
        }
        
        [Test]
        public void Measure_ReturnsWrap_WhenContentReturnsFullRender()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .MeasureElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.FullRender(100, 50))
                .ExpectChildMeasure("content", new Size(400, 200), SpacePlan.FullRender(150, 100))
                .CheckMeasureResult(SpacePlan.FullRender(150, 200));
        }

        #endregion
        
        #region Draw
        
        [Test]
        public void Draw_Append()
        {
            TestPlan
                .For(CreateRepeatingHeaderFooter)
                .DrawElement(new Size(400, 300))
                .ExpectChildMeasure("header", new Size(400, 300), SpacePlan.FullRender(200, 40))
                .ExpectChildMeasure("footer", new Size(400, 300), SpacePlan.FullRender(200, 60))
                .ExpectChildMeasure("content", new Size(400, 200), SpacePlan.FullRender(300, 100))
                
                .ExpectCanvasTranslate(0, 0)
                .ExpectChildDraw("header", new Size(300, 40))
                .ExpectCanvasTranslate(0, 0)
                
                .ExpectCanvasTranslate(0, 40)
                .ExpectChildDraw("content", new Size(300, 100))
                .ExpectCanvasTranslate(0, -40)
                
                .ExpectCanvasTranslate(0, 140)
                .ExpectChildDraw("footer", new Size(300, 60))
                .ExpectCanvasTranslate(0, -140)

                .CheckDrawResult();
        }

        #endregion
    }
}