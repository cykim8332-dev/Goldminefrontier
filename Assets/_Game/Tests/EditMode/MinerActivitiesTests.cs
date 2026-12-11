using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 063: miner activities — a new miner is Idle; only the miner rules' changes happen (Idle → Moving → Mining → Finishing →
    /// Idle and so on), everything else is refused and changes nothing; a miner is never in two activities, whatever is asked in
    /// whatever order; Finishing ends by itself after 5 game minutes; an unpaid miner cannot start work and stops at the payday
    /// that leaves it unpaid (developer decisions); firing forgets the miner; after loading everyone is Idle.
    /// (광부 상태: 새 광부는 대기, 규칙에 있는 전환만, 언제나 상태 하나, 작업 종료 5분 뒤 대기, 밀린 급여는 일 시작 거부·멈춤, 불러오면 모두 대기)
    /// </summary>
    public class MinerActivitiesTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";

        private EventBus _bus;
        private WorkerRoster _roster;
        private HashSet<GameId> _unpaid;
        private MinerActivities _activities;
        private List<MinerActivityChangedEvent> _changes;
        private WorkerTypeDefinition _type;
        private long _nextId;
        private long _minute;

        [SetUp]
        public void SetUp()
        {
            _type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_Rookie.asset");
            _nextId = 0;
            _minute = 0;
            _bus = new EventBus();
            _roster = new WorkerRoster(_bus, () => new GameId(EntityKind.Worker, ++_nextId), k => k == _type.DefinitionId ? _type : null);
            _unpaid = new HashSet<GameId>();
            _activities = new MinerActivities(_roster, _unpaid.Contains, _bus);
            _changes = new List<MinerActivityChangedEvent>();
            _bus.Subscribe<MinerActivityChangedEvent>(e => _changes.Add(e));
        }

        [TearDown]
        public void TearDown()
        {
            _activities.Dispose();
        }

        private GameId Add(string name = "Test Miner")
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_type, name, new WorkerStats(50, 50, 50, 50), 100, out GameId id));
            return id;
        }

        private void Minutes(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _bus.Publish(new GameMinutePassedEvent(++_minute));
            }
        }

        private static readonly MinerActivity[] All = (MinerActivity[])Enum.GetValues(typeof(MinerActivity));

        [Test]
        public void NewMiner_IsIdle_AndAWholeWorkCycleFollowsTheRules()
        {
            GameId id = Add();
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(id));
            Assert.AreEqual(1, _activities.Count(MinerActivity.Idle));

            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Mining));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Finishing));
            Assert.AreEqual(MinerActivity.Finishing, _activities.Get(id));
            Assert.AreEqual(MinerActivities.FinishingMinutes, _activities.FinishingMinutesLeft(id));
            Minutes(MinerActivities.FinishingMinutes - 1);
            Assert.AreEqual(MinerActivity.Finishing, _activities.Get(id), "still wrapping up");
            Minutes(1);
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(id), "developer decision: back to Idle after a few game minutes");

            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Resting));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Idle));
            CollectionAssert.AreEqual(
                new[] { "Idle>Moving", "Moving>Mining", "Mining>Finishing", "Finishing>Idle", "Idle>Moving", "Moving>Resting", "Resting>Idle" },
                _changes.Select(c => c.From + ">" + c.To).ToArray(), "every change announced once");
            Assert.IsTrue(_changes.All(c => c.WorkerId == id && !c.Forced));
        }

        [Test]
        public void ChangesOutsideTheRules_AreRefused_AndChangeNothing()
        {
            GameId id = Add();
            Assert.AreEqual(MinerActivityResult.NotAllowed, _activities.TryChange(id, MinerActivity.Mining), "must walk to the vein first");
            Assert.AreEqual(MinerActivityResult.NotAllowed, _activities.TryChange(id, MinerActivity.Idle), "already Idle");
            _activities.TryChange(id, MinerActivity.Moving);
            _activities.TryChange(id, MinerActivity.Mining);
            Assert.AreEqual(MinerActivityResult.NotAllowed, _activities.TryChange(id, MinerActivity.Driving), "never mining and driving at once");
            Assert.AreEqual(MinerActivityResult.NotAllowed, _activities.TryChange(id, MinerActivity.Idle), "finish first");
            Assert.AreEqual(MinerActivityResult.NotAllowed, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivity.Mining, _activities.Get(id));
            Assert.AreEqual(MinerActivityResult.UnknownWorker, _activities.TryChange(new GameId(EntityKind.Worker, 999), MinerActivity.Moving));
            Assert.AreEqual(2, _changes.Count, "refusals announce nothing");
        }

        [Test]
        public void EveryAskedChange_MatchesTheRuleTable_AndAMinerIsAlwaysInExactlyOneActivity()
        {
            // Every pair of activities, asked from every state: the result is exactly the table, and the activity is always one value.
            foreach (MinerActivity from in All)
            {
                foreach (MinerActivity to in All)
                {
                    GameId id = Add("Miner " + (int)from + "-" + (int)to); // names stay within 24 characters
                    Assert.IsTrue(Reach(id, from), "can reach " + from);
                    int before = _changes.Count;
                    MinerActivityResult result = _activities.TryChange(id, to);
                    bool allowed = MinerActivities.IsAllowed(from, to);
                    Assert.AreEqual(allowed ? MinerActivityResult.Success : MinerActivityResult.NotAllowed, result, from + " -> " + to);
                    Assert.AreEqual(allowed ? to : from, _activities.Get(id));
                    Assert.AreEqual(allowed ? before + 1 : before, _changes.Count);
                }
            }
            Assert.IsFalse(MinerActivities.IsAllowed(MinerActivity.Mining, MinerActivity.Driving));
            Assert.IsFalse(MinerActivities.IsAllowed(MinerActivity.Driving, MinerActivity.Mining));
            Assert.IsFalse(MinerActivities.IsAllowed(MinerActivity.Idle, MinerActivity.Mining));
            // STEP 066 developer decision: a tired miner rests at its spot and mines again from there.
            Assert.IsTrue(MinerActivities.IsAllowed(MinerActivity.Mining, MinerActivity.Resting));
            Assert.IsTrue(MinerActivities.IsAllowed(MinerActivity.Resting, MinerActivity.Mining));
            // STEP 072 developer decision: a tired operator rests inside its machine and drives again from there.
            Assert.IsTrue(MinerActivities.IsAllowed(MinerActivity.Driving, MinerActivity.Resting), "rests inside the machine");
            Assert.IsTrue(MinerActivities.IsAllowed(MinerActivity.Resting, MinerActivity.Driving));

            // Random requests for many miners: each miner's announced changes form one unbroken chain (never two at once).
            var random = new System.Random(63);
            var ids = Enumerable.Range(0, 6).Select(i => Add("Random Miner " + (char)('A' + i))).ToList();
            _changes.Clear();
            var current = ids.ToDictionary(i => i, i => _activities.Get(i));
            _bus.Subscribe<MinerActivityChangedEvent>(e =>
            {
                if (!current.ContainsKey(e.WorkerId))
                {
                    return; // miners from the table above finishing their wrap-up
                }
                Assert.AreEqual(current[e.WorkerId], e.From, "a change starts from the one activity the miner was in");
                current[e.WorkerId] = e.To;
            });
            for (int step = 0; step < 3000; step++)
            {
                GameId id = ids[random.Next(ids.Count)];
                int roll = random.Next(10);
                if (roll == 0)
                {
                    Minutes(1);
                }
                else if (roll == 1)
                {
                    _activities.Stop(id);
                }
                else
                {
                    _activities.TryChange(id, All[random.Next(All.Length)]);
                }
                Assert.AreEqual(current[id], _activities.Get(id));
            }
            Assert.AreEqual(ids.Count + All.Length * All.Length, All.Sum(a => _activities.Count(a)), "every miner counted in exactly one activity");
        }

        // Walks a miner to an activity along allowed changes.
        private bool Reach(GameId id, MinerActivity target)
        {
            switch (target)
            {
                case MinerActivity.Idle: return true;
                case MinerActivity.Moving: return _activities.TryChange(id, MinerActivity.Moving) == MinerActivityResult.Success;
                case MinerActivity.Finishing: return Reach(id, MinerActivity.Mining) && _activities.TryChange(id, MinerActivity.Finishing) == MinerActivityResult.Success;
                default: return Reach(id, MinerActivity.Moving) && _activities.TryChange(id, target) == MinerActivityResult.Success;
            }
        }

        [Test]
        public void ChangesAskedForWhileAChangeIsAnnounced_AreRefused()
        {
            GameId id = Add();
            MinerActivityResult nested = MinerActivityResult.Success;
            _bus.Subscribe<MinerActivityChangedEvent>(e =>
            {
                if (e.To == MinerActivity.Moving)
                {
                    nested = _activities.TryChange(id, MinerActivity.Mining);
                }
            });
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Busy, nested);
            Assert.AreEqual(MinerActivity.Moving, _activities.Get(id));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Mining), "afterwards it works");
        }

        [Test]
        public void UnpaidMiner_CannotStartWork_ButMayWalkAndRest()
        {
            GameId id = Add();
            _unpaid.Add(id);
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Unpaid, _activities.TryChange(id, MinerActivity.Mining), "developer decision");
            Assert.AreEqual(MinerActivityResult.Unpaid, _activities.TryChange(id, MinerActivity.Driving));
            Assert.AreEqual(MinerActivity.Moving, _activities.Get(id));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Resting));
            _unpaid.Remove(id);
            _activities.TryChange(id, MinerActivity.Idle);
            _activities.TryChange(id, MinerActivity.Moving);
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Mining), "paid again: works again");
        }

        [Test]
        public void PaydayThatLeavesAMinerUnpaid_StopsItsWorkAtOnce()
        {
            GameId mining = Add("Miner One");
            GameId driving = Add("Miner Two");
            GameId paid = Add("Miner Three");
            foreach (GameId id in new[] { mining, paid })
            {
                _activities.TryChange(id, MinerActivity.Moving);
                _activities.TryChange(id, MinerActivity.Mining);
            }
            _activities.TryChange(driving, MinerActivity.Moving);
            _activities.TryChange(driving, MinerActivity.Driving);
            _unpaid.Add(mining);
            _unpaid.Add(driving);
            _changes.Clear();

            _bus.Publish(new PayrollPaidEvent(1, 100, 1, 2, 200));

            Assert.AreEqual(MinerActivity.Idle, _activities.Get(mining), "developer decision: stops at once");
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(driving));
            Assert.AreEqual(MinerActivity.Mining, _activities.Get(paid), "paid miners keep working");
            Assert.AreEqual(2, _changes.Count);
            Assert.IsTrue(_changes.All(c => c.Forced && c.To == MinerActivity.Idle));
        }

        [Test]
        public void RealPayroll_ShortOfMoney_StopsTheUnpaidMiner()
        {
            _activities.Dispose();
            var wallet = new Wallet(_bus, 150, Money.MaxAmount);
            int day = 1;
            var payroll = new Payroll(_roster, wallet, () => new GameId(EntityKind.Transaction, ++_nextId), () => day, _bus);
            _activities = new MinerActivities(_roster, payroll.IsUnpaid, _bus);
            GameId first = Add("Paid Miner");
            GameId second = Add("Short Miner");
            foreach (GameId id in new[] { first, second })
            {
                _activities.TryChange(id, MinerActivity.Moving);
                _activities.TryChange(id, MinerActivity.Mining);
            }
            day = 2;
            payroll.OnDayStarted(2); // $150 pays one $100 salary; the second is owed
            Assert.IsFalse(payroll.IsUnpaid(first));
            Assert.IsTrue(payroll.IsUnpaid(second));
            Assert.AreEqual(MinerActivity.Mining, _activities.Get(first));
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(second), "stopped at the payday that left it unpaid");
            _activities.TryChange(second, MinerActivity.Moving);
            Assert.AreEqual(MinerActivityResult.Unpaid, _activities.TryChange(second, MinerActivity.Mining));
        }

        [Test]
        public void Stop_DropsAnyActivity_FiringForgets_LoadingMakesEveryoneIdle()
        {
            GameId a = Add("Miner One");
            GameId b = Add("Miner Two");
            _activities.TryChange(a, MinerActivity.Moving);
            _activities.TryChange(a, MinerActivity.Driving);
            Assert.IsTrue(_activities.Stop(a));
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(a));
            Assert.IsTrue(_changes.Last().Forced);
            Assert.IsFalse(_activities.Stop(a), "already Idle");

            _activities.TryChange(b, MinerActivity.Moving);
            Assert.AreEqual(WorkerResult.Success, _roster.TryRemoveWorker(b));
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(b), "a fired worker is nobody");
            Assert.AreEqual(MinerActivityResult.UnknownWorker, _activities.TryChange(b, MinerActivity.Mining));
            Assert.IsFalse(_activities.Stop(b));

            // Save and load: activities are not saved (developer decision) — everyone starts Idle.
            _activities.TryChange(a, MinerActivity.Moving);
            _activities.TryChange(a, MinerActivity.Mining);
            string json = _roster.CaptureJson();
            _roster.RestoreJson(json, _roster.SaveDataVersion);
            _activities.ResetToRoster();
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(a));
            Assert.AreEqual(1, _activities.Count(MinerActivity.Idle));
            Assert.AreEqual(0, _activities.Count(MinerActivity.Mining));
        }
    }
}
