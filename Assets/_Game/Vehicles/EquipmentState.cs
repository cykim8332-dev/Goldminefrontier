using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// One owned piece of equipment during play (STEP 069): its own id, model card, fuel tank (a storage in the central inventory —
    /// fuel and a truck's load live there, never in this object), durability in fine units (<see cref="EquipmentFleet.DurabilityScale"/>
    /// per point), operator (none until STEP 072), work state, position on the ground (x, z in metres, heading in degrees) and upgrade
    /// level. Two machines of the same model keep separate states. Read-only from outside; only <see cref="EquipmentFleet"/> changes it.
    /// (장비 한 대의 플레이 중 상태: ID·모델·연료통 저장소·내구도·운전원·작업 상태·위치·업그레이드)
    /// </summary>
    public sealed class EquipmentState : EntityState
    {
        internal EquipmentState(GameId id, EquipmentDefinition model, GameId tankStorageId, long durabilityFine, GameId operatorId,
            EquipmentWorkState state, float x, float z, float heading, int upgradeLevel)
            : base(id, model.DefinitionId)
        {
            Model = model;
            TankStorageId = tankStorageId;
            DurabilityFine = durabilityFine;
            OperatorId = operatorId;
            Machine = EquipmentFleet.NewMachine(state);
            X = x;
            Z = z;
            Heading = heading;
            UpgradeLevel = upgradeLevel;
        }

        /// <summary>The model card.</summary>
        public EquipmentDefinition Model { get; }

        /// <summary>The storage holding this machine's fuel (and a truck's load).</summary>
        public GameId TankStorageId { get; }

        /// <summary>Durability in fine units (0 = broken, full = MaxDurability × DurabilityScale).</summary>
        public long DurabilityFine { get; private set; }

        /// <summary>Durability in whole points, rounded down.</summary>
        public int Durability => (int)(DurabilityFine / EquipmentFleet.DurabilityScale);

        /// <summary>The worker driving it, or GameId.None.</summary>
        public GameId OperatorId { get; private set; }

        public EquipmentWorkState WorkState => Machine.Current;

        public float X { get; private set; }
        public float Z { get; private set; }
        public float Heading { get; private set; }
        public int UpgradeLevel { get; private set; }

        internal StateMachine<EquipmentWorkState> Machine { get; }

        internal void SetDurability(long fine) => DurabilityFine = fine;
        internal void SetOperator(GameId workerId) => OperatorId = workerId;
        internal void SetUpgrade(int level) => UpgradeLevel = level;

        internal void SetPosition(float x, float z, float heading)
        {
            X = x;
            Z = z;
            Heading = heading;
        }

        public override string ToString() => "Equipment " + Id + " " + DefinitionId + " (" + WorkState + ", durability " + Durability + ")";
    }
}
