using System.Collections;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 091 in the real scene: the build grid covers the mine (30 × 30), and everything already there takes up cells with its kind —
    /// the six buildings exactly on their cards' cells, the vein rocks and work room, the loading / unloading spots, the parking spots,
    /// the truck road and the test space. The development Grid button shows and hides the coloured cells.
    /// (장면 격자: 건물·광맥·작업 자리·적재/하역·주차장·도로·테스트 공간 등록, Grid 버튼 표시)
    /// </summary>
    public class BuildGridSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<GridOverlay>()?.SetShown(false);
        }

        private static BuildGrid Grid => ConstructionSystem.Current.Grid;

        [Test]
        public void Grid_CoversTheMine_AndEveryBuildingTakesExactlyItsCells()
        {
            Assert.IsNotNull(Grid);
            Assert.AreEqual(new Vector2Int(30, 30), Grid.Size);
            Assert.AreEqual(new Vector2Int(-15, -15), Grid.MinCell);
            int buildingCells = 0;
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                Assert.IsTrue(Grid.IsInside(b.Cell, b.Size), b + " is inside the mine");
                foreach (Vector2Int cell in BuildGrid.FootprintCells(b.Cell, b.Card.FootprintCells, b.Rotation))
                {
                    CellOccupant o = Grid.Get(cell);
                    Assert.AreEqual(CellUse.Building, o.Use, b + " at " + cell);
                    Assert.AreEqual(b.Id, o.Owner);
                }
                Assert.AreEqual(b.Size.x * b.Size.y, Grid.CountOwnedBy(b.Id), b + " takes no extra cells");
                buildingCells += b.Size.x * b.Size.y;
            }
            Assert.AreEqual(45, buildingCells, "4×3 + 3×3 + 4×3 + 2×2 + 2×2 + 2×2");
            Assert.AreEqual(45, Grid.CountOf(CellUse.Building));
            int total = 0;
            foreach (CellUse use in (CellUse[])System.Enum.GetValues(typeof(CellUse)))
            {
                total += Grid.CountOf(use);
            }
            Assert.AreEqual(900, total);
            Assert.Greater(Grid.CountOf(CellUse.Free), 500, "most of the mine is still free to build on");
        }

        [Test]
        public void VeinsSpotsParkingRoadAndTestSpace_TakeUpTheirCells()
        {
            foreach (OreVeinView vein in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                Vector2Int rock = BuildGrid.WorldToCell(vein.transform.Find("Rock").position);
                Assert.AreEqual(CellUse.Vein, Grid.Get(rock).Use, vein.name + " rock");
                Assert.AreEqual(vein.VeinId, Grid.Get(rock).Owner);
                foreach (Transform spot in vein.WorkSpots)
                {
                    CellOccupant o = Grid.Get(BuildGrid.WorldToCell(spot.position));
                    Assert.IsTrue(o.Use == CellUse.VeinWork || o.Use == CellUse.Vein, vein.name + " work spot " + spot.name + ": " + o);
                    Assert.AreEqual(vein.VeinId, o.Owner);
                }
                Assert.AreEqual(CellUse.VeinWork, Grid.Get(BuildGrid.WorldToCell(vein.EquipmentSpot.position)).Use, vein.name + " excavator spot");
                Assert.AreEqual(CellUse.VeinWork, Grid.Get(BuildGrid.WorldToCell(vein.OreDropPoint.position)).Use, vein.name + " ore drop point");
            }
            foreach (TransportSpot spot in Object.FindObjectsByType<TransportSpot>(FindObjectsSortMode.None))
            {
                Assert.AreEqual(CellUse.TransportSpot, Grid.Get(BuildGrid.WorldToCell(spot.transform.position)).Use, spot.name);
            }
            foreach (ParkingSpot parking in VehicleSystem.Current.Purchase.Spots)
            {
                Assert.AreEqual(CellUse.Parking, Grid.Get(BuildGrid.WorldToCell(new Vector3(parking.X, 0f, parking.Z))).Use, "parking " + parking);
            }
            TruckRoute route = Object.FindAnyObjectByType<TruckRoute>();
            for (int i = 0; i + 1 < route.Count; i++)
            {
                Vector3 middle = (route.PointAt(i) + route.PointAt(i + 1)) / 2f;
                Assert.IsFalse(Grid.Get(BuildGrid.WorldToCell(middle)).IsFree, "road leg " + i + " at " + middle);
            }
            Assert.Greater(Grid.CountOf(CellUse.Road), 20, "the road runs between the spots");
            Assert.AreEqual(CellUse.TestSpace, Grid.Get(BuildGrid.WorldToCell(new Vector3(18f, 0f, 2f))).Use, "test space centre");
            Assert.AreEqual(CellUse.Free, Grid.Get(BuildGrid.WorldToCell(new Vector3(-24f, 0f, -24f))).Use, "the empty south-west corner");
        }

        [Test]
        public void GridButton_ShowsAndHidesTheColouredCells()
        {
            GridOverlay overlay = Object.FindAnyObjectByType<GridOverlay>();
            Assert.IsNotNull(overlay);
            Assert.IsNotNull(overlay.ToggleButton);
            Assert.IsTrue(overlay.ToggleButton.gameObject.activeSelf, "shown in development builds and the editor");
            Assert.IsFalse(overlay.IsShown);
            overlay.ToggleButton.onClick.Invoke();
            Assert.IsTrue(overlay.IsShown);
            GameObject quad = GameObject.Find("BuildGridOverlay");
            Assert.IsNotNull(quad);
            Assert.IsNull(quad.GetComponent<Collider>(), "not tappable");
            var texture = (Texture2D)quad.GetComponent<Renderer>().sharedMaterial.mainTexture;
            Assert.AreEqual(30 * GridOverlay.PixelsPerCell, texture.width);

            BuildingState vault = null;
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (b.Card.DefinitionId == "building.gold_vault_basic")
                {
                    vault = b;
                }
            }
            Vector2Int local = vault.Cell - Grid.MinCell;
            Color pixel = texture.GetPixel(local.x * GridOverlay.PixelsPerCell + 4, local.y * GridOverlay.PixelsPerCell + 4);
            Color want = GridOverlay.ColorOf(CellUse.Building);
            Assert.AreEqual(want.r, pixel.r, 0.02f, "the vault's cell is building red");
            Assert.AreEqual(want.a, pixel.a, 0.02f);
            Vector2Int empty = BuildGrid.WorldToCell(new Vector3(-24f, 0f, -24f)) - Grid.MinCell;
            Assert.AreEqual(0f, texture.GetPixel(empty.x * GridOverlay.PixelsPerCell + 4, empty.y * GridOverlay.PixelsPerCell + 4).a, 0.01f, "free cells are clear");

            overlay.ToggleButton.onClick.Invoke();
            Assert.IsFalse(overlay.IsShown);
        }
    }
}
