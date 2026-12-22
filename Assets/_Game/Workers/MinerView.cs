using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A hired miner standing in the mine (STEP 062, prefab Prefabs/Workers/Miner): a person (STEP 114, chosen by
    /// <see cref="MinerSpawner"/>) with a hard hat in its type's color, a selectable collider, and a <see cref="CharacterMover"/> for walking (STEP 061).
    /// <see cref="Bind"/> links it to its worker: the id goes on the <see cref="SelectableObject"/> so a tap finds the worker's
    /// data. It holds no worker data of its own — the roster stays the only place for that. Made and removed only by
    /// <see cref="MinerSpawner"/>.
    /// STEP 117: the person digs while mining (pickaxe in hand) and stands catching its breath while resting.
    /// (광산의 광부 물체: 인물 모델·유형 색 안전모·선택 충돌체·이동. 광부 ID만 들고, 데이터는 명부에서 찾음. 채굴·휴식 동작)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SelectableObject))]
    [RequireComponent(typeof(CharacterMover))]
    public sealed class MinerView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int HelmetColorId = Shader.PropertyToID("_HelmetColor");

        [Tooltip("Plain capsule in the type color, shown only when there is no person model.")]
        [SerializeField] private Renderer _body;

        private SelectableObject _selectable;
        private CharacterMover _mover;
        private MaterialPropertyBlock _block;
        private GameObject _model;
        private Renderer[] _shown = System.Array.Empty<Renderer>();
        private CharacterMotion _motion;

        /// <summary>The worker this miner shows, or None before <see cref="Bind"/>.</summary>
        public GameId WorkerId => Selectable.Id;

        /// <summary>The person shown, or null while the plain capsule is.</summary>
        public GameObject Model => _model;

        /// <summary>The color of the hard hat (or the capsule).</summary>
        public Color BodyColor { get; private set; } = WorkerTypeColors.Unknown;

        public Renderer Body => _body;

        /// <summary>The person's animation (STEP 117), or null while the plain capsule is shown.</summary>
        public CharacterMotion Motion => _motion;

        public SelectableObject Selectable => _selectable != null ? _selectable : (_selectable = GetComponent<SelectableObject>());

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        /// <summary>True while the miner sits inside a machine (STEP 072): hidden, not tappable, off the walkable map.</summary>
        public bool IsRiding { get; private set; }

        /// <summary>Gets in (hidden at <paramref name="position"/>) or out (shown and walkable at <paramref name="position"/>).</summary>
        public void SetRiding(bool riding, Vector3 position)
        {
            IsRiding = riding;
            ShowRenderers();
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                c.enabled = !riding;
            }
            Mover.SetOnMap(!riding, position);
        }

        private void ShowRenderers()
        {
            foreach (Renderer r in _shown)
            {
                r.enabled = !IsRiding;
            }
            if (_body != null)
            {
                _body.enabled = !IsRiding && _model == null;
            }
        }

        /// <summary>Links this miner to a hired worker: id, name for selection, the person it looks like (may be null), type color.</summary>
        public void Bind(WorkerState worker, GameObject person = null)
        {
            if (worker == null)
            {
                return;
            }
            Selectable.Configure(EntityKind.Worker, worker.Name);
            Selectable.SetId(worker.Id);
            name = "Miner " + worker.Id.Value + " " + worker.Name;
            if (_model != null)
            {
                Destroy(_model);
                _model = null;
            }
            if (person != null)
            {
                _model = Instantiate(person, transform);
                _model.name = "Model";
            }
            _motion = _model != null ? _model.GetComponent<CharacterMotion>() : null;
            _shown = _model != null ? _model.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
            ShowRenderers();
            SetColor(WorkerTypeColors.For(worker.DefinitionId));
        }

        /// <summary>What a miner doing <paramref name="activity"/> is shown doing (STEP 117): digging while it works or wraps up.</summary>
        public static CharacterAction ActionFor(MinerActivity activity)
        {
            switch (activity)
            {
                case MinerActivity.Mining:
                case MinerActivity.Finishing:
                    return CharacterAction.Mine;
                case MinerActivity.Resting:
                    return CharacterAction.Rest;
                default:
                    return CharacterAction.Move;
            }
        }

        // the look follows the miner's activity (STEP 117); it only reads it
        private void LateUpdate()
        {
            if (_motion == null)
            {
                return;
            }
            MinerActivities activities = WorkerSystem.Current != null ? WorkerSystem.Current.Activities : null;
            _motion.SetAction(activities != null && WorkerId.IsValid && !IsRiding ? ActionFor(activities.Get(WorkerId)) : CharacterAction.Move);
        }

        private void SetColor(Color color)
        {
            BodyColor = color;
            _block = _block ?? new MaterialPropertyBlock();
            foreach (Renderer r in _shown)
            {
                Paint(r, HelmetColorId, color);
            }
            if (_body != null)
            {
                Paint(_body, BaseColorId, color);
            }
        }

        private void Paint(Renderer r, int property, Color color)
        {
            r.GetPropertyBlock(_block);
            _block.SetColor(property, color);
            r.SetPropertyBlock(_block);
            _block.Clear();
        }
    }
}
