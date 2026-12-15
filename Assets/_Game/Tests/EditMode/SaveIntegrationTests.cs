using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 107: the whole save brought together — the save list (<see cref="SaveRegistry"/>), the guards section (list, health,
    /// wages owed, the order; a Focus order comes back as Auto) and the theft records of the raids. Bad data is refused and changes
    /// nothing. (전체 저장 통합: 저장 목록·경비원 저장·도난 기록 복원)
    /// </summary>
    public class SaveIntegrationTests
    {
        private static readonly GuardRules Rules = new GuardRules(500, 120, 4, 15f);

        private sealed class Guards
        {
            public IdGenerator Ids;
            public Wallet Wallet;
            public CombatRoster Combat;
            public GuardHiring Hiring;
            public GuardPayroll Payroll;
            public GuardTactics Tactics;
            public GuardSaveSection Section;
            public int Day = 1;
        }

        private static CombatantDefinition Card =>
            AssetDatabase.LoadAssetAtPath<CombatantDefinition>("Assets/_Game/Data/Configs/Combat/Combatant_Guard.asset");

        private static Guards MakeGuards()
        {
            var g = new Guards();
            var bus = new EventBus();
            g.Ids = new IdGenerator();
            g.Wallet = new Wallet(bus, 10_000, Money.MaxAmount);
            g.Combat = new CombatRoster(g.Ids.Next);
            int names = 0;
            g.Hiring = new GuardHiring(g.Combat, Card, Rules, g.Wallet, () => g.Ids.Next(EntityKind.Transaction), () => "Guard " + (++names), bus);
            g.Payroll = new GuardPayroll(g.Hiring, g.Wallet, () => g.Ids.Next(EntityKind.Transaction), () => g.Day);
            g.Tactics = new GuardTactics(GuardBehaviour.Default, new GameRandom(7));
            g.Section = new GuardSaveSection(g.Hiring, g.Payroll, g.Tactics, g.Combat, Card);
            return g;
        }

        private static GuardRecord Hire(Guards g)
        {
            Assert.AreEqual(GuardResult.Success, g.Hiring.TryHire(out GuardRecord guard));
            return guard;
        }

        [Test]
        public void Guards_RoundTrip_KeepsListHealthWagesAndOrder()
        {
            Guards a = MakeGuards();
            GuardRecord first = Hire(a);
            GuardRecord second = Hire(a);
            Assert.IsTrue(a.Combat.TryGet(first.Id, out CombatUnit hurt));
            hurt.SetHealth(hurt.MaxHealth - 7);
            Assert.IsTrue(a.Combat.TryGet(second.Id, out CombatUnit down));
            down.SetHealth(0);
            a.Payroll.Restore(5, new Dictionary<GameId, long> { { second.Id, 240 } });
            Assert.IsTrue(a.Tactics.SetCommand(GuardCommand.DefendVault(new Vector3(3f, 0f, -4f))));
            string json = a.Section.CaptureJson();

            Guards b = MakeGuards();
            Hire(b); // something already there is replaced
            Assert.IsTrue(b.Section.TryValidateJson(json, 1, out string error), error);
            b.Section.RestoreJson(json, 1);

            Assert.AreEqual(2, b.Hiring.Count);
            Assert.AreEqual(first.Id, b.Hiring.Guards[0].Id);
            Assert.AreEqual(first.Name, b.Hiring.Guards[0].Name);
            Assert.AreEqual(first.Place, b.Hiring.Guards[0].Place);
            Assert.AreEqual(second.DailyWage, b.Hiring.Guards[1].DailyWage);
            Assert.AreEqual(2, b.Combat.Count, "only the restored guards are in the combat list");
            Assert.IsTrue(b.Combat.TryGet(first.Id, out CombatUnit u1));
            Assert.AreEqual(hurt.MaxHealth - 7, u1.Health);
            Assert.IsFalse(u1.IsDown);
            Assert.IsTrue(b.Combat.TryGet(second.Id, out CombatUnit u2));
            Assert.IsTrue(u2.IsDown);
            Assert.AreEqual(5, b.Payroll.PaidThroughDay);
            Assert.AreEqual(240, b.Payroll.Owed(second.Id));
            Assert.AreEqual(0, b.Payroll.Owed(first.Id));
            Assert.AreEqual(GuardCommandKind.DefendVault, b.Tactics.Command.Kind);
            Assert.AreEqual(new Vector3(3f, 0f, -4f), b.Tactics.Command.Point);
        }

        [Test]
        public void Guards_FocusOrder_ComesBackAsAuto()
        {
            Guards a = MakeGuards();
            Hire(a);
            a.Tactics.SetCommand(GuardCommand.Focus(new GameId(EntityKind.Thief, 3)));
            GuardsSaveData data = a.Section.CaptureState();
            Assert.AreEqual((int)GuardCommandKind.Auto, data.command);
        }

        [Test]
        public void Guards_BadData_IsRefusedAndChangesNothing()
        {
            Guards a = MakeGuards();
            Hire(a);
            Hire(a);
            GuardsSaveData good = a.Section.CaptureState();

            Guards b = MakeGuards();
            GuardRecord mine = Hire(b);
            var bad = new List<string>();
            GuardsSaveData d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.guards[1].id = d.guards[0].id;
            bad.Add(JsonUtility.ToJson(d));
            d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.guards[1].place = d.guards[0].place;
            bad.Add(JsonUtility.ToJson(d));
            d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.guards[0].dailyWage = -1;
            bad.Add(JsonUtility.ToJson(d));
            d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.guards[0].health = 100_000;
            bad.Add(JsonUtility.ToJson(d));
            d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.guards[0].name = " ";
            bad.Add(JsonUtility.ToJson(d));
            d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.command = 99;
            bad.Add(JsonUtility.ToJson(d));
            d = JsonUtility.FromJson<GuardsSaveData>(JsonUtility.ToJson(good));
            d.guards = new[] { d.guards[0], d.guards[1], Copy(d.guards[0], 11, 2), Copy(d.guards[0], 12, 3), Copy(d.guards[0], 13, 1) };
            bad.Add(JsonUtility.ToJson(d)); // five guards, at most four
            bad.Add("");
            bad.Add("{not json");

            foreach (string json in bad)
            {
                Assert.IsFalse(b.Section.TryValidateJson(json, 1, out _), json);
                Assert.Throws<System.InvalidOperationException>(() => b.Section.RestoreJson(json, 1));
            }
            Assert.IsFalse(b.Section.TryValidateJson(JsonUtility.ToJson(good), 2, out _), "unknown version");
            Assert.AreEqual(1, b.Hiring.Count, "nothing changed");
            Assert.AreEqual(mine.Id, b.Hiring.Guards[0].Id);
        }

        private static GuardSaveData Copy(GuardSaveData g, long id, int place) =>
            new GuardSaveData { id = id, name = g.name, dailyWage = g.dailyWage, place = place, health = g.health, downSinceMinute = -1, owed = 0 };

        [Test]
        public void Guards_NewGame_EmptiesEverything()
        {
            Guards a = MakeGuards();
            Hire(a);
            a.Tactics.SetCommand(GuardCommand.Retreat);
            a.Section.ResetToNewGame();
            Assert.AreEqual(0, a.Hiring.Count);
            Assert.AreEqual(0, a.Combat.Count);
            Assert.AreEqual(GuardCommandKind.Auto, a.Tactics.Command.Kind);
        }

        [Test]
        public void Ledger_Restore_KeepsRecordsAndReturnsWaitingGold()
        {
            const long gram = 1000;
            long tx = 0;
            long storage = 0;
            var inventory = new Inventory(new EventBus(), new List<StorageSetup> { new StorageSetup("vault").Holds(ResourceType.Gold, 200 * gram) },
                () => new GameId(EntityKind.Storage, ++storage));
            GameId vault = inventory.StorageIds[0];
            var ledger = new StolenGoldLedger(inventory, () => new GameId(EntityKind.Transaction, ++tx), 50 * gram);
            var t1 = new GameId(EntityKind.Thief, 1);
            var t2 = new GameId(EntityKind.Thief, 2);
            var t3 = new GameId(EntityKind.Thief, 3);
            ledger.Restore(new[]
            {
                new TheftRecord(t1, 50 * gram, 0, 0, 50 * gram, StolenGoldOutcome.Lost, new GameId(EntityKind.Transaction, 9), vault),
                new TheftRecord(t2, 40 * gram, 40 * gram, 0, 0, StolenGoldOutcome.Recovered, new GameId(EntityKind.Transaction, 10), vault),
                new TheftRecord(t3, 30 * gram, 10 * gram, 20 * gram, 0, StolenGoldOutcome.Returning, new GameId(EntityKind.Transaction, 11), vault),
            });
            Assert.AreEqual(3, ledger.HistoryCount);
            Assert.IsTrue(ledger.HasStolen(t1), "a settled thief cannot steal again");
            Assert.AreEqual(0, ledger.Count, "nobody carries gold after loading");
            Assert.IsTrue(ledger.IsBalanced);
            Assert.AreEqual(20 * gram, ledger.TotalReturning);

            Assert.AreEqual(20 * gram, ledger.RetryReturns(), "waiting gold goes in when there is room");
            Assert.AreEqual(20 * gram, inventory.GetAmount(vault, ResourceType.Gold));
            Assert.IsTrue(ledger.TryGetRecord(t3, out TheftRecord r3));
            Assert.AreEqual(StolenGoldOutcome.Recovered, r3.Outcome);
            Assert.IsTrue(ledger.IsBalanced);

            Assert.Throws<System.ArgumentException>(() => ledger.Restore(new[]
            {
                new TheftRecord(t1, 50 * gram, 0, 0, 0, StolenGoldOutcome.Carried, GameId.None, vault),
            }), "carried gold is never loaded");
        }

        private sealed class Part : ISaveable
        {
            public Part(string key) { SaveKey = key; }
            public string SaveKey { get; }
            public int SaveDataVersion => 1;
            public string CaptureJson() => "{}";
            public bool TryValidateJson(string json, int version, out string error) { error = null; return true; }
            public void RestoreJson(string json, int version) { }
            public void ResetToNewGame() { }
        }

        [Test]
        public void Registry_ReplacesByKey_KeepsKeyOrder_AndUnregistersOnlyTheSamePart()
        {
            var registry = new SaveRegistry();
            var b = new Part("b.part");
            var a = new Part("a.part");
            var b2 = new Part("b.part");
            registry.Register(b, a);
            registry.Register(b2);
            Assert.AreEqual(2, registry.Count);
            Assert.IsTrue(registry.TryGet("b.part", out ISaveable listed));
            Assert.AreSame(b2, listed, "the newer part with the same key replaces the old one");
            var keys = new List<string>();
            foreach (ISaveable p in registry.All)
            {
                keys.Add(p.SaveKey);
            }
            CollectionAssert.AreEqual(new[] { "a.part", "b.part" }, keys);
            registry.Unregister(b); // the old one is not listed any more: nothing happens
            Assert.IsTrue(registry.Contains("b.part"));
            registry.Unregister(b2);
            Assert.IsFalse(registry.Contains("b.part"));
        }
    }
}
