using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 032: the real input system in the test mine — start-up, blocking, and the UI touch check.
    /// (실제 장면의 입력 시스템: 시작, 입력 잠시 끄기, 화면 버튼 위 판정)
    /// </summary>
    public class GameInputTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        [Test]
        public void GameInput_StartsWithBootstrap()
        {
            GameInput input = GameInput.Current;
            Assert.IsNotNull(input, "GameInput must be a child of GameBootstrap");
            Assert.AreSame(GameBootstrap.Instance.transform, input.transform.parent);
            Assert.AreEqual(SystemInitOrder.Input, input.InitOrder);
            Assert.IsTrue(input.IsEnabled);
            Assert.IsTrue(EnhancedTouch.EnhancedTouchSupport.enabled, "touch reading is on");
            Assert.IsEmpty(input.Commands, "no input this frame → no commands");
        }

        [Test]
        public void Blockers_PauseAndResumeInput()
        {
            GameInput input = GameInput.Current;
            Assert.IsTrue(input.AddBlocker("test.popupA"));
            Assert.IsTrue(input.AddBlocker("test.popupB"));
            Assert.IsFalse(input.AddBlocker("test.popupA"), "same reason twice");
            Assert.IsFalse(input.AddBlocker(" "), "empty reason");
            Assert.IsFalse(input.IsEnabled);

            Assert.IsTrue(input.RemoveBlocker("test.popupA"));
            Assert.IsFalse(input.IsEnabled, "still blocked by popupB");
            Assert.IsTrue(input.RemoveBlocker("test.popupB"));
            Assert.IsTrue(input.IsEnabled);
            Assert.IsFalse(input.RemoveBlocker("test.popupB"), "already removed");
        }

        [Test]
        public void Scene_HasEventSystem_WithInputSystemModule_AndUiFilterRegistered()
        {
            EventSystem es = Object.FindFirstObjectByType<EventSystem>();
            Assert.IsNotNull(es);
            Assert.IsNotNull(es.GetComponent<InputSystemUIInputModule>(), "UI must use the Input System module (no old Input Manager)");
            Assert.IsNotNull(es.GetComponent<UiPointerFilter>());
            Assert.IsTrue(GameInput.Current.HasUiHitTest, "UI check registered with the input system");
        }

        [UnityTest]
        public IEnumerator UiFilter_DetectsButtonArea()
        {
            // A button covering the left quarter of the screen.
            var canvasGo = new GameObject("TestCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var buttonGo = new GameObject("TestButton", typeof(RectTransform), typeof(Image));
            buttonGo.transform.SetParent(canvasGo.transform, false);
            var rect = buttonGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0.25f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            yield return null;

            UiPointerFilter filter = Object.FindFirstObjectByType<UiPointerFilter>();
            Assert.IsTrue(filter.IsOverUi(new Vector2(Screen.width * 0.1f, Screen.height * 0.5f)), "point on the button");
            Assert.IsFalse(filter.IsOverUi(new Vector2(Screen.width * 0.7f, Screen.height * 0.5f)), "point on the map");

            Object.Destroy(canvasGo);
        }
    }
}
