using System;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// One upgrade level of a building card (STEP 090, developer decision: the fields now, the values and their effects in STEP 097):
    /// what it costs to reach this level and how much more the building stores and how much faster it works, in percent of level 0.
    /// (건물 업그레이드 한 단계: 비용·저장 용량 증가 %·작업 속도 증가 %)
    /// </summary>
    [Serializable]
    public sealed class BuildingUpgradeLevel
    {
        [Tooltip("Price of upgrading to this level, dollars.")]
        [Min(0)] [SerializeField] private long _cost;

        [Tooltip("Extra storage capacity at this level, % of level 0 (e.g. 50 = 1.5 times).")]
        [Min(0)] [SerializeField] private int _capacityBonusPercent;

        [Tooltip("Extra work speed at this level, % of level 0 (e.g. 25 = 1.25 times).")]
        [Min(0)] [SerializeField] private int _speedBonusPercent;

        public BuildingUpgradeLevel()
        {
        }

        public BuildingUpgradeLevel(long cost, int capacityBonusPercent, int speedBonusPercent)
        {
            _cost = cost;
            _capacityBonusPercent = capacityBonusPercent;
            _speedBonusPercent = speedBonusPercent;
        }

        public long Cost => _cost;
        public int CapacityBonusPercent => _capacityBonusPercent;
        public int SpeedBonusPercent => _speedBonusPercent;
    }
}
