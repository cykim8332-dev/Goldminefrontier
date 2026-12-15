using GoldMineFrontier.Raid;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The red raid line at the top of the screen (STEP 106): "Raid incoming from the east!" during the warning hour, "Raid! Thieves
    /// from the east" while they are in the mine, hidden otherwise. (습격 경고 띠)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaidBanner : MonoBehaviour
    {
        [SerializeField] private RaidDirector _director;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _text;

        public bool IsShowing => _root != null && _root.activeSelf;
        public TMP_Text Text => _text;

        private void LateUpdate() => Refresh();

        /// <summary>Shows or hides the line for the raid now (public for tests).</summary>
        public void Refresh()
        {
            if (_director == null)
            {
                _director = FindAnyObjectByType<RaidDirector>();
            }
            string line = _director != null ? RaidFormat.BannerText(_director.State, _director.Plan.Side) : "";
            bool show = line.Length > 0;
            if (_root != null && _root.activeSelf != show)
            {
                _root.SetActive(show);
            }
            if (show && _text != null && _text.text != line)
            {
                _text.text = line;
            }
        }
    }
}
