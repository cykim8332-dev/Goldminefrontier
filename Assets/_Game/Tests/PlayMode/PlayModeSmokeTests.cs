using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// Basic Play Mode checks: frames advance and the main scene loads.
    /// (플레이 모드 기본 검사: 프레임이 진행되고 메인 장면이 열리는지)
    /// </summary>
    public class PlayModeSmokeTests
    {
        private const string MainSceneName = "SampleScene";

        [UnityTest]
        public IEnumerator Frames_Advance()
        {
            int startFrame = Time.frameCount;
            yield return null;
            yield return null;
            Assert.Greater(Time.frameCount, startFrame);
        }

        [UnityTest]
        public IEnumerator MainScene_Loads_WithCameraAndLight()
        {
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);

            Assert.AreEqual(MainSceneName, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Camera.main, "Main scene must have a camera tagged MainCamera.");
            Assert.IsNotNull(Object.FindAnyObjectByType<Light>(), "Main scene must have a light.");
        }
    }
}
