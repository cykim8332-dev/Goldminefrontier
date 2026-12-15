using System.Collections.Generic;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Numbers of the thief behaviour (STEP 102 — developer decisions: stay at the vault 10 game minutes, then run to the nearest map
    /// edge; hit back when hit; at 30% health or less run away hurt at 2.0 m/s, slower than a guard).
    /// (도둑 행동 수치: 훔치는 시간, 도주 체력, 다친 도주 속도)
    /// </summary>
    public readonly struct ThiefBehaviour
    {
        public ThiefBehaviour(int stealMinutes, int fleeHealthPercent, float woundedSpeed, double defendSeconds, float arriveDistance)
        {
            StealMinutes = stealMinutes;
            FleeHealthPercent = fleeHealthPercent;
            WoundedSpeed = woundedSpeed;
            DefendSeconds = defendSeconds;
            ArriveDistance = arriveDistance;
        }

        /// <summary>The developer's numbers.</summary>
        public static ThiefBehaviour Default => new ThiefBehaviour(10, 30, 2.0f, 2d, 1.0f);

        /// <summary>Game minutes a thief stays at the vault before it runs.</summary>
        public int StealMinutes { get; }

        /// <summary>At this share of its full health or less it runs away (percent).</summary>
        public int FleeHealthPercent { get; }

        /// <summary>Speed of a thief running away hurt, metres per second at 1x.</summary>
        public float WoundedSpeed { get; }

        /// <summary>A hit taken this recently (combat seconds) makes it hit back.</summary>
        public double DefendSeconds { get; }

        /// <summary>This close to the vault entrance or the exit counts as there, metres.</summary>
        public float ArriveDistance { get; }

        /// <summary>Health at or below which a thief with this full health runs away.</summary>
        public int FleeHealth(int maxHealth) => maxHealth * FleeHealthPercent / 100;

        public bool IsValid(List<string> errors)
        {
            int before = errors.Count;
            if (StealMinutes < 0) errors.Add("Steal time cannot be negative.");
            if (FleeHealthPercent < 0 || FleeHealthPercent >= 100) errors.Add("Flee health must be 0 to 99 percent.");
            if (!(WoundedSpeed > 0f)) errors.Add("Wounded speed must be above 0.");
            if (!(DefendSeconds > 0d)) errors.Add("Defend time must be above 0.");
            if (!(ArriveDistance > 0f)) errors.Add("Arrive distance must be above 0.");
            return errors.Count == before;
        }
    }
}
