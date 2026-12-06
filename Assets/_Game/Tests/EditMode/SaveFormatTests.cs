using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Save;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 027: save file format, versions, id links and all-or-nothing restore.
    /// (저장 파일 양식·버전·ID 연결·전부 아니면 전무 복원)
    /// </summary>
    public class SaveFormatTests
    {
        // ---------- test-only saveable (stands in for a future wallet/inventory) ----------

        [Serializable]
        private sealed class TestWalletV1Data
        {
            public int money;
        }

        [Serializable]
        private sealed class TestWalletData
        {
            public long gold;
            public List<GameId> ownedWorkers = new List<GameId>();
        }

        /// <summary>Version 2 layout: gold (long) + worker id links. Version 1 had "money" (int).</summary>
        private sealed class TestWallet : ISaveable
        {
            public long Gold;
            public List<GameId> OwnedWorkers = new List<GameId>();
            public int RestoreCalls;
            public int ResetCalls;
            public string KeyOverride;
            public int VersionOverride = 2;

            public string SaveKey => KeyOverride ?? "test.wallet";
            public int SaveDataVersion => VersionOverride;

            public string CaptureJson() =>
                JsonUtility.ToJson(new TestWalletData { gold = Gold, ownedWorkers = new List<GameId>(OwnedWorkers) });

            public bool TryValidateJson(string json, int version, out string error)
            {
                if (version == 1)
                {
                    var v1 = JsonUtility.FromJson<TestWalletV1Data>(json);
                    error = v1 != null && v1.money >= 0 ? null : "money must not be negative";
                    return error == null;
                }
                var data = JsonUtility.FromJson<TestWalletData>(json);
                if (data == null || data.gold < 0)
                {
                    error = "gold must not be negative";
                    return false;
                }
                foreach (GameId id in data.ownedWorkers)
                {
                    if (!id.IsValid || id.Kind != EntityKind.Worker)
                    {
                        error = "invalid worker id " + id;
                        return false;
                    }
                }
                error = null;
                return true;
            }

            public void RestoreJson(string json, int version)
            {
                RestoreCalls++;
                if (version == 1)
                {
                    // Migration v1 -> v2: money becomes gold, no workers were saved yet.
                    Gold = JsonUtility.FromJson<TestWalletV1Data>(json).money;
                    OwnedWorkers = new List<GameId>();
                    return;
                }
                var data = JsonUtility.FromJson<TestWalletData>(json);
                Gold = data.gold;
                OwnedWorkers = new List<GameId>(data.ownedWorkers);
            }

            public void ResetToNewGame()
            {
                ResetCalls++;
                Gold = 0;
                OwnedWorkers = new List<GameId>();
            }
        }

        private static SaveFileData Parse(string text)
        {
            Assert.IsTrue(SaveGameSerializer.TryParse(text, out SaveFileData file, out string error), error);
            return file;
        }

        private static string Serialize(params ISaveable[] systems)
        {
            string text = SaveGameSerializer.TrySerialize(systems, out string error);
            Assert.IsNotNull(text, error);
            return text;
        }

        // ---------- round trip ----------

        [Test]
        public void RoundTrip_RestoresValuesAndIdLinks_AndIdsContinue()
        {
            var ids = new IdGenerator();
            var wallet = new TestWallet { Gold = 1234567890123L };
            wallet.OwnedWorkers.Add(ids.Next(EntityKind.Worker));
            wallet.OwnedWorkers.Add(ids.Next(EntityKind.Worker));
            ids.Next(EntityKind.Equipment);

            string text = Serialize(ids, wallet);

            var ids2 = new IdGenerator();
            var wallet2 = new TestWallet();
            Assert.IsTrue(SaveGameSerializer.TryRestore(Parse(text), new ISaveable[] { ids2, wallet2 }, out string error), error);

            Assert.AreEqual(1234567890123L, wallet2.Gold);
            CollectionAssert.AreEqual(wallet.OwnedWorkers, wallet2.OwnedWorkers);
            Assert.AreEqual(new GameId(EntityKind.Worker, 3), ids2.Next(EntityKind.Worker), "new ids must not reuse saved ones");
            Assert.AreEqual(new GameId(EntityKind.Equipment, 2), ids2.Next(EntityKind.Equipment));
        }

        [Test]
        public void Serialize_WritesFormatVersionGameVersionTimeAndSortedSections()
        {
            var file = Parse(Serialize(new TestWallet(), new IdGenerator()));
            Assert.AreEqual(SaveGameSerializer.CurrentFormatVersion, file.formatVersion);
            Assert.AreEqual(Application.version, file.gameVersion);
            Assert.IsTrue(DateTime.TryParse(file.savedAtUtc, out _), "savedAtUtc: " + file.savedAtUtc);
            Assert.AreEqual(2, file.sections.Count);
            Assert.AreEqual("core.ids", file.sections[0].key);
            Assert.AreEqual(1, file.sections[0].version);
            Assert.AreEqual("test.wallet", file.sections[1].key);
            Assert.AreEqual(2, file.sections[1].version);
        }

        // ---------- outer file checks ----------

        [Test]
        public void Parse_RejectsEmptyAndGarbageText()
        {
            Assert.IsFalse(SaveGameSerializer.TryParse("", out _, out _));
            Assert.IsFalse(SaveGameSerializer.TryParse(null, out _, out _));
            Assert.IsFalse(SaveGameSerializer.TryParse("this is not json {", out _, out string error));
            StringAssert.Contains("JSON", error);
            Assert.IsFalse(SaveGameSerializer.TryParse("{}", out _, out _), "no format version");
        }

        [Test]
        public void Parse_RejectsFileFromNewerGame()
        {
            var file = Parse(Serialize(new IdGenerator()));
            file.formatVersion = SaveGameSerializer.CurrentFormatVersion + 1;
            Assert.IsFalse(SaveGameSerializer.TryParse(JsonUtility.ToJson(file), out _, out string error));
            StringAssert.Contains("newer", error);
        }

        [Test]
        public void Parse_RejectsDuplicateAndKeylessSections()
        {
            var file = Parse(Serialize(new IdGenerator()));
            file.sections.Add(new SaveSectionData { key = "core.ids", version = 1, json = file.sections[0].json });
            Assert.IsFalse(SaveGameSerializer.TryParse(JsonUtility.ToJson(file), out _, out _), "duplicate");

            file.sections.RemoveAt(1);
            file.sections.Add(new SaveSectionData { key = "", version = 1, json = "{}" });
            Assert.IsFalse(SaveGameSerializer.TryParse(JsonUtility.ToJson(file), out _, out _), "no key");
        }

        [Test]
        public void Serialize_RejectsBadOrDuplicateKeysAndVersions()
        {
            Assert.IsNull(SaveGameSerializer.TrySerialize(new ISaveable[] { new TestWallet(), new TestWallet() }, out _), "duplicate key");
            Assert.IsNull(SaveGameSerializer.TrySerialize(new ISaveable[] { new TestWallet { KeyOverride = "Wallet" } }, out _), "no module prefix / uppercase");
            Assert.IsNull(SaveGameSerializer.TrySerialize(new ISaveable[] { new TestWallet { KeyOverride = "economy wallet" } }, out _), "space");
            Assert.IsNull(SaveGameSerializer.TrySerialize(new ISaveable[] { new TestWallet { VersionOverride = 0 } }, out _), "version 0");
            Assert.IsNull(SaveGameSerializer.TrySerialize(new ISaveable[] { null }, out _), "null entry");
        }

        // ---------- section versions ----------

        [Test]
        public void Restore_RejectsSectionFromNewerVersion()
        {
            var file = Parse(Serialize(new TestWallet { Gold = 5 }));
            file.sections[0].version = 3;
            var wallet = new TestWallet { Gold = 99 };
            Assert.IsFalse(SaveGameSerializer.TryRestore(file, new ISaveable[] { wallet }, out string error));
            StringAssert.Contains("newer", error);
            Assert.AreEqual(99, wallet.Gold);
        }

        [Test]
        public void Restore_MigratesOlderSectionVersion()
        {
            var file = Parse(Serialize(new IdGenerator()));
            file.sections.Add(new SaveSectionData { key = "test.wallet", version = 1, json = "{\"money\":500}" });
            var wallet = new TestWallet { Gold = 1 };
            Assert.IsTrue(SaveGameSerializer.TryRestore(file, new ISaveable[] { new IdGenerator(), wallet }, out string error), error);
            Assert.AreEqual(500, wallet.Gold);
            Assert.AreEqual(0, wallet.OwnedWorkers.Count);
        }

        // ---------- missing / unknown sections ----------

        [Test]
        public void Restore_MissingSection_ResetsToNewGameWithNote()
        {
            var file = Parse(Serialize(new IdGenerator()));
            var wallet = new TestWallet { Gold = 77 };
            var notes = new List<string>();
            Assert.IsTrue(SaveGameSerializer.TryRestore(file, new ISaveable[] { new IdGenerator(), wallet }, out string error, notes), error);
            Assert.AreEqual(1, wallet.ResetCalls);
            Assert.AreEqual(0, wallet.Gold);
            Assert.IsTrue(notes.Exists(n => n.Contains("test.wallet")), string.Join("\n", notes));
        }

        [Test]
        public void Restore_UnknownSection_IsIgnoredWithNote()
        {
            var file = Parse(Serialize(new IdGenerator(), new TestWallet { Gold = 3 }));
            var ids = new IdGenerator();
            var notes = new List<string>();
            Assert.IsTrue(SaveGameSerializer.TryRestore(file, new ISaveable[] { ids }, out string error, notes), error);
            Assert.IsTrue(notes.Exists(n => n.Contains("test.wallet")), string.Join("\n", notes));
        }

        // ---------- all-or-nothing ----------

        [Test]
        public void Restore_OneInvalidSection_ChangesNothing()
        {
            var savedIds = new IdGenerator();
            savedIds.Next(EntityKind.Worker);
            var file = Parse(Serialize(savedIds, new TestWallet { Gold = 10 }));
            // Break the wallet section: negative gold. core.ids comes first in key order and is valid.
            file.sections[1].json = "{\"gold\":-5,\"ownedWorkers\":[]}";

            var ids = new IdGenerator();
            ids.Next(EntityKind.Worker);
            ids.Next(EntityKind.Worker);
            ids.Next(EntityKind.Worker);
            var wallet = new TestWallet { Gold = 42 };

            Assert.IsFalse(SaveGameSerializer.TryRestore(file, new ISaveable[] { ids, wallet }, out string error));
            StringAssert.Contains("test.wallet", error);
            Assert.AreEqual(42, wallet.Gold);
            Assert.AreEqual(0, wallet.RestoreCalls);
            Assert.AreEqual(3, ids.LastIssued(EntityKind.Worker), "id counters must stay unchanged");
        }

        [Test]
        public void Restore_BrokenIdSection_IsRejected()
        {
            var file = Parse(Serialize(new IdGenerator()));
            file.sections[0].json = "{\"counters\":[{\"kind\":1,\"lastIssued\":-1}]}";
            Assert.IsFalse(SaveGameSerializer.TryRestore(file, new ISaveable[] { new IdGenerator() }, out string error));
            StringAssert.Contains("core.ids", error);

            file.sections[0].json = "not json";
            Assert.IsFalse(SaveGameSerializer.TryRestore(file, new ISaveable[] { new IdGenerator() }, out _));
        }

        [Test]
        public void Restore_RejectsInvalidIdLinks()
        {
            var file = Parse(Serialize(new TestWallet()));
            var bad = new TestWalletData { gold = 1 };
            bad.ownedWorkers.Add(new GameId(EntityKind.Equipment, 1));
            file.sections[0].json = JsonUtility.ToJson(bad);
            Assert.IsFalse(SaveGameSerializer.TryRestore(file, new ISaveable[] { new TestWallet() }, out string error));
            StringAssert.Contains("invalid worker id", error);
        }
    }
}
