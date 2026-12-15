using System.Collections.Generic;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 097: upgrading buildings. 3 levels; each costs the build cost × the level once; the level's capacity, speed and upkeep
    /// bonuses come from the card; the top level, a building built in the game and too little money are refused; a failing effect puts
    /// the level and the money back. Also the card values of the real cards and the machine bonus rule.
    /// (건물 업그레이드: 단계별 비용 한 번, 카드 값, 최고 단계·새 건물·돈 부족 거절, 실패하면 되돌림, 실제 카드 값)
    /// </summary>
    public class BuildingUpgradesTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<BuildingUpgradedEvent> _upgraded = new List<BuildingUpgradedEvent>();
        private EventBus _bus;
        private Wallet _wallet;
        private BuildingRegistry _buildings;
        private BuildingDefinition _card;
        private GameId _startingId;
        private GameId _builtId;
        private int _nextTransaction;
        private int _applied;
        private bool _applyWorks;

        [SetUp]
        public void SetUp()
        {
            _card = Card();
            _bus = new EventBus();
            _upgraded.Clear();
            _bus.Subscribe<BuildingUpgradedEvent>(e => _upgraded.Add(e));
            _wallet = new Wallet(_bus, 10_000, Money.MaxAmount);
            _buildings = new BuildingRegistry(id => id == _card.DefinitionId ? _card : null);
            _startingId = new GameId(EntityKind.Building, 1);
            _builtId = new GameId(EntityKind.Building, 2);
            Assert.AreEqual(BuildingResult.Success, _buildings.TryAdd(_startingId, _card, new Vector2Int(4, 2), BuildingRotation.Deg0, GameId.None, out _));
            _buildings.RememberAsNewGame();
            Assert.AreEqual(BuildingResult.Success, _buildings.TryAdd(_builtId, _card, new Vector2Int(0, 2), BuildingRotation.Deg0, GameId.None, out _));
            _nextTransaction = 0;
            _applied = 0;
            _applyWorks = true;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                Object.DestroyImmediate(o);
            }
            _made.Clear();
        }

        private BuildingUpgrades Upgrades() => new BuildingUpgrades(_buildings, _wallet, () => new GameId(EntityKind.Transaction, ++_nextTransaction),
            b =>
            {
                _applied++;
                return _applyWorks;
            },
            _bus);

        private BuildingDefinition Card()
        {
            var card = ScriptableObject.CreateInstance<BuildingDefinition>();
            _made.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = "building.test";
            so.FindProperty("_displayName").stringValue = "Test Vault";
            so.FindProperty("_category").intValue = (int)BuildingCategory.GoldVault;
            so.FindProperty("_footprintCells").vector2IntValue = new Vector2Int(2, 2);
            so.FindProperty("_entranceCell").vector2IntValue = new Vector2Int(1, -1);
            so.FindProperty("_buildCost").longValue = 1000;
            so.FindProperty("_operatingCostPerDay").longValue = 20;
            so.FindProperty("_storageCapacity").floatValue = 100f;
            so.FindProperty("_maxUpgradeLevel").intValue = 3;
            SerializedProperty levels = so.FindProperty("_upgradeLevels");
            levels.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                SerializedProperty l = levels.GetArrayElementAtIndex(i);
                l.FindPropertyRelative("_cost").longValue = 1000 * (i + 1);
                l.FindPropertyRelative("_capacityBonusPercent").intValue = 50 * (i + 1);
                l.FindPropertyRelative("_speedBonusPercent").intValue = 0;
                l.FindPropertyRelative("_upkeepBonusPercent").intValue = 25 * (i + 1);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsEmpty(card.Validate());
            return card;
        }

        [Test]
        public void Upgrade_PaysTheLevelPriceOnce_RaisesTheLevel_AppliesIt_AndTellsOnce()
        {
            BuildingUpgrades upgrades = Upgrades();
            Assert.AreEqual(1000, BuildingUpgrades.NextCost(_buildings.Buildings[0]));
            Assert.AreEqual(BuildingUpgradeResult.Success, upgrades.TryUpgrade(_startingId, out long cost));
            Assert.AreEqual(1000, cost);
            Assert.AreEqual(9000, _wallet.Balance);
            Assert.AreEqual(1, _buildings.Buildings[0].UpgradeLevel);
            Assert.AreEqual(1, _applied);
            Assert.AreEqual(1, _upgraded.Count);
            Assert.AreEqual(1, _upgraded[0].Level);
            Assert.IsTrue(_upgraded[0].TransactionId.IsValid);

            Assert.AreEqual(BuildingUpgradeResult.Success, upgrades.TryUpgrade(_startingId, out cost));
            Assert.AreEqual(2000, cost, "level 2 costs the build cost × 2");
            Assert.AreEqual(BuildingUpgradeResult.Success, upgrades.TryUpgrade(_startingId, out cost));
            Assert.AreEqual(3000, cost);
            Assert.AreEqual(4000, _wallet.Balance, "$1,000 + $2,000 + $3,000");
            Assert.AreEqual(3, _buildings.Buildings[0].UpgradeLevel);

            Assert.AreEqual(BuildingUpgradeResult.MaxLevel, upgrades.TryUpgrade(_startingId, out cost), "no level 4");
            Assert.AreEqual(0, cost);
            Assert.AreEqual(4000, _wallet.Balance);
            Assert.AreEqual(3, _upgraded.Count);
        }

        [Test]
        public void TheCard_GivesEachLevelsCapacityUpkeepAndSpeed()
        {
            Assert.Greater(_card.StorageCapacityBaseUnits, 0);
            Assert.AreEqual(_card.StorageCapacityBaseUnits, _card.StorageCapacityAt(0), "level 0 is the card's capacity");
            Assert.AreEqual(_card.StorageCapacityBaseUnits * 3 / 2, _card.StorageCapacityAt(1));
            Assert.AreEqual(_card.StorageCapacityBaseUnits * 2, _card.StorageCapacityAt(2));
            Assert.AreEqual(_card.StorageCapacityBaseUnits * 5 / 2, _card.StorageCapacityAt(3));
            Assert.AreEqual(20, _card.OperatingCostAt(0));
            Assert.AreEqual(25, _card.OperatingCostAt(1));
            Assert.AreEqual(35, _card.OperatingCostAt(3));
            Assert.AreEqual(0, _card.SpeedBonusAt(2));
        }

        [Test]
        public void BuiltBuildings_TooLittleMoney_AndUnknownBuildings_AreRefused()
        {
            BuildingUpgrades upgrades = Upgrades();
            Assert.AreEqual(BuildingUpgradeResult.NotWorking, upgrades.TryUpgrade(_builtId, out _), "built buildings do not work yet (KI-030)");
            Assert.AreEqual(BuildingUpgradeResult.NotFound, upgrades.TryUpgrade(new GameId(EntityKind.Building, 99), out _));
            var poor = new Wallet(_bus, 999, Money.MaxAmount);
            var poorUpgrades = new BuildingUpgrades(_buildings, poor, () => new GameId(EntityKind.Transaction, ++_nextTransaction), b => true, _bus);
            Assert.AreEqual(BuildingUpgradeResult.NotEnoughMoney, poorUpgrades.CanUpgrade(_startingId));
            Assert.AreEqual(BuildingUpgradeResult.NotEnoughMoney, poorUpgrades.TryUpgrade(_startingId, out _));
            Assert.AreEqual(999, poor.Balance);
            Assert.AreEqual(0, _buildings.Buildings[0].UpgradeLevel);
            Assert.AreEqual(0, _upgraded.Count);
        }

        [Test]
        public void WhenTheEffectCannotBeApplied_TheLevelAndTheMoneyGoBack()
        {
            _applyWorks = false;
            BuildingUpgrades upgrades = Upgrades();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("could not be applied"));
            Assert.AreEqual(BuildingUpgradeResult.ApplyFailed, upgrades.TryUpgrade(_startingId, out long cost));
            Assert.AreEqual(0, cost);
            Assert.AreEqual(0, _buildings.Buildings[0].UpgradeLevel);
            Assert.AreEqual(10_000, _wallet.Balance, "paid back");
            Assert.AreEqual(2, _applied, "the new level, then the old one again");
            Assert.AreEqual(0, _upgraded.Count);
        }

        [Test]
        public void TheLevelIsSaved_AndRefusedOutsideTheCardsRange()
        {
            Assert.AreEqual(BuildingResult.InvalidLevel, _buildings.TrySetLevel(_startingId, 4));
            Assert.AreEqual(BuildingResult.Success, _buildings.TrySetLevel(_startingId, 2));
            BuildingSaveData saved = _buildings.CaptureState();
            var again = new BuildingRegistry(id => id == _card.DefinitionId ? _card : null);
            again.Restore(saved);
            Assert.IsTrue(again.TryGet(_startingId, out BuildingState b));
            Assert.AreEqual(2, b.UpgradeLevel);
        }

        [Test]
        public void RealCards_HaveThreeLevels_PricedAtTheBuildCostTimesTheLevel()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BuildingDefinition", new[] { "Assets/_Game/Data/Configs/Buildings" }))
            {
                var card = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsEmpty(card.Validate(), card.name);
                if (card.Category == BuildingCategory.GuardPost)
                {
                    Assert.AreEqual(0, card.MaxUpgradeLevel, "the guard post does nothing yet");
                    continue;
                }
                Assert.AreEqual(3, card.MaxUpgradeLevel, card.name);
                for (int level = 1; level <= 3; level++)
                {
                    BuildingUpgradeLevel up = card.UpgradeAt(level);
                    Assert.AreEqual(card.BuildCost * level, up.Cost, card.name + " level " + level);
                    Assert.AreEqual(25 * level, up.UpkeepBonusPercent, card.name);
                    Assert.AreEqual(card.StoredResources.Count > 0 ? 50 * level : 0, up.CapacityBonusPercent, card.name);
                    bool works = card.Category == BuildingCategory.Crusher || card.Category == BuildingCategory.GoldProcessing;
                    Assert.AreEqual(works ? 25 * level : 0, up.SpeedBonusPercent, card.name);
                }
            }
        }

        [Test]
        public void MachineBonus_And_Texts()
        {
            Assert.AreEqual(1000, EquipmentUpgrades.Boosted(1000, 0));
            Assert.AreEqual(1200, EquipmentUpgrades.Boosted(1000, 1));
            Assert.AreEqual(1600, EquipmentUpgrades.Boosted(1000, 3));
            Assert.AreEqual("1 / 3 (+50% space)", UpgradeFormat.LevelText(1, 3, 50, "space"));
            Assert.AreEqual("0 / 3", UpgradeFormat.LevelText(0, 3, 0, "space"));
            Assert.AreEqual("-", UpgradeFormat.LevelText(0, 0, 0, "space"));
            Assert.AreEqual("2 / 3 (+100% space, +50% speed)", UpgradeFormat.LevelText(2, 3, 100, 50));
            Assert.AreEqual("3 / 3 (+75% speed)", UpgradeFormat.LevelText(3, 3, 0, 75));
            Assert.AreEqual("0 / 3", UpgradeFormat.LevelText(0, 3, 0, 0));
            Assert.AreEqual("Upgrade $2,000", UpgradeFormat.ButtonText(2000));
            Assert.AreEqual("Upgraded Basic Gold Vault to level 2 (-$2,000)", UpgradeFormat.UpgradedText("Basic Gold Vault", 2, 2000));
        }
    }
}
