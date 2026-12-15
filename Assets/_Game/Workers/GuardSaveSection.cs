using System;
using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Saves and restores the guards (STEP 107 — developer decision: the list, health, wages and the order; on loading they start
    /// again at their places by the post). Section "workers.guards". A Focus order is not kept (thieves are not saved): it comes
    /// back as Auto. Restoring puts each guard's combat character back with its own id.
    /// (경비원 저장·복원: 명단·체력·밀린 급여·명령, 불러오면 초소 옆 자리에서 시작)
    /// </summary>
    public sealed class GuardSaveSection : ISaveable
    {
        private readonly GuardHiring _hiring;
        private readonly GuardPayroll _payroll;
        private readonly GuardTactics _tactics;
        private readonly CombatRoster _combat;
        private readonly CombatantDefinition _card;

        public GuardSaveSection(GuardHiring hiring, GuardPayroll payroll, GuardTactics tactics, CombatRoster combat, CombatantDefinition guardCard)
        {
            _hiring = hiring ?? throw new ArgumentNullException(nameof(hiring));
            _payroll = payroll ?? throw new ArgumentNullException(nameof(payroll));
            _tactics = tactics ?? throw new ArgumentNullException(nameof(tactics));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _card = guardCard ?? throw new ArgumentNullException(nameof(guardCard));
        }

        public string SaveKey => "workers.guards";

        public int SaveDataVersion => 1;

        public GuardsSaveData CaptureState()
        {
            GuardCommand command = _tactics.Command;
            var data = new GuardsSaveData
            {
                paidThroughDay = _payroll.PaidThroughDay,
                command = (int)(command.Kind == GuardCommandKind.Focus ? GuardCommandKind.Auto : command.Kind),
                commandX = command.Point.x,
                commandY = command.Point.y,
                commandZ = command.Point.z,
                guards = new GuardSaveData[_hiring.Count],
            };
            for (int i = 0; i < _hiring.Count; i++)
            {
                GuardRecord g = _hiring.Guards[i];
                bool found = _combat.TryGet(g.Id, out CombatUnit unit);
                data.guards[i] = new GuardSaveData
                {
                    id = g.Id.Value,
                    name = g.Name,
                    dailyWage = g.DailyWage,
                    place = g.Place,
                    health = found ? unit.Health : _card.MaxHealth,
                    downSinceMinute = found && unit.IsDown ? Math.Max(0, unit.DownSinceMinute) : -1,
                    owed = _payroll.Owed(g.Id),
                };
            }
            return data;
        }

        public string CaptureJson() => JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out GuardsSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Restore(data);
        }

        /// <summary>Puts checked data back: the guards (with their combat characters), the wages owed and the order.</summary>
        public void Restore(GuardsSaveData data)
        {
            _hiring.ResetToNewGame();
            var owed = new Dictionary<GameId, long>();
            foreach (GuardSaveData g in data.guards)
            {
                var id = new GameId(EntityKind.Guard, g.id);
                if (!_combat.TryRestore(_card, id, g.health, g.downSinceMinute, out _))
                {
                    throw new InvalidOperationException("Could not put guard " + id + " back into the combat list.");
                }
                _hiring.AddRestored(id, g.name, g.dailyWage, g.place);
                owed[id] = g.owed;
            }
            _payroll.Restore(data.paidThroughDay, owed);
            _tactics.ResetToNewGame();
            var point = new Vector3(data.commandX, data.commandY, data.commandZ);
            switch ((GuardCommandKind)data.command)
            {
                case GuardCommandKind.MoveTo: _tactics.SetCommand(GuardCommand.MoveTo(point)); break;
                case GuardCommandKind.DefendVault: _tactics.SetCommand(GuardCommand.DefendVault(point)); break;
                case GuardCommandKind.Retreat: _tactics.SetCommand(GuardCommand.Retreat); break;
                default: _tactics.SetCommand(GuardCommand.Auto); break;
            }
        }

        public void ResetToNewGame()
        {
            _hiring.ResetToNewGame();
            _payroll.ResetToNewGame();
            _tactics.ResetToNewGame();
        }

        private bool TryParse(string json, int version, out GuardsSaveData data, out string error)
        {
            data = null;
            if (version != SaveDataVersion)
            {
                error = "Unsupported guard data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Guard data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<GuardsSaveData>(json);
            }
            catch (Exception e)
            {
                error = "Guard data is not readable: " + e.Message;
                return false;
            }
            if (data == null || data.guards == null)
            {
                error = "Guard data has no guard list.";
                return false;
            }
            if (data.guards.Length > _hiring.Rules.MaxGuards)
            {
                error = "Too many guards: " + data.guards.Length + " (at most " + _hiring.Rules.MaxGuards + ").";
                return false;
            }
            if (data.paidThroughDay < 0)
            {
                error = "Guard wage day is negative.";
                return false;
            }
            if (!Enum.IsDefined(typeof(GuardCommandKind), data.command))
            {
                error = "Unknown guard order " + data.command + ".";
                return false;
            }
            if (float.IsNaN(data.commandX) || float.IsNaN(data.commandY) || float.IsNaN(data.commandZ)
                || float.IsInfinity(data.commandX) || float.IsInfinity(data.commandY) || float.IsInfinity(data.commandZ))
            {
                error = "Guard order spot is not a number.";
                return false;
            }
            var ids = new HashSet<long>();
            var places = new HashSet<int>();
            foreach (GuardSaveData g in data.guards)
            {
                if (g == null || g.id <= 0 || !ids.Add(g.id))
                {
                    error = "Guard id is missing or used twice.";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(g.name))
                {
                    error = "Guard " + g.id + " has no name.";
                    return false;
                }
                if (g.dailyWage < 0 || g.owed < 0)
                {
                    error = "Guard " + g.id + " has a negative wage or debt.";
                    return false;
                }
                if (g.place < 0 || g.place >= _hiring.Rules.MaxGuards || !places.Add(g.place))
                {
                    error = "Guard " + g.id + " has a bad place " + g.place + ".";
                    return false;
                }
                if (g.health < 0 || g.health > _card.MaxHealth || g.downSinceMinute < -1 || (g.health == 0 && g.downSinceMinute < 0))
                {
                    error = "Guard " + g.id + " has bad health " + g.health + ".";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
