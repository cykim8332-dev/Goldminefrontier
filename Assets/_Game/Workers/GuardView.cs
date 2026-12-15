using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A guard in the mine (STEP 100): the Guard prefab — a miner-sized body in a navy uniform with a cap, so it is told apart
    /// from the yellow-helmeted miners at once. Linked to its hired guard by <see cref="Bind"/>; walking comes in STEP 101.
    /// (광산의 경비원 모습: 남색 제복과 모자)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SelectableObject))]
    public sealed class GuardView : MonoBehaviour
    {
        private SelectableObject _selectable;
        private CharacterMover _mover;

        public GameId GuardId => Selectable.Id;

        public SelectableObject Selectable => _selectable != null ? _selectable : (_selectable = GetComponent<SelectableObject>());

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        /// <summary>Links this body to a hired guard: id and name for selection.</summary>
        public void Bind(GuardRecord guard)
        {
            if (guard == null)
            {
                return;
            }
            Selectable.Configure(EntityKind.Guard, guard.Name);
            Selectable.SetId(guard.Id);
            name = "Guard " + guard.Id.Value + " " + guard.Name;
        }
    }
}
