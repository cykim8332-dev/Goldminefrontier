using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Name tag above the selected miner (STEP 062, developer decision: shown only while a miner is selected). Follows the miner
    /// on screen every frame; hidden when nothing or something else is selected, when the miner is fired, or when it is behind
    /// the camera. The name comes from the roster (the miner object holds only the id).
    /// (선택한 광부 머리 위 이름표: 선택했을 때만, 광부를 따라 움직임, 해고되면 숨김)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinerNameTag : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The tag (child of the HUD canvas).")]
        [SerializeField] private RectTransform _tag;

        [SerializeField] private TMP_Text _text;

        [Tooltip("Meters above the miner's feet where the tag sits (miner is 1.75 m tall).")]
        [SerializeField, Min(0f)] private float _height = 2.3f;

        private SelectableObject _target;

        /// <summary>True while the tag is showing.</summary>
        public bool IsShowing => _tag != null && _tag.gameObject.activeSelf;

        public TMP_Text Text => _text;

        public RectTransform Tag => _tag;

        private void Awake()
        {
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (_selection != null)
            {
                _selection.SelectionChanged += OnSelectionChanged;
                OnSelectionChanged(_selection.Current);
            }
        }

        private void OnDisable()
        {
            if (_selection != null)
            {
                _selection.SelectionChanged -= OnSelectionChanged;
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Places or hides the tag now (called every frame; tests call it directly).</summary>
        public void Refresh()
        {
            if (_tag == null || !TryGetName(_target, out string workerName))
            {
                SetVisible(false);
                return;
            }
            Camera cam = Camera.main;
            if (cam == null)
            {
                SetVisible(false);
                return;
            }
            Vector3 screen = cam.WorldToScreenPoint(_target.transform.position + Vector3.up * _height);
            if (screen.z <= 0f)
            {
                SetVisible(false); // behind the camera
                return;
            }
            var parent = _tag.parent as RectTransform;
            if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 local))
            {
                _tag.anchoredPosition = local;
            }
            if (_text != null && _text.text != workerName)
            {
                _text.text = workerName;
            }
            SetVisible(true);
        }

        private void OnSelectionChanged(SelectableObject target)
        {
            _target = target;
            Refresh();
        }

        // A selected, still-present miner whose worker is in the roster.
        private static bool TryGetName(SelectableObject target, out string workerName)
        {
            workerName = null;
            if (target == null || !target.isActiveAndEnabled || target.Kind != EntityKind.Worker)
            {
                return false;
            }
            WorkerRoster roster = WorkerSystem.Current != null ? WorkerSystem.Current.Roster : null;
            if (roster == null || !roster.TryGet(target.Id, out WorkerState worker))
            {
                return false;
            }
            workerName = worker.Name;
            return true;
        }

        private void SetVisible(bool visible)
        {
            if (_tag != null && _tag.gameObject.activeSelf != visible)
            {
                _tag.gameObject.SetActive(visible);
            }
        }
    }
}
