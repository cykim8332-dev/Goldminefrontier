using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// The crusher (STEP 083, ISaveable "processing.crusher"; developer decisions: 1 t per game minute, a 20 t crushed-ore output inside
    /// the crusher, works by itself with an On/Off switch). Every game minute <see cref="PassMinute"/> turns up to
    /// <see cref="KilogramsPerMinute"/> of the hopper's raw ore into crushed ore in the same storage, as one inventory transaction that
    /// keeps the gold (<see cref="Inventory.TryConvertOre"/>). It takes less when the hopper holds less or the output has less room, and
    /// nothing when it is off, the hopper is empty or the output is full. Work is done minute by minute, so stopping loses nothing.
    /// The hopper is the work queue: ore is crushed in the order it piles up (one mixed pile).
    /// (쇄석기: 게임 1분마다 투입구 원광석을 최대 1 t 가공 광석으로 — 금 함유량 유지, 꺼짐·광석 없음·출구 가득이면 멈춤)
    /// </summary>
    public sealed class CrusherWork : ISaveable
    {
        public const string Reason = "crusher";

        private readonly Inventory _inventory;
        private readonly Func<GameId> _storage;
        private readonly Func<GameId> _newTransactionId;

        public CrusherWork(Inventory inventory, Func<GameId> storage, Func<GameId> newTransactionId, long kilogramsPerMinute)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            if (kilogramsPerMinute <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kilogramsPerMinute), "The crusher must crush some ore each minute.");
            }
            BaseKilogramsPerMinute = kilogramsPerMinute;
        }

        public string SaveKey => "processing.crusher";

        public int SaveDataVersion => 1;

        /// <summary>Raw ore crushed per game minute at most, kg.</summary>
        public long KilogramsPerMinute => SpeedBonusPercent > 0 ? BaseKilogramsPerMinute * (100 + SpeedBonusPercent) / 100 : BaseKilogramsPerMinute;

        /// <summary>The speed without upgrades, kg per game minute.</summary>
        public long BaseKilogramsPerMinute { get; }

        /// <summary>Extra speed from upgrades, % (STEP 097; asked each time, 0..1000).</summary>
        public int SpeedBonusPercent
        {
            get
            {
                int bonus = SpeedBonus != null ? SpeedBonus() : 0;
                return bonus < 0 ? 0 : bonus > 1000 ? 1000 : bonus;
            }
        }

        /// <summary>Tells the extra speed from upgrades, % (set by the construction system from the building's level; empty = none).</summary>
        public Func<int> SpeedBonus { get; set; }

        /// <summary>Whether the crusher is switched on (new game: on).</summary>
        public bool IsOn { get; private set; } = true;

        /// <summary>The crusher's storage (raw-ore hopper and crushed-ore output), or None.</summary>
        public GameId StorageId => _storage();

        /// <summary>Raw ore in the hopper, kg.</summary>
        public long HopperKilograms => _inventory.GetAmount(StorageId, ResourceType.RawOre);

        /// <summary>Crushed ore in the output, kg.</summary>
        public long OutputKilograms => _inventory.GetAmount(StorageId, ResourceType.CrushedOre);

        /// <summary>Output capacity, kg.</summary>
        public long OutputCapacity => _inventory.GetCapacity(StorageId, ResourceType.CrushedOre);

        /// <summary>What the crusher does now (worked out from the switch and the stock).</summary>
        public CrusherState State
        {
            get
            {
                if (!IsOn)
                {
                    return CrusherState.Off;
                }
                GameId storage = StorageId;
                if (_inventory.GetAmount(storage, ResourceType.RawOre) <= 0)
                {
                    return CrusherState.NoOre;
                }
                return _inventory.GetFreeSpace(storage, ResourceType.CrushedOre) <= 0 ? CrusherState.OutputFull : CrusherState.Crushing;
            }
        }

        /// <summary>Switches the crusher on or off. True if it changed.</summary>
        public bool SetOn(bool on)
        {
            if (IsOn == on)
            {
                return false;
            }
            IsOn = on;
            GameLog.Info("Processing", "Crusher switched " + (on ? "on." : "off."));
            return true;
        }

        /// <summary>One game minute of crushing. Returns the raw ore crushed, kg (0 when stopped).</summary>
        public long PassMinute()
        {
            if (State != CrusherState.Crushing)
            {
                return 0;
            }
            GameId storage = StorageId;
            long amount = Math.Min(KilogramsPerMinute, Math.Min(_inventory.GetAmount(storage, ResourceType.RawOre),
                _inventory.GetFreeSpace(storage, ResourceType.CrushedOre)));
            if (amount <= 0)
            {
                return 0;
            }
            InventoryResult result = _inventory.TryConvertOre(_newTransactionId(), storage, ResourceType.RawOre, ResourceType.CrushedOre,
                amount, Reason);
            if (result != InventoryResult.Success)
            {
                GameLog.Warning("Processing", "The crusher could not crush " + amount + " kg: " + result + ".");
                return 0;
            }
            return amount;
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson() => JsonUtility.ToJson(new CrusherWorkSaveData { on = IsOn });

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out CrusherWorkSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            IsOn = data.on;
        }

        /// <summary>Switched on (also used when a save has no crusher section).</summary>
        public void ResetToNewGame()
        {
            IsOn = true;
        }

        private static bool TryParse(string json, int version, out CrusherWorkSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported crusher data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Crusher data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<CrusherWorkSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Crusher data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Crusher data is missing.";
                return false;
            }
            error = null;
            return true;
        }
    }
}
