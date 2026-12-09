using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 062: the miner prefab — a selectable Worker with a collider on the Selectable layer, a 1.75 m body, a NavMeshAgent
    /// walking 2.5 m/s and a CharacterMover; and each worker type has its own color, the same in the hire screen and the mine.
    /// (광부 Prefab: 선택 가능한 Worker·충돌체·키 1.75 m·걷는 속도 2.5 m/s, 유형 색은 채용 화면과 같음)
    /// </summary>
    public class MinerPrefabTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/Workers/Miner.prefab";

        [Test]
        public void Prefab_IsASelectableWalkingMiner()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);

            var selectable = prefab.GetComponent<SelectableObject>();
            Assert.IsNotNull(selectable);
            Assert.AreEqual(EntityKind.Worker, selectable.Kind);
            Assert.IsFalse(selectable.Id.IsValid, "the id comes from the hired worker, not the prefab");

            var view = prefab.GetComponent<MinerView>();
            Assert.IsNotNull(view);
            Assert.IsNotNull(view.Body, "body renderer for the type color");
            Assert.IsNotNull(prefab.GetComponent<CharacterMover>());

            var agent = prefab.GetComponent<NavMeshAgent>();
            Assert.IsNotNull(agent);
            Assert.AreEqual(WorldScale.MinerWalkSpeed, agent.speed, 0.001f);
            Assert.AreEqual(WorldScale.MinerHeight, agent.height, 0.001f);
            Assert.AreEqual(0.35f, agent.radius, 0.001f);

            Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(1, colliders.Length, "one collider: the body");
            Assert.AreEqual(SelectableObject.Layer, colliders[0].gameObject.layer, "body collider on the Selectable layer");
            Assert.IsFalse(colliders[0].isTrigger, "taps use non-trigger colliders");

            Bounds b = view.Body.GetComponent<MeshFilter>().sharedMesh.bounds;
            float height = b.size.y * view.Body.transform.lossyScale.y;
            Assert.AreEqual(WorldScale.MinerHeight, height, 0.01f, "1.75 m tall");
            float feet = view.Body.transform.position.y - height / 2f;
            Assert.AreEqual(0f, feet, 0.01f, "feet at the root (on the ground)");
        }

        [Test]
        public void EachWorkerType_HasItsOwnColor_SameAsTheHireScreen()
        {
            string[] keys = { "worker.rookie", "worker.strong", "worker.enduring", "worker.veteran", "worker.technician" };
            for (int i = 0; i < keys.Length; i++)
            {
                Assert.AreEqual(HireFormat.TypeColor(keys[i]), WorkerTypeColors.For(keys[i]), keys[i]);
                Assert.AreNotEqual(WorkerTypeColors.Unknown, WorkerTypeColors.For(keys[i]));
                for (int j = i + 1; j < keys.Length; j++)
                {
                    Assert.AreNotEqual(WorkerTypeColors.For(keys[i]), WorkerTypeColors.For(keys[j]));
                }
            }
            Assert.AreEqual(WorkerTypeColors.Unknown, WorkerTypeColors.For("worker.ghost"));
            Assert.AreEqual(WorkerTypeColors.Unknown, WorkerTypeColors.For(null));
        }
    }
}
