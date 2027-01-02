using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Guard employment numbers (STEP 100 — developer decisions, test values balanced in STEP 106): hiring fee $800, daily wage
    /// $180 (STEP 133; was $500 and $120), at most 4 guards, guard zone 15 m around the guard post. (경비원 고용 규칙: 고용비·하루 급여·최대 인원·경비 구역)
    /// </summary>
    public readonly struct GuardRules
    {
        public const int MaxGuardsLimit = 8;
        public const float MaxZoneRadius = 60f;

        public GuardRules(long hireCost, long dailyWage, int maxGuards, float zoneRadius)
        {
            HireCost = hireCost;
            DailyWage = dailyWage;
            MaxGuards = maxGuards;
            ZoneRadius = zoneRadius;
        }

        public long HireCost { get; }
        public long DailyWage { get; }
        public int MaxGuards { get; }

        /// <summary>Radius of the guard zone around the guard post, metres.</summary>
        public float ZoneRadius { get; }

        /// <summary>Adds one message per invalid value; true when all are valid.</summary>
        public bool IsValid(List<string> errors)
        {
            int before = errors.Count;
            if (!Money.IsValidAmount(HireCost))
            {
                errors.Add("Guard hiring fee must be a valid amount (is " + HireCost + ").");
            }
            if (!Money.IsValidAmount(DailyWage))
            {
                errors.Add("Guard daily wage must be a valid amount (is " + DailyWage + ").");
            }
            if (MaxGuards < 1 || MaxGuards > MaxGuardsLimit)
            {
                errors.Add("Most guards must be 1 to " + MaxGuardsLimit + " (is " + MaxGuards + ").");
            }
            if (!(ZoneRadius > 0f && ZoneRadius <= MaxZoneRadius))
            {
                errors.Add("Guard zone radius must be above 0 and at most " + MaxZoneRadius + " m (is " + ZoneRadius + ").");
            }
            return errors.Count == before;
        }
    }
}
