using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Save;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The notice after building (STEP 094, developer decision): "Built Basic Gold Plant (-$4,000)" for a few real seconds when a
    /// <see cref="BuildingBuiltEvent"/> comes; STEP 096 adds "Moved …" and "Demolished … (+$2,000)", STEP 097 "Upgraded … to level 2 (-$2,000)", STEP 100 "Hired guard … (-$500)" and "Fired guard …". (건설 완료 알림: 몇 초 동안)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildNotice : MonoBehaviour
    {
        private static readonly Color NoticeColor = new Color(0.45f, 1f, 0.5f, 1f);

        /// <summary>Bad news (STEP 104: gold stolen).</summary>
        public static readonly Color AlarmColor = new Color(1f, 0.35f, 0.3f, 1f);

        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _text;

        [Tooltip("Real seconds the notice stays on screen.")]
        [SerializeField, Min(0.5f)] private float _seconds = 4f;

        private EventBus _events;
        private float _hideAt = -1f;

        public bool IsShowing => _root != null && _root.activeSelf;
        public TMP_Text Text => _text;

        private void Start()
        {
            Hide();
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<BuildingBuiltEvent>(Show);
            _events?.Subscribe<BuildingMovedEvent>(OnMoved);
            _events?.Subscribe<BuildingDemolishedEvent>(OnDemolished);
            _events?.Subscribe<BuildingUpgradedEvent>(OnUpgraded);
            _events?.Subscribe<EquipmentUpgradedEvent>(OnMachineUpgraded);
            _events?.Subscribe<GuardHiredEvent>(OnGuardHired);
            _events?.Subscribe<GuardFiredEvent>(OnGuardFired);
            _events?.Subscribe<GoldStolenEvent>(OnGoldStolen);
            _events?.Subscribe<GoldRecoveredEvent>(OnGoldRecovered);
            _events?.Subscribe<GoldLostEvent>(OnGoldLost);
            _events?.Subscribe<SaveFailedEvent>(OnSaveFailed);
            _events?.Subscribe<SaveLoadFailedEvent>(OnLoadFailed);
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<BuildingBuiltEvent>(Show);
            _events?.Unsubscribe<BuildingMovedEvent>(OnMoved);
            _events?.Unsubscribe<BuildingDemolishedEvent>(OnDemolished);
            _events?.Unsubscribe<BuildingUpgradedEvent>(OnUpgraded);
            _events?.Unsubscribe<EquipmentUpgradedEvent>(OnMachineUpgraded);
            _events?.Unsubscribe<GuardHiredEvent>(OnGuardHired);
            _events?.Unsubscribe<GuardFiredEvent>(OnGuardFired);
            _events?.Unsubscribe<GoldStolenEvent>(OnGoldStolen);
            _events?.Unsubscribe<GoldRecoveredEvent>(OnGoldRecovered);
            _events?.Unsubscribe<GoldLostEvent>(OnGoldLost);
            _events?.Unsubscribe<SaveFailedEvent>(OnSaveFailed);
            _events?.Unsubscribe<SaveLoadFailedEvent>(OnLoadFailed);
            _events = null;
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt)
            {
                Hide();
            }
        }

        /// <summary>Shows the notice for a built building (public for tests).</summary>
        public void Show(BuildingBuiltEvent e) => Show(BuildFormat.BuiltText(e));

        private void OnMoved(BuildingMovedEvent e) => Show(BuildFormat.MovedText(e));

        private void OnDemolished(BuildingDemolishedEvent e) => Show(BuildFormat.DemolishedText(e));

        private void OnUpgraded(BuildingUpgradedEvent e) => Show(UpgradeFormat.UpgradedText(e.DisplayName, e.Level, e.Cost));

        private void OnMachineUpgraded(EquipmentUpgradedEvent e) => Show(UpgradeFormat.UpgradedText(e.DisplayName, e.Level, e.Cost));

        private void OnGuardHired(GuardHiredEvent e) => Show(GuardFormat.HiredText(e.Name, e.Cost));

        private void OnGuardFired(GuardFiredEvent e) => Show(GuardFormat.FiredText(e.Name));

        private void OnGoldStolen(GoldStolenEvent e) => Show(RaidFormat.StoleText(e.Milligrams), AlarmColor);

        private void OnGoldRecovered(GoldRecoveredEvent e) => Show(RaidFormat.RecoveredText(e.Milligrams));

        private void OnGoldLost(GoldLostEvent e) => Show(RaidFormat.LostText(e.Milligrams), AlarmColor);

        /// <summary>STEP 108: a failed save shows in red (the game goes on, the next automatic save tries again).</summary>
        private void OnSaveFailed(SaveFailedEvent e) => Show(SaveFailedText, AlarmColor);

        /// <summary>STEP 109: the save could not be loaded when the app started (a new game started).</summary>
        private void OnLoadFailed(SaveLoadFailedEvent e) => Show(LoadFailedText, AlarmColor);

        /// <summary>The notice of a save that could not be loaded on start.</summary>
        public const string LoadFailedText = "Save could not be loaded \u2014 new game started";

        /// <summary>The notice of a failed save.</summary>
        public const string SaveFailedText = "Save failed \u2014 previous save kept";

        /// <summary>Shows a notice line for a few seconds (public for tests).</summary>
        public void Show(string message) => Show(message, NoticeColor);

        /// <summary>Shows a notice line in a colour for a few seconds (public for tests).</summary>
        public void Show(string message, Color color)
        {
            if (_text != null)
            {
                _text.text = Loc.T(message); // STEP 126-B: fixed notices; translated sentences pass through
                _text.color = color;
            }
            if (_root != null)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
            }
            _hideAt = Time.unscaledTime + _seconds;
        }

        public void Hide()
        {
            _hideAt = -1f;
            if (_root != null && _root.activeSelf)
            {
                _root.SetActive(false);
            }
        }
    }
}
