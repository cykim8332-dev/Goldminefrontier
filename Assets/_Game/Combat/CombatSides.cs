using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Combat
{
    /// <summary>Rules about sides (STEP 098). (진영 규칙: 누가 적인지, 진영별 ID 종류)</summary>
    public static class CombatSides
    {
        /// <summary>True when both are real sides and different — only enemies fight each other.</summary>
        public static bool AreEnemies(CombatFaction a, CombatFaction b) =>
            a != CombatFaction.None && b != CombatFaction.None && a != b;

        /// <summary>The id kind of a side's characters: allies are guards, enemies thieves (None for no side).</summary>
        public static EntityKind KindOf(CombatFaction faction)
        {
            switch (faction)
            {
                case CombatFaction.Ally:
                    return EntityKind.Guard;
                case CombatFaction.Enemy:
                    return EntityKind.Thief;
                default:
                    return EntityKind.None;
            }
        }
    }
}
