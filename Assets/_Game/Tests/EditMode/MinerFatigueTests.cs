using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 066: fatigue and automatic rest (developer decisions) — mining makes a miner tired, slower with more endurance
    /// (endurance 50 ≈ 4 game hours from 20% to 80%, 0 half, 100 twice); at 80% it rests right at its spot keeping its job, at
    /// 20% it mines again (1 hour of rest); resting and idle miners recover; mining slows from 50% fatigue to -30% at 100%;
    /// a whole day repeats work and rest without flipping back and forth (done criterion).
    /// (피로·자동 휴식: 지구력에 따른 피로, 80% 휴식·20% 복귀, 그 자리에서 쉼, 회복, 효율 감소, 하루 동안 반복)
    /// </summary>
    public class MinerFatigueTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const string WorkerFolder = "Assets/_Game/Data/Configs/Workers/";

        private OreVeinDefinition _cardA;
        private WorkerTypeDefinition _type;
        private FatigueRules _rules;
        private EventBus _bus;
        private OreVeins _veins;
        private WorkerRoster _roster;
        private HashSet<GameId> _unpaid;
        private MinerActivities _activities;
        private MinerJobs _jobs;
        private MinerFatigue _fatigue;
        private GameId _a;
        private long _next;
        private int _hired;

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(WorkerFolder + "WorkerType_Rookie.asset");
            var card = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(WorkerFolder + "WorkerRules_Default.asset");
            Assert.IsTrue(FatigueRules.TryFrom(card, out _rules), "fatigue values on the worker rules card");
            _next = 0;
            _hired = 0;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA) }, () => new GameId(EntityKind.OreVein, ++_next),
                k => k == _cardA.DefinitionId ? _cardA : null);
            _a = _veins.VeinIds[0];
            _roster = new WorkerRoster(_bus, () => new GameId(EntityKind.Worker, ++_next), k => k == _type.DefinitionId ? _type : null);
            _unpaid = new HashSet<GameId>();
            _activities = new MinerActivities(_roster, _unpaid.Contains, _bus);
            _jobs = new MinerJobs(_veins, _roster, _activities, _unpaid.Contains, _bus);
            _fatigue = new MinerFatigue(_roster, _activities, _jobs, _rules, null); // minutes are passed by hand
        }

        [TearDown]
        public void TearDown()
        {
            _fatigue.Dispose();
            _jobs.Dispose();
            _activities.Dispose();
        }

        private GameId Hire(int endurance, int fatigue = 0)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_type, "Miner " + (char)('A' + _hired++), new WorkerStats(50, endurance, 50, 50), 100, out GameId id));
            if (fatigue > 0)
            {
                Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(id, fatigue));
            }
            return id;
        }

        // Assigned and standing at its spot, mining (the scene walks it there; here it is put there directly).
        private GameId HireMining(int endurance, int fatigue)
        {
            GameId id = Hire(endurance, fatigue);
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(id, _a));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Mining));
            return id;
        }

        private int Fatigue(GameId id)
        {
            Assert.IsTrue(_roster.TryGet(id, out WorkerState worker));
            return worker.Fatigue;
        }

        private int MinutesUntil(GameId id, MinerActivity activity, int limit = 5000)
        {
            for (int minute = 1; minute <= limit; minute++)
            {
                _fatigue.PassMinute();
                if (_activities.Get(id) == activity)
                {
                    return minute;
                }
            }
            return -1;
        }

        [Test]
        public void Card_HasTheDevelopersFatigueRules()
        {
            Assert.AreEqual(80, _rules.RestAt, "developer decision: rest at 80%");
            Assert.AreEqual(20, _rules.ResumeAt, "back to work at 20%");
            Assert.AreEqual(240, _rules.WorkMinutesFor(50), "endurance 50: about 4 game hours of work");
            Assert.AreEqual(120, _rules.WorkMinutesFor(0), "endurance 0: half");
            Assert.AreEqual(480, _rules.WorkMinutesFor(100), "endurance 100: twice");
            Assert.AreEqual(360, _rules.WorkMinutesFor(75));
            Assert.AreEqual(2_500, _rules.GainPerMinute(50), "60 points over 240 minutes");
            Assert.AreEqual(10_000, _rules.RecoveryPerMinute, "60 points over 60 minutes of rest");
            Assert.AreEqual(0, _rules.WorkMinutesFor(101));
            Assert.AreEqual(0, default(FatigueRules).GainPerMinute(50));

            Assert.AreEqual(1000, _rules.SpeedPermille(0));
            Assert.AreEqual(1000, _rules.SpeedPermille(50), "no slowdown up to 50%");
            Assert.AreEqual(850, _rules.SpeedPermille(75));
            Assert.AreEqual(700, _rules.SpeedPermille(100), "-30% at 100%");
            int previous = 1000;
            for (int f = 0; f <= 100; f++)
            {
                Assert.LessOrEqual(_rules.SpeedPermille(f), previous, "more tired never faster");
                previous = _rules.SpeedPermille(f);
            }
            Assert.Throws<System.ArgumentException>(() => new FatigueRules(50, 50, 240, 60, 50, 30), "resume must be below rest");
            Assert.Throws<System.ArgumentException>(() => new FatigueRules(80, 20, 0, 60, 50, 30));
        }

        [Test]
        public void TiredMiner_RestsAtItsSpot_ThenMinesAgain_KeepingTheJob()
        {
            GameId id = HireMining(50, 20);
            Assert.AreEqual(240, MinutesUntil(id, MinerActivity.Resting), "4 game hours from 20% to 80%");
            Assert.AreEqual(80, Fatigue(id));
            Assert.AreEqual(_a, _jobs.VeinOf(id), "keeps its job while resting (developer decision: rests at the spot)");
            Assert.AreEqual(60, MinutesUntil(id, MinerActivity.Mining), "1 game hour of rest");
            Assert.AreEqual(20, Fatigue(id));
            Assert.AreEqual(_a, _jobs.VeinOf(id));
        }

        [Test]
        public void Endurance_DecidesHowLongAMinerWorks()
        {
            GameId weak = HireMining(0, 20);
            GameId average = HireMining(50, 20);
            GameId strong = HireMining(100, 20);
            var restedAt = new Dictionary<GameId, int>();
            for (int minute = 1; minute <= 600 && restedAt.Count < 3; minute++)
            {
                _fatigue.PassMinute();
                foreach (GameId id in new[] { weak, average, strong })
                {
                    if (!restedAt.ContainsKey(id) && _activities.Get(id) == MinerActivity.Resting)
                    {
                        restedAt[id] = minute;
                    }
                }
            }
            Assert.AreEqual(120, restedAt[weak]);
            Assert.AreEqual(240, restedAt[average]);
            Assert.AreEqual(480, restedAt[strong], "an Enduring miner works about twice as long");
        }

        [Test]
        public void AWholeDay_RepeatsWorkAndRest_WithoutFlipping()
        {
            GameId id = HireMining(50, 0);
            var changes = new List<int>();
            MinerActivity last = _activities.Get(id);
            for (int minute = 1; minute <= 24 * 60; minute++)
            {
                _fatigue.PassMinute();
                MinerActivity now = _activities.Get(id);
                Assert.IsTrue(now == MinerActivity.Mining || now == MinerActivity.Resting, "only works and rests");
                if (now != last)
                {
                    changes.Add(minute);
                    last = now;
                }
                Assert.That(Fatigue(id), Is.InRange(0, 100));
            }
            // 0% → 80% in 320 minutes, then 1 h rest and 4 h work again and again.
            Assert.AreEqual(320, changes[0]);
            Assert.GreaterOrEqual(changes.Count, 7, "several rests in one game day (done criterion: repeats by itself)");
            for (int i = 1; i < changes.Count; i++)
            {
                Assert.GreaterOrEqual(changes[i] - changes[i - 1], 60, "never flips back within an hour");
            }
        }

        [Test]
        public void IdleRecovers_WalkingAndWrappingUpChangeNothing_AndUnpaidDoesNotResume()
        {
            GameId idle = Hire(50, 50);
            GameId walking = Hire(50, 50);
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(walking, MinerActivity.Moving));
            for (int i = 0; i < 30; i++)
            {
                _fatigue.PassMinute();
            }
            Assert.AreEqual(20, Fatigue(idle), "waiting is resting: 1 point a minute");
            Assert.AreEqual(50, Fatigue(walking), "walking does not tire or rest");
            for (int i = 0; i < 100; i++)
            {
                _fatigue.PassMinute();
            }
            Assert.AreEqual(0, Fatigue(idle), "never below 0");
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(idle), "an idle miner is not sent anywhere");

            GameId tired = HireMining(50, 79);
            Assert.AreEqual(4, MinutesUntil(tired, MinerActivity.Resting));
            _unpaid.Add(tired);
            for (int i = 0; i < 120; i++)
            {
                _fatigue.PassMinute();
            }
            Assert.AreEqual(MinerActivity.Resting, _activities.Get(tired), "owed wages: does not start mining again");

            _unpaid.Clear();
            Assert.IsTrue(_jobs.TryCancel(tired));
            _fatigue.PassMinute();
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(tired), "rested with no job left: Idle");
        }

        [Test]
        public void FatigueChanges_GoThroughTheRoster_AndFollowOutsideChanges()
        {
            GameId id = HireMining(50, 20);
            var notices = new List<WorkerChangedEvent>();
            _bus.Subscribe<WorkerChangedEvent>(e => notices.Add(e));
            for (int i = 0; i < 8; i++)
            {
                _fatigue.PassMinute();
            }
            Assert.AreEqual(22, Fatigue(id), "2,500 fine units a minute: 1 point every 4 minutes");
            Assert.AreEqual(2, notices.FindAll(e => e.Change == WorkerChange.FatigueChanged).Count, "one notice per whole point");
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(id, 40)); // someone else changed it (e.g. loading)
            _fatigue.PassMinute();
            Assert.AreEqual(62, Fatigue(id), "continues from the roster's value");
            Assert.AreEqual(62 * FatigueRules.Scale + 2_500, _fatigue.FineFatigue(id));
        }
    }
}
