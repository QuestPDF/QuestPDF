using System;
using NUnit.Framework;
using QuestPDF.Drawing;
using QuestPDF.Elements;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace QuestPDF.UnitTests
{
    [TestFixture]
    public class AspectRatioTests
    {
        #region Ratio Validation
        
        [Test]
        public void RatioCannotBeZero()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                EmptyContainer.Create().AspectRatio(0);
            });
            
            Assert.That(exception.Message, Is.EqualTo("The aspect ratio must be greater than zero. (Parameter 'ratio')"));
        }
        
        [Test]
        public void RatioCannotBeNegative()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                EmptyContainer.Create().AspectRatio(-1.5f);
            });
            
            Assert.That(exception.Message, Is.EqualTo("The aspect ratio must be greater than zero. (Parameter 'ratio')"));
        }
        
        [Test]
        public void RatioCannotBeNaN()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                EmptyContainer.Create().AspectRatio(float.NaN);
            });
            
            Assert.That(exception.Message, Is.EqualTo("The aspect ratio must be a finite number. (Parameter 'ratio')"));
        }
        
        [Test]
        public void RatioCannotBeInfinite()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                EmptyContainer.Create().AspectRatio(float.PositiveInfinity);
            });
            
            Assert.That(exception.Message, Is.EqualTo("The aspect ratio must be a finite number. (Parameter 'ratio')"));
        }
        
        #endregion

        #region Obsolete Options

        [Test]
        public void ObsoleteFitAreaOptionConfiguresContain()
        {
            var container = EmptyContainer.Create();
#pragma warning disable CS0618
            container.AspectRatio(2, AspectRatioOption.FitArea);
#pragma warning restore CS0618

            var aspectRatio = container.Child as AspectRatio;
            Assert.That(aspectRatio?.Option, Is.EqualTo(AspectRatioOption.Contain));
        }

        #endregion
        
        #region Companion Hint
        
        [Test]
        public void FitWidthCompanionHint()
        {
            var container = EmptyContainer.Create();
            container.AspectRatio(2);
            
            var aspectRatio = container.Child as AspectRatio;
            Assert.That(aspectRatio?.GetCompanionHint(), Is.EqualTo("FitWidth with ratio 2:1"));
        }
        
        [Test]
        public void FitHeightCompanionHint()
        {
            var container = EmptyContainer.Create();
            container.AspectRatio(0.5f, AspectRatioOption.FitHeight);
            
            var aspectRatio = container.Child as AspectRatio;
            Assert.That(aspectRatio?.GetCompanionHint(), Is.EqualTo("FitHeight with ratio 1:2"));
        }
        
        [Test]
        public void ContainCompanionHint()
        {
            // the obsolete FitArea option has the same value, so the hint could show either name
            var container = EmptyContainer.Create();
            container.AspectRatio(1.5f, AspectRatioOption.Contain);
            
            var aspectRatio = container.Child as AspectRatio;
            Assert.That(aspectRatio?.GetCompanionHint(), Is.EqualTo("Contain with ratio 3:2"));
        }

        [TestCase(16f / 9f, "16:9")]
        [TestCase(1920f / 1080f, "16:9")]
        [TestCase(9f / 16f, "9:16")]
        [TestCase(4f / 3f, "4:3")]
        [TestCase(5f / 4f, "5:4")] // the decimal form showed 4:3 and 5:4 both as 1.3
        [TestCase(1.25f, "5:4")]
        [TestCase(1f, "1:1")]
        [TestCase(16f / 10f, "8:5")] // the fraction is always reduced
        [TestCase(21f / 9f, "7:3")]
        [TestCase(32f / 9f, "32:9")] // largest allowed width
        [TestCase(1f / 32f, "1:32")] // largest allowed height
        [TestCase(31f / 32f, "31:32")]
        [TestCase(33f, "33")] // the width is above the cap
        [TestCase(1f / 33f, "0.03")] // the height is above the cap
        [TestCase(1.333333f, "4:3")]
        [TestCase(1.3333f, "1.333")] // too far from 4:3 to claim it
        [TestCase(1000f / 667f, "1.499")] // a photo close to, but not exactly, 3:2
        [TestCase(210f / 297f, "0.707")] // the A4 page is exactly 70:99, above the cap
        [TestCase(595.28f / 841.89f, "0.707")] // the A4 page in points
        [TestCase(1.85f, "1.85")]
        [TestCase(2.35f, "2.35")]
        public void CompanionHintShowsRatioAsFraction(float ratio, string expectedRatio)
        {
            var container = EmptyContainer.Create();
            container.AspectRatio(ratio);

            var aspectRatio = container.Child as AspectRatio;
            Assert.That(aspectRatio?.GetCompanionHint(), Is.EqualTo($"FitWidth with ratio {expectedRatio}"));
        }

        #endregion

        #region Companion Location

        [Test]
        public void CompanionLocatesBoxFromRightToLeftWhereItIsDrawn()
        {
            // the 100x50 box is drawn at the right edge of the 300-wide page
            var document = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(300, 200);
                    page.Content().ContentFromRightToLeft().Height(50).AspectRatio(2, AspectRatioOption.FitHeight).Text("Logo");
                });
            });

            var location = TestDocument.GetCompanionLocation(document, "AspectRatio");

            Assert.That(location.Left, Is.EqualTo(200));
            Assert.That(location.Top, Is.EqualTo(0));
            Assert.That(location.Right, Is.EqualTo(300));
            Assert.That(location.Bottom, Is.EqualTo(50));
        }

        #endregion
    }
}