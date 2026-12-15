using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Saves and restores the raids (STEP 107, section "raid.state"): today's planned raid (a warning comes back as planned and shows
    /// again at once), the last raid day, the vault doors and the theft records. Thieves are not saved: loading takes every thief
    /// away, and gold a thief still carries is saved as lost. A raid going on is not kept.
    /// (습격 저장·복원: 예정·경고·마지막 습격일·창고 문·도난 기록, 도둑은 저장 안 함 — 든 금은 손실)
    /// </summary>
    public sealed class RaidSaveSection : ISaveable
    {
        private readonly RaidDirector _director;
        private readonly ThiefController _controller;
        private readonly ThiefSpawner _spawner;

        public RaidSaveSection(RaidDirector director, ThiefController controller, ThiefSpawner spawner)
        {
            _director = director != null ? director : throw new ArgumentNullException(nameof(director));
            _controller = controller;
            _spawner = spawner;
        }

        public string SaveKey => "raid.state";

        public int SaveDataVersion => 1;

        public RaidSaveData CaptureState()
        {
            RaidState state = _director.State;
            bool keep = state == RaidState.Planned || state == RaidState.Warning;
            RaidPlan plan = _director.Plan;
            var data = new RaidSaveData
            {
                lastRaidDay = _director.Schedule.LastRaidDay,
                state = keep ? (int)state : (int)RaidState.Idle,
                planDay = keep ? plan.Day : 0,
                planArriveMinute = keep ? plan.ArriveMinute : 0,
                planWarnMinute = keep ? plan.WarnMinute : 0,
                planSide = keep ? (int)plan.Side : 0,
                planThieves = keep ? plan.Thieves : 0,
                doorsBroken = new bool[RaidTarget.All.Count],
            };
            for (int i = 0; i < RaidTarget.All.Count; i++)
            {
                data.doorsBroken[i] = RaidTarget.All[i].DoorBroken;
            }
            var thefts = new List<TheftSaveData>();
            StolenGoldLedger ledger = _controller != null ? _controller.Ledger : null;
            if (ledger != null)
            {
                foreach (TheftRecord r in ledger.History)
                {
                    bool carried = r.Outcome == StolenGoldOutcome.Carried;
                    thefts.Add(new TheftSaveData
                    {
                        thiefId = r.ThiefId.Value,
                        stolen = r.Stolen,
                        recovered = r.Recovered,
                        returning = r.Returning,
                        lost = carried ? r.Stolen : r.Lost,
                        outcome = (int)(carried ? StolenGoldOutcome.Lost : r.Outcome),
                        stealTransactionId = r.StealTransactionId.Value,
                        storageId = r.StorageId.Value,
                    });
                }
            }
            data.thefts = thefts.ToArray();
            return data;
        }

        public string CaptureJson() => JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out RaidSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Restore(data);
        }

        /// <summary>Puts checked data back: every thief goes, then the schedule, the planned raid, the doors and the records.</summary>
        public void Restore(RaidSaveData data)
        {
            _spawner?.Clear();
            RaidState state = (RaidState)data.state;
            RaidPlan plan = state == RaidState.Idle ? default
                : new RaidPlan(data.planDay, data.planArriveMinute, (RaidSide)data.planSide, data.planThieves, data.planWarnMinute);
            _director.Restore(state, plan, data.lastRaidDay);
            for (int i = 0; i < RaidTarget.All.Count; i++)
            {
                RaidTarget.All[i].RestoreDoor(i < data.doorsBroken.Length && data.doorsBroken[i]);
            }
            var records = new List<TheftRecord>();
            foreach (TheftSaveData t in data.thefts)
            {
                records.Add(new TheftRecord(new GameId(EntityKind.Thief, t.thiefId), t.stolen, t.recovered, t.returning, t.lost,
                    (StolenGoldOutcome)t.outcome, Id(EntityKind.Transaction, t.stealTransactionId), Id(EntityKind.Storage, t.storageId)));
            }
            StolenGoldLedger ledger = _controller != null ? _controller.PrepareLedger() : null;
            ledger?.Restore(records);
        }

        public void ResetToNewGame()
        {
            _spawner?.Clear();
            _director.ResetToNewGame();
            foreach (RaidTarget target in RaidTarget.All)
            {
                target.ResetToNewGame();
            }
            if (_controller != null && _controller.Ledger != null)
            {
                _controller.Ledger.ResetToNewGame();
            }
        }

        private static GameId Id(EntityKind kind, long value) => value > 0 ? new GameId(kind, value) : GameId.None;

        private static bool TryParse(string json, int version, out RaidSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported raid data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Raid data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<RaidSaveData>(json);
            }
            catch (Exception e)
            {
                error = "Raid data is not readable: " + e.Message;
                return false;
            }
            if (data == null || data.doorsBroken == null || data.thefts == null)
            {
                error = "Raid data has missing lists.";
                return false;
            }
            if (data.lastRaidDay < 0)
            {
                error = "Last raid day is negative.";
                return false;
            }
            RaidState state = (RaidState)data.state;
            if (state != RaidState.Idle && state != RaidState.Planned && state != RaidState.Warning)
            {
                error = "Raid state " + data.state + " cannot be saved.";
                return false;
            }
            RaidRules rules = RaidRules.Default;
            if (state != RaidState.Idle
                && (data.planDay < 1 || data.planArriveMinute < 0 || data.planWarnMinute > data.planArriveMinute
                    || !Enum.IsDefined(typeof(RaidSide), data.planSide)
                    || data.planThieves < rules.MinThieves || data.planThieves > rules.MaxThieves))
            {
                error = "The planned raid is not valid.";
                return false;
            }
            var ids = new HashSet<long>();
            foreach (TheftSaveData t in data.thefts)
            {
                if (t == null || t.thiefId <= 0 || !ids.Add(t.thiefId))
                {
                    error = "Theft record thief id is missing or used twice.";
                    return false;
                }
                if (t.stolen <= 0 || t.recovered < 0 || t.returning < 0 || t.lost < 0 || t.recovered + t.returning + t.lost != t.stolen
                    || t.storageId < 0 || t.stealTransactionId < 0)
                {
                    error = "Theft record of thief " + t.thiefId + " does not add up.";
                    return false;
                }
                var outcome = (StolenGoldOutcome)t.outcome;
                bool fits = outcome == StolenGoldOutcome.Lost ? t.lost == t.stolen
                    : outcome == StolenGoldOutcome.Recovered ? t.recovered == t.stolen
                    : outcome == StolenGoldOutcome.Returning && t.returning > 0 && t.lost == 0;
                if (!fits)
                {
                    error = "Theft record of thief " + t.thiefId + " has a wrong outcome " + t.outcome + ".";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
