using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Vehicles and equipment system (STEP 068). Put it on a child of GameBootstrap; it starts with the domains (InitOrder Domains + 10).
    /// Checks the equipment cards listed in the Inspector at game start (an invalid list stops the game with an error) and offers them
    /// as <see cref="Models"/>. Owned equipment (STEP 069) and buying (STEP 070) come later.
    /// (장비 시스템: 게임 시작 때 장비 카드 목록을 검사하고 Models로 제공)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehicleSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Vehicles";

        [Tooltip("Equipment models the player can buy (STEP 068: Basic Excavator, Basic Dump Truck).")]
        [SerializeField] private List<EquipmentDefinition> _models = new List<EquipmentDefinition>();

        /// <summary>The running vehicle system (set after start, cleared at shutdown).</summary>
        public static VehicleSystem Current { get; private set; }

        /// <summary>The checked equipment models (valid after start).</summary>
        public EquipmentModels Models { get; private set; }

        public string SystemName => "Vehicles";

        public int InitOrder => SystemInitOrder.Domains + 10;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            var errors = new List<string>();
            EquipmentModels models = EquipmentModels.TryCreate(_models, errors);
            if (models == null)
            {
                throw new InvalidOperationException("Vehicle setup is invalid: " + string.Join(" ", errors));
            }
            Models = models;
            Current = this;
            GameLog.Info(LogCategory, "Vehicles ready: " + Models.Count + " equipment model(s).", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            Models = null;
        }
    }
}
