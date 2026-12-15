using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>A guard standing up somewhere in the mine this frame, as thieves see it (STEP 102). (서 있는 경비원 하나의 위치)</summary>
    public readonly struct GuardSighting
    {
        public GuardSighting(GameId id, Vector3 position)
        {
            Id = id;
            Position = position;
        }

        public GameId Id { get; }
        public Vector3 Position { get; }
    }
}
