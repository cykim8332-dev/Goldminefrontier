using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 046: ore vein runtime state — each vein has its own id, ore left, ore taken, workers and stop flag,
    /// managed independently; refused requests change nothing; depleted veins stay listed; save round trip and broken data. STEP 047: veins are found by site key.
    /// (광맥 런타임 상태: 광맥마다 고유 ID·남은 양·캔 양·작업자·멈춤을 따로 관리, 거절 시 그대로, 고갈 유지, 저장)
    /// </summary>
    public class OreVeinsTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";

        private OreVeinDefinition _cardA;
        private OreVeinDefinition _cardB;
        private EventBus _bus;
        private List<VeinChangedEvent> _events;
        private long _nextVein;
        private OreVeins _veins;
        private GameId _a;
        private GameId _b;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            Assert.IsNotNull(_cardA);
            Assert.IsNotNull(_cardB);
            _bus = new EventBus();
            _events = new List<VeinChangedEvent>();
            _bus.Subscribe<VeinChangedEvent>(e => _events.Add(e));
            _nextVein = 0;
            _veins = NewVeins(_bus);
            _a = _veins.VeinIds[0];
            _b = _veins.VeinIds[1];
            _events.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private OreVeins NewVeins(EventBus bus)
        {
            return new OreVeins(bus, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) }, () => new GameId(EntityKind.OreVein, ++_nextVein), FindCard);
        }

        private OreVeinDefinition FindCard(string key)
        {
            if (key == _cardA.DefinitionId) return _cardA;
            if (key == _cardB.DefinitionId) return _cardB;
            return null;
        }

        private static GameId Worker(long n) => new GameId(EntityKind.Worker, n);

        private OreVeinState Vein(GameId id)
        {
            Assert.IsTrue(_veins.TryGet(id, out OreVeinState vein), "vein " + id + " exists");
            return vein;
        }

        private static void AssertConsistent(OreVeinState v)
        {
            Assert.GreaterOrEqual(v.RemainingKilograms, 0, v.Id + " remaining never negative");
            Assert.AreEqual(v.InitialReserveKilograms, v.RemainingKilograms + v.ProducedKilograms, v.Id + " remaining + produced = initial");
            Assert.LessOrEqual(v.WorkerCount, v.MaxWorkers, v.Id + " workers within limit");
        }

        [Test]
        public void NewGame_CreatesEachVein_WithOwnId_AndFullReserve()
        {
            var bus = new EventBus();
            var created = new List<VeinChangedEvent>();
            bus.Subscribe<VeinChangedEvent>(e => created.Add(e));
            _nextVein = 100;
            OreVeins veins = NewVeins(bus);

            Assert.AreEqual(2, veins.Count);
            Assert.AreEqual(new GameId(EntityKind.OreVein, 101), veins.VeinIds[0]);
            Assert.AreEqual(new GameId(EntityKind.OreVein, 102), veins.VeinIds[1]);
            Assert.AreEqual(2, created.Count);
            Assert.AreEqual(VeinChange.Created, created[0].Change);

            Assert.IsTrue(veins.TryGet(veins.VeinIds[0], out OreVeinState a));
            Assert.AreEqual("vein.test_a", a.DefinitionId);
            Assert.AreEqual("test_a", a.SiteKey);
            Assert.AreEqual(a.Id, veins.FindBySite("test_a"));
            Assert.AreEqual(veins.VeinIds[1], veins.FindBySite("test_b"));
            Assert.AreEqual(GameId.None, veins.FindBySite("nowhere"));
            Assert.AreSame(_cardA, a.Definition);
            Assert.AreEqual(800_000, a.InitialReserveKilograms);
            Assert.AreEqual(800_000, a.RemainingKilograms);
            Assert.AreEqual(0, a.ProducedKilograms);
            Assert.AreEqual(4000, a.Grade.MilligramsPerTonne);
            Assert.AreEqual(3_200_000, a.RemainingGoldMilligrams);
            Assert.AreEqual(3, a.MaxWorkers);
            Assert.AreEqual(0, a.WorkerCount);
            Assert.IsFalse(a.IsStopped);
            Assert.IsFalse(a.IsDepleted);
            Assert.IsTrue(a.CanMine);

            Assert.IsTrue(veins.TryGet(veins.VeinIds[1], out OreVeinState b));
            Assert.AreEqual(500_000, b.RemainingKilograms);
            Assert.AreEqual(6, b.RockHardness);
            Assert.AreEqual(5, b.MiningDifficulty);
            Assert.AreEqual(2, b.MaxWorkers);
            Assert.AreEqual(1_300_000, veins.TotalRemainingKilograms);
        }

        [Test]
        public void TakingOre_ChangesOnlyThatVein_AndPublishesAfterwards()
        {
            VeinChangedEvent seen = default;
            long remainingWhenSeen = -1;
            _bus.Subscribe<VeinChangedEvent>(e => { seen = e; remainingWhenSeen = Vein(e.VeinId).RemainingKilograms; });

            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_a, 1_250, out long taken));
            Assert.AreEqual(1_250, taken);
            Assert.AreEqual(798_750, Vein(_a).RemainingKilograms);
            Assert.AreEqual(1_250, Vein(_a).ProducedKilograms);
            Assert.AreEqual(500_000, Vein(_b).RemainingKilograms, "other vein untouched");
            Assert.AreEqual(0, Vein(_b).ProducedKilograms);

            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(_a, seen.VeinId);
            Assert.AreEqual(VeinChange.OreTaken, seen.Change);
            Assert.AreEqual(1_250, seen.AmountKilograms);
            Assert.AreEqual(798_750, seen.RemainingKilograms);
            Assert.AreEqual(1_250, seen.ProducedKilograms);
            Assert.AreEqual(798_750, remainingWhenSeen, "event comes after the change");
            AssertConsistent(Vein(_a));
        }

        [Test]
        public void TakingMoreThanLeft_GivesTheRest_ThenVeinIsDepleted_AndStaysListed()
        {
            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_b, 499_000, out _));
            _events.Clear();

            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_b, 5_000, out long taken));
            Assert.AreEqual(1_000, taken, "only what was left");
            OreVeinState b = Vein(_b);
            Assert.AreEqual(0, b.RemainingKilograms);
            Assert.AreEqual(500_000, b.ProducedKilograms, "history kept");
            Assert.IsTrue(b.IsDepleted);
            Assert.IsFalse(b.CanMine);
            Assert.IsFalse(b.HasFreeWorkerSlot);
            Assert.AreEqual(2, _events.Count);
            Assert.AreEqual(VeinChange.OreTaken, _events[0].Change);
            Assert.AreEqual(VeinChange.Depleted, _events[1].Change);

            _events.Clear();
            Assert.AreEqual(VeinResult.Depleted, _veins.TryTakeOre(_b, 1, out taken));
            Assert.AreEqual(0, taken);
            Assert.AreEqual(0, b.RemainingKilograms, "never negative");
            Assert.IsEmpty(_events);
            Assert.AreEqual(2, _veins.Count, "depleted vein stays in the list (developer decision)");
            Assert.IsTrue(_veins.Contains(_b));
            Assert.IsTrue(Vein(_a).CanMine, "vein A not affected");
            AssertConsistent(b);
        }

        [Test]
        public void StoppedVein_RefusesOre_UntilResumed()
        {
            Assert.AreEqual(VeinResult.Success, _veins.TrySetStopped(_a, true));
            Assert.IsTrue(Vein(_a).IsStopped);
            Assert.IsFalse(Vein(_a).CanMine);
            Assert.IsTrue(Vein(_b).CanMine, "only vein A stopped");
            Assert.AreEqual(VeinChange.Stopped, _events[0].Change);

            _events.Clear();
            Assert.AreEqual(VeinResult.Stopped, _veins.TryTakeOre(_a, 100, out long taken));
            Assert.AreEqual(0, taken);
            Assert.AreEqual(800_000, Vein(_a).RemainingKilograms);
            Assert.AreEqual(VeinResult.Success, _veins.TrySetStopped(_a, true), "already stopped");
            Assert.IsEmpty(_events, "no change, no event");

            Assert.AreEqual(VeinResult.Success, _veins.TrySetStopped(_a, false));
            Assert.AreEqual(VeinChange.Resumed, _events[0].Change);
            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_a, 100, out taken));
            Assert.AreEqual(100, taken);
        }

        [Test]
        public void Workers_RespectLimit_AndAreOnOneVeinOnly()
        {
            // Vein B allows 2 workers.
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(_b, Worker(1)));
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(_b, Worker(2)));
            Assert.AreEqual(VeinResult.WorkersFull, _veins.TryAddWorker(_b, Worker(3)));
            Assert.AreEqual(2, Vein(_b).WorkerCount);
            CollectionAssert.AreEqual(new[] { Worker(1), Worker(2) }, Vein(_b).WorkerIds);
            Assert.AreEqual(VeinChange.WorkerAdded, _events[0].Change);
            Assert.AreEqual(Worker(1), _events[0].WorkerId);
            Assert.AreEqual(2, _events[1].WorkerCount);

            Assert.AreEqual(VeinResult.WorkerAlreadyAssigned, _veins.TryAddWorker(_b, Worker(1)), "same vein twice");
            Assert.AreEqual(VeinResult.WorkerAlreadyAssigned, _veins.TryAddWorker(_a, Worker(1)), "already on another vein");
            Assert.AreEqual(0, Vein(_a).WorkerCount);
            Assert.AreEqual(_b, _veins.FindVeinOf(Worker(1)));
            Assert.AreEqual(GameId.None, _veins.FindVeinOf(Worker(9)));

            _events.Clear();
            Assert.AreEqual(VeinResult.Success, _veins.TryRemoveWorker(_b, Worker(1)));
            Assert.AreEqual(VeinChange.WorkerRemoved, _events[0].Change);
            Assert.AreEqual(1, _events[0].WorkerCount);
            Assert.AreEqual(VeinResult.WorkerNotAssigned, _veins.TryRemoveWorker(_b, Worker(1)));
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(_a, Worker(1)), "free again, can join A");

            Assert.AreEqual(VeinResult.InvalidWorker, _veins.TryAddWorker(_a, GameId.None));
            Assert.AreEqual(VeinResult.InvalidWorker, _veins.TryAddWorker(_a, new GameId(EntityKind.Equipment, 5)));

            // A depleted vein takes no new workers, but its workers can leave.
            _veins.TryTakeOre(_b, 500_000, out _);
            Assert.AreEqual(VeinResult.Depleted, _veins.TryAddWorker(_b, Worker(4)));
            Assert.AreEqual(VeinResult.Success, _veins.TryRemoveWorker(_b, Worker(2)));
            Assert.AreEqual(0, Vein(_b).WorkerCount);
        }

        [Test]
        public void InvalidRequests_ChangeNothing()
        {
            string before = _veins.CaptureJson();
            var unknown = new GameId(EntityKind.OreVein, 999);
            var wrongKind = new GameId(EntityKind.Storage, 1);

            Assert.AreEqual(VeinResult.UnknownVein, _veins.TryTakeOre(unknown, 10, out long taken));
            Assert.AreEqual(VeinResult.UnknownVein, _veins.TryTakeOre(wrongKind, 10, out taken));
            Assert.AreEqual(VeinResult.UnknownVein, _veins.TryTakeOre(GameId.None, 10, out taken));
            Assert.AreEqual(VeinResult.InvalidAmount, _veins.TryTakeOre(_a, 0, out taken));
            Assert.AreEqual(VeinResult.InvalidAmount, _veins.TryTakeOre(_a, -5, out taken));
            Assert.AreEqual(VeinResult.InvalidAmount, _veins.TryTakeOre(_a, long.MaxValue, out taken));
            Assert.AreEqual(0, taken);
            Assert.AreEqual(VeinResult.UnknownVein, _veins.TrySetStopped(unknown, true));
            Assert.AreEqual(VeinResult.UnknownVein, _veins.TryAddWorker(unknown, Worker(1)));
            Assert.AreEqual(VeinResult.UnknownVein, _veins.TryRemoveWorker(unknown, Worker(1)));

            Assert.AreEqual(before, _veins.CaptureJson());
            Assert.IsEmpty(_events);
        }

        [Test]
        public void CreateVein_RefusesMissingOrInvalidCard_AndBadIds()
        {
            var broken = ScriptableObject.CreateInstance<OreVeinDefinition>();
            _created.Add(broken);
            var so = new SerializedObject(broken);
            so.FindProperty("_definitionId").stringValue = "vein.broken";
            so.FindProperty("_displayName").stringValue = "Broken";
            so.FindProperty("_rockHardness").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsFalse(_veins.TryCreateVein(null, "test_c", out GameId id));
            Assert.IsFalse(_veins.TryCreateVein(broken, "test_c", out id));
            Assert.IsFalse(_veins.TryCreateVein(_cardA, "test_a", out id), "site already has a vein");
            Assert.IsFalse(_veins.TryCreateVein(_cardA, "Bad Key", out id), "invalid site key");
            Assert.IsFalse(_veins.TryCreateVein(_cardA, "", out id), "empty site key");
            Assert.AreEqual(GameId.None, id);

            var badIds = new OreVeins(null, new VeinSite[0], () => new GameId(EntityKind.Storage, 1), FindCard);
            Assert.IsFalse(badIds.TryCreateVein(_cardA, "test_a", out id), "not an OreVein id");
            Assert.AreEqual(0, badIds.Count);

            Assert.IsTrue(_veins.TryCreateVein(_cardA, "test_c", out id), "same card can make a second vein at another site");
            Assert.AreEqual(3, _veins.Count);
            Assert.AreEqual(800_000, Vein(id).RemainingKilograms);
            Assert.AreEqual(800_000, Vein(_a).RemainingKilograms);
            Assert.Throws<InvalidOperationException>(() => new OreVeins(null, new VeinSite[] { null },
                () => new GameId(EntityKind.OreVein, 1), FindCard));
        }

        [Test]
        public void SaveAndLoad_KeepsEveryVeinsState()
        {
            _veins.TryTakeOre(_a, 12_345, out _);
            _veins.TrySetStopped(_a, true);
            _veins.TryAddWorker(_a, Worker(7));
            _veins.TryAddWorker(_a, Worker(3));
            _veins.TryTakeOre(_b, 500_000, out _);
            string json = _veins.CaptureJson();

            var bus = new EventBus();
            int loadEvents = 0;
            bus.Subscribe<VeinChangedEvent>(e => loadEvents++);
            _nextVein = 50;
            OreVeins loaded = NewVeins(bus);
            loadEvents = 0;
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);

            Assert.AreEqual(0, loadEvents, "loading publishes nothing");
            CollectionAssert.AreEqual(new[] { _a, _b }, loaded.VeinIds, "same ids, same order");
            Assert.IsTrue(loaded.TryGet(_a, out OreVeinState a));
            Assert.AreEqual(787_655, a.RemainingKilograms);
            Assert.AreEqual(12_345, a.ProducedKilograms);
            Assert.IsTrue(a.IsStopped);
            CollectionAssert.AreEqual(new[] { Worker(7), Worker(3) }, a.WorkerIds);
            Assert.AreSame(_cardA, a.Definition);
            Assert.AreEqual("test_a", a.SiteKey);
            Assert.AreEqual(_b, loaded.FindBySite("test_b"));
            Assert.IsTrue(loaded.TryGet(_b, out OreVeinState b));
            Assert.IsTrue(b.IsDepleted);
            Assert.AreEqual(500_000, b.ProducedKilograms);
            Assert.AreEqual(json, loaded.CaptureJson());

            Assert.AreEqual(VeinResult.WorkerAlreadyAssigned, loaded.TryAddWorker(_b, Worker(7)), "assignments restored");
            Assert.AreEqual(VeinResult.Success, loaded.TrySetStopped(_a, false));
            Assert.AreEqual(VeinResult.Success, loaded.TryTakeOre(_a, 655, out _));
            Assert.AreEqual(787_000, a.RemainingKilograms);
        }

        [Test]
        public void BrokenSaveData_IsRefused_AndChangesNothing()
        {
            string before = _veins.CaptureJson();
            string ok = "{\"veins\":[{\"id\":1,\"site\":\"test_a\",\"definitionId\":\"vein.test_a\",\"initialReserve\":800000,\"remaining\":700000,\"produced\":100000,\"stopped\":false,\"workers\":[1]}]}";
            Assert.IsTrue(_veins.TryValidateJson(ok, 1, out string error), error);

            var broken = new Dictionary<string, string>
            {
                { "empty", "" },
                { "not json", "{veins:[" },
                { "vein id 0", ok.Replace("\"id\":1", "\"id\":0") },
                { "duplicate vein id", "{\"veins\":[" + Entry(1, "s1", "vein.test_a", 10, 10, 0, "") + "," + Entry(1, "s2", "vein.test_b", 10, 10, 0, "") + "]}" },
                { "duplicate site", "{\"veins\":[" + Entry(1, "s1", "vein.test_a", 10, 10, 0, "") + "," + Entry(2, "s1", "vein.test_b", 10, 10, 0, "") + "]}" },
                { "missing site", ok.Replace("\"site\":\"test_a\",", "") },
                { "bad site key", ok.Replace("test_a\",\"definitionId", "Test A\",\"definitionId") },
                { "unknown card", ok.Replace("vein.test_a", "vein.missing") },
                { "amounts do not add up", ok.Replace("\"produced\":100000", "\"produced\":99999") },
                { "negative remaining", "{\"veins\":[" + Entry(1, "s1", "vein.test_a", 10, -5, 15, "") + "]}" },
                { "worker id 0", ok.Replace("\"workers\":[1]", "\"workers\":[0]") },
                { "worker on two veins", "{\"veins\":[" + Entry(1, "s1", "vein.test_a", 10, 10, 0, "4") + "," + Entry(2, "s2", "vein.test_b", 10, 10, 0, "4") + "]}" },
                { "null entry", "{\"veins\":[null]}" },
            };
            foreach (KeyValuePair<string, string> pair in broken)
            {
                Assert.IsFalse(_veins.TryValidateJson(pair.Value, 1, out error), pair.Key + " should be refused");
                Assert.IsFalse(string.IsNullOrEmpty(error), pair.Key + " needs a reason");
            }
            Assert.IsFalse(_veins.TryValidateJson(ok, 3, out error), "newer version (STEP 071 reads 1 and 2)");
            Assert.Throws<InvalidOperationException>(() => _veins.RestoreJson("{veins:[", 1));
            Assert.AreEqual(before, _veins.CaptureJson(), "nothing changed");
        }

        private static string Entry(long id, string site, string card, long initial, long remaining, long produced, string workers)
        {
            return "{\"id\":" + id + ",\"site\":\"" + site + "\",\"definitionId\":\"" + card + "\",\"initialReserve\":" + initial + ",\"remaining\":" + remaining
                + ",\"produced\":" + produced + ",\"stopped\":false,\"workers\":[" + workers + "]}";
        }

        [Test]
        public void ResetToNewGame_GivesFreshIds_AndFullReserves()
        {
            _veins.TryTakeOre(_a, 1_000, out _);
            _veins.TryAddWorker(_a, Worker(1));
            _veins.ResetToNewGame();

            Assert.AreEqual(2, _veins.Count);
            Assert.IsFalse(_veins.Contains(_a), "old ids are gone");
            OreVeinState a = Vein(_veins.VeinIds[0]);
            Assert.AreEqual(800_000, a.RemainingKilograms);
            Assert.AreEqual(0, a.WorkerCount);
            Assert.AreEqual(GameId.None, _veins.FindVeinOf(Worker(1)));
        }

        [Test]
        public void MinedBatches_CarryTheirVeinsGold_AndAddUpExactly()
        {
            long batchNo = 0;
            System.Func<GameId> batchId = () => new GameId(EntityKind.OreBatch, ++batchNo);
            OreVeinState a = Vein(_a);
            Assert.AreEqual(3_200_000, a.InitialGoldMilligrams, "800 t × 4 g/t");

            Assert.AreEqual(VeinResult.Success, _veins.TryMineOre(_a, 1_300, batchId(), out GoldMineFrontier.Economy.OreBatch first));
            Assert.AreEqual(1_300, first.Kilograms);
            Assert.AreEqual(5_200, first.GoldMilligrams, "1.3 t × 4 g/t = 5.2 g");
            Assert.AreEqual(_a, first.SourceVeinId);
            Assert.AreEqual(EntityKind.OreBatch, first.Id.Kind);
            Assert.AreEqual(3_200_000 - 5_200, a.RemainingGoldMilligrams);

            Assert.AreEqual(VeinResult.InvalidBatch, _veins.TryMineOre(_a, 10, new GameId(EntityKind.Storage, 1), out _));
            Assert.AreEqual(VeinResult.UnknownVein, _veins.TryMineOre(new GameId(EntityKind.OreVein, 99), 10, batchId(), out _));
            Assert.AreEqual(1_300, a.ProducedKilograms, "refused requests take nothing");

            // Vein B (9 g/t): mine it out in odd-sized pieces; the batches' gold must add up to the vein's gold exactly.
            OreVeinState b = Vein(_b);
            var random = new System.Random(500);
            long goldSum = 0, kgSum = 0;
            while (!b.IsDepleted)
            {
                Assert.AreEqual(VeinResult.Success, _veins.TryMineOre(_b, random.Next(1, 997), batchId(), out GoldMineFrontier.Economy.OreBatch piece));
                Assert.AreEqual(_b, piece.SourceVeinId);
                goldSum += piece.GoldMilligrams;
                kgSum += piece.Kilograms;
                Assert.AreEqual(b.InitialGoldMilligrams, goldSum + b.RemainingGoldMilligrams, "mined gold + gold left = vein gold");
            }
            Assert.AreEqual(500_000, kgSum);
            Assert.AreEqual(4_500_000, goldSum, "all 4,500 g of vein B, not a milligram more or less");
            Assert.AreEqual(0, b.RemainingGoldMilligrams);
            Assert.AreEqual(VeinResult.Depleted, _veins.TryMineOre(_b, 1, batchId(), out _));
        }

        [Test]
        public void ThousandsOfRandomRequests_KeepEveryVeinConsistent()
        {
            var random = new System.Random(46);
            for (int i = 0; i < 3000; i++)
            {
                GameId vein = random.Next(2) == 0 ? _a : _b;
                switch (random.Next(5))
                {
                    case 0:
                    case 1:
                        _veins.TryTakeOre(vein, random.Next(1, 2_000), out _);
                        break;
                    case 2:
                        _veins.TrySetStopped(vein, random.Next(4) == 0);
                        break;
                    case 3:
                        _veins.TryAddWorker(vein, Worker(random.Next(1, 8)));
                        break;
                    default:
                        _veins.TryRemoveWorker(vein, Worker(random.Next(1, 8)));
                        break;
                }
                AssertConsistent(Vein(_a));
                AssertConsistent(Vein(_b));
                foreach (GameId w in Vein(_a).WorkerIds)
                {
                    Assert.IsFalse(Vein(_b).HasWorker(w), w + " on both veins");
                }
            }
            Assert.Greater(Vein(_a).ProducedKilograms + Vein(_b).ProducedKilograms, 0);
        }
    }
}
