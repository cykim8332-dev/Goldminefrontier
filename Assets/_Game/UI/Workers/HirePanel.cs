using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Hiring screen (STEP 058, developer decisions: opened with the "Hire" button at the bottom left, the candidate cards in one
    /// row, game time keeps running while it is open). Shows the market's candidates with stats, mining efficiency (work fit),
    /// salary, strengths and a hire button; the header shows hired / max workers and the time until the next list.
    /// The hire button only calls <see cref="WorkerHiring.TryHire"/>; buttons are greyed with the reason from
    /// <see cref="WorkerHiring.CheckHire"/>. Cards are rebuilt only when the list, the money or the roster changed.
    /// (채용 화면: 왼쪽 아래 Hire 버튼으로 열기, 후보 카드 한 줄, 열려 있어도 시간 흐름, 채용은 TryHire만 호출)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HirePanel : MonoBehaviour
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;

        [Tooltip("Hidden while the screen is open, besides the Hire button (e.g. the Crew button, STEP 059).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];
        private readonly System.Collections.Generic.List<GameObject> _hiddenByMe = new System.Collections.Generic.List<GameObject>();

        [Header("Header")]
        [SerializeField] private TMP_Text _workerCountText;
        [SerializeField] private TMP_Text _nextListText;
        [SerializeField] private TMP_Text _messageText;

        [Header("Cards (one per market place)")]
        [SerializeField] private CandidateCardView[] _cards = new CandidateCardView[0];

        private readonly List<GameId> _shownIds = new List<GameId>();
        private readonly List<UnityEngine.Events.UnityAction> _cardHandlers = new List<UnityEngine.Events.UnityAction>();
        private bool _hasValues;
        private long _balance;
        private int _rosterCount;
        private string _nextList;

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public Button OpenButton => _openButton;
        public Button CloseButton => _closeButton;
        public TMP_Text WorkerCountText => _workerCountText;
        public TMP_Text NextListText => _nextListText;
        public TMP_Text MessageText => _messageText;
        public IReadOnlyList<CandidateCardView> Cards => _cards;

        private void Awake()
        {
            if (_openButton != null)
            {
                _openButton.onClick.AddListener(Open);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                UnityEngine.Events.UnityAction handler = () => OnHireClicked(index);
                _cardHandlers.Add(handler);
                if (_cards[i] != null && _cards[i].HireButton != null)
                {
                    _cards[i].HireButton.onClick.AddListener(handler);
                }
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_openButton != null)
            {
                _openButton.onClick.RemoveListener(Open);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
            for (int i = 0; i < _cards.Length && i < _cardHandlers.Count; i++)
            {
                if (_cards[i] != null && _cards[i].HireButton != null)
                {
                    _cards[i].HireButton.onClick.RemoveListener(_cardHandlers[i]);
                }
            }
        }

        private void LateUpdate()
        {
            if (IsOpen)
            {
                Refresh();
            }
        }

        public void Open()
        {
            SetText(_messageText, "");
            _hasValues = false;
            SetOpen(true);
            Refresh();
        }

        public void Close()
        {
            SetOpen(false);
        }

        /// <summary>Updates the screen from the game state; only changed parts are rebuilt (every frame while open; public for tests).</summary>
        public void Refresh()
        {
            WorkerSystem workers = WorkerSystem.Current;
            if (workers == null || workers.Market == null || workers.Hiring == null)
            {
                return;
            }
            RecruitmentMarket market = workers.Market;
            long balance = EconomySystem.Current != null && EconomySystem.Current.Wallet != null ? EconomySystem.Current.Wallet.Balance : 0;
            int rosterCount = workers.Roster.Count;

            ListChange change = !_hasValues ? ListChange.NewList : Compare(market);
            if (change == ListChange.NewList)
            {
                _shownIds.Clear();
                for (int i = 0; i < _cards.Length; i++)
                {
                    WorkerCandidate c = i < market.Count ? market.Candidates[i] : null;
                    _shownIds.Add(c != null ? c.Id : GameId.None);
                    if (_cards[i] == null)
                    {
                        continue;
                    }
                    if (c != null)
                    {
                        _cards[i].Show(c, WorkerAbility.MiningEfficiency(workers.Rules, c.Stats), workers.Hiring.CheckHire(c.Id));
                    }
                    else
                    {
                        _cards[i].ShowEmpty();
                    }
                }
            }
            else if (change == ListChange.Removed)
            {
                // Hired candidates leave their own place empty; the other cards stay where they are.
                for (int i = 0; i < _shownIds.Count; i++)
                {
                    if (_shownIds[i].IsValid && !market.TryGet(_shownIds[i], out _))
                    {
                        _shownIds[i] = GameId.None;
                        if (_cards[i] != null)
                        {
                            _cards[i].ShowEmpty();
                        }
                    }
                }
            }
            if (change != ListChange.NewList && (change == ListChange.Removed || balance != _balance || rosterCount != _rosterCount))
            {
                foreach (CandidateCardView card in _cards)
                {
                    if (card != null && card.Candidate != null)
                    {
                        card.ShowCheck(workers.Hiring.CheckHire(card.Candidate.Id));
                    }
                }
            }
            if (!_hasValues || rosterCount != _rosterCount)
            {
                SetText(_workerCountText, HireFormat.WorkerCountText(rosterCount, workers.Hiring.MaxWorkers));
            }

            long minutes = GameTimeSystem.Current != null && GameTimeSystem.Current.Clock != null ? GameTimeSystem.Current.Clock.TotalMinutes : 0;
            string nextList = HireFormat.NextListText(market.NextRefreshDay, minutes);
            if (nextList != _nextList)
            {
                _nextList = nextList;
                SetText(_nextListText, nextList);
            }

            _hasValues = true;
            _balance = balance;
            _rosterCount = rosterCount;
        }

        private enum ListChange
        {
            Same,
            Removed,
            NewList,
        }

        // Same candidates as shown, only some removed (hired), or a different list.
        private ListChange Compare(RecruitmentMarket market)
        {
            int shown = 0;
            foreach (GameId id in _shownIds)
            {
                if (id.IsValid)
                {
                    shown++;
                }
            }
            if (market.Count > shown || market.Count > _cards.Length)
            {
                return ListChange.NewList;
            }
            foreach (WorkerCandidate c in market.Candidates)
            {
                if (!_shownIds.Contains(c.Id))
                {
                    return ListChange.NewList;
                }
            }
            return market.Count == shown ? ListChange.Same : ListChange.Removed;
        }

        private void OnHireClicked(int index)
        {
            CandidateCardView card = index < _cards.Length ? _cards[index] : null;
            WorkerSystem workers = WorkerSystem.Current;
            if (card == null || card.Candidate == null || workers == null || workers.Hiring == null)
            {
                return;
            }
            WorkerCandidate candidate = card.Candidate;
            HireResult result = workers.Hiring.TryHire(candidate.Id, out _);
            SetText(_messageText, HireFormat.ResultText(result, candidate.Name));
            Refresh();
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
            // The Hire button sits under the panel's bottom edge; hide it while
            // the panel is open so its label does not show through the message.
            if (_openButton != null && _openButton.gameObject.activeSelf == open)
            {
                _openButton.gameObject.SetActive(!open);
            }
            // STEP 122: only what this window hid comes back (developer buttons stay off in a release build)
            if (open)
            {
                foreach (GameObject target in _hideWhileOpen)
                {
                    if (target != null && target.activeSelf)
                    {
                        target.SetActive(false);
                        _hiddenByMe.Add(target);
                    }
                }
            }
            else
            {
                foreach (GameObject target in _hiddenByMe)
                {
                    if (target != null && !target.activeSelf)
                    {
                        target.SetActive(true);
                    }
                }
                _hiddenByMe.Clear();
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
