using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>A thief standing up somewhere in the mine this frame (STEP 101). (서 있는 도둑 하나의 위치)</summary>
    public readonly struct ThreatSense
    {
        public ThreatSense(GameId id, Vector3 position)
        {
            Id = id;
            Position = position;
        }

        public GameId Id { get; }
        public Vector3 Position { get; }
    }
}
