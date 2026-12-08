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
    /// STEP 051: mining and ore stock together — every game minute veins with workers lose ore and the ore storage gains exactly
    /// that ore and its gold; veins deplete without going negative; a full storage makes mining wait without losing ore;
    /// each minute is produced once; minute-by-minute mining equals the calculator's total at any speed; thousands of random
    /// minutes keep ore and gold totals exact.
    /// (채굴·광석 재고 통합: 매장량 감소 = 재고 증가, 고갈, 저장소 포화, 음수 없음, 같은 분 한 번만, 배속 무관, 총량 정확)
    /// </summary>
    public class MiningProductionTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const long Ton = 1000;

        private OreVeinDefinition _cardA;
        private OreVeinDefinition _cardB;
        private MiningRates _rates;
        private EventBus _bus;
        private OreVeins _veins;
        private Inventory _inventory;
        private GameId _store;
        private GameId _a;
        private GameId _b;
        private long _next;

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            var rules = AssetDatabase.LoadAssetAtPath<MiningDefinition>("Assets/_Game/Data/Configs/Mining/Mining_Default.asset");
            Assert.IsNotNull(_cardA);
            Assert.IsNotNull(_cardB);
            Assert.IsTrue(MiningRates.TryFrom(rules, out _rates));
            _next = 0;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) },
                () => new GameId(EntityKind.OreVein, ++_next), FindCard);
            _a = _veins.VeinIds[0];
            _b = _veins.VeinIds[1];
        }

        private OreVeinDefinition FindCard(string key)
        {
            if (key == _cardA.DefinitionId) return _cardA;
            if (key == _cardB.DefinitionId) return _cardB;
            return null;
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private MiningProduction NewProduction(long capacityKilograms, long startMinute = 0)
        {
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, capacityKilograms) },
                () => Next(EntityKind.Storage));
            _store = _inventory.StorageIds[0];
            return new MiningProduction(_veins, _inventory, () => _store, _rates, () => Next(EntityKind.Transaction), () => Next(EntityKind.OreBatch), startMinute);
        }

        private void AddWorkers(GameId vein, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(vein, Next(EntityKind.Worker)));
            }
        }

        private OreVeinState Vein(GameId id)
        {
            Assert.IsTrue(_veins.TryGet(id, out OreVeinState vein));
            return vein;
        }

        private long Stock => _inventory.GetAmount(_store, ResourceType.RawOre);

        private long StockGold => _inventory.GetOreGold(_store, ResourceType.RawOre);

        private long ProducedFromVeins => Vein(_a).ProducedKilograms + Vein(_b).ProducedKilograms;

        private long GoldFromVeins => Vein(_a).ProducedGoldMilligrams + Vein(_b).ProducedGoldMilligrams;

        [Test]
        public void EachMinute_VeinLosesOre_AndStorageGainsTheSameOreAndGold()
        {
            MiningProduction production = NewProduction(200 * Ton);
            AddWorkers(_a, 3);
            long initial = Vein(_a).InitialReserveKilograms;
            var stockEvents = new List<InventoryChangedEvent>();
            _bus.Subscribe<InventoryChangedEvent>(e => stockEvents.Add(e));

            for (long minute = 1; minute <= 60; minute++)
            {
                long before = Stock;
                long mined = production.ProduceMinute(minute);
                Assert.AreEqual(before + mined, Stock, "minute " + minute + ": stock grows by what was mined");
                Assert.AreEqual(initial, Vein(_a).RemainingKilograms + Stock, "minute " + minute + ": ore left + ore in storage = start");
            }

            Assert.AreEqual(1_300, Stock, "vein A with 3 workers: 1,300 kg in one game hour (STEP 049)");
            Assert.AreEqual(MiningCalculator.Kilograms(_rates, _cardA.RockHardness, 3, 60), Stock);
            Assert.AreEqual(1_300, production.MinedKilograms);
            Assert.AreEqual(Vein(_a).ProducedGoldMilligrams, StockGold, "the storage got exactly the vein's gold");
            Assert.AreEqual(4_000, _inventory.GetOreGrade(_store, ResourceType.RawOre).MilligramsPerTonne, "grade kept: 4 g/t");
            Assert.AreEqual(0, Vein(_b).ProducedKilograms, "vein B has no workers");
            Assert.AreEqual(60, stockEvents.Count, "one stock change per minute with ore");
            Assert.IsTrue(stockEvents.TrueForAll(e => e.Delta > 0));
        }

        [Test]
        public void MinuteByMinute_EqualsTheWholeTime_EvenWhenWorkersChange()
        {
            MiningProduction production = NewProduction(200 * Ton);
            AddWorkers(_b, 2);
            for (long minute = 1; minute <= 1_000; minute++)
            {
                production.ProduceMinute(minute);
            }
            Assert.AreEqual(MiningCalculator.Kilograms(_rates, _cardB.RockHardness, 2, 1_000), Vein(_b).ProducedKilograms, "no fractions lost");

            // Worker counts change: the total stays the sum of all work, rounded down once.
            var random = new Random(51);
            long work = Vein(_b).ProducedKilograms * MiningCalculator.WorkUnitsPerKilogram + production.LeftoverWork(_b);
            long startProduced = Vein(_b).ProducedKilograms;
            long startWork = work;
            for (long minute = 1_001; minute <= 3_000; minute++)
            {
                if (random.Next(20) == 0)
                {
                    if (Vein(_b).WorkerCount > 0 && random.Next(2) == 0) _veins.TryRemoveWorker(_b, Vein(_b).WorkerIds[0]);
                    else if (Vein(_b).HasFreeWorkerSlot) AddWorkers(_b, 1);
                }
                work += MiningCalculator.WorkUnitsPerMinute(_rates, _cardB.RockHardness, Vein(_b).WorkerCount);
                production.ProduceMinute(minute);
            }
            Assert.Greater(Vein(_b).ProducedKilograms, startProduced, "kept mining while workers changed");
            Assert.Greater(work, startWork);
            Assert.AreEqual(work / MiningCalculator.WorkUnitsPerKilogram, Vein(_b).ProducedKilograms, "all work, rounded down once");
            Assert.AreEqual(work % MiningCalculator.WorkUnitsPerKilogram, production.LeftoverWork(_b), "the rest waits for the next minute");
        }

        [Test]
        public void NoWorkers_Stopped_OrDepleted_ProduceNothing()
        {
            MiningProduction production = NewProduction(200 * Ton);
            Assert.AreEqual(0, production.ProduceMinute(1), "no workers: nothing");

            AddWorkers(_a, 1);
            Assert.AreEqual(VeinResult.Success, _veins.TrySetStopped(_a, true));
            for (long minute = 2; minute <= 120; minute++)
            {
                Assert.AreEqual(0, production.ProduceMinute(minute), "stopped: nothing");
            }
            Assert.AreEqual(0, Stock);
            Assert.AreEqual(0, production.LeftoverWork(_a), "a stopped vein does no work");

            Assert.AreEqual(VeinResult.Success, _veins.TrySetStopped(_a, false));
            long mined = 0;
            for (long minute = 121; minute <= 180; minute++)
            {
                mined += production.ProduceMinute(minute);
            }
            Assert.AreEqual(MiningCalculator.Kilograms(_rates, _cardA.RockHardness, 1, 60), mined, "resumed: mines again");
        }

        [Test]
        public void VeinRunsDry_StopsAtZero_AndEveryKilogramIsInStorage()
        {
            MiningProduction production = NewProduction(1_000 * Ton);
            AddWorkers(_b, 2);
            long initial = Vein(_b).InitialReserveKilograms;
            long minute = 0;
            while (!Vein(_b).IsDepleted && minute < 100_000)
            {
                production.ProduceMinute(++minute);
                Assert.GreaterOrEqual(Vein(_b).RemainingKilograms, 0);
            }

            Assert.IsTrue(Vein(_b).IsDepleted, "vein B (500 t, 2 workers) runs dry");
            Assert.AreEqual(0, Vein(_b).RemainingKilograms);
            Assert.AreEqual(initial, Stock, "every kilogram of the vein is in storage");
            Assert.AreEqual(Vein(_b).InitialGoldMilligrams, StockGold, "and all of its gold");
            Assert.AreEqual(0, production.LeftoverWork(_b), "a dry vein keeps no leftover work");

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(0, production.ProduceMinute(++minute), "nothing more from a dry vein");
            }
            Assert.AreEqual(initial, Stock);
            Assert.AreEqual(0, Vein(_b).RemainingKilograms, "never negative");
        }

        [Test]
        public void FullStorage_MiningWaits_WithoutLosingOre_ThenContinues()
        {
            MiningProduction production = NewProduction(2 * Ton);
            AddWorkers(_a, 3);
            long initial = Vein(_a).InitialReserveKilograms;
            long minute = 0;
            for (; minute < 180; )
            {
                production.ProduceMinute(++minute);
            }

            Assert.AreEqual(2 * Ton, Stock, "storage filled exactly");
            Assert.IsTrue(production.IsStorageFull);
            Assert.AreEqual(2 * Ton, Vein(_a).ProducedKilograms, "the vein gave only what fit — nothing thrown away");
            Assert.AreEqual(initial, Vein(_a).RemainingKilograms + Stock);
            Assert.AreEqual(Vein(_a).ProducedGoldMilligrams, StockGold);

            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemoveOre(Next(EntityKind.Transaction), _store, ResourceType.RawOre, Ton,
                Next(EntityKind.OreBatch), "test.haul", out OreBatch hauled));
            long mined = 0;
            for (int i = 0; i < 10; i++)
            {
                mined += production.ProduceMinute(++minute);
            }
            Assert.Greater(mined, 0, "space again: mining continues");
            Assert.IsFalse(production.IsStorageFull);
            Assert.AreEqual(initial, Vein(_a).RemainingKilograms + Stock + hauled.Kilograms, "ore left + stored + hauled = start");
            Assert.AreEqual(Vein(_a).ProducedGoldMilligrams, StockGold + hauled.GoldMilligrams);
        }

        [Test]
        public void SameMinute_IsProducedOnce_AndATimeJumpSkipsWithoutProducing()
        {
            MiningProduction production = NewProduction(200 * Ton, startMinute: 100);
            AddWorkers(_a, 3);

            Assert.AreEqual(0, production.ProduceMinute(100), "the start minute itself is not produced");
            long first = production.ProduceMinute(101);
            Assert.Greater(first, 0);
            long stock = Stock;
            Assert.AreEqual(0, production.ProduceMinute(101), "the same minute again: nothing");
            Assert.AreEqual(0, production.ProduceMinute(50), "an older minute: nothing");
            Assert.AreEqual(stock, Stock);
            Assert.AreEqual(101, production.LastMinute);

            production.JumpTo(5_000);
            Assert.AreEqual(stock, Stock, "jumping does not produce the skipped time");
            Assert.AreEqual(0, production.ProduceMinute(4_000), "minutes before the jump are not produced");
            Assert.Greater(production.ProduceMinute(5_001), 0, "continues after the jump");

            production.JumpTo(10);
            Assert.Greater(production.ProduceMinute(11), 0, "loading an earlier save continues from its time");
        }

        [TestCase(1f)]
        [TestCase(2f)]
        [TestCase(3f)]
        public void GameSpeed_ChangesOnlyHowFastMinutesCome_NotTheOrePerMinute(float speed)
        {
            MiningProduction production = NewProduction(200 * Ton);
            AddWorkers(_a, 3);
            AddWorkers(_b, 2);
            var clock = new GameClock(_bus, 0, 10f);
            Assert.IsTrue(clock.SetSpeedMultiplier(speed));
            _bus.Subscribe<GameMinutePassedEvent>(e => production.ProduceMinute(e.TotalMinutes));

            float realSeconds = 0f;
            while (clock.TotalMinutes < 600)
            {
                clock.Advance(0.1f);
                realSeconds += 0.1f;
            }

            long minutes = clock.TotalMinutes;
            long expected = MiningCalculator.Kilograms(_rates, _cardA.RockHardness, 3, minutes) + MiningCalculator.Kilograms(_rates, _cardB.RockHardness, 2, minutes);
            Assert.AreEqual(expected, Stock, speed + "x: same ore per game minute as the calculator");
            Assert.AreEqual(minutes, production.LastMinute, "every minute produced once");
            Assert.AreEqual(60f / speed, realSeconds, 0.5f, speed + "x: 600 game minutes take 60 s ÷ speed");
        }

        [Test]
        public void ThousandsOfRandomMinutes_KeepOreAndGoldTotalsExact()
        {
            MiningProduction production = NewProduction(30 * Ton);
            long initialA = Vein(_a).InitialReserveKilograms;
            long initialB = Vein(_b).InitialReserveKilograms;
            var random = new Random(2051);
            long hauledKg = 0;
            long hauledGold = 0;
            long duplicates = 0;

            for (long minute = 1; minute <= 20_000; minute++)
            {
                GameId vein = random.Next(2) == 0 ? _a : _b;
                switch (random.Next(30))
                {
                    case 0:
                        if (Vein(vein).HasFreeWorkerSlot) AddWorkers(vein, 1);
                        break;
                    case 1:
                        if (Vein(vein).WorkerCount > 0) _veins.TryRemoveWorker(vein, Vein(vein).WorkerIds[0]);
                        break;
                    case 2:
                        _veins.TrySetStopped(vein, !Vein(vein).IsStopped);
                        break;
                    case 3:
                        long take = Math.Min(Stock, random.Next(1, 8_000));
                        if (take > 0)
                        {
                            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemoveOre(Next(EntityKind.Transaction), _store, ResourceType.RawOre,
                                take, Next(EntityKind.OreBatch), "test.haul", out OreBatch hauled));
                            hauledKg += hauled.Kilograms;
                            hauledGold += hauled.GoldMilligrams;
                        }
                        break;
                }

                production.ProduceMinute(minute);
                if (random.Next(10) == 0)
                {
                    duplicates++;
                    Assert.AreEqual(0, production.ProduceMinute(minute), "a repeated minute adds nothing");
                }

                Assert.GreaterOrEqual(Vein(_a).RemainingKilograms, 0);
                Assert.GreaterOrEqual(Vein(_b).RemainingKilograms, 0);
                Assert.LessOrEqual(Stock, 30 * Ton, "storage never over capacity");
                Assert.AreEqual(ProducedFromVeins, Stock + hauledKg, "minute " + minute + ": mined = stored + hauled");
                Assert.AreEqual(GoldFromVeins, StockGold + hauledGold, "minute " + minute + ": gold mined = gold stored + hauled");
            }

            Assert.AreEqual(initialA + initialB, Vein(_a).RemainingKilograms + Vein(_b).RemainingKilograms + Stock + hauledKg, "no ore created or lost");
            Assert.AreEqual(ProducedFromVeins, production.MinedKilograms);
            Assert.Greater(production.MinedKilograms, 50 * Ton, "the run really mined a lot");
            Assert.Greater(duplicates, 1_000);
        }

        [Test]
        public void NewInventoryGame_GivesNewStorageIds_AndMiningFollowsThem()
        {
            MiningProduction production = NewProduction(200 * Ton);
            AddWorkers(_a, 3);
            Assert.Greater(production.ProduceMinute(1), 0);
            GameId oldStore = _store;

            _inventory.ResetToNewGame();
            _store = _inventory.StorageIds[0];
            Assert.AreNotEqual(oldStore, _store, "a new game makes new storage ids");
            Assert.AreEqual(_store, production.OreStorageId, "production looks the ore storage up each time");
            Assert.Greater(production.ProduceMinute(2), 0, "mining goes into the new storage");
            Assert.Greater(Stock, 0);
            Assert.IsFalse(production.IsStorageFull);
        }

        [Test]
        public void InvalidSetup_IsRefused()
        {
            NewProduction(200 * Ton);
            Assert.Throws<ArgumentException>(() => new MiningProduction(_veins, _inventory, () => new GameId(EntityKind.Storage, 999), _rates,
                () => Next(EntityKind.Transaction), () => Next(EntityKind.OreBatch), 0), "unknown storage");
            Assert.Throws<ArgumentException>(() => new MiningProduction(_veins, _inventory, () => _store, default,
                () => Next(EntityKind.Transaction), () => Next(EntityKind.OreBatch), 0), "no rates");
            Assert.Throws<ArgumentNullException>(() => new MiningProduction(null, _inventory, () => _store, _rates,
                () => Next(EntityKind.Transaction), () => Next(EntityKind.OreBatch), 0));
        }
    }
}
