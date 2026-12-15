using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A guard in the mine (STEP 100): the Guard prefab — a miner-sized body in a navy uniform with a cap, so it is told apart
    /// from the yellow-helmeted miners at once. Linked to its hired guard by <see cref="Bind"/>. STEP 101: registers where it
    /// stands with the combat system (thieves find it there), walks through its <see cref="Mover"/>, and lies on the ground
    /// while down (<see cref="SetLyingDown"/>).
    /// (광산의 경비원 모습: 남색 제복과 모자, 위치 등록, 쓰러지면 누움)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SelectableObject))]
    public sealed class GuardView : MonoBehaviour
    {
        private SelectableObject _selectable;
        private CharacterMover _mover;
        private LyingBody _lying;
        private CombatPositions _positions;

        public GameId GuardId => Selectable.Id;

        public SelectableObject Selectable => _selectable != null ? _selectable : (_selectable = GetComponent<SelectableObject>());

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        public bool IsLyingDown => _lying != null && _lying.IsLying;

        /// <summary>Links this body to a hired guard: id and name for selection, and its place in the combat position list.</summary>
        public void Bind(GuardRecord guard)
        {
            if (guard == null)
            {
                return;
            }
            Selectable.Configure(EntityKind.Guard, guard.Name);
            Selectable.SetId(guard.Id);
            name = "Guard " + guard.Id.Value + " " + guard.Name;
            _positions = CombatSystem.Current != null ? CombatSystem.Current.Positions : null;
            _positions?.Register(guard.Id, transform);
        }

        private void OnDestroy()
        {
            _positions?.Unregister(GuardId, transform);
            _positions = null;
        }

        /// <summary>Lays the body on its back on the ground (true) or stands it up again (false).</summary>
        public void SetLyingDown(bool lying)
        {
            (_lying ?? (_lying = new LyingBody(transform))).Set(lying);
        }
    }
}
