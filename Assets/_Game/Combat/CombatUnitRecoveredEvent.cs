using GoldMineFrontier.Core;

namespace GoldMineFrontier.Combat
{
    /// <summary>A down combat character got up again (STEP 099): published once by <see cref="CombatResolver"/>. (전투 캐릭터 회복 알림)</summary>
    public readonly struct CombatUnitRecoveredEvent : IGameEvent
    {
        public CombatUnitRecoveredEvent(GameId unitId, int health)
        {
            UnitId = unitId;
            Health = health;
        }

        public GameId UnitId { get; }

        /// <summary>Health on getting up.</summary>
        public int Health { get; }

        public override string ToString() => UnitId + " got up with " + Health + " health";
    }
}
