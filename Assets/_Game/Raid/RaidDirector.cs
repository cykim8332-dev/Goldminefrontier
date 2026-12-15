using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Runs the random raids (STEP 106). At each midnight the <see cref="RaidSchedule"/> may plan a raid for the day; an hour before
    /// it arrives the warning shows (<see cref="RaidWarningEvent"/>, a red marker on that side), then its 2 to 3 thieves come in one
    /// after another on that side (<see cref="RaidStartedEvent"/>) and once every one of them was caught or got away the raid is over
    /// (<see cref="RaidEndedEvent"/> with the result from the theft ledger). One raid at a time, none the day after a raid.
    /// <see cref="StartNow"/> starts one at once (development button). Put it next to the <see cref="ThiefSpawner"/>.
    /// (무작위 습격 진행: 자정에 계획 → 1시간 전 경고 → 한쪽에서 2~3명 등장 → 모두 잡히거나 도주하면 종료·결과)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaidDirector : MonoBehaviour
    {
        /// <summary>Game seconds between two thieves of a raid coming in.</summary>
        public const float SpawnGapSeconds = 2f;

        /// <summary>A raid stops waiting for room to bring in its last thieves after this many game seconds.</summary>
        public const float GiveUpSpawnSeconds = 30f;

        private const string LogCategory = "Raid";

        [Tooltip("Brings the thieves in.")]
        [SerializeField] private ThiefSpawner _spawner;

        [Tooltip("Runs the thieves and keeps the theft ledger.")]
        [SerializeField] private ThiefController _controller;

        [Tooltip("Red marker shown on the raid's side during the warning (optional).")]
        [SerializeField] private GameObject _warningMarker;

        private readonly List<GameId> _raidThieves = new List<GameId>();
        private readonly HashSet<GameId> _escaped = new HashSet<GameId>();
        private EventBus _events;
        private float _along = 0.5f;
        private float _spawnTimer;
        private float _waitedSeconds;

        public RaidSchedule Schedule { get; private set; }

        public RaidState State { get; private set; }

        /// <summary>The raid of today (valid unless Idle).</summary>
        public RaidPlan Plan { get; private set; }

        /// <summary>The result of the last raid that ended.</summary>
        public RaidSummary LastSummary { get; private set; }

        /// <summary>Raids that ended so far (for tests).</summary>
        public int RaidsEnded { get; private set; }

        /// <summary>The thieves of the raid now (ids).</summary>
        public IReadOnlyList<GameId> RaidThieves => _raidThieves;

        public GameObject WarningMarker => _warningMarker;

        private void Awake()
        {
            if (_spawner == null)
            {
                _spawner = GetComponent<ThiefSpawner>();
            }
            if (_controller == null)
            {
                _controller = GetComponent<ThiefController>();
            }
            Schedule = new RaidSchedule(RaidRules.Default, new GameRandom(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0)));
            ShowMarker(false);
        }

        /// <summary>The raids' part of the save file (STEP 107).</summary>
        public RaidSaveSection SaveSection { get; private set; }

        private void Start()
        {
            SaveSection = new RaidSaveSection(this, _controller, _spawner);
            GameBootstrap.Instance?.Saves.Register(SaveSection); // STEP 107: part of the save file
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GameDayStartedEvent>(OnDayStarted);
            _events?.Subscribe<ThiefEscapedEvent>(OnEscaped);
        }

        private void OnDestroy()
        {
            if (SaveSection != null && GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Saves.Unregister(SaveSection);
            }
            _events?.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
            _events?.Unsubscribe<ThiefEscapedEvent>(OnEscaped);
            _events = null;
        }

        /// <summary>The day's roll (public for tests): plans a raid when none is going on.</summary>
        public void OnDayStarted(GameDayStartedEvent e)
        {
            if (State != RaidState.Idle)
            {
                return;
            }
            if (Schedule.TryPlanDay(e.Day, out RaidPlan plan))
            {
                Plan = plan;
                State = RaidState.Planned;
                GameLog.Info(LogCategory, "A raid is planned: " + plan + ".", this);
            }
        }

        /// <summary>Starts a raid now: the warning shows at once, the thieves come an hour later (development button). False while a raid is on.</summary>
        public bool StartNow()
        {
            if (State != RaidState.Idle && State != RaidState.Planned)
            {
                return false;
            }
            Plan = Schedule.PlanNow(CurrentMinute());
            State = RaidState.Planned;
            GameLog.Info(LogCategory, "Development raid: " + Plan + ".", this);
            Tick(CurrentMinute());
            return true;
        }

        /// <summary>A new game: no raid planned or going on.</summary>
        public void ResetToNewGame()
        {
            State = RaidState.Idle;
            Plan = default;
            LastSummary = default;
            _raidThieves.Clear();
            _escaped.Clear();
            Schedule.ResetToNewGame();
            ShowMarker(false);
        }

        /// <summary>
        /// Puts a saved raid back (STEP 107 loading): planned stays planned; a warning comes back as planned so it shows again at
        /// once. No thieves of a raid are left.
        /// </summary>
        public void Restore(RaidState state, RaidPlan plan, int lastRaidDay)
        {
            _raidThieves.Clear();
            _escaped.Clear();
            Schedule.RestoreLastRaidDay(lastRaidDay);
            bool keep = state == RaidState.Planned || state == RaidState.Warning;
            State = keep ? RaidState.Planned : RaidState.Idle;
            Plan = keep ? plan : default;
            ShowMarker(false);
        }

        private void Update()
        {
            if (State != RaidState.Idle)
            {
                Tick(CurrentMinute());
            }
        }

        private void Tick(long minute)
        {
            switch (State)
            {
                case RaidState.Planned:
                    if (minute >= Plan.WarnMinute)
                    {
                        Warn();
                    }
                    break;
                case RaidState.Warning:
                    if (minute >= Plan.ArriveMinute)
                    {
                        Arrive();
                    }
                    break;
                case RaidState.Arriving:
                    BringNext();
                    break;
                case RaidState.Active:
                    if (AllGone())
                    {
                        End();
                    }
                    break;
            }
        }

        private void Warn()
        {
            // pick where on the side they come in (outside the guard zone); another side when this one has no such spot
            for (int i = 0; i < 4; i++)
            {
                RaidSide side = (RaidSide)(((int)Plan.Side + i) % 4);
                if (_spawner == null || _spawner.TryFindSpotOn(side, out _, out _along))
                {
                    if (side != Plan.Side)
                    {
                        Plan = new RaidPlan(Plan.Day, Plan.ArriveMinute, side, Plan.Thieves, Plan.WarnMinute);
                    }
                    break;
                }
            }
            State = RaidState.Warning;
            if (_spawner != null && _warningMarker != null)
            {
                Vector3 p = _spawner.PointOn(Plan.Side, _along);
                _warningMarker.transform.position = new Vector3(p.x, _warningMarker.transform.position.y, p.z);
                _warningMarker.transform.rotation = Plan.Side == RaidSide.East || Plan.Side == RaidSide.West
                    ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            }
            ShowMarker(true);
            GameLog.Info(LogCategory, "Raid warning: " + Plan + ".", this);
            _events?.Publish(new RaidWarningEvent(Plan));
        }

        private void Arrive()
        {
            State = RaidState.Arriving;
            _raidThieves.Clear();
            _escaped.Clear();
            _spawnTimer = SpawnGapSeconds;
            _waitedSeconds = 0f;
            Schedule.MarkRaid(Plan.Day);
            GameLog.Info(LogCategory, "Raid started: " + Plan + ".", this);
            _events?.Publish(new RaidStartedEvent(Plan));
            BringNext();
        }

        private void BringNext()
        {
            _spawnTimer += Time.deltaTime;
            if (_raidThieves.Count < Plan.Thieves && _spawnTimer >= SpawnGapSeconds)
            {
                if (_spawner != null && _spawner.TrySpawnOnSide(Plan.Side, _along, out ThiefView thief))
                {
                    _raidThieves.Add(thief.UnitId);
                    _spawnTimer = 0f;
                    _waitedSeconds = 0f;
                }
                else
                {
                    _waitedSeconds += Time.deltaTime;
                }
            }
            if (_raidThieves.Count >= Plan.Thieves || _waitedSeconds >= GiveUpSpawnSeconds || _spawner == null)
            {
                State = RaidState.Active;
                ShowMarker(false);
            }
        }

        private bool AllGone()
        {
            if (_spawner == null)
            {
                return true;
            }
            foreach (ThiefView view in _spawner.Thieves)
            {
                if (_raidThieves.Contains(view.UnitId))
                {
                    return false;
                }
            }
            return true;
        }

        private void End()
        {
            long stolen = 0;
            long recovered = 0;
            long lost = 0;
            StolenGoldLedger ledger = _controller != null ? _controller.Ledger : null;
            foreach (GameId id in _raidThieves)
            {
                if (ledger != null && ledger.TryGetRecord(id, out TheftRecord r))
                {
                    stolen += r.Stolen;
                    recovered += r.Recovered + r.Returning;
                    lost += r.Lost;
                }
            }
            int escaped = 0;
            foreach (GameId id in _raidThieves)
            {
                if (_escaped.Contains(id))
                {
                    escaped++;
                }
            }
            LastSummary = new RaidSummary(Plan.Day, Plan.Side, _raidThieves.Count, _raidThieves.Count - escaped, escaped, stolen, recovered, lost);
            RaidsEnded++;
            State = RaidState.Idle;
            ShowMarker(false);
            GameLog.Info(LogCategory, "Raid over: " + LastSummary.Caught + " caught, " + LastSummary.Escaped + " got away, stolen "
                + ResourceUnits.Format(ResourceType.Gold, stolen) + ", recovered " + ResourceUnits.Format(ResourceType.Gold, recovered)
                + ", lost " + ResourceUnits.Format(ResourceType.Gold, lost) + ".", this);
            _events?.Publish(new RaidEndedEvent(LastSummary));
        }

        private void OnEscaped(ThiefEscapedEvent e)
        {
            if (_raidThieves.Contains(e.ThiefId))
            {
                _escaped.Add(e.ThiefId);
            }
        }

        private void ShowMarker(bool show)
        {
            if (_warningMarker != null && _warningMarker.activeSelf != show)
            {
                _warningMarker.SetActive(show);
            }
        }

        private static long CurrentMinute()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            return time != null && time.Clock != null ? time.Clock.TotalMinutes : 0;
        }
    }
}
