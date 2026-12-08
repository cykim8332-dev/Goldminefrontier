using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 024: unique id issuing, equality, save/restore and duplicate checks.
    /// (고유 ID 발급·비교·저장/복원·중복 검사)
    /// </summary>
    public class IdSystemTests
    {
        [Test]
        public void Next_StartsAtOne_AndCountsPerKindSeparately()
        {
            var ids = new IdGenerator();
            Assert.AreEqual(new GameId(EntityKind.Worker, 1), ids.Next(EntityKind.Worker));
            Assert.AreEqual(new GameId(EntityKind.Worker, 2), ids.Next(EntityKind.Worker));
            Assert.AreEqual(new GameId(EntityKind.OreVein, 1), ids.Next(EntityKind.OreVein));
            Assert.AreEqual(new GameId(EntityKind.Worker, 3), ids.Next(EntityKind.Worker));
        }

        [Test]
        public void Next_ForNone_Throws()
        {
            Assert.Throws<ArgumentException>(() => new IdGenerator().Next(EntityKind.None));
        }

        [Test]
        public void SameNumber_DifferentKind_AreDifferentIds()
        {
            var worker = new GameId(EntityKind.Worker, 5);
            var vein = new GameId(EntityKind.OreVein, 5);
            Assert.AreNotEqual(worker, vein);
            Assert.IsTrue(worker != vein);
            Assert.AreEqual(worker, new GameId(EntityKind.Worker, 5));
            Assert.AreEqual(worker.GetHashCode(), new GameId(EntityKind.Worker, 5).GetHashCode());
        }

        [Test]
        public void None_IsInvalid_AndPrintsNone()
        {
            Assert.IsFalse(GameId.None.IsValid);
            Assert.IsFalse(new GameId(EntityKind.Worker, 0).IsValid);
            Assert.IsFalse(new GameId(EntityKind.Worker, -3).IsValid);
            Assert.AreEqual("None", GameId.None.ToString());
            Assert.AreEqual("Worker#12", new GameId(EntityKind.Worker, 12).ToString());
        }

        [Test]
        public void ManyIds_AreAllUnique()
        {
            var ids = new IdGenerator();
            var seen = new HashSet<GameId>();
            for (int i = 0; i < 100000; i++)
            {
                Assert.IsTrue(seen.Add(ids.Next(EntityKind.Transaction)));
            }
        }

        [Test]
        public void SaveAndRestore_ContinuesNumbering_WithoutReuse()
        {
            var original = new IdGenerator();
            original.Next(EntityKind.Worker);
            original.Next(EntityKind.Worker);
            original.Next(EntityKind.Building);

            // Round-trip through JSON like a real save file.
            string json = JsonUtility.ToJson(original.CaptureState());
            var loadedState = JsonUtility.FromJson<IdGeneratorSaveData>(json);

            var restored = new IdGenerator();
            Assert.IsTrue(restored.TryRestoreState(loadedState, out string error), error);
            Assert.AreEqual(new GameId(EntityKind.Worker, 3), restored.Next(EntityKind.Worker));
            Assert.AreEqual(new GameId(EntityKind.Building, 2), restored.Next(EntityKind.Building));
            Assert.AreEqual(new GameId(EntityKind.OreVein, 1), restored.Next(EntityKind.OreVein));
        }

        [Test]
        public void EntityId_SurvivesJsonRoundTrip()
        {
            var holder = new IdHolder { id = new GameId(EntityKind.Equipment, 42) };
            var back = JsonUtility.FromJson<IdHolder>(JsonUtility.ToJson(holder));
            Assert.AreEqual(holder.id, back.id);
        }

        [Serializable]
        private class IdHolder
        {
            public GameId id;
        }

        [Test]
        public void EnsureIssued_PreventsCollision_WithLoadedIds()
        {
            var ids = new IdGenerator();
            // A loaded worker has number 7 but the saved counter was lost.
            ids.EnsureIssued(new GameId(EntityKind.Worker, 7));
            Assert.AreEqual(new GameId(EntityKind.Worker, 8), ids.Next(EntityKind.Worker));

            // A lower loaded number never lowers the counter.
            ids.EnsureIssued(new GameId(EntityKind.Worker, 2));
            Assert.AreEqual(new GameId(EntityKind.Worker, 9), ids.Next(EntityKind.Worker));
        }

        [Test]
        public void EnsureIssued_RejectsInvalidId()
        {
            Assert.Throws<ArgumentException>(() => new IdGenerator().EnsureIssued(GameId.None));
        }

        [Test]
        public void RestoreState_RejectsBadData_AndKeepsCurrentCounters()
        {
            var ids = new IdGenerator();
            ids.Next(EntityKind.Worker);

            var negative = new IdGeneratorSaveData();
            negative.counters.Add(new IdGeneratorSaveData.Counter { kind = EntityKind.Worker, lastIssued = -1 });
            Assert.IsFalse(ids.TryRestoreState(negative, out _));

            var twice = new IdGeneratorSaveData();
            twice.counters.Add(new IdGeneratorSaveData.Counter { kind = EntityKind.Worker, lastIssued = 5 });
            twice.counters.Add(new IdGeneratorSaveData.Counter { kind = EntityKind.Worker, lastIssued = 9 });
            Assert.IsFalse(ids.TryRestoreState(twice, out _));

            var unknown = new IdGeneratorSaveData();
            unknown.counters.Add(new IdGeneratorSaveData.Counter { kind = (EntityKind)999, lastIssued = 1 });
            Assert.IsFalse(ids.TryRestoreState(unknown, out _));

            Assert.IsFalse(ids.TryRestoreState(null, out _));

            // Failed restores changed nothing.
            Assert.AreEqual(new GameId(EntityKind.Worker, 2), ids.Next(EntityKind.Worker));
        }

        [Test]
        public void Validator_FindsDuplicatesAndInvalidIds()
        {
            var a = new GameId(EntityKind.Worker, 1);
            var b = new GameId(EntityKind.Worker, 2);
            var veinOne = new GameId(EntityKind.OreVein, 1);

            Assert.IsNull(IdValidator.Check(new[] { a, b, veinOne }));
            CollectionAssert.AreEqual(new[] { a }, IdValidator.FindDuplicates(new[] { a, b, a }));
            StringAssert.Contains("Duplicate", IdValidator.Check(new[] { a, b, a }));
            StringAssert.Contains("invalid", IdValidator.Check(new[] { a, GameId.None }));
        }

        [Test]
        public void EntityKindNumbers_AreStable()
        {
            // These numbers are written to save files. Changing them breaks old saves.
            Assert.AreEqual(0, (int)EntityKind.None);
            Assert.AreEqual(1, (int)EntityKind.Worker);
            Assert.AreEqual(2, (int)EntityKind.Equipment);
            Assert.AreEqual(3, (int)EntityKind.OreVein);
            Assert.AreEqual(4, (int)EntityKind.Building);
            Assert.AreEqual(5, (int)EntityKind.Transaction);
            Assert.AreEqual(6, (int)EntityKind.Storage);
            Assert.AreEqual(7, (int)EntityKind.OreBatch);
            Assert.AreEqual(8, (int)EntityKind.Guard);
            Assert.AreEqual(9, (int)EntityKind.Thief);
            Assert.AreEqual(10, (int)EntityKind.Candidate);
        }
    }
}
