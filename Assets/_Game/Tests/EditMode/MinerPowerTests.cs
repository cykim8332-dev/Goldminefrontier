using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 065: mining by the miner's stats — the amount follows each miner's stat efficiency (capped at 150%); strength spares
    /// part of the hardness loss (developer decision), so strong miners gain most on hard rock; a plain miner (100%, no strength)
    /// mines exactly the old amount; broken or unknown miners mine nothing; minute-by-minute production with mixed miners
    /// equals the per-miner rates and loses no fractions.
    /// (능력치 기반 채굴: 능력치 효율·상한 150%, 근력이 경도 감소를 줄임, 보통 광부는 예전과 같음, 잘못된 광부는 0, 분 단위 합 정확)
    /// </summary>
    public class MinerPowerTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";

        private MiningRates _rates;
        private OreVeinDefinition _cardA;
        private OreVeinDefinition _cardB;
        private EventBus _bus;
        private OreVeins _veins;
        private Inventory _inventory;
        private GameId _store;
        private GameId _a;
        private long _next;
        private Dictionary<GameId, MinerPower> _powers;

        [SetUp]
        public void SetUp()
        {
            var rules = AssetDatabase.LoadAssetAtPath<MiningDefinition>("Assets/_Game/Data/Configs/Mining/Mining_Default.asset");
            Assert.IsTrue(MiningRates.TryFrom(rules, out _rates));
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            _next = 0;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) },
                () => new GameId(EntityKind.OreVein, ++_next), k => k == _cardA.DefinitionId ? _cardA : k == _cardB.DefinitionId ? _cardB : null);
            _a = _veins.VeinIds[0];
            _powers = new Dictionary<GameId, MinerPower>();
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private MiningProduction NewProduction()
        {
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200_000) }, () => Next(EntityKind.Storage));
            _store = _inventory.StorageIds[0];
            var production = new MiningProduction(_veins, _inventory, () => _store, _rates, () => Next(EntityKind.Transaction),
                () => Next(EntityKind.OreBatch), 0);
            production.WorkerPower = id => _powers.TryGetValue(id, out MinerPower p) ? p : default;
            return production;
        }

        private GameId AddMiner(GameId vein, int efficiencyPermille, int strength)
        {
            GameId id = Next(EntityKind.Worker);
            _powers[id] = new MinerPower(efficiencyPermille, strength);
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(vein, id));
            return id;
        }

        [Test]
        public void MiningCard_HasTheStrengthRelief()
        {
            Assert.AreEqual(50, _rates.StrengthReliefPercent, "developer decision: strength 100 is spared half the hardness loss");
            Assert.Throws<ArgumentException>(() => new MiningRates(500, 1000, 400, 101));
            Assert.Throws<ArgumentException>(() => new MiningRates(500, 1000, 400, -1));
            Assert.AreEqual(0, new MiningRates(500, 1000, 400).StrengthReliefPercent, "old rates: strength does not matter");
        }

        [Test]
        public void Strength_SparesPartOfTheHardnessLoss_MostOnHardRock()
        {
            // Hardness 10: plain 40% (loss 60%). Strength 100 spares half of the loss: 70%. Strength 50: 55%. Strength 0: 40%.
            Assert.AreEqual(400, MiningCalculator.HardnessPermille(_rates, 10, 0));
            Assert.AreEqual(550, MiningCalculator.HardnessPermille(_rates, 10, 50));
            Assert.AreEqual(700, MiningCalculator.HardnessPermille(_rates, 10, 100));
            // Hardness 3 (vein A): plain 86.7% (loss 13.3%).
            Assert.AreEqual(867, MiningCalculator.HardnessPermille(_rates, 3, 0));
            Assert.AreEqual(900, MiningCalculator.HardnessPermille(_rates, 3, 50));
            Assert.AreEqual(933, MiningCalculator.HardnessPermille(_rates, 3, 100));
            // Softest rock: nothing to spare.
            Assert.AreEqual(1000, MiningCalculator.HardnessPermille(_rates, 1, 0));
            Assert.AreEqual(1000, MiningCalculator.HardnessPermille(_rates, 1, 100));

            for (int hardness = 1; hardness <= OreVeinDefinition.MaxHardness; hardness++)
            {
                int previous = -1;
                for (int strength = 0; strength <= 100; strength++)
                {
                    int value = MiningCalculator.HardnessPermille(_rates, hardness, strength);
                    Assert.GreaterOrEqual(value, previous, "more strength never mines less");
                    Assert.LessOrEqual(value, _rates.SoftestPermille, "never better than the softest rock");
                    previous = value;
                }
            }

            int gainSoft = MiningCalculator.HardnessPermille(_rates, 2, 90) - MiningCalculator.HardnessPermille(_rates, 2, 10);
            int gainHard = MiningCalculator.HardnessPermille(_rates, 10, 90) - MiningCalculator.HardnessPermille(_rates, 10, 10);
            Assert.Greater(gainHard, gainSoft * 5, "the strong miner's lead is much bigger on hard rock");
        }

        [Test]
        public void MinerRate_FollowsStats_CappedAt150Percent()
        {
            for (int hardness = 1; hardness <= OreVeinDefinition.MaxHardness; hardness++)
            {
                Assert.AreEqual(MiningCalculator.EfficiencyPermille(_rates, hardness),
                    MiningCalculator.MinerPermille(_rates, hardness, MinerPower.Standard), "a plain miner mines the old amount");
            }
            Assert.AreEqual(1050, MiningCalculator.MinerPermille(_rates, 10, new MinerPower(1500, 100)), "150% × 70%");
            Assert.AreEqual(200, MiningCalculator.MinerPermille(_rates, 10, new MinerPower(500, 0)), "50% × 40%");
            Assert.AreEqual(1500, MiningCalculator.MinerPermille(_rates, 1, new MinerPower(1500, 100)), "the cap: 150%");
            Assert.AreEqual(0, MiningCalculator.MinerPermille(_rates, 1, new MinerPower(1501, 50)), "above the cap is a broken miner");
            Assert.AreEqual(0, MiningCalculator.MinerPermille(_rates, 3, new MinerPower(0, 50)));
            Assert.AreEqual(0, MiningCalculator.MinerPermille(_rates, 3, new MinerPower(1000, 101)));
            Assert.AreEqual(0, MiningCalculator.MinerPermille(_rates, 3, new MinerPower(1000, -1)));
            Assert.AreEqual(0, MiningCalculator.MinerPermille(_rates, 3, default), "unknown worker");
            Assert.AreEqual(0, MiningCalculator.MinerPermille(default, 3, MinerPower.Standard), "no rates");
            Assert.AreEqual(0, MiningCalculator.MinerPermille(_rates, 11, MinerPower.Standard), "hardness out of range");

            Assert.AreEqual(525, MiningCalculator.MinerKilogramsPerHour(_rates, 10, new MinerPower(1500, 100)), "0.5 t × 105%");
            Assert.AreEqual(433, MiningCalculator.MinerKilogramsPerHour(_rates, 3, MinerPower.Standard), "0.5 t × 86.7%, rounded down");
            Assert.AreEqual(0, MiningCalculator.MinerKilogramsPerHour(default, 3, MinerPower.Standard));
        }

        [Test]
        public void Production_AddsEachMinersOwnRate_WithNoFractionLost()
        {
            MiningProduction production = NewProduction();
            GameId strong = AddMiner(_a, 1500, 100); // 150% × 93.3% = 1,399‰
            GameId weak = AddMiner(_a, 500, 0);      // 50% × 86.7% = 433‰
            Assert.IsTrue(_veins.TryGet(_a, out OreVeinState vein));
            Assert.AreEqual(1399 + 433, production.TeamPermille(vein));
            Assert.AreEqual(699, production.MinerKilogramsPerHour(vein, strong));
            Assert.AreEqual(216, production.MinerKilogramsPerHour(vein, weak));
            for (long minute = 1; minute <= 60; minute++)
            {
                production.ProduceMinute(minute);
            }
            Assert.AreEqual(916, vein.ProducedKilograms, "500 kg/h × 1.832 = 916 kg in one game hour");
            Assert.AreEqual(916, _inventory.GetAmount(_store, ResourceType.RawOre), "all of it in the storage");

            // 7 more hours, the weak miner leaves halfway: the sum is exact (work below 1 kg carried over).
            for (long minute = 61; minute <= 480; minute++)
            {
                if (minute == 241)
                {
                    Assert.AreEqual(VeinResult.Success, _veins.TryRemoveWorker(_a, weak));
                }
                production.ProduceMinute(minute);
            }
            long expectedWork = 500L * 1832 * 240 + 500L * 1399 * 240;
            Assert.AreEqual(expectedWork / MiningCalculator.WorkUnitsPerKilogram, vein.ProducedKilograms);
            Assert.AreEqual(expectedWork % MiningCalculator.WorkUnitsPerKilogram, production.LeftoverWork(_a));
        }

        [Test]
        public void BetterMiners_MineMore_UnknownMinesNothing()
        {
            MiningProduction production = NewProduction();
            Assert.IsTrue(_veins.TryGet(_a, out OreVeinState vein));
            GameId rookie = AddMiner(_a, 700, 20);
            long rookieRate = production.MinerKilogramsPerHour(vein, rookie);
            Assert.AreEqual(VeinResult.Success, _veins.TryRemoveWorker(_a, rookie));
            GameId veteran = AddMiner(_a, 1300, 60);
            Assert.Greater(production.MinerKilogramsPerHour(vein, veteran), rookieRate, "stats decide the amount (completion criterion)");

            GameId stranger = Next(EntityKind.Worker); // not in the power list
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(_a, stranger));
            Assert.AreEqual(0, production.MinerKilogramsPerHour(vein, stranger));
            Assert.AreEqual(MiningCalculator.MinerPermille(_rates, vein.RockHardness, _powers[veteran]), production.TeamPermille(vein),
                "an unknown worker adds nothing");

            production.WorkerPower = null;
            Assert.AreEqual(2L * MiningCalculator.EfficiencyPermille(_rates, vein.RockHardness), production.TeamPermille(vein),
                "no power list: everybody counts as a plain miner (before workers exist)");
        }
    }
}
