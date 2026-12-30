using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// One candidate card on the hiring screen (STEP 058): placeholder portrait (type color + initials), name, type,
    /// four stat bars, mining efficiency (work fit), daily salary, strengths line and the hire button.
    /// An empty card (the candidate was hired) shows "Hired" until the next list. Only displays; the panel does the hiring.
    /// (후보 카드: 초상화·이름·유형·능력치 막대·채굴 효율·급여·장단점·채용 버튼, 채용된 자리는 빈 카드)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CandidateCardView : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private GameObject _empty;

        [Header("Candidate")]
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _initialsText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _typeText;
        [SerializeField] private RectTransform[] _statFills = new RectTransform[4];
        [SerializeField] private TMP_Text[] _statValues = new TMP_Text[4];
        [SerializeField] private TMP_Text _miningText;
        [SerializeField] private TMP_Text _salaryText;
        [SerializeField] private TMP_Text _summaryText;

        [Header("Hire button")]
        [SerializeField] private Button _hireButton;
        [SerializeField] private TMP_Text _hireButtonText;

        /// <summary>The candidate shown, or null for an empty card.</summary>
        public WorkerCandidate Candidate { get; private set; }

        public bool IsEmpty => Candidate == null;
        public Button HireButton => _hireButton;
        public TMP_Text HireButtonText => _hireButtonText;
        public TMP_Text NameText => _nameText;
        public TMP_Text TypeText => _typeText;
        public TMP_Text InitialsText => _initialsText;
        public TMP_Text MiningText => _miningText;
        public TMP_Text SalaryText => _salaryText;
        public TMP_Text SummaryText => _summaryText;
        public Image Portrait => _portrait;

        /// <summary>Stat value text, 0 strength, 1 endurance, 2 skill, 3 technique.</summary>
        public TMP_Text StatValue(int index) => _statValues[index];

        /// <summary>Stat bar fill (its right edge is at value / 100 of the bar).</summary>
        public RectTransform StatFill(int index) => _statFills[index];

        /// <summary>Shows a candidate with its mining efficiency (permille) and what pressing hire would do now.</summary>
        public void Show(WorkerCandidate candidate, int miningPermille, HireResult check)
        {
            Candidate = candidate;
            SetActive(_content, true);
            SetActive(_empty, false);
            Color color = HireFormat.TypeColor(candidate.Type.DefinitionId);
            if (_portrait != null)
            {
                _portrait.color = color;
            }
            SetText(_initialsText, HireFormat.Initials(candidate.Name));
            SetText(_nameText, candidate.Name);
            SetText(_typeText, Loc.T(candidate.Type.DisplayName));
            if (_typeText != null)
            {
                _typeText.color = HireFormat.TypeTextColor(candidate.Type.DefinitionId);
            }
            int[] stats = { candidate.Stats.Strength, candidate.Stats.Endurance, candidate.Stats.Skill, candidate.Stats.Technique };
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
            SetText(_salaryText, HireFormat.SalaryText(candidate.DailySalary));
            SetText(_summaryText, Loc.T(candidate.Type.Summary));
            ShowCheck(check);
        }

        /// <summary>Updates only the hire button (money or roster changed).</summary>
        public void ShowCheck(HireResult check)
        {
            if (Candidate == null)
            {
                return;
            }
            SetText(_hireButtonText, HireFormat.HireButtonText(check, Candidate.HireCost));
            if (_hireButton != null)
            {
                _hireButton.interactable = check == HireResult.Success;
            }
        }

        /// <summary>An empty place (hired) until the next list.</summary>
        public void ShowEmpty()
        {
            Candidate = null;
            SetActive(_content, false);
            SetActive(_empty, true);
            if (_hireButton != null)
            {
                _hireButton.interactable = false;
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
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
