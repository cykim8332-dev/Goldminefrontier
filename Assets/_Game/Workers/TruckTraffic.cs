using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The trucks' traffic state (STEP 081, developer decisions): which trucks wait for a machine ahead ("Waiting: vehicle ahead"),
    /// which ignore the machine ahead for a few seconds to squeeze past (first recovery step), which gave up a jammed drive and drive
    /// home ("Stuck, recovering"), and the <see cref="JamWatch"/>. The scene's EquipmentWorkController decides and fills it every
    /// frame; windows read it. Not saved (a loaded game starts with free roads).
    /// (트럭 교통 상태: 앞차 대기·비켜 가기·정체 복구 중 — 장면이 매 프레임 채우고 창이 읽음, 저장 안 함)
    /// </summary>
    public sealed class TruckTraffic
    {
        /// <summary>First recovery step: seconds (game speed) a truck ignores the machine ahead.</summary>
        public const float SqueezeSeconds = 5f;

        private readonly HashSet<GameId> _held = new HashSet<GameId>();
        private readonly HashSet<GameId> _recovering = new HashSet<GameId>();
        private readonly Dictionary<GameId, float> _squeeze = new Dictionary<GameId, float>();

        public JamWatch Jams { get; } = new JamWatch();

        /// <summary>True while the truck stands still for a machine ahead.</summary>
        public bool IsHeld(GameId id) => _held.Contains(id);

        /// <summary>True from giving up a jammed drive until the truck is parked or starts a new drive.</summary>
        public bool IsRecovering(GameId id) => _recovering.Contains(id);

        /// <summary>True while the truck ignores the machine ahead (first recovery step).</summary>
        public bool IsSqueezing(GameId id) => _squeeze.TryGetValue(id, out float left) && left > 0f;

        /// <summary>Records whether the truck waits for a machine ahead; true when that changed.</summary>
        public bool SetHeld(GameId id, bool held) => held ? _held.Add(id) : _held.Remove(id);

        /// <summary>The truck ignores the machine ahead for <see cref="SqueezeSeconds"/>.</summary>
        public void StartSqueeze(GameId id) => _squeeze[id] = SqueezeSeconds;

        /// <summary>Counts down the squeeze time by <paramref name="deltaSeconds"/> (game speed).</summary>
        public void Tick(GameId id, float deltaSeconds)
        {
            if (_squeeze.TryGetValue(id, out float left))
            {
                left -= deltaSeconds;
                if (left > 0f)
                {
                    _squeeze[id] = left;
                }
                else
                {
                    _squeeze.Remove(id);
                }
            }
        }

        public void SetRecovering(GameId id, bool recovering)
        {
            if (recovering)
            {
                _recovering.Add(id);
            }
            else
            {
                _recovering.Remove(id);
            }
        }

        /// <summary>Forgets one truck (sold, gone from the scene).</summary>
        public void Forget(GameId id)
        {
            _held.Remove(id);
            _recovering.Remove(id);
            _squeeze.Remove(id);
            Jams.Forget(id);
        }

        /// <summary>Free roads (new game, after loading, tests).</summary>
        public void Reset()
        {
            _held.Clear();
            _recovering.Clear();
            _squeeze.Clear();
            Jams.Clear();
        }
    }
}
