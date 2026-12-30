using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 036: tap selection in the real test mine — selectable layer, facility / miner / vein kinds,
    /// small-object tolerance, empty tap clears, blocked input ignored, selection outline.
    /// (탭 선택: 선택 가능 레이어, 시설·광부·광맥 구분, 작은 물체 허용 범위, 빈 곳 탭 해제, 입력 차단, 선택 표시)
    /// </summary>
    public class SelectionTests
    {
        private const float Dt = 1f / 30f;
        private Camera _cam;
        private QuarterViewCameraController _cameraController;
        private SelectionController _selection;
        private SelectionHighlight _highlight;
        private int _changes;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            Camera.main.GetComponent<QuarterViewCamera>().FitWholeArea(); // the game opens closer (STEP 111); these tests use the whole-mine view
            _cam = Camera.main;
            _cameraController = _cam.GetComponent<QuarterViewCameraController>();
            _selection = _cam.GetComponent<SelectionController>();
            _highlight = Object.FindAnyObjectByType<SelectionHighlight>();
            Assert.IsNotNull(_selection, "Main Camera has a SelectionController");
            Assert.IsNotNull(_highlight, "scene has a SelectionHighlight");
            _cameraController.enabled = false; // tests drive input; real mouse must not interfere
            _selection.enabled = false;
            _changes = 0;
            _selection.SelectionChanged += CountChange;
        }

        [TearDown]
        public void Unsubscribe()
        {
            if (_selection != null)
            {
                _selection.SelectionChanged -= CountChange;
            }
        }

        private void CountChange(SelectableObject _) => _changes++;

        private void Tap(Vector2 screen, bool inputEnabled = true)
        {
            _selection.ProcessFrame(new List<InputCommand> { InputCommand.Tap(screen) }, inputEnabled);
            _highlight.Refresh();
        }

        /// <summary>The truck scale box is switched off in the game since STEP 119-B (KI-024); these tests switch it back on for themselves.</summary>
        private static void ShowScaleBox(string name)
        {
            GameObject.Find("TestMine/ScaleReference").transform.Find(name).gameObject.SetActive(true);
        }

        private static SelectableObject Find(string path)
        {
            GameObject go = GameObject.Find(path);
            Assert.IsNotNull(go, path);
            SelectableObject s = go.GetComponent<SelectableObject>();
            Assert.IsNotNull(s, path + " is selectable");
            return s;
        }

        private Vector2 ScreenOf(Vector3 world) => _cam.WorldToScreenPoint(world);

        private Vector2 ScreenOfBody(SelectableObject s)
        {
            Bounds b = s.GetComponentInChildren<Collider>().bounds;
            return ScreenOf(new Vector3(b.center.x, b.max.y, b.center.z)); // top center: visible from above
        }

        [Test]
        public void Scene_SelectableObjects_AreSetUp()
        {
            int layer = SelectableObject.Layer;
            string[] buildings = { "OreStorage", "Crusher", "GoldProcessing", "GoldVault", "GuardPost" };
            foreach (string b in buildings)
            {
                Assert.AreEqual(EntityKind.Building, Find("TestMine/Buildings/" + b).Kind, b);
            }
            Assert.AreEqual(EntityKind.OreVein, Find("TestMine/OreVeins/Vein_TestA").Kind);
            Assert.AreEqual(EntityKind.OreVein, Find("TestMine/OreVeins/Vein_TestB").Kind);
            Assert.AreEqual(EntityKind.Worker, Find("TestMine/ScaleReference/Miner_1.75m").Kind);
            ShowScaleBox("DumpTruck_2.6x3x7m");
            Assert.AreEqual(EntityKind.Equipment, Find("TestMine/ScaleReference/DumpTruck_2.6x3x7m").Kind);

            foreach (SelectableObject s in Object.FindObjectsByType<SelectableObject>(FindObjectsSortMode.None))
            {
                Assert.IsFalse(string.IsNullOrEmpty(s.DisplayName));
                foreach (Collider c in s.GetComponentsInChildren<Collider>())
                {
                    Assert.AreEqual(layer, c.gameObject.layer, c.name + " collider is on the Selectable layer");
                }
            }
            Assert.AreNotEqual(layer, GameObject.Find("TestMine/Map/Ground").layer, "ground is not selectable");
            Assert.AreNotEqual(layer, GameObject.Find("TestMine/Map/TestSpace").layer, "test space is not selectable");
            Assert.AreNotEqual(layer, GameObject.Find("TestMine/Map/Boundary/Boundary_North").layer, "boundary is not selectable");
        }

        [Test]
        public void TapBuilding_SelectsFacility()
        {
            SelectableObject crusher = Find("TestMine/Buildings/Crusher");
            Tap(ScreenOfBody(crusher));
            Assert.AreSame(crusher, _selection.Current);
            Assert.AreEqual(EntityKind.Building, _selection.Current.Kind);
            Assert.AreEqual(1, _changes);

            Tap(ScreenOfBody(crusher));
            Assert.AreEqual(1, _changes, "tapping the same object again is not a change");
        }

        [Test]
        public void TapMiner_SelectsWorker_EvenWhenFarAway()
        {
            SelectableObject miner = Find("TestMine/ScaleReference/Miner_1.75m");
            Tap(ScreenOf(miner.transform.position));
            Assert.AreSame(miner, _selection.Current);
            Assert.AreEqual(EntityKind.Worker, _selection.Current.Kind, "miner and facility are told apart");
        }

        [Test]
        public void TapNearSmallObject_WithinTolerance_Selects()
        {
            SelectableObject miner = Find("TestMine/ScaleReference/Miner_1.75m");
            Vector2 center = ScreenOf(miner.transform.position);
            // Step sideways, away from the second miner standing 1 m away, just beside the 0.5 m body.
            Vector2 toOther = (ScreenOf(Find("TestMine/ScaleReference/Miner_1.75m (2)").transform.position) - center).normalized;
            Vector2 offset = new Vector2(-toOther.y, toOther.x) * (_selection.TapTolerancePixels * 0.5f + 4f);
            Assert.IsFalse(Physics.Raycast(_cam.ScreenPointToRay(center - offset), 2000f, 1 << SelectableObject.Layer),
                "precondition: an exact ray beside the miner misses it");
            Tap(center - offset);
            Assert.AreSame(miner, _selection.Current, "a tap a few millimeters beside a tiny object still picks it");
        }

        [Test]
        public void TapEmptyGround_ClearsSelection()
        {
            Tap(ScreenOfBody(Find("TestMine/Buildings/GoldVault")));
            Assert.IsNotNull(_selection.Current);

            Tap(ScreenOf(new Vector3(0f, 0f, 14f))); // open ground between the storage and the veins
            Assert.IsNull(_selection.Current);
            Assert.AreEqual(2, _changes);

            Tap(ScreenOf(new Vector3(13f, 0f, -4f))); // 4 m from the miners: outside the tolerance
            Assert.IsNull(_selection.Current, "far from everything selects nothing");
        }

        [Test]
        public void BlockedInput_IgnoresTaps()
        {
            Tap(ScreenOfBody(Find("TestMine/Buildings/GuardPost")), inputEnabled: false);
            Assert.IsNull(_selection.Current);
            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void CameraCommands_DoNotChangeSelection()
        {
            SelectableObject vein = Find("TestMine/OreVeins/Vein_TestB");
            Tap(ScreenOfBody(vein));
            Assert.AreSame(vein, _selection.Current);
            Assert.AreEqual(EntityKind.OreVein, _selection.Current.Kind);

            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            _selection.ProcessFrame(new List<InputCommand>
            {
                InputCommand.Pan(c, new Vector2(20f, 0f)), InputCommand.Zoom(c, 1.2f), InputCommand.Rotate(c, 10f),
            }, true);
            Assert.AreSame(vein, _selection.Current, "only taps select");
        }

        [Test]
        public void AfterRotationAndZoom_TapStillPicksCorrectObject()
        {
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            _cameraController.ProcessFrame(new List<InputCommand> { InputCommand.Zoom(c, 2f) }, 2, true, Dt);
            _cameraController.ProcessFrame(new List<InputCommand> { InputCommand.Rotate(c, 120f) }, 2, true, Dt);
            SelectableObject storage = Find("TestMine/Buildings/OreStorage");
            Tap(ScreenOfBody(storage));
            Assert.AreSame(storage, _selection.Current);
        }

        [Test]
        public void Highlight_OutlinesSelection_AndHidesWhenCleared()
        {
            Assert.IsFalse(_highlight.IsVisible, "nothing selected at start");
            SelectableObject storage = Find("TestMine/Buildings/OreStorage");
            Tap(ScreenOfBody(storage));
            Assert.IsTrue(_highlight.IsVisible);
            Assert.AreSame(storage, _highlight.Target);

            Bounds b = storage.GetComponentInChildren<Collider>().bounds;
            Vector3 min = _highlight.GetCorner(0);
            Vector3 max = _highlight.GetCorner(2);
            Assert.Less(min.x, b.min.x); Assert.Less(min.z, b.min.z);
            Assert.Greater(max.x, b.max.x); Assert.Greater(max.z, b.max.z);
            Assert.Less(max.x - min.x, b.size.x + 3f, "outline hugs the footprint");
            Assert.That(min.y, Is.InRange(0.01f, 0.2f), "just above the ground");

            Tap(ScreenOf(new Vector3(0f, 0f, 14f)));
            Assert.IsFalse(_highlight.IsVisible);
        }

        [Test]
        public void Highlight_StaysReadable_WhenZoomedOut()
        {
            SelectableObject miner = Find("TestMine/ScaleReference/Miner_1.75m");
            Tap(ScreenOf(miner.transform.position));
            float farWidth = _highlight.LineWidth;
            Vector3 c0 = _highlight.GetCorner(0), c2 = _highlight.GetCorner(2);
            Assert.GreaterOrEqual(c2.x - c0.x, 1.8f - 1e-3f, "a miner's outline has a visible minimum size");

            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < 10; i++)
            {
                _cameraController.ProcessFrame(new List<InputCommand> { InputCommand.Zoom(c, 1.5f) }, 2, true, Dt);
            }
            _highlight.Refresh();
            Assert.Greater(farWidth, _highlight.LineWidth, "line is thicker when far so it looks the same on screen");
        }

        [UnityTest]
        public IEnumerator DestroyedSelection_IsCleared()
        {
            ShowScaleBox("DumpTruck_2.6x3x7m");
            yield return null;
            SelectableObject truck = Find("TestMine/ScaleReference/DumpTruck_2.6x3x7m");
            Tap(ScreenOfBody(truck));
            Assert.AreSame(truck, _selection.Current);
            Assert.AreEqual(EntityKind.Equipment, _selection.Current.Kind);

            Object.Destroy(truck.gameObject);
            yield return null;
            _selection.ProcessFrame(new List<InputCommand>(), true);
            _highlight.Refresh();
            Assert.IsTrue(_selection.Current == null);
            Assert.IsFalse(_highlight.IsVisible);
        }
    }
}
