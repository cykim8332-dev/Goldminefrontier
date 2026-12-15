using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Marks a gold vault building as a thief target (STEP 102): where thieves stand to steal (<see cref="Entrance"/>). Every enabled
    /// marker is in <see cref="All"/>; it counts only while the mine has a gold storage (<see cref="HoldsGold"/>).
    /// STEP 106: a reinforced vault (<see cref="UpgradeLevel"/>, set from the building) makes stealing longer; a theft breaks the door
    /// (<see cref="DoorBroken"/>) so the next thief steals fast until <see cref="TryRepair"/> pays for it.
    /// (금 창고를 도둑 목표로 표시: 훔칠 때 서는 자리, 강화 단계·문 피해·수리)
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

        /// <summary>The vault building's upgrade level (0..3), kept up to date by the UI link.</summary>
        public int UpgradeLevel { get; private set; }

        /// <summary>True after a theft until the door is repaired.</summary>
        public bool DoorBroken { get; private set; }

        public void SetUpgradeLevel(int level) => UpgradeLevel = level < 0 ? 0 : level;

        /// <summary>A thief took gold through the door: it is broken.</summary>
        public void BreakDoor() => DoorBroken = true;

        /// <summary>Game minutes a thief needs here: the base time plus the reinforcement, or the short time while the door is broken.</summary>
        public int StealMinutes(int baseMinutes, RaidRules rules) =>
            DoorBroken ? rules.BrokenDoorStealMinutes : baseMinutes + UpgradeLevel * rules.ExtraStealMinutesPerLevel;

        /// <summary>Can the door be repaired now?</summary>
        public VaultRepairResult CanRepair(RaidRules rules)
        {
            if (!DoorBroken)
            {
                return VaultRepairResult.NotBroken;
            }
            EconomySystem economy = EconomySystem.Current;
            if (economy == null || economy.Wallet == null)
            {
                return VaultRepairResult.NoEconomy;
            }
            return economy.Wallet.CanAfford(rules.RepairCost) ? VaultRepairResult.Success : VaultRepairResult.NotEnoughMoney;
        }

        /// <summary>Repairs the broken door for <see cref="RaidRules.RepairCost"/> (one wallet transaction) — or nothing at all.</summary>
        public VaultRepairResult TryRepair(RaidRules rules)
        {
            VaultRepairResult check = CanRepair(rules);
            if (check != VaultRepairResult.Success)
            {
                return check;
            }
            if (rules.RepairCost > 0 && EconomySystem.Current.TrySpend(rules.RepairCost, RepairReason, out _) != MoneyResult.Success)
            {
                return VaultRepairResult.NotEnoughMoney;
            }
            DoorBroken = false;
            GameLog.Info("Raid", "Gold vault door repaired for $" + rules.RepairCost + ".", this);
            return VaultRepairResult.Success;
        }

        /// <summary>A new game: the door is whole.</summary>
        public void ResetToNewGame() => DoorBroken = false;

        /// <summary>Puts the saved door back (STEP 107 loading).</summary>
        public void RestoreDoor(bool broken) => DoorBroken = broken;

        /// <summary>The wallet reason of a door repair.</summary>
        public const string RepairReason = "raid.repair";

        /// <summary>The target with this key, or null.</summary>
        public static RaidTarget Find(int key)
        {
            foreach (RaidTarget t in Targets)
            {
                if (t.Key == key)
                {
                    return t;
                }
            }
            return null;
        }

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
