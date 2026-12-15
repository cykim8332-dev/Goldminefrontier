using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Marks a gold vault building as a thief target (STEP 102): where thieves stand to steal (<see cref="Entrance"/>). Every enabled
    /// marker is in <see cref="All"/>; it counts only while the mine has a gold storage (<see cref="HoldsGold"/>).
    /// (금 창고를 도둑 목표로 표시: 훔칠 때 서는 자리)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaidTarget : MonoBehaviour
    {
        private static readonly List<RaidTarget> Targets = new List<RaidTarget>();
        private static int _nextKey;

        [Tooltip("Where a thief stands to steal (walkable ground in front of the vault).")]
        [SerializeField] private Transform _entrance;

        /// <summary>Every enabled target in the scene.</summary>
        public static IReadOnlyList<RaidTarget> All => Targets;

        /// <summary>A number that stays the same while this target exists.</summary>
        public int Key { get; private set; } = -1;

        public Vector3 Entrance => _entrance != null ? _entrance.position : transform.position;

        /// <summary>True when the mine has a gold storage to steal from.</summary>
        public static bool HoldsGold
        {
            get
            {
                InventorySystem inventory = InventorySystem.Current;
                return inventory != null && inventory.Inventory != null && inventory.FindStorageFor(ResourceType.Gold).IsValid;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Targets.Clear();
            _nextKey = 0;
        }

        private void OnEnable()
        {
            if (Key < 0)
            {
                Key = ++_nextKey;
            }
            if (!Targets.Contains(this))
            {
                Targets.Add(this);
            }
        }

        private void OnDisable()
        {
            Targets.Remove(this);
        }
    }
}
