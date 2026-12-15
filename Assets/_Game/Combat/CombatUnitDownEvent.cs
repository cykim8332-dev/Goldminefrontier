using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// A combat character went down (STEP 099): published once by <see cref="CombatResolver"/> when a hit takes its health to 0.
    /// <see cref="IsCaught"/> is true for characters that do not get up (thieves). (전투 캐릭터 쓰러짐 알림)
    /// </summary>
    public readonly struct CombatUnitDownEvent : IGameEvent
    {
        public CombatUnitDownEvent(GameId unitId, CombatFaction faction, GameId byUnitId, bool isCaught, long totalMinutes)
        {
            UnitId = unitId;
            Faction = faction;
            ByUnitId = byUnitId;
            IsCaught = isCaught;
            TotalMinutes = totalMinutes;
        }

        public GameId UnitId { get; }
        public CombatFaction Faction { get; }

        /// <summary>Who landed the last hit.</summary>
        public GameId ByUnitId { get; }

        /// <summary>True when it will not get up (a caught thief).</summary>
        public bool IsCaught { get; }

        /// <summary>Game time it went down, in minutes since day 1 00:00.</summary>
        public long TotalMinutes { get; }

        public override string ToString() => UnitId + (IsCaught ? " caught by " : " down by ") + ByUnitId;
    }
}
