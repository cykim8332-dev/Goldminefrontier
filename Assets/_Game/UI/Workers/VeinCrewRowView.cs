using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// One work spot line in the vein info window (STEP 064): the miner on the spot with its status, its rate at this vein (STEP 065) and an X to cancel the job,
    /// or "Free spot". (광맥 창의 작업 위치 한 줄: 광부 이름·상태·해제 X, 비었으면 Free spot)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VeinCrewRowView : MonoBehaviour
    {
        private static readonly Color FreeColor = new Color(0.55f, 0.57f, 0.60f, 1f);
        private static readonly Color RateColor = new Color(0.78f, 0.80f, 0.84f, 1f);

        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _rateText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _removeButton;

        private Action<GameId> _onRemove;

        /// <summary>The miner on this spot, or None when free.</summary>
        public GameId WorkerId { get; private set; }

        public TMP_Text NameText => _nameText;
        public TMP_Text RateText => _rateText;
        public TMP_Text StatusText => _statusText;
        public Button RemoveButton => _removeButton;

        private void Awake()
        {
            if (_removeButton != null)
            {
                _removeButton.onClick.AddListener(OnRemoveClicked);
            }
        }

        private void OnDestroy()
        {
            if (_removeButton != null)
            {
                _removeButton.onClick.RemoveListener(OnRemoveClicked);
            }
        }

        /// <summary>Shows a miner on the spot (called every frame; texts change only when the values do).</summary>
        public void ShowMiner(GameId workerId, string name, MinerActivity activity, long kilogramsPerHour, Action<GameId> onRemove)
        {
            SetVisible(true);
            WorkerId = workerId;
            _onRemove = onRemove;
            SetText(_nameText, name, Color.white);
            SetText(_rateText, JobFormat.RateText(kilogramsPerHour), RateColor);
            SetText(_statusText, CrewFormat.ActivityText(activity), CrewFormat.ActivityColor(activity));
            SetRemove(true);
        }

        /// <summary>Shows a free spot.</summary>
        public void ShowFree()
        {
            SetVisible(true);
            WorkerId = GameId.None;
            _onRemove = null;
            SetText(_nameText, JobFormat.EmptySpot, FreeColor);
            SetText(_rateText, "", FreeColor);
            SetText(_statusText, "", FreeColor);
            SetRemove(false);
        }

        /// <summary>Hides the line (the vein has fewer spots).</summary>
        public void Hide()
        {
            WorkerId = GameId.None;
            _onRemove = null;
            SetVisible(false);
        }

        private void OnRemoveClicked()
        {
            if (WorkerId.IsValid)
            {
                _onRemove?.Invoke(WorkerId);
            }
        }

        private void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        private void SetRemove(bool visible)
        {
            if (_removeButton != null && _removeButton.gameObject.activeSelf != visible)
            {
                _removeButton.gameObject.SetActive(visible);
            }
        }

        private static void SetText(TMP_Text text, string value, Color color)
        {
            value = Loc.T(value); // STEP 126-B: fixed English words in this window; translated sentences and numbers pass through
            if (text == null)
            {
                return;
            }
            if (text.text != value)
            {
                text.text = value;
            }
            text.color = color;
        }
    }
}
