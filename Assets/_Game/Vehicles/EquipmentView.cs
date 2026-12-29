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
    /// STEP 073: it can be tapped (SelectableObject, kind Equipment, collider on the Selectable layer) to open the equipment window.
    /// (광산의 장비 물체: 임시 모습·이동. 장비 ID만 들고, 데이터는 Fleet에서 찾음)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMover))]
    [RequireComponent(typeof(SelectableObject))]
    public sealed class EquipmentView : MonoBehaviour
    {
        private CharacterMover _mover;
        private SelectableObject _selectable;
        private EquipmentMotion _motion;
        private bool _lookedForMotion;

        /// <summary>The machine this object shows, or None before <see cref="Bind"/>.</summary>
        public GameId EquipmentId { get; private set; }

        /// <summary>The fleet entry it was made for (a new one after loading means the object must be made again).</summary>
        public EquipmentState State { get; private set; }

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        /// <summary>STEP 118: the model's moving parts (wheels, bed, arm), or null for a model without them.</summary>
        public EquipmentMotion Motion
        {
            get
            {
                if (!_lookedForMotion)
                {
                    _motion = GetComponentInChildren<EquipmentMotion>(true);
                    _lookedForMotion = true;
                }
                return _motion;
            }
        }

        /// <summary>STEP 073: the tap target (kind Equipment, the machine id) — developer decision: trucks and excavators can be selected.</summary>
        public SelectableObject Selectable => _selectable != null ? _selectable : (_selectable = GetComponent<SelectableObject>());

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
            Selectable.Configure(EntityKind.Equipment, equipment.Model != null ? equipment.Model.DisplayName : "Equipment");
            Selectable.SetId(equipment.Id);
            if (equipment.Model != null)
            {
                Mover.SetSpeed(equipment.Model.MoveSpeed);
            }
        }
    }
}
