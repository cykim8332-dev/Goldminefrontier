using GoldMineFrontier.Core;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// A piece of equipment changed. Published only by <see cref="EquipmentFleet"/> (STEP 069) after the change is final.
    /// (장비 변경 알림: 어느 장비, 무슨 변화, 지금 상태)
    /// </summary>
    public readonly struct EquipmentChangedEvent : IGameEvent
    {
        public EquipmentChangedEvent(GameId equipmentId, EquipmentChange change, EquipmentWorkState state)
        {
            EquipmentId = equipmentId;
            Change = change;
            State = state;
        }

        /// <summary>The equipment that changed (EntityKind.Equipment).</summary>
        public GameId EquipmentId { get; }

        public EquipmentChange Change { get; }

        /// <summary>Work state after the change.</summary>
        public EquipmentWorkState State { get; }

        public override string ToString() => "Equipment " + EquipmentId + " " + Change + " (" + State + ")";
    }
}
