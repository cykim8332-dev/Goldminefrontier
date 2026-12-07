using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 036: tap tolerance → world radius (how close a tap must be to a small object).
    /// (탭 허용 범위를 화면 픽셀에서 실제 거리로 바꾸는 계산)
    /// </summary>
    public class SelectionMathTests
    {
        [Test]
        public void PickRadius_MatchesScreenScale()
        {
            // 90° vertical view at 10 m: screen height covers 20 m. 1000 px tall → 2 cm per pixel.
            Assert.AreEqual(0.2f, SelectionController.PickRadius(10f, 90f, 1000f, 10f), 1e-4f);
        }

        [Test]
        public void PickRadius_GrowsWithDistance()
        {
            float near = SelectionController.PickRadius(15f, 35f, 1080f, 19f);
            float far = SelectionController.PickRadius(135f, 35f, 1080f, 19f);
            Assert.AreEqual(9f, far / near, 1e-3f, "same finger size on screen covers 9× more ground when 9× farther");
            Assert.Greater(far, 0.5f, "far away a 3 mm tolerance is wider than a miner (0.5 m)");
            Assert.Less(near, 0.25f, "close up it is smaller than a miner, so neighbours are not picked by mistake");
        }

        [Test]
        public void PickRadius_InvalidInput_IsZero()
        {
            Assert.AreEqual(0f, SelectionController.PickRadius(0f, 35f, 1080f, 10f));
            Assert.AreEqual(0f, SelectionController.PickRadius(10f, 0f, 1080f, 10f));
            Assert.AreEqual(0f, SelectionController.PickRadius(10f, 35f, 0f, 10f));
            Assert.AreEqual(0f, SelectionController.PickRadius(10f, 35f, 1080f, 0f));
        }

        [Test]
        public void SelectableLayer_ExistsInProjectSettings()
        {
            Assert.AreEqual(8, LayerMask.NameToLayer(GoldMineFrontier.Core.SelectableObject.LayerName));
        }
    }
}
