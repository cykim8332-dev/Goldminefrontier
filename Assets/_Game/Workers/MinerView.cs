using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A hired miner standing in the mine (STEP 062, prefab Prefabs/Workers/Miner): temporary capsule body in its type's color
    /// (developer decision), a selectable collider, and a <see cref="CharacterMover"/> for walking (STEP 061).
    /// <see cref="Bind"/> links it to its worker: the id goes on the <see cref="SelectableObject"/> so a tap finds the worker's
    /// data. It holds no worker data of its own — the roster stays the only place for that. Made and removed only by
    /// <see cref="MinerSpawner"/>.
    /// (광산의 광부 물체: 유형 색 캡슐·선택 충돌체·이동. 광부 ID만 들고, 데이터는 명부에서 찾음)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SelectableObject))]
    [RequireComponent(typeof(CharacterMover))]
    public sealed class MinerView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("The body that shows the type color.")]
        [SerializeField] private Renderer _body;

        private SelectableObject _selectable;
        private CharacterMover _mover;
        private MaterialPropertyBlock _block;

        /// <summary>The worker this miner shows, or None before <see cref="Bind"/>.</summary>
        public GameId WorkerId => Selectable.Id;

        /// <summary>The color the body shows now.</summary>
        public Color BodyColor { get; private set; } = WorkerTypeColors.Unknown;

        public Renderer Body => _body;

        public SelectableObject Selectable => _selectable != null ? _selectable : (_selectable = GetComponent<SelectableObject>());

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        /// <summary>True while the miner sits inside a machine (STEP 072): hidden, not tappable, off the walkable map.</summary>
        public bool IsRiding { get; private set; }

        /// <summary>Gets in (hidden at <paramref name="position"/>) or out (shown and walkable at <paramref name="position"/>).</summary>
        public void SetRiding(bool riding, Vector3 position)
        {
            IsRiding = riding;
            if (_body != null)
            {
                _body.enabled = !riding;
            }
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                c.enabled = !riding;
            }
            Mover.SetOnMap(!riding, position);
        }

        /// <summary>Links this miner to a hired worker: id, name for selection, type color.</summary>
        public void Bind(WorkerState worker)
        {
            if (worker == null)
            {
                return;
            }
            Selectable.Configure(EntityKind.Worker, worker.Name);
            Selectable.SetId(worker.Id);
            name = "Miner " + worker.Id.Value + " " + worker.Name;
            SetColor(WorkerTypeColors.For(worker.DefinitionId));
        }

        private void SetColor(Color color)
        {
            BodyColor = color;
            if (_body == null)
            {
                return;
            }
            _block = _block ?? new MaterialPropertyBlock();
            _body.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _body.SetPropertyBlock(_block);
        }
    }
}
