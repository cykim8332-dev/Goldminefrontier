using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// What one guard knows about itself this frame (STEP 101): where it stands, its place at the post, health, reach, down or
    /// unpaid, and who hit it last and when (combat-clock seconds). (경비원 한 명의 현재 상황)
    /// </summary>
    public struct GuardSense
    {
        public GameId Id;
        public Vector3 Position;

        /// <summary>Its place in front of the guard post (where it rests).</summary>
        public Vector3 Home;

        public int Health;
        public float AttackRange;
        public bool IsDown;
        public bool IsUnpaid;
        public GameId LastHitBy;
        public double LastHitTime;
    }
}
