using System.Collections;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 048: the ore vein info panel in the real scene — closed until a vein is selected, shows that vein's real
    /// state, follows selection changes and live changes, closes on deselect / close button / non-vein selection,
    /// stop/resume button, depleted display.
    /// (광맥 정보 창: 광맥을 고르면 열리고 실제 상태 표시, 선택·값 변경 반영, 해제·X·다른 물체면 닫힘, 멈춤/재개, 고갈)
    /// </summary>
    public class VeinInfoPanelTests
    {
        private VeinInfoPanel _panel;
        private SelectionController _selection;
        private OreVeins _veins;
        private SelectableObject _a;
        private SelectableObject _b;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _panel = Object.FindAnyObjectByType<VeinInfoPanel>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_panel, "vein panel in the scene");
            _veins = MiningSystem.Current.Veins;
            _veins.ResetToNewGame();
            foreach (OreVeinView view in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                view.Link(); // new ids after the reset
            }
            _a = GameObject.Find("TestMine/OreVeins/Vein_TestA").GetComponent<SelectableObject>();
            _b = GameObject.Find("TestMine/OreVeins/Vein_TestB").GetComponent<SelectableObject>();
            _selection.SetSelection(null);
            _panel.Refresh();
        }

        [TearDown]
        public void TearDown()
        {
            if (_selection != null)
            {
                _selection.SetSelection(null);
            }
            if (MiningSystem.Current != null)
            {
                MiningSystem.Current.Veins.ResetToNewGame();
            }
        }

        private void Select(SelectableObject target)
        {
            _selection.SetSelection(target);
            _panel.Refresh();
        }

        [Test]
        public void Panel_IsOnTheRight_UnderTheTopBar_AndClosedAtStart()
        {
            Assert.IsFalse(_panel.IsOpen);
            Select(_a);
            var rect = (RectTransform)_panel.TitleText.GetComponentInParent<VerticalLayoutGroup>().transform;
            Assert.AreEqual(new Vector2(1, 1), rect.anchorMin, "anchored to the top right");
            Assert.AreEqual(new Vector2(1, 1), rect.anchorMax);
            var topBar = (RectTransform)_panel.transform.Find("SafeArea/TopBar");
            Assert.IsNotNull(topBar);
            Assert.GreaterOrEqual(-rect.anchoredPosition.y, topBar.rect.height, "starts below the top bar");
            Assert.Less(rect.sizeDelta.x, 1920f / 3f, "takes less than a third of the width");
            Assert.IsTrue(rect.GetComponent<Image>().raycastTarget, "taps on the panel do not reach the map");
            Assert.GreaterOrEqual(((RectTransform)_panel.StopButton.transform).rect.height, 90f, "stop button easy to press");
            Assert.GreaterOrEqual(((RectTransform)_panel.CloseButton.transform).rect.height, 80f, "close button easy to press");
        }

        [Test]
        public void SelectingVeins_ShowsTheirRealState()
        {
            Select(_a);
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual(_a.Id, _panel.ShownVeinId);
            Assert.AreEqual("Test Vein A", _panel.TitleText.text);
            Assert.AreEqual("Mining", _panel.StatusText.text);
            Assert.AreEqual("3,200.00 / 3,200.00 t", _panel.RemainingText.text);
            Assert.AreEqual("4 g/t", _panel.GradeText.text);
            Assert.AreEqual("3 / 10 · 3 / 10", _panel.HardnessText.text);
            Assert.AreEqual("3 / 10", _panel.DifficultyText.text);
            Assert.AreEqual("0 / 3", _panel.WorkersText.text);
            Assert.AreEqual("0.00 t", _panel.ProducedText.text);
            Assert.AreEqual("Stop", _panel.StopButtonText.text);

            Select(_b);
            Assert.AreEqual(_b.Id, _panel.ShownVeinId, "follows the new selection");
            Assert.AreEqual("Test Vein B", _panel.TitleText.text);
            Assert.AreEqual("2,000.00 / 2,000.00 t", _panel.RemainingText.text);
            Assert.AreEqual("9 g/t", _panel.GradeText.text);
            Assert.AreEqual("6 / 10 · 5 / 10", _panel.HardnessText.text);
            Assert.AreEqual("5 / 10", _panel.DifficultyText.text);
            Assert.AreEqual("0 / 2", _panel.WorkersText.text);

            Select(null);
            Assert.IsFalse(_panel.IsOpen, "closes when nothing is selected");
            Assert.AreEqual(GameId.None, _panel.ShownVeinId);
        }

        [Test]
        public void LiveChanges_AppearWhileOpen()
        {
            Select(_a);
            _veins.TryTakeOre(_a.Id, 1_250, out _);
            _veins.TryAddWorker(_a.Id, new GameId(EntityKind.Worker, 1));
            _panel.Refresh();
            Assert.AreEqual("3,198.75 / 3,200.00 t", _panel.RemainingText.text);
            Assert.AreEqual("1.25 t", _panel.ProducedText.text);
            Assert.AreEqual("1 / 3", _panel.WorkersText.text);

            _veins.TryTakeOre(_b.Id, 100_000, out _);
            _panel.Refresh();
            Assert.AreEqual("3,198.75 / 3,200.00 t", _panel.RemainingText.text, "changes to another vein do not show here");
        }

        [Test]
        public void StopButton_StopsAndResumesTheShownVein()
        {
            Select(_a);
            _panel.StopButton.onClick.Invoke();
            Assert.IsTrue(_veins.TryGet(_a.Id, out OreVeinState a));
            Assert.IsTrue(a.IsStopped);
            Assert.AreEqual("Stopped", _panel.StatusText.text);
            Assert.AreEqual("Resume", _panel.StopButtonText.text);
            Assert.IsTrue(_veins.TryGet(_b.Id, out OreVeinState b));
            Assert.IsFalse(b.IsStopped, "other vein untouched");

            _panel.StopButton.onClick.Invoke();
            Assert.IsFalse(a.IsStopped);
            Assert.AreEqual("Mining", _panel.StatusText.text);
            Assert.AreEqual("Stop", _panel.StopButtonText.text);
        }

        [Test]
        public void DepletedVein_ShowsDepleted_AndCannotBeStopped()
        {
            _veins.TryTakeOre(_b.Id, 2_000_000, out _); // all of vein B (2,000 t since STEP 133)
            Select(_b);
            Assert.AreEqual("Depleted", _panel.StatusText.text);
            Assert.AreEqual("0.00 / 2,000.00 t", _panel.RemainingText.text);
            Assert.AreEqual("2,000.00 t", _panel.ProducedText.text);
            Assert.IsFalse(_panel.StopButton.interactable);
        }

        [Test]
        public void CloseButton_AndNonVeinSelection_ClosePanel()
        {
            Select(_a);
            _panel.CloseButton.onClick.Invoke();
            Assert.IsNull(_selection.Current, "close clears the selection");
            Assert.IsFalse(_panel.IsOpen);

            SelectableObject building = Object.FindObjectsByType<SelectableObject>(FindObjectsSortMode.None)
                .First(s => s.Kind == EntityKind.Building);
            Select(_a);
            Select(building);
            Assert.IsFalse(_panel.IsOpen, "a building is not a vein");
        }
    }
}
