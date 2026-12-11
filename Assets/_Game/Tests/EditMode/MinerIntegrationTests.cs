using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 067 integration (PHASE 08 done criterion): the real mining, worker, fatigue, growth, payroll, wallet and inventory
    /// pieces run together for several game days, minute by minute — with a job cancelled, a vein depleted, a miner fired and the
    /// money running out. Ore taken from veins = ore in storage = the miners' records added up; every miner's XP and skill follow
    /// the growth rules; miners rest and mine again; wages are paid exactly and unpaid miners stop producing.
    /// (통합 테스트: 여러 게임일 자동 작업, 취소·해고·고갈·급여 부족, 재고·자금·기록·성장·피로 정확성)
    /// </summary>
    public class MinerIntegrationTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const string WorkerFolder = "Assets/_Game/Data/Configs/Workers/";

        private long _next;
        private EventBus _bus;
        private OreVeins _veins;
        private Inventory _inventory;
        private GameId _store;
        private MiningProduction _production;
        private WorkerRoster _roster;
        private WorkerRules _workerRules;
        private Wallet _wallet;
        private Payroll _payroll;
        private MinerActivities _activities;
        private MinerJobs _jobs;
        private MinerFatigue _fatigue;
        private MinerGrowth _growth;
        private WorkerDismissal _dismissal;
        private WorkerTypeDefinition _type;
        private int _day;

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        [SetUp]
        public void SetUp()
        {
            var cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            var cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            var miningCard = AssetDatabase.LoadAssetAtPath<MiningDefinition>("Assets/_Game/Data/Configs/Mining/Mining_Default.asset");
            var rulesCard = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(WorkerFolder + "WorkerRules_Default.asset");
            _type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(WorkerFolder + "WorkerType_Rookie.asset");
            Assert.IsTrue(MiningRates.TryFrom(miningCard, out MiningRates rates));
            Assert.IsTrue(WorkerRules.TryFrom(rulesCard, out _workerRules));
            Assert.IsTrue(FatigueRules.TryFrom(rulesCard, out FatigueRules fatigueRules));
            Assert.IsTrue(GrowthRules.TryFrom(rulesCard, out GrowthRules growthRules));

            _next = 0;
            _day = 1;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", cardA), new VeinSite("test_b", cardB) }, () => Next(EntityKind.OreVein),
                k => k == cardA.DefinitionId ? cardA : k == cardB.DefinitionId ? cardB : null);
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 1_000_000_000) }, () => Next(EntityKind.Storage));
            _store = _inventory.StorageIds[0];
            _production = new MiningProduction(_veins, _inventory, () => _store, rates, () => Next(EntityKind.Transaction), () => Next(EntityKind.OreBatch), 0);
            _roster = new WorkerRoster(_bus, () => Next(EntityKind.Worker), k => k == _type.DefinitionId ? _type : null);
            _wallet = new Wallet(_bus, 1000, Money.MaxAmount);
            _payroll = new Payroll(_roster, _wallet, () => Next(EntityKind.Transaction), () => _day, _bus);
            _activities = new MinerActivities(_roster, _payroll.IsUnpaid, _bus);
            _jobs = new MinerJobs(_veins, _roster, _activities, _payroll.IsUnpaid, _bus);
            _fatigue = new MinerFatigue(_roster, _activities, _jobs, fatigueRules, null); // minutes are passed by hand below
            _growth = new MinerGrowth(_roster, _veins, _activities, (vein, id) => MiningCalculator.MinerPermille(rates, vein.RockHardness, PowerOf(id)),
                growthRules, _bus);
            _dismissal = new WorkerDismissal(_roster, new IWorkerLinks[] { new VeinWorkerLinks(_veins) }, _bus);
            // The same rules the worker system gives production.
            _production.IsWorkerWorking = id => _activities.Get(id) == MinerActivity.Mining;
            _production.WorkerPower = PowerOf;
        }

        [TearDown]
        public void TearDown()
        {
            _growth.Dispose();
            _fatigue.Dispose();
            _jobs.Dispose();
            _activities.Dispose();
        }

        // Copy of WorkerSystem.PowerOf: stat efficiency slowed by fatigue, and strength.
        private MinerPower PowerOf(GameId id)
        {
            if (!_roster.TryGet(id, out WorkerState w))
            {
                return default;
            }
            return new MinerPower(WorkerAbility.MiningEfficiency(_workerRules, w.Stats) * _fatigue.Rules.SpeedPermille(w.Fatigue) / 1000, w.Stats.Strength);
        }

        private GameId Hire(string name, int skill, long salary)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_type, name, new WorkerStats(50, 50, skill, 50), salary, out GameId id));
            return id;
        }

        // Assigned and at the spot (the scene walks it there).
        private void StartMining(GameId id, GameId vein)
        {
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(id, vein));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Mining));
        }

        // What the scene's work controller does when a miner loses its job (STEP 064): wrap up, walk back, wait.
        private void WrapUpAndWalkBack(GameId id)
        {
            if (_activities.Get(id) == MinerActivity.Mining)
            {
                Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Finishing));
            }
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Idle));
        }

        private WorkerState Worker(GameId id)
        {
            Assert.IsTrue(_roster.TryGet(id, out WorkerState w));
            return w;
        }

        private OreVeinState Vein(GameId id)
        {
            Assert.IsTrue(_veins.TryGet(id, out OreVeinState v));
            return v;
        }

        [Test]
        public void SeveralGameDays_CancelDepleteFireAndNoMoney_EverythingAddsUp()
        {
            GameId a = _veins.VeinIds[0];
            GameId b = _veins.VeinIds[1];
            // Vein B is almost empty before anyone works there (taken with nobody mining: credited to nobody).
            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(b, Vein(b).RemainingKilograms - 800, out long drained));
            long bBefore = Vein(b).ProducedKilograms;
            Assert.AreEqual(drained, bBefore);

            GameId mentor = Hire("Old Hand", 80, 300);
            GameId apprentice = Hire("New Kid", 30, 100);
            GameId other = Hire("Mid Miner", 60, 200);
            StartMining(mentor, a);
            StartMining(apprentice, a);
            StartMining(other, a);

            var rested = new HashSet<GameId>();
            var minedAgain = new HashSet<GameId>();
            long otherMinedAtFiring = -1;
            long otherXpAtFiring = -1;
            bool bDepleted = false;
            long aProducedAtNoMoney = -1;
            const int days = 3;
            const int lastMinute = days * 1440 + 120;
            for (int m = 1; m <= lastMinute; m++)
            {
                if (m % 1440 == 0)
                {
                    _day = m / 1440 + 1;
                    _payroll.OnDayStarted(_day);
                    if (_day == days + 1)
                    {
                        aProducedAtNoMoney = Vein(a).ProducedKilograms;
                    }
                }
                _production.ProduceMinute(m);
                _fatigue.PassMinute();

                if (m == 720)
                {
                    // Cancel a job at noon of day 1; the miner wraps up, walks back, then goes to vein B.
                    Assert.IsTrue(_jobs.TryCancel(other));
                    Assert.AreEqual(GameId.None, _jobs.VeinOf(other), "off the vein at once: it no longer adds to A");
                    WrapUpAndWalkBack(other);
                    StartMining(other, b);
                }
                if (!bDepleted && Vein(b).IsDepleted)
                {
                    bDepleted = true;
                    Assert.AreEqual(GameId.None, _jobs.VeinOf(other), "a depleted vein lets its miners go (STEP 065)");
                    WrapUpAndWalkBack(other);
                }
                if (m == 2000)
                {
                    otherMinedAtFiring = Worker(other).MinedKilograms;
                    otherXpAtFiring = Worker(other).Experience;
                    Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(other));
                }
                foreach (GameId id in new[] { mentor, apprentice })
                {
                    MinerActivity now = _activities.Get(id);
                    if (now == MinerActivity.Resting)
                    {
                        rested.Add(id);
                    }
                    else if (now == MinerActivity.Mining && rested.Contains(id))
                    {
                        minedAgain.Add(id);
                    }
                }
            }

            // Ore: taken from veins = in storage = miners' records (fired miner included).
            long fromVeins = Vein(a).ProducedKilograms + Vein(b).ProducedKilograms - bBefore;
            long stock = _inventory.GetAmount(_store, ResourceType.RawOre);
            Assert.Greater(stock, 10_000, "several days of work");
            Assert.AreEqual(fromVeins, stock, "vein ore = stored ore");
            Assert.AreEqual(_production.MinedKilograms, stock);
            Assert.AreEqual(stock, Worker(mentor).MinedKilograms + Worker(apprentice).MinedKilograms + otherMinedAtFiring, "records add up to the ore");
            Assert.IsTrue(bDepleted, "vein B ran out");
            Assert.AreEqual(0, Vein(b).RemainingKilograms);
            Assert.Greater(otherMinedAtFiring, 800, "worked on A, then emptied B");

            // Experience and growth.
            Assert.AreEqual(Worker(mentor).MinedKilograms / 10, Worker(mentor).Experience, "100 XP per tonne");
            Assert.AreEqual(otherMinedAtFiring / 10, otherXpAtFiring, "skill 60: no apprentice bonus");
            Assert.Greater(Worker(apprentice).Experience, Worker(apprentice).MinedKilograms / 10, "learned faster next to the mentor");
            Assert.LessOrEqual(Worker(apprentice).Experience, Worker(apprentice).MinedKilograms / 5, "at most 2x");
            GrowthRules g = _growth.Rules;
            foreach (GameId id in new[] { mentor, apprentice })
            {
                WorkerState w = Worker(id);
                Assert.AreEqual(g.SkillFor(w.StartSkill, w.Experience), w.Stats.Skill, w.Name + " skill follows experience");
            }
            Assert.Greater(Worker(apprentice).Stats.Skill, 30, "the apprentice grew");
            Assert.AreEqual(100, Worker(apprentice).DailySalary, "salary stays as hired");
            Assert.AreEqual(300, Worker(mentor).DailySalary);

            // Fatigue: work, rest at the spot, work again.
            CollectionAssert.AreEquivalent(new[] { mentor, apprentice }, rested, "everyone rested");
            CollectionAssert.AreEquivalent(new[] { mentor, apprentice }, minedAgain, "and mined again");

            // Money: day 1 paid 600 (three miners), day 2 paid 400 (the fired miner is gone), day 3 nothing left.
            Assert.AreEqual(0, _wallet.Balance, "1,000 - 600 - 400");
            Assert.AreEqual(400, _payroll.TotalOwed, "day 3 wages owed");
            Assert.IsTrue(_payroll.IsUnpaid(mentor));
            Assert.IsTrue(_payroll.IsUnpaid(apprentice));
            Assert.AreNotEqual(MinerActivity.Mining, _activities.Get(mentor), "unpaid miners stop");
            Assert.AreEqual(aProducedAtNoMoney, Vein(a).ProducedKilograms, "no ore after the money ran out");
            Assert.IsFalse(_roster.Contains(other));
        }
    }
}
