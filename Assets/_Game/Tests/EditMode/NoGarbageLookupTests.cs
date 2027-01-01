using System;
using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Editor;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.UI;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using UnityEditor;
using UnityEngine.TestTools.Constraints;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 130: the lookups the game does every frame give the same answers as before and make no garbage (the crowd measurement
    /// found them making about 10 KB a frame): storages by index, registry objects by index in id order, vein lookups, the nearest
    /// machine sounds into a kept list, the combat state check without Enum.IsDefined, and the script names the measuring tool reads.
    /// (매 프레임 찾기: 결과 동일 + 메모리 쓰레기 없음)
    /// </summary>
    public class NoGarbageLookupTests
    {
        private const long Ton = 1000;
        private const int Calls = 100;

        private sealed class TestState : EntityState
        {
            public TestState(long n) : base(new GameId(EntityKind.OreVein, n), "vein.test_a") { }
        }

        // Fails when calling the action (Calls times, after one warm-up call) makes any garbage (Unity's GC.Alloc check).
        private static void NoGarbage(Action action)
        {
            action();
            Assert.That(() =>
            {
                for (int i = 0; i < Calls; i++)
                {
                    action();
                }
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void NoGarbage_SeesRealAllocations()
        {
            object keep = null;
            Assert.That(() => { keep = new int[4]; }, Is.AllocatingGCMemory(), "the check itself works");
        }

        [Test]
        public void Registry_At_FollowsIdOrder_AfterAddsAndRemoves()
        {
            var registry = new EntityRegistry<TestState>(EntityKind.OreVein);
            foreach (long n in new long[] { 5, 2, 9, 7, 1 })
            {
                Assert.IsTrue(registry.TryAdd(new TestState(n), out _));
            }
            Assert.IsTrue(registry.Remove(new GameId(EntityKind.OreVein, 7)));
            var byIndex = new List<long>();
            for (int i = 0; i < registry.Count; i++)
            {
                byIndex.Add(registry.At(i).Id.Value);
            }
            var byAll = new List<long>();
            foreach (TestState s in registry.All)
            {
                byAll.Add(s.Id.Value);
            }
            CollectionAssert.AreEqual(new long[] { 1, 2, 5, 9 }, byIndex);
            CollectionAssert.AreEqual(byAll, byIndex, "At() and All give the same order");
            NoGarbage(() => registry.At(2));
        }

        [Test]
        public void Inventory_StorageIdAt_MatchesStorageIds_AndFindsMakeNoGarbage()
        {
            long next = 0;
            var setups = new List<StorageSetup>
            {
                new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200 * Ton),
                new StorageSetup("쇄석기").Holds(ResourceType.RawOre, 20 * Ton).Holds(ResourceType.CrushedOre, 20 * Ton),
                new StorageSetup("Hopper").Holds(ResourceType.RawOre, 20 * Ton),
            };
            var inventory = new Inventory(new EventBus(), setups, () => new GameId(EntityKind.Storage, ++next));
            IReadOnlyList<GameId> ids = inventory.StorageIds;
            Assert.AreEqual(ids.Count, inventory.StorageCount);
            for (int i = 0; i < ids.Count; i++)
            {
                Assert.AreEqual(ids[i], inventory.StorageIdAt(i));
            }
            Assert.AreEqual(ids[2], TransportStorages.FindHopper(inventory, "Hopper"));
            Assert.AreEqual(ids[0], TransportStorages.FindOreSource(inventory, ids[2], id => id == ids[1]));
            Assert.AreEqual(ids[1], CrusherStorage.Find(inventory, "쇄석기"));
            Func<GameId, bool> machine = id => id == ids[1];
            Assert.That(() => { IReadOnlyList<GameId> copy = inventory.StorageIds; }, Is.AllocatingGCMemory(),
                "the old way (a copied list each time) is caught by the check");
            NoGarbage(() => TransportStorages.FindHopper(inventory, "Hopper"));
            NoGarbage(() => TransportStorages.FindOreSource(inventory, ids[2], machine));
            NoGarbage(() => CrusherStorage.Find(inventory, "쇄석기"));
        }

        [Test]
        public void VeinLookups_GiveTheSameAnswers_WithoutGarbage()
        {
            var cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>("Assets/_Game/Data/Configs/OreVeins/Vein_TestA.asset");
            Assert.IsNotNull(cardA);
            long next = 0;
            var veins = new OreVeins(new EventBus(), new[] { new VeinSite("test_a", cardA), new VeinSite("test_b", cardA) },
                () => new GameId(EntityKind.OreVein, ++next), k => k == cardA.DefinitionId ? cardA : null);
            var worker = new GameId(EntityKind.Worker, 1);
            var excavator = new GameId(EntityKind.Equipment, 1);
            GameId b = veins.FindBySite("test_b");
            Assert.AreEqual(veins.VeinIds[1], b);
            Assert.AreEqual(VeinResult.Success, veins.TryAddWorker(b, worker));
            Assert.AreEqual(b, veins.FindVeinOf(worker));
            Assert.AreEqual(GameId.None, veins.FindVeinOfEquipment(excavator));
            long sum = 0;
            foreach (GameId id in veins.VeinIds)
            {
                Assert.IsTrue(veins.TryGet(id, out OreVeinState vein));
                sum += vein.RemainingKilograms;
            }
            Assert.AreEqual(sum, veins.TotalRemainingKilograms);
            Assert.Greater(sum, 0);
            NoGarbage(() => veins.FindVeinOf(worker));
            NoGarbage(() => veins.FindVeinOfEquipment(excavator));
            NoGarbage(() => veins.FindBySite("test_b"));
            NoGarbage(() => { long kg = veins.TotalRemainingKilograms; });
        }

        [Test]
        public void NearestSounds_IntoAList_SameAsTheArray_WithoutGarbage()
        {
            var random = new Random(130);
            var heard = new List<int>();
            for (int round = 0; round < 200; round++)
            {
                var meters = new float[random.Next(0, 12)];
                for (int i = 0; i < meters.Length; i++)
                {
                    meters[i] = random.Next(0, 4) * 15f; // the same distance often, some too far to hear
                }
                int max = random.Next(1, 5);
                AudioRules.Nearest(meters, meters.Length, max, heard);
                CollectionAssert.AreEqual(OldNearest(meters, max), heard, "round " + round);
            }
            var many = new float[] { 30f, 5f, 12f, 5f, 80f, 1f, 7f };
            NoGarbage(() => AudioRules.Nearest(many, many.Length, AudioRules.MaxLoops, heard));
        }

        // What Nearest did before STEP 130 (sort by distance, then index).
        private static int[] OldNearest(float[] meters, int max)
        {
            var heard = new List<int>();
            for (int i = 0; i < meters.Length; i++)
            {
                if (AudioRules.DistanceVolume(meters[i]) > 0f)
                {
                    heard.Add(i);
                }
            }
            heard.Sort((a, b) => meters[a] != meters[b] ? meters[a].CompareTo(meters[b]) : a.CompareTo(b));
            if (heard.Count > max)
            {
                heard.RemoveRange(max, heard.Count - max);
            }
            return heard.ToArray();
        }

        [Test]
        public void CombatState_IsExactlyIdleToDown_SoTheRangeCheckMatchesIsDefined()
        {
            var values = new List<int>();
            foreach (CombatState state in Enum.GetValues(typeof(CombatState)))
            {
                values.Add((int)state);
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, values,
                "CombatUnit.TrySetState checks Idle..Down; a new state needs that check changed too");
            Assert.AreEqual(CombatState.Idle, (CombatState)0);
            Assert.AreEqual(CombatState.Down, (CombatState)4);
        }

        [Test]
        public void ScriptName_ReadsTheProfilerMarker()
        {
            Assert.AreEqual("HudController.LateUpdate",
                PerformanceCapture.ScriptName("GoldMineFrontier.UI.dll!GoldMineFrontier.UI::HudController.LateUpdate() [Invoke]"));
            Assert.AreEqual("EquipmentWorkController.Update",
                PerformanceCapture.ScriptName("GoldMineFrontier.Workers.dll!GoldMineFrontier.Workers::EquipmentWorkController.Update() [Invoke]"));
            Assert.AreEqual("Plain", PerformanceCapture.ScriptName("Plain"));
        }
    }
}
