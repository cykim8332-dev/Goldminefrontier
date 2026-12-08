using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 047: the ore vein prefab has a selectable rock collider, work spots, an ore drop point and hidden markers.
    /// (광맥 Prefab: 선택 레이어 충돌체, 작업 위치, 광석 내려놓는 위치, 숨겨진 표시)
    /// </summary>
    public class OreVeinPrefabTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/Mining/OreVein.prefab";

        [Test]
        public void Prefab_HasSelectableRock_Spots_AndDropPoint()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);

            var selectable = prefab.GetComponent<SelectableObject>();
            Assert.IsNotNull(selectable);
            Assert.AreEqual(EntityKind.OreVein, selectable.Kind);
            Assert.IsNotNull(prefab.GetComponent<OreVeinView>());

            Transform rock = prefab.transform.Find("Rock");
            Assert.IsNotNull(rock);
            Assert.IsNotNull(rock.GetComponent<Collider>(), "rock can be tapped");
            Assert.AreEqual(SelectableObject.Layer, rock.gameObject.layer, "rock collider on the Selectable layer");
            Assert.AreEqual(1, prefab.GetComponentsInChildren<Collider>(true).Length, "only the rock has a collider");

            Transform spots = prefab.transform.Find("WorkSpots");
            Assert.IsNotNull(spots);
            Assert.GreaterOrEqual(spots.childCount, 3);
            foreach (Transform spot in spots)
            {
                Transform marker = spot.Find(OreVeinView.MarkerName);
                Assert.IsNotNull(marker, spot.name + " has a marker");
                Assert.IsFalse(marker.gameObject.activeSelf, spot.name + " marker hidden by default");
                Assert.AreEqual(0f, spot.localPosition.y, 0.001f, spot.name + " on the ground");
            }
            Transform drop = prefab.transform.Find("OreDropPoint");
            Assert.IsNotNull(drop);
            Assert.IsNotNull(drop.Find(OreVeinView.MarkerName));
            Assert.IsFalse(drop.Find(OreVeinView.MarkerName).gameObject.activeSelf);
        }
    }
}
