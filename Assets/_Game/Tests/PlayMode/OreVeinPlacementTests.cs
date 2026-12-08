using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 047: the two test veins in the scene come from the vein prefab, are linked to their runtime state by site key,
    /// have one work spot per allowed worker and an ore drop point outside the rock, and show those spots only while selected.
    /// (장면의 시험 광맥 2개: Prefab, 자리 이름으로 상태 ID 연결, 인원 수만큼 작업 위치, 바위 밖 위치, 선택했을 때만 표시)
    /// </summary>
    public class OreVeinPlacementTests
    {
        private OreVeinView[] _views;
        private SelectionController _selection;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null; // Start() links the views
            _views = Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None).OrderBy(v => v.SiteKey).ToArray();
            _selection = Object.FindAnyObjectByType<SelectionController>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_selection != null)
            {
                _selection.SetSelection(null);
            }
        }

        [Test]
        public void TwoVeins_AreLinkedToTheirOwnState()
        {
            Assert.AreEqual(2, _views.Length);
            OreVeins veins = MiningSystem.Current.Veins;
            var ids = new HashSet<GameId>();
            foreach (OreVeinView view in _views)
            {
                Assert.IsEmpty(view.Validate(), string.Join(" | ", view.Validate()));
                Assert.IsTrue(view.VeinId.IsValid, view.name + " linked");
                Assert.AreEqual(veins.FindBySite(view.SiteKey), view.VeinId);
                Assert.AreEqual(view.VeinId, view.GetComponent<SelectableObject>().Id, "selection sees the vein id");
                Assert.IsTrue(veins.TryGet(view.VeinId, out OreVeinState state));
                Assert.AreSame(view.Definition, state.Definition, view.name + " card matches its state");
                Assert.IsTrue(ids.Add(view.VeinId), "ids differ");
            }
            Assert.AreEqual("Vein_TestA", _views[0].name);
            Assert.AreEqual("test_a", _views[0].SiteKey);
            Assert.AreEqual("Vein_TestB", _views[1].name);
        }

        [Test]
        public void WorkSpots_MatchWorkerLimit_AndStandOutsideTheRock()
        {
            foreach (OreVeinView view in _views)
            {
                Collider rock = view.GetComponentInChildren<Collider>();
                Assert.AreEqual(view.Definition.MaxWorkers, view.WorkSpots.Count, view.name + " one spot per worker");

                var points = view.WorkSpots.Select(s => s.position).ToList();
                points.Add(view.OreDropPoint.position);
                foreach (Vector3 p in points)
                {
                    Assert.AreEqual(0f, p.y, 0.01f, view.name + " spot on the ground");
                    Vector3 probe = p + Vector3.up * 0.5f;
                    Assert.Greater(Vector3.Distance(rock.ClosestPoint(probe), probe), 0.3f, view.name + " spot is outside the rock");
                    Assert.IsFalse(Physics.CheckSphere(probe, 0.4f, ~0, QueryTriggerInteraction.Ignore), view.name + " spot is free of colliders at " + p);
                }
                for (int i = 0; i < points.Count; i++)
                {
                    for (int j = i + 1; j < points.Count; j++)
                    {
                        Assert.Greater(Vector3.Distance(points[i], points[j]), 1.5f, view.name + " spots are apart");
                    }
                }
            }
        }

        [Test]
        public void SpotMarkers_ShowOnlyForTheSelectedVein()
        {
            Assert.IsNotNull(_selection);
            Assert.IsNotNull(_selection.GetComponent<VeinSpotMarkers>(), "marker display next to the selection");
            OreVeinView a = _views[0];
            OreVeinView b = _views[1];
            Assert.IsFalse(a.MarkersVisible);
            Assert.IsFalse(b.MarkersVisible);
            Assert.IsFalse(AnyMarkerActive(a));

            _selection.SetSelection(a.GetComponent<SelectableObject>());
            Assert.IsTrue(a.MarkersVisible);
            Assert.AreEqual(a.WorkSpots.Count + 1, ActiveMarkers(a), "work spots + drop point");
            Assert.IsFalse(b.MarkersVisible);

            _selection.SetSelection(b.GetComponent<SelectableObject>());
            Assert.IsFalse(a.MarkersVisible, "previous vein hidden");
            Assert.IsFalse(AnyMarkerActive(a));
            Assert.IsTrue(b.MarkersVisible);
            Assert.AreEqual(b.WorkSpots.Count + 1, ActiveMarkers(b), "vein B shows only its 2 used spots + drop point");

            _selection.SetSelection(null);
            Assert.IsFalse(b.MarkersVisible);
            Assert.IsFalse(AnyMarkerActive(b));
        }

        private static int ActiveMarkers(OreVeinView view) =>
            view.GetComponentsInChildren<Transform>(true).Count(t => t.name == OreVeinView.MarkerName && t.gameObject.activeInHierarchy);

        private static bool AnyMarkerActive(OreVeinView view) => ActiveMarkers(view) > 0;
    }
}
