using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The excavator line of a vein's info window (STEP 071, developer decision: send an excavator from the vein window): status
    /// ("None", "On the way", "Digging 1.60 t/h") and one button — "Send" (a free excavator drives here; grey when none is free)
    /// or "Recall" (it drives back to the parking area). Follows the vein the window shows. Jobs change only through
    /// <see cref="EquipmentJobs"/>.
    /// (광맥 창의 굴착기 줄: 상태·속도, Send/Recall 버튼)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VeinExcavatorView : MonoBehaviour
    {
        [SerializeField] private VeinInfoPanel _veinPanel;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionText;
        [SerializeField] private Image _actionImage;
        [SerializeField] private Color _sendColor = new Color(0.20f, 0.36f, 0.24f, 1f);
        [SerializeField] private Color _recallColor = new Color(0.45f, 0.18f, 0.16f, 1f);
        [SerializeField] private Color _workingColor = new Color(0.45f, 0.90f, 0.45f, 1f);
        [SerializeField] private Color _idleColor = new Color(0.78f, 0.80f, 0.84f, 1f);

        private GameId _shownVein;

        public TMP_Text StatusText => _statusText;
        public Button ActionButton => _actionButton;
        public TMP_Text ActionText => _actionText;

        /// <summary>The result of the last button press, or null (for tests and the log).</summary>
        public string LastMessage { get; private set; }

        private void Awake()
        {
            if (_actionButton != null)
            {
                _actionButton.onClick.AddListener(OnActionClicked);
            }
        }

        private void OnDestroy()
        {
            if (_actionButton != null)
            {
                _actionButton.onClick.RemoveListener(OnActionClicked);
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Redraws the line for the shown vein (every frame; public for tests).</summary>
        public void Refresh()
        {
            _shownVein = _veinPanel != null && _veinPanel.IsOpen ? _veinPanel.ShownVeinId : GameId.None;
            EquipmentJobs jobs = WorkerSystem.Current != null ? WorkerSystem.Current.EquipmentJobs : null;
            OreVeinState vein = null;
            if (_shownVein.IsValid && MiningSystem.Current != null && MiningSystem.Current.Veins != null)
            {
                MiningSystem.Current.Veins.TryGet(_shownVein, out vein);
            }
            if (vein == null || jobs == null)
            {
                SetStatus(ExcavatorFormat.None, _idleColor);
                SetButton(ExcavatorFormat.Send, _sendColor, false);
                return;
            }
            bool hasExcavator = vein.HasEquipment;
            EquipmentWorkState state = EquipmentWorkState.Parked;
            EquipmentFleet fleet = VehicleSystem.Current != null ? VehicleSystem.Current.Fleet : null;
            if (hasExcavator && fleet != null && fleet.TryGet(vein.EquipmentId, out EquipmentState machine))
            {
                state = machine.WorkState;
            }
            long rate = MiningSystem.Current.Production != null ? MiningSystem.Current.Production.EquipmentRate(vein) : 0;
            EquipmentOperators operators = WorkerSystem.Current.Operators;
            GameId op = hasExcavator && operators != null ? operators.OperatorOf(vein.EquipmentId) : GameId.None;
            string status = operators == null
                ? ExcavatorFormat.StatusText(hasExcavator, state, rate)
                : ExcavatorFormat.StatusText(hasExcavator, state, rate, op.IsValid, op.IsValid && operators.IsAboard(op), WorkerSystem.Current.Activities.Get(op));
            SetStatus(status, state == EquipmentWorkState.Working && status == ExcavatorFormat.StatusText(true, EquipmentWorkState.Working, rate) ? _workingColor : _idleColor); // STEP 126-B: compare the whole text, it may be Korean
            if (hasExcavator)
            {
                SetButton(ExcavatorFormat.Recall, _recallColor, true);
            }
            else
            {
                SetButton(ExcavatorFormat.Send, _sendColor, jobs.CheckSend(_shownVein) == EquipmentJobResult.Success);
            }
        }

        private void SetStatus(string text, Color color)
        {
            text = Loc.T(text); // STEP 126-B
            if (_statusText != null)
            {
                _statusText.text = text;
                _statusText.color = color;
            }
        }

        private void SetButton(string text, Color color, bool interactable)
        {
            text = Loc.T(text); // STEP 126-B
            if (_actionText != null)
            {
                _actionText.text = text;
            }
            // STEP 122-B: a themed button takes the theme's yellow (Send) or red (Recall) instead of the old colours.
            ThemedButton themed = _actionButton != null ? _actionButton.GetComponent<ThemedButton>() : null;
            if (themed != null && themed.Theme != null)
            {
                themed.SetRole(color == _recallColor ? ButtonRole.Danger : ButtonRole.Primary);
            }
            else if (_actionImage != null)
            {
                _actionImage.color = color;
            }
            if (_actionButton != null)
            {
                _actionButton.interactable = interactable;
            }
        }

        /// <summary>Send or Recall for the shown vein (the button calls this).</summary>
        public void OnActionClicked()
        {
            EquipmentJobs jobs = WorkerSystem.Current != null ? WorkerSystem.Current.EquipmentJobs : null;
            if (jobs == null || !_shownVein.IsValid)
            {
                return;
            }
            if (jobs.FindExcavatorOn(_shownVein).IsValid)
            {
                jobs.TryRecall(_shownVein);
                LastMessage = null;
            }
            else
            {
                EquipmentJobResult result = jobs.TrySend(_shownVein, out _);
                LastMessage = ExcavatorFormat.RefusalText(result);
            }
            Refresh();
        }
    }
}
