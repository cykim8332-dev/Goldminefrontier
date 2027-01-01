using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 131: the HUD fits the height on screens as wide as 16:9 or wider (phones: 16:9 to 21:9, the layout as made) and the
    /// width on narrower ones (16:10, 4:3 tablets), so the reference width always fits.
    /// (화면 비율 맞춤: 16:9 이상은 높이, 더 좁으면 너비)
    /// </summary>
    public class CanvasAspectMatchTests
    {
        private static readonly Vector2 Reference = new Vector2(1920f, 1080f);

        [TestCase(1920, 1080)] // 16:9
        [TestCase(2160, 1080)] // 18:9
        [TestCase(2340, 1080)] // 19.5:9
        [TestCase(2400, 1080)] // 20:9, Galaxy A52s
        [TestCase(2520, 1080)] // 21:9
        [TestCase(3840, 2160)] // 16:9 at another size
        public void AsWideAs16x9OrWider_FitsTheHeight(int width, int height)
        {
            Assert.AreEqual(CanvasAspectMatch.MatchHeight, CanvasAspectMatch.MatchFor(width, height, Reference));
        }

        [TestCase(1440, 1080)] // 4:3
        [TestCase(2560, 1600)] // 16:10
        [TestCase(2048, 1536)] // 4:3 tablet
        [TestCase(1919, 1080)] // a pixel narrower than 16:9
        [TestCase(1080, 2400)] // portrait (the game is landscape only, but never off screen)
        public void NarrowerThan16x9_FitsTheWidth(int width, int height)
        {
            Assert.AreEqual(CanvasAspectMatch.MatchWidth, CanvasAspectMatch.MatchFor(width, height, Reference));
        }

        [Test]
        public void NoScreenSize_FitsTheHeight()
        {
            Assert.AreEqual(CanvasAspectMatch.MatchHeight, CanvasAspectMatch.MatchFor(0, 0, Reference));
            Assert.AreEqual(CanvasAspectMatch.MatchHeight, CanvasAspectMatch.MatchFor(1920, 1080, Vector2.zero));
        }
    }
}
