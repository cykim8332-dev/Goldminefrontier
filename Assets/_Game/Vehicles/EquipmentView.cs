using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// An owned machine standing in the mine (STEP 071, prefabs Prefabs/Vehicles/Excavator and DumpTruck): a temporary body in
    /// its kind's color and a <see cref="CharacterMover"/> for driving at the card's speed. It holds only the equipment id — the
    /// fleet (<see cref="EquipmentFleet"/>) stays the only place for the machine's data. Made and removed only by
    /// <see cref="EquipmentSpawner"/>.
    /// (광산의 장비 물체: 임시 모습·이동. 장비 ID만 들고, 데이터는 Fleet에서 찾음)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMover))]
    public sealed class EquipmentView : MonoBehaviour
    {
        private CharacterMover _mover;

        /// <summary>The machine this object shows, or None before <see cref="Bind"/>.</summary>
        public GameId EquipmentId { get; private set; }

        /// <summary>The fleet entry it was made for (a new one after loading means the object must be made again).</summary>
        public EquipmentState State { get; private set; }

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        /// <summary>Links this object to an owned machine: id, name, driving speed from the card.</summary>
        public void Bind(EquipmentState equipment)
        {
            if (equipment == null)
            {
                return;
            }
            State = equipment;
            EquipmentId = equipment.Id;
            name = (equipment.Model != null ? equipment.Model.DisplayName : "Equipment") + " " + equipment.Id.Value;
            if (equipment.Model != null)
            {
                Mover.SetSpeed(equipment.Model.MoveSpeed);
            }
        }
    }
}
