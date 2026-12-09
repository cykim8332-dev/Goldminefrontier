using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 030: world unit, grid and asset size standard.
    /// (월드 단위·건설 격자·에셋 크기 기준 검사)
    /// </summary>
    public class WorldScaleTests
    {
        [Test]
        public void MinerWalkSpeed_IsTheDevelopersChoice()
        {
            Assert.AreEqual(2.5f, WorldScale.MinerWalkSpeed, "STEP 061 developer decision");
            Assert.IsTrue(GoldMineFrontier.AI.CharacterMover.IsWithinArrival(new UnityEngine.Vector3(1f, 0f, 1f), new UnityEngine.Vector3(1.2f, 5f, 1.1f)), "height does not matter");
            Assert.IsFalse(GoldMineFrontier.AI.CharacterMover.IsWithinArrival(UnityEngine.Vector3.zero, new UnityEngine.Vector3(0.31f, 0f, 0f)));
        }

        [Test]
        public void BaseUnits_AreFixed()
        {
            Assert.AreEqual(1f, WorldScale.MetersPerUnit);
            Assert.AreEqual(0f, WorldScale.GroundHeight);
            Assert.AreEqual(2f, WorldScale.CellSize);
            Assert.AreEqual(4f, WorldScale.CellsToMeters(2));
            Assert.AreEqual(WorldScale.CellsToMeters(2), WorldScale.RoadWidth, "one truck lane = 2 cells");
        }

        [Test]
        public void SizeStandards_AreConsistent()
        {
            Assert.That(WorldScale.MinerHeight, Is.InRange(WorldScale.MinerHeightRange.x, WorldScale.MinerHeightRange.y));
            Assert.Less(WorldScale.MinerHeightRange.x, WorldScale.MinerHeightRange.y);

            // A truck must fit its lane with some margin, and be taller than a person.
            Assert.Less(WorldScale.DumpTruckSize.x, WorldScale.RoadWidth - 0.5f);
            Assert.Greater(WorldScale.DumpTruckSize.y, WorldScale.MinerHeight);
            Assert.Greater(WorldScale.DumpTruckSize.z, WorldScale.DumpTruckSize.x, "trucks are longer than wide (+Z forward)");
            Assert.Greater(WorldScale.ExcavatorSize.z, WorldScale.ExcavatorSize.x);
        }

        [Test]
        public void IsOnGrid_ChecksFootprintEdges()
        {
            var origin = new Vector2(-30, -30);
            Assert.IsTrue(WorldScale.IsOnGrid(new Vector2(12, -18), new Vector2Int(2, 2), origin), "even cells: center on a grid line");
            Assert.IsTrue(WorldScale.IsOnGrid(new Vector2(-15, -11), new Vector2Int(3, 3), origin), "odd cells: center in a cell middle");
            Assert.IsTrue(WorldScale.IsOnGrid(new Vector2(-2, 1), new Vector2Int(4, 3), origin));
            Assert.IsFalse(WorldScale.IsOnGrid(new Vector2(-16, -10), new Vector2Int(3, 3), origin));
            Assert.IsFalse(WorldScale.IsOnGrid(new Vector2(12.5f, -18), new Vector2Int(2, 2), origin));
        }

        [Test]
        public void BuildingDefinitions_FitInsideTestMine()
        {
            const float mineSize = 60f;
            Assert.AreEqual(0f, mineSize % WorldScale.CellSize, "mine edge must be whole cells");
            foreach (string guid in AssetDatabase.FindAssets("t:BuildingDefinition"))
            {
                var def = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.LessOrEqual(WorldScale.CellsToMeters(def.FootprintCells.x), mineSize / 2, def.DefinitionId);
                Assert.LessOrEqual(WorldScale.CellsToMeters(def.FootprintCells.y), mineSize / 2, def.DefinitionId);
            }
        }
    }
}
