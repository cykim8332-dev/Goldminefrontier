using System.Collections.Generic;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Numbers of the guard behaviour (STEP 101 — developer decisions: patrol to any spot in the zone and wait 5–10 game minutes;
    /// spot thieves within 10 m, chase up to 5 m beyond the zone; at 30 health or less walk back to the post and rest, 1 health per
    /// game minute, until 70). (경비원 행동 수치: 순찰 대기, 발견 거리, 추적 한계, 후퇴·회복 체력)
    /// </summary>
    public readonly struct GuardBehaviour
    {
        public GuardBehaviour(float spotRadius, float chaseMargin, int retreatHealth, int resumeHealth, int healPerMinute,
            int patrolWaitMinMinutes, int patrolWaitMaxMinutes, double ignoreSeconds, double defendSeconds, float restDistance)
        {
            SpotRadius = spotRadius;
            ChaseMargin = chaseMargin;
            RetreatHealth = retreatHealth;
            ResumeHealth = resumeHealth;
            HealPerMinute = healPerMinute;
            PatrolWaitMinMinutes = patrolWaitMinMinutes;
            PatrolWaitMaxMinutes = patrolWaitMaxMinutes;
            IgnoreSeconds = ignoreSeconds;
            DefendSeconds = defendSeconds;
            RestDistance = restDistance;
        }

        /// <summary>The developer's numbers.</summary>
        public static GuardBehaviour Default => new GuardBehaviour(10f, 5f, 30, 70, 1, 5, 10, 10d, 2d, 1.5f);

        /// <summary>A thief this close to a guard is seen, metres.</summary>
        public float SpotRadius { get; }

        /// <summary>How far beyond the zone edge a guard still chases, metres (chase limit = zone radius + this, from the post).</summary>
        public float ChaseMargin { get; }

        /// <summary>At this health or less a guard walks back to the post.</summary>
        public int RetreatHealth { get; }

        /// <summary>A resting guard goes back on patrol at this health.</summary>
        public int ResumeHealth { get; }

        /// <summary>Health a resting guard gets back per game minute.</summary>
        public int HealPerMinute { get; }

        public int PatrolWaitMinMinutes { get; }
        public int PatrolWaitMaxMinutes { get; }

        /// <summary>After it cannot find a way to a thief, a guard leaves that thief alone this long (combat seconds).</summary>
        public double IgnoreSeconds { get; }

        /// <summary>A hit taken this recently (combat seconds) makes a retreating guard fight back.</summary>
        public double DefendSeconds { get; }

        /// <summary>Within this distance of its place a retreating guard starts to rest, metres.</summary>
        public float RestDistance { get; }

        public bool IsValid(List<string> errors)
        {
            int before = errors.Count;
            if (!(SpotRadius > 0f)) errors.Add("Spot radius must be above 0.");
            if (!(ChaseMargin >= 0f)) errors.Add("Chase margin cannot be negative.");
            if (RetreatHealth < 0) errors.Add("Retreat health cannot be negative.");
            if (ResumeHealth <= RetreatHealth) errors.Add("Resume health must be above the retreat health.");
            if (HealPerMinute <= 0) errors.Add("Healing per minute must be above 0.");
            if (PatrolWaitMinMinutes < 0 || PatrolWaitMaxMinutes < PatrolWaitMinMinutes) errors.Add("Patrol wait must be 0 or more, min not above max.");
            if (!(IgnoreSeconds >= 0d)) errors.Add("Ignore time cannot be negative.");
            if (!(DefendSeconds > 0d)) errors.Add("Defend time must be above 0.");
            if (!(RestDistance > 0f)) errors.Add("Rest distance must be above 0.");
            return errors.Count == before;
        }
    }
}
