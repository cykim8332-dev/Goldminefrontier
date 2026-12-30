using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The selected worker's details on the crew screen (STEP 059): placeholder portrait, name, type, four stat bars, mining
    /// efficiency, daily salary, experience, fatigue, current job and the Fire button. STEP 122: an experience bar (how far to the
    /// next +1 skill, "Max" once growth is done) and a fatigue bar (green / yellow / red by the fatigue rules).
    /// Only displays; the panel does the firing.
    /// (선택한 광부 상세: 초상화·이름·유형·능력치 막대·채굴 효율·급여·경험치 막대·피로도 막대·작업·해고 버튼)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkerDetailView : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private GameObject _empty;

        [Header("Worker")]
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _initialsText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _typeText;
        [SerializeField] private RectTransform[] _statFills = new RectTransform[4];
        [SerializeField] private TMP_Text[] _statValues = new TMP_Text[4];
        [SerializeField] private TMP_Text _miningText;
        [SerializeField] private TMP_Text _salaryText;
        [SerializeField] private TMP_Text _experienceText;
        [SerializeField] private TMP_Text _minedText;
        [SerializeField] private TMP_Text _fatigueText;
        [SerializeField] private TMP_Text _jobText;

        [Tooltip("Status line (STEP 063): what the miner is doing.")]
        [SerializeField] private TMP_Text _statusText;

        [Tooltip("Red unpaid-wages line (STEP 060), empty when paid up.")]
        [SerializeField] private TMP_Text _owedText;

        [Header("Fire button")]
        [SerializeField] private Button _fireButton;

        [Header("STEP 122 bars")]
        [SerializeField] private UiBar _experienceBar;
        [SerializeField] private UiBar _fatigueBar;

        /// <summary>The worker shown, or None.</summary>
        public Core.GameId WorkerId { get; private set; }

        public bool IsEmpty => !WorkerId.IsValid;
        public Button FireButton => _fireButton;
        public TMP_Text NameText => _nameText;
        public TMP_Text TypeText => _typeText;
        public TMP_Text MiningText => _miningText;
        public TMP_Text SalaryText => _salaryText;
        public TMP_Text ExperienceText => _experienceText;
        public TMP_Text MinedText => _minedText;
        public TMP_Text FatigueText => _fatigueText;
        public TMP_Text JobText => _jobText;
        public TMP_Text StatusText => _statusText;
        public TMP_Text OwedText => _owedText;
        public Image Portrait => _portrait;
        public UiBar ExperienceBar => _experienceBar;
        public UiBar FatigueBar => _fatigueBar;

        /// <summary>Stat value text, 0 strength, 1 endurance, 2 skill, 3 technique.</summary>
        public TMP_Text StatValue(int index) => _statValues[index];

        /// <summary>Stat bar fill (its right edge is at value / 100 of the bar).</summary>
        public RectTransform StatFill(int index) => _statFills[index];

        /// <summary>Shows a worker; called every frame while open, texts only change when the values do.</summary>
        /// <param name="growth">Experience rules for the experience bar (invalid: the bar stays empty and only the XP shows).</param>
        /// <param name="fatigueRules">Fatigue rules for the bar colour.</param>
        public void Show(WorkerState worker, int miningPermille, string job, long owed = 0, MinerActivity activity = MinerActivity.Idle,
            GrowthRules growth = default, FatigueRules fatigueRules = default)
        {
            WorkerId = worker.Id;
            SetActive(_content, true);
            SetActive(_empty, false);
            Color color = HireFormat.TypeColor(worker.DefinitionId);
            if (_portrait != null)
            {
                _portrait.color = color;
            }
            SetText(_initialsText, HireFormat.Initials(worker.Name));
            SetText(_nameText, worker.Name);
            SetText(_typeText, worker.Type != null ? Loc.T(worker.Type.DisplayName) : worker.DefinitionId);
            if (_typeText != null)
            {
                _typeText.color = HireFormat.TypeTextColor(worker.DefinitionId);
            }
            int[] stats = { worker.Stats.Strength, worker.Stats.Endurance, worker.Stats.Skill, worker.Stats.Technique };
            for (int i = 0; i < stats.Length; i++)
            {
                if (i < _statFills.Length && _statFills[i] != null)
                {
                    _statFills[i].anchorMax = new Vector2(HireFormat.StatFill(stats[i]), 1f);
                }
                if (i < _statValues.Length)
                {
                    SetText(_statValues[i], stats[i].ToString());
                }
            }
            SetText(_miningText, HireFormat.MiningText(miningPermille));
            SetText(_salaryText, HireFormat.SalaryText(worker.DailySalary));
            bool grows = growth.IsValid;
            SetText(_experienceText, grows ? CrewFormat.ExperienceProgressText(growth, worker.StartSkill, worker.Experience)
                : CrewFormat.ExperienceText(worker.Experience));
            if (_experienceBar != null)
            {
                _experienceBar.Show(grows ? CrewFormat.ExperienceFill(growth, worker.StartSkill, worker.Experience) : 0f, UiColorRole.Accent);
            }
            if (_fatigueBar != null)
            {
                _fatigueBar.Show(CrewFormat.FatigueFill(worker.Fatigue), CrewFormat.FatigueColor(worker.Fatigue, fatigueRules));
            }
            SetText(_minedText, CrewFormat.MinedText(worker.MinedKilograms));
            SetText(_fatigueText, CrewFormat.FatigueText(worker.Fatigue));
            SetText(_jobText, CrewFormat.JobText(job));
            SetText(_statusText, CrewFormat.StatusText(activity));
            if (_statusText != null)
            {
                _statusText.color = CrewFormat.ActivityColor(activity);
            }
            SetText(_owedText, CrewFormat.OwedText(owed));
            if (_fireButton != null)
            {
                _fireButton.interactable = true;
            }
        }

        /// <summary>No worker selected (or none hired).</summary>
        public void ShowEmpty()
        {
            WorkerId = Core.GameId.None;
            SetActive(_content, false);
            SetActive(_empty, true);
            if (_fireButton != null)
            {
                _fireButton.interactable = false;
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            // Skip unchanged texts so the per-frame refresh does not rebuild the text meshes.
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
