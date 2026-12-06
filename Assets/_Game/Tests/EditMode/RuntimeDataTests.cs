using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 026: runtime state is separate from config assets; registry rules for creating/removing objects.
    /// (현재 상태와 원본 설정 분리, 개체 등록·제거 규칙)
    /// </summary>
    public class RuntimeDataTests
    {
        // Example runtime state used only by these tests (the real OreVeinState comes in STEP 046).
        private sealed class TestVeinState : EntityState
        {
            public TestVeinState(GameId id, OreVeinDefinition definition) : base(id, definition.DefinitionId)
            {
                RemainingTons = definition.TotalReserveTons; // copied once at creation
            }

            public TestVeinState(GameId id, string definitionId) : base(id, definitionId) { }

            public float RemainingTons { get; set; }
        }

        private const string VeinAssetPath = "Assets/_Game/Data/Configs/OreVeins/Vein_TestA.asset";

        // ---------- config vs state separation ----------

        [Test]
        public void ChangingState_DoesNotChangeConfigAsset()
        {
            var definition = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinAssetPath);
            Assert.IsNotNull(definition, "Sample vein asset missing: " + VeinAssetPath);
            float original = definition.TotalReserveTons;
            Assert.IsFalse(EditorUtility.IsDirty(definition), "Asset should start unmodified.");

            var ids = new IdGenerator();
            var vein = new TestVeinState(ids.Next(EntityKind.OreVein), definition);
            vein.RemainingTons -= 150f;

            Assert.AreEqual(original - 150f, vein.RemainingTons, 0.0001f);
            Assert.AreEqual(original, definition.TotalReserveTons, "Config asset value must not change.");
            Assert.IsFalse(EditorUtility.IsDirty(definition), "Config asset must not be marked as modified.");
        }

        [Test]
        public void TwoStatesFromSameDefinition_AreIndependent()
        {
            var definition = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinAssetPath);
            var ids = new IdGenerator();
            var first = new TestVeinState(ids.Next(EntityKind.OreVein), definition);
            var second = new TestVeinState(ids.Next(EntityKind.OreVein), definition);

            first.RemainingTons = 1f;

            Assert.AreEqual(definition.TotalReserveTons, second.RemainingTons);
            Assert.AreNotEqual(first.Id, second.Id);
            Assert.AreEqual(first.DefinitionId, second.DefinitionId);
        }

        [Test]
        public void ConfigClasses_CannotBeChangedFromCode()
        {
            // Every GameDefinition subclass: no public fields and no public setters.
            var definitionTypes = typeof(GameDefinition).Assembly.GetTypes()
                .Where(t => typeof(GameDefinition).IsAssignableFrom(t) && !t.IsAbstract).ToList();
            Assert.GreaterOrEqual(definitionTypes.Count, 5);

            var problems = new List<string>();
            foreach (Type type in definitionTypes)
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    problems.Add(type.Name + "." + field.Name + " is a public field");
                }
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                             .Where(p => p.DeclaringType != typeof(Object) && p.DeclaringType != typeof(ScriptableObject)))
                {
                    MethodInfo setter = property.GetSetMethod(false);
                    if (setter != null)
                    {
                        problems.Add(type.Name + "." + property.Name + " has a public setter");
                    }
                }
            }
            Assert.IsEmpty(problems, string.Join(", ", problems));
        }

        // ---------- EntityState rules ----------

        [Test]
        public void State_RequiresValidId_AndDefinitionKey()
        {
            Assert.Throws<ArgumentException>(() => new TestVeinState(GameId.None, "vein.test_a"));
            Assert.Throws<ArgumentException>(() => new TestVeinState(new GameId(EntityKind.OreVein, 1), " "));
        }

        // ---------- EntityRegistry rules ----------

        private static TestVeinState Vein(long n) => new TestVeinState(new GameId(EntityKind.OreVein, n), "vein.test_a");

        [Test]
        public void Registry_AddGetRemove()
        {
            var registry = new EntityRegistry<TestVeinState>(EntityKind.OreVein);
            var vein = Vein(1);

            Assert.IsTrue(registry.TryAdd(vein, out _));
            Assert.AreEqual(1, registry.Count);
            Assert.IsTrue(registry.TryGet(vein.Id, out var found));
            Assert.AreSame(vein, found);

            Assert.IsTrue(registry.Remove(vein.Id));
            Assert.AreEqual(0, registry.Count);
            Assert.IsFalse(registry.TryGet(vein.Id, out found), "A removed object must not be found (stale reference).");
            Assert.IsNull(found);
            Assert.IsFalse(registry.Remove(vein.Id), "Removing twice does nothing.");
        }

        [Test]
        public void Registry_RejectsNull_Duplicate_WrongKind_AndReuse()
        {
            var registry = new EntityRegistry<TestVeinState>(EntityKind.OreVein);
            Assert.IsFalse(registry.TryAdd(null, out _));

            registry.TryAdd(Vein(1), out _);
            Assert.IsFalse(registry.TryAdd(Vein(1), out string duplicateError));
            StringAssert.Contains("already registered", duplicateError);

            var wrongKind = new TestVeinState(new GameId(EntityKind.Worker, 2), "vein.test_a");
            Assert.IsFalse(registry.TryAdd(wrongKind, out string kindError));
            StringAssert.Contains("cannot hold", kindError);

            registry.Remove(new GameId(EntityKind.OreVein, 1));
            Assert.IsFalse(registry.TryAdd(Vein(1), out string reuseError));
            StringAssert.Contains("never reused", reuseError);
        }

        [Test]
        public void Registry_LookupWithOtherKind_FindsNothing()
        {
            var registry = new EntityRegistry<TestVeinState>(EntityKind.OreVein);
            registry.TryAdd(Vein(3), out _);
            Assert.IsFalse(registry.Contains(new GameId(EntityKind.Worker, 3)));
            Assert.IsFalse(registry.TryGet(new GameId(EntityKind.Worker, 3), out _));
            Assert.IsFalse(registry.Remove(new GameId(EntityKind.Worker, 3)));
            Assert.AreEqual(1, registry.Count);
        }

        [Test]
        public void Registry_IteratesInIdOrder()
        {
            var registry = new EntityRegistry<TestVeinState>(EntityKind.OreVein);
            registry.TryAdd(Vein(5), out _);
            registry.TryAdd(Vein(2), out _);
            registry.TryAdd(Vein(9), out _);
            CollectionAssert.AreEqual(new long[] { 2, 5, 9 }, registry.All.Select(s => s.Id.Value).ToArray());
        }

        [Test]
        public void Registry_RaisesEventsOncePerChange()
        {
            var registry = new EntityRegistry<TestVeinState>(EntityKind.OreVein);
            var added = new List<GameId>();
            var removed = new List<GameId>();
            Action<TestVeinState> onAdded = s => added.Add(s.Id);
            Action<TestVeinState> onRemoved = s => removed.Add(s.Id);
            registry.Added += onAdded;
            registry.Removed += onRemoved;

            registry.TryAdd(Vein(1), out _);
            registry.TryAdd(Vein(1), out _);              // rejected: no event
            registry.Remove(new GameId(EntityKind.OreVein, 1));
            registry.Remove(new GameId(EntityKind.OreVein, 1)); // nothing to remove: no event

            registry.Added -= onAdded;
            registry.Removed -= onRemoved;

            Assert.AreEqual(1, added.Count);
            Assert.AreEqual(1, removed.Count);
        }

        [Test]
        public void Registry_RequiresRealKind()
        {
            Assert.Throws<ArgumentException>(() => new EntityRegistry<TestVeinState>(EntityKind.None));
        }

        // ---------- DefinitionCatalog ----------

        [Test]
        public void Catalog_FindsByKeyAndType()
        {
            var veinA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinAssetPath);
            var economy = AssetDatabase.LoadAssetAtPath<EconomyDefinition>("Assets/_Game/Data/Configs/Economy/Economy_Default.asset");
            var catalog = DefinitionCatalog.TryCreate(new GameDefinition[] { veinA, economy }, out string error);
            Assert.IsNotNull(catalog, error);

            Assert.IsTrue(catalog.TryGet("vein.test_a", out OreVeinDefinition vein));
            Assert.AreSame(veinA, vein);
            Assert.IsFalse(catalog.TryGet("vein.test_a", out EconomyDefinition _), "Wrong type must not match.");
            Assert.IsFalse(catalog.TryGet("vein.missing", out OreVeinDefinition _));
            Assert.IsFalse(catalog.TryGet(null, out OreVeinDefinition _));
        }

        [Test]
        public void Catalog_RejectsDuplicatesAndEmptyEntries()
        {
            var veinA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinAssetPath);
            Assert.IsNull(DefinitionCatalog.TryCreate(new GameDefinition[] { veinA, veinA }, out string dupError));
            StringAssert.Contains("Duplicate", dupError);
            Assert.IsNull(DefinitionCatalog.TryCreate(new GameDefinition[] { veinA, null }, out string nullError));
            StringAssert.Contains("empty", nullError);
        }
    }
}
