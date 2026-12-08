using GoldMineFrontier.Mining;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Shows the work spots and ore drop point of the selected ore vein (STEP 047, developer decision: only while selected).
    /// Listens to the <see cref="SelectionController"/>; hides the markers of the previous vein when the selection changes.
    /// (선택한 광맥의 작업 위치·광석 내려놓는 위치 표시를 켜고, 선택이 바뀌면 이전 광맥 표시를 끈다)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VeinSpotMarkers : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController on this object, then in the scene.")]
        [SerializeField] private SelectionController _selection;

        private OreVeinView _shown;

        /// <summary>Vein whose markers are showing, or null.</summary>
        public OreVeinView Shown => _shown;

        private void OnEnable()
        {
            if (_selection == null)
            {
                _selection = GetComponent<SelectionController>();
            }
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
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
            Show(null);
        }

        private void OnSelectionChanged(GoldMineFrontier.Core.SelectableObject selected)
        {
            Show(selected != null ? selected.GetComponent<OreVeinView>() : null);
        }

        private void Show(OreVeinView vein)
        {
            if (_shown == vein)
            {
                return;
            }
            if (_shown != null)
            {
                _shown.SetMarkersVisible(false);
            }
            _shown = vein;
            if (_shown != null)
            {
                _shown.SetMarkersVisible(true);
            }
        }
    }
}
