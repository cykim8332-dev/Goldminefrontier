using System.Collections;
using GoldMineFrontier.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 023: the real GameBootstrap in the main scene.
    /// (실제 장면의 시작 담당 검사: 준비 상태, 30FPS, 장면 전환 유지, 중복 제거)
    /// </summary>
    public class GameBootstrapTests
    {
        private const string MainSceneName = "SampleScene";

        [UnityTest]
        public IEnumerator MainScene_Bootstrap_IsReady_AndSets30Fps()
        {
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);

            Assert.IsNotNull(GameBootstrap.Instance, "Main scene must contain a GameBootstrap.");
            Assert.AreEqual(SystemInitializer.InitState.Ready, GameBootstrap.Instance.State);
            Assert.AreEqual(GameBootstrap.TargetFrameRate, Application.targetFrameRate);
        }

        [UnityTest]
        public IEnumerator Bootstrap_ProvidesIdGenerator_ThatSurvivesSceneReload()
        {
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(GameBootstrap.Instance.Ids);
            GameId first = GameBootstrap.Instance.Ids.Next(EntityKind.Building);

            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);

            // Same issuer after the scene change: numbering continues, never restarts.
            GameId second = GameBootstrap.Instance.Ids.Next(EntityKind.Building);
            Assert.AreEqual(first.Value + 1, second.Value);
        }

        private struct ProbeEvent : IGameEvent
        {
        }

        [UnityTest]
        public IEnumerator Bootstrap_ProvidesEventBus_ThatSurvivesSceneReload()
        {
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);
            EventBus bus = GameBootstrap.Instance.Events;
            Assert.IsNotNull(bus);

            int received = 0;
            System.Action<ProbeEvent> handler = _ => received++;
            Assert.IsTrue(bus.Subscribe(handler));

            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);

            Assert.AreSame(bus, GameBootstrap.Instance.Events, "The same bus must be used after a scene change.");
            GameBootstrap.Instance.Events.Publish(new ProbeEvent());
            Assert.AreEqual(1, received);
            Assert.IsTrue(bus.Unsubscribe(handler), "test cleans up its own subscription");
        }

        [UnityTest]
        public IEnumerator SceneReload_KeepsExactlyOneBootstrap()
        {
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);
            GameBootstrap first = GameBootstrap.Instance;

            // Reloading puts a second copy in the scene; it must remove itself.
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Duplicate GameBootstrap"));
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);
            yield return null;

            Assert.AreSame(first, GameBootstrap.Instance, "The original bootstrap must survive the scene change.");
            Assert.AreEqual(1, Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator ExtraBootstrap_CreatedAtRuntime_IsRemoved()
        {
            yield return SceneManager.LoadSceneAsync(MainSceneName, LoadSceneMode.Single);
            GameBootstrap original = GameBootstrap.Instance;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Duplicate GameBootstrap"));
            var extra = new GameObject("ExtraBootstrap").AddComponent<GameBootstrap>();
            yield return null;

            Assert.IsTrue(extra == null, "The extra bootstrap should have been destroyed.");
            Assert.AreSame(original, GameBootstrap.Instance);
        }
    }
}
