using System.Collections.Generic;
using System.Linq;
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
    /// STEP 064: vein jobs — assigning gives the first free work spot, at most the card's max workers, one miner per spot and
    /// never two veins; cancel frees the spot for the next miner; unpaid, busy, unknown, full and depleted are refused and change
    /// nothing; a payday that leaves a miner unpaid takes its job; firing frees the spot; spots are rebuilt after loading; random
    /// assign / cancel never breaks the rules; production counts only miners that are Mining (developer decision).
    /// (광부 작업 배정: 첫 빈 작업 위치, 최대 인원, 한 자리 한 명, 광맥 하나만, 취소, 거절 사유, 밀린 급여·해고·불러오기, 도착한 광부만 생산)
    /// </summary>
    public class MinerJobsTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const string WorkerFolder = "Assets/_Game/Data/Configs/Workers/";

        private OreVeinDefinition _cardA;
        private OreVeinDefinition _cardB;
        private WorkerTypeDefinition _type;
        private EventBus _bus;
        private OreVeins _veins;
        private WorkerRoster _roster;
        private HashSet<GameId> _unpaid;
        private MinerActivities _activities;
        private MinerJobs _jobs;
        private List<MinerJobChangedEvent> _changes;
        private GameId _a;
        private GameId _b;
        private long _next;

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            _type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(WorkerFolder + "WorkerType_Rookie.asset");
            _next = 0;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) },
                () => new GameId(EntityKind.OreVein, ++_next), k => k == _cardA.DefinitionId ? _cardA : k == _cardB.DefinitionId ? _cardB : null);
            _a = _veins.VeinIds[0];
            _b = _veins.VeinIds[1];
            _roster = new WorkerRoster(_bus, () => new GameId(EntityKind.Worker, ++_next), k => k == _type.DefinitionId ? _type : null);
            _unpaid = new HashSet<GameId>();
            _activities = new MinerActivities(_roster, _unpaid.Contains, _bus);
            _jobs = new MinerJobs(_veins, _roster, _activities, _unpaid.Contains, _bus);
            _changes = new List<MinerJobChangedEvent>();
            _bus.Subscribe<MinerJobChangedEvent>(e => _changes.Add(e));
        }

        [TearDown]
        public void TearDown()
        {
            _jobs.Dispose();
            _activities.Dispose();
        }

        private GameId Hire(int index)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_type, "Miner " + (char)('A' + index), new WorkerStats(50, 50, 50, 50), 100, out GameId id));
            return id;
        }

        private int SpotOf(GameId worker)
        {
            Assert.IsTrue(_jobs.TryGetJob(worker, out _, out int spot));
            return spot;
        }

        [Test]
        public void Assign_GivesTheFirstFreeSpot_UpToTheVeinsMaxWorkers()
        {
            Assert.AreEqual(3, _cardA.MaxWorkers);
            GameId[] m = Enumerable.Range(0, 4).Select(Hire).ToArray();
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(m[i], _a));
                Assert.AreEqual(i, SpotOf(m[i]), "spots in order");
                Assert.AreEqual(_a, _jobs.VeinOf(m[i]));
                Assert.AreEqual(m[i], _jobs.WorkerAt(_a, i));
            }
            Assert.AreEqual(AssignResult.VeinFull, _jobs.TryAssign(m[3], _a), "max workers (card)");
            Assert.IsFalse(_jobs.TryGetJob(m[3], out _, out _));
            Assert.AreEqual(3, _veins.TryGet(_a, out OreVeinState vein) ? vein.WorkerCount : -1);
            Assert.AreEqual(3, _jobs.Count);
            Assert.AreEqual(3, _changes.Count);
            Assert.IsTrue(_changes.All(c => c.Assigned && c.VeinId == _a));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, _changes.Select(c => c.Spot).ToArray());
        }

        [Test]
        public void AMinerHasOneJob_AndCancelFreesItsSpotForTheNext()
        {
            GameId x = Hire(0);
            GameId y = Hire(1);
            GameId z = Hire(2);
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(x, _a));
            Assert.AreEqual(AssignResult.AlreadyAssigned, _jobs.TryAssign(x, _a), "same vein twice");
            Assert.AreEqual(AssignResult.AlreadyAssigned, _jobs.TryAssign(x, _b), "never two veins");
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(y, _a));
            Assert.AreEqual(1, SpotOf(y));

            Assert.IsTrue(_jobs.TryCancel(x));
            Assert.IsFalse(_jobs.TryGetJob(x, out _, out _));
            Assert.IsFalse(_jobs.TryCancel(x), "nothing to cancel");
            Assert.IsFalse(_changes.Last().Assigned);
            Assert.AreEqual(0, _changes.Last().Spot);
            Assert.AreEqual(1, SpotOf(y), "the others keep their spots");
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(z, _a));
            Assert.AreEqual(0, SpotOf(z), "the freed spot is given again");
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(x, _b), "after cancel the miner can take another vein");
        }

        [Test]
        public void Refusals_ChangeNothing()
        {
            GameId x = Hire(0);
            int before = _changes.Count;
            Assert.AreEqual(AssignResult.UnknownWorker, _jobs.TryAssign(new GameId(EntityKind.Worker, 999), _a));
            Assert.AreEqual(AssignResult.UnknownVein, _jobs.TryAssign(x, new GameId(EntityKind.OreVein, 999)));

            _unpaid.Add(x);
            Assert.AreEqual(AssignResult.Unpaid, _jobs.TryAssign(x, _a), "developer decision: no work for an unpaid miner");
            _unpaid.Remove(x);

            _activities.TryChange(x, MinerActivity.Resting);
            Assert.AreEqual(AssignResult.Busy, _jobs.TryAssign(x, _a));
            _activities.TryChange(x, MinerActivity.Idle);
            _activities.TryChange(x, MinerActivity.Moving);
            Assert.AreEqual(AssignResult.Success, _jobs.Check(x, _a), "a walking miner can be sent to work");

            Assert.AreEqual(VeinResult.Success, _veins.TryMineOre(_b, _veins.TryGet(_b, out OreVeinState vb) ? vb.RemainingKilograms : 0, new GameId(EntityKind.OreBatch, 1), out _));
            Assert.AreEqual(AssignResult.VeinDepleted, _jobs.TryAssign(x, _b));
            Assert.AreEqual(before, _changes.Count);
            Assert.IsFalse(_jobs.TryGetJob(x, out _, out _));
            Assert.AreEqual(0, _jobs.Count);
        }

        [Test]
        public void Payday_TakesTheJobOfUnpaidMiners_FiringAndOtherRemovalsFreeTheSpot()
        {
            GameId x = Hire(0);
            GameId y = Hire(1);
            GameId z = Hire(2);
            _jobs.TryAssign(x, _a);
            _jobs.TryAssign(y, _a);
            _jobs.TryAssign(z, _b);
            _unpaid.Add(y);
            _bus.Publish(new PayrollPaidEvent(1, 100, 2, 1, 100));
            Assert.IsFalse(_jobs.TryGetJob(y, out _, out _), "developer decision: an unpaid miner loses its job");
            Assert.AreEqual(_a, _jobs.VeinOf(x));
            Assert.AreEqual(GameId.None, _veins.FindVeinOf(y));

            var dismissal = new WorkerDismissal(_roster, new IWorkerLinks[] { new VeinWorkerLinks(_veins) }, _bus);
            Assert.AreEqual(DismissResult.Success, dismissal.TryDismiss(x));
            Assert.IsFalse(_jobs.TryGetJob(x, out _, out _), "firing frees the spot");
            Assert.AreEqual(GameId.None, _jobs.WorkerAt(_a, 0));

            Assert.AreEqual(VeinResult.Success, _veins.TryRemoveWorker(_b, z)); // other code taking the miner off
            Assert.IsFalse(_jobs.TryGetJob(z, out _, out _));
            Assert.AreEqual(0, _jobs.Count);
        }

        [Test]
        public void DepletedVein_LetsItsMinersGo_OthersKeepTheirJobs()
        {
            // STEP 065 developer decision: when a vein runs dry its miners lose the job (they wrap up and walk back in the scene).
            GameId x = Hire(0);
            GameId y = Hire(1);
            GameId z = Hire(2);
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(x, _a));
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(y, _a));
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(z, _b));
            _changes.Clear();
            Assert.IsTrue(_veins.TryGet(_a, out OreVeinState vein));
            Assert.AreEqual(VeinResult.Success, _veins.TryMineOre(_a, vein.RemainingKilograms, new GameId(EntityKind.OreBatch, ++_next), out _));
            Assert.IsTrue(vein.IsDepleted);
            Assert.AreEqual(GameId.None, _jobs.VeinOf(x), "dry vein: job gone");
            Assert.AreEqual(GameId.None, _jobs.VeinOf(y));
            Assert.AreEqual(0, vein.WorkerCount, "the vein lists nobody");
            Assert.AreEqual(2, _changes.Count(c => !c.Assigned && c.VeinId == _a), "one job-ended notice per miner");
            Assert.AreEqual(_b, _jobs.VeinOf(z), "a miner on another vein keeps working");
            Assert.AreEqual(1, _jobs.Count);
            Assert.AreEqual(AssignResult.VeinDepleted, _jobs.TryAssign(x, _a), "a dry vein takes nobody");
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(x, _b), "the freed miner can work elsewhere");
        }

        [Test]
        public void SpotsAreRebuiltFromTheVeins_AfterLoading()
        {
            GameId x = Hire(0);
            GameId y = Hire(1);
            _jobs.TryAssign(x, _a);
            _jobs.TryAssign(y, _a);
            _jobs.TryCancel(x); // y keeps spot 1
            string saved = _veins.CaptureJson();
            _veins.ResetToNewGame(); // no events
            Assert.IsFalse(_jobs.TryGetJob(y, out _, out _), "a job the vein no longer lists is gone");
            Assert.AreEqual(0, _jobs.Count);
            _veins.RestoreJson(saved, _veins.SaveDataVersion);
            _jobs.ResetToVeins();
            Assert.AreEqual(_a, _jobs.VeinOf(y));
            Assert.AreEqual(0, SpotOf(y), "spots are not saved; rebuilt in join order");
            Assert.AreEqual(1, _jobs.Count);
        }

        [Test]
        public void RandomAssignAndCancel_NeverBreakTheRules()
        {
            var random = new System.Random(64);
            GameId[] miners = Enumerable.Range(0, 8).Select(Hire).ToArray();
            GameId[] veins = { _a, _b };
            for (int step = 0; step < 4000; step++)
            {
                GameId m = miners[random.Next(miners.Length)];
                if (random.Next(3) == 0)
                {
                    _jobs.TryCancel(m);
                }
                else
                {
                    _jobs.TryAssign(m, veins[random.Next(2)]);
                }
                foreach (GameId vein in veins)
                {
                    _veins.TryGet(vein, out OreVeinState state);
                    Assert.LessOrEqual(state.WorkerCount, state.MaxWorkers);
                    var spots = state.WorkerIds.Select(SpotOf).ToList();
                    Assert.AreEqual(spots.Count, spots.Distinct().Count(), "one miner per spot");
                    Assert.IsTrue(spots.All(s => s >= 0 && s < state.MaxWorkers));
                }
                foreach (GameId miner in miners)
                {
                    int veinsOfMiner = veins.Count(v => _veins.TryGet(v, out OreVeinState s) && s.WorkerIds.Contains(miner));
                    Assert.LessOrEqual(veinsOfMiner, 1, "never on two veins");
                    Assert.AreEqual(veinsOfMiner == 1, _jobs.TryGetJob(miner, out _, out _));
                }
            }
        }

        [Test]
        public void Production_CountsOnlyMinersThatAreMining()
        {
            var inventory = new Inventory(_bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200000) }, () => new GameId(EntityKind.Storage, ++_next));
            Assert.IsTrue(MiningRates.TryFrom(AssetDatabase.LoadAssetAtPath<MiningDefinition>("Assets/_Game/Data/Configs/Mining/Mining_Default.asset"), out MiningRates rates));
            GameId store = inventory.StorageIds[0];
            var production = new MiningProduction(_veins, inventory, () => store, rates, () => new GameId(EntityKind.Transaction, ++_next),
                () => new GameId(EntityKind.OreBatch, ++_next), 0);
            production.IsWorkerWorking = id => _activities.Get(id) == MinerActivity.Mining;
            GameId x = Hire(0);
            GameId y = Hire(1);
            _jobs.TryAssign(x, _a);
            _jobs.TryAssign(y, _a);
            _veins.TryGet(_a, out OreVeinState vein);
            Assert.AreEqual(0, production.CountWorking(vein), "assigned and walking: not working yet");
            for (long minute = 1; minute <= 60; minute++)
            {
                production.ProduceMinute(minute);
            }
            Assert.AreEqual(0, production.MinedKilograms, "developer decision: nothing mined before arrival");

            _activities.TryChange(x, MinerActivity.Moving);
            _activities.TryChange(x, MinerActivity.Mining);
            Assert.AreEqual(1, production.CountWorking(vein));
            for (long minute = 61; minute <= 120; minute++)
            {
                production.ProduceMinute(minute);
            }
            long oneMiner = production.MinedKilograms;
            Assert.Greater(oneMiner, 0, "the arrived miner mines");

            _activities.TryChange(y, MinerActivity.Moving);
            _activities.TryChange(y, MinerActivity.Mining);
            Assert.AreEqual(2, production.CountWorking(vein));
            for (long minute = 121; minute <= 180; minute++)
            {
                production.ProduceMinute(minute);
            }
            Assert.AreEqual(oneMiner * 2, production.MinedKilograms - oneMiner, 1, "two miners mine twice as much");

            production.IsWorkerWorking = null;
            Assert.AreEqual(2, production.CountWorking(vein), "without the worker system every listed worker counts (STEP 051 behavior)");
        }
    }
}
