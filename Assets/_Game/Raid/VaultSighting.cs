using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>A gold vault thieves may go for this frame: a key that stays the same while it exists, and the spot in front of it (STEP 102). (도둑 목표가 될 수 있는 금 창고 하나)</summary>
    public readonly struct VaultSighting
    {
        public VaultSighting(int key, Vector3 entrance) : this(key, entrance, true)
        {
        }

        public VaultSighting(int key, Vector3 entrance, bool hasGold) : this(key, entrance, hasGold, -1)
        {
        }

        public VaultSighting(int key, Vector3 entrance, bool hasGold, int stealMinutes)
        {
            Key = key;
            Entrance = entrance;
            HasGold = hasGold;
            StealMinutes = stealMinutes;
        }

        /// <summary>Game minutes a thief needs at this vault (STEP 106: reinforcement, broken door); below 0 = the thieves' usual time.</summary>
        public int StealMinutes { get; }

        public int Key { get; }

        /// <summary>Where a thief stands to steal.</summary>
        public Vector3 Entrance { get; }

        /// <summary>True when there is gold to steal (STEP 104: a thief at an empty vault runs at once).</summary>
        public bool HasGold { get; }
    }
}
