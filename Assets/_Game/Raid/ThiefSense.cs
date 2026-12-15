using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>What one thief knows about itself this frame (STEP 102). (도둑 한 명의 현재 상황)</summary>
    public struct ThiefSense
    {
        public GameId Id;
        public Vector3 Position;
        public int Health;
        public int MaxHealth;
        public float AttackRange;
        public bool IsDown;
        public GameId LastHitBy;
        public double LastHitTime;
    }
}
