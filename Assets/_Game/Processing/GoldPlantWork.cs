using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// The gold processing plant (STEP 084, ISaveable "processing.gold_plant"; developer decisions: 85% recovery, 1 t per game minute,
    /// works by itself with an On/Off switch). Every game minute <see cref="PassMinute"/> takes up to <see cref="KilogramsPerMinute"/> of
    /// crushed ore straight from the crusher output next door and, in ONE inventory transaction (<see cref="Inventory.TryExtractGold"/>),
    /// puts the recovered part of its gold into the gold vault; the rest leaves with the tailings. The gold is worked out by
    /// <see cref="GoldRecovery"/>, carrying parts of a milligram to the next batch. When the vault has no room nothing changes and the
    /// plant shows <see cref="GoldPlantState.VaultFull"/>. STEP 085 (developer decision): when the vault has room for only part of a minute's
    /// gold the plant processes the most ore whose gold still fits, so the vault fills right up; only when not even 1 kg fits does it wait,
    /// leaving the ore and its gold in the crusher output until room is made (nothing is ever lost).
    /// (금 가공 시설: 1분마다 쇄석기 출구의 가공 광석 최대 1 t → 금의 85%를 금 창고로, 나머지는 광미)
    /// </summary>
    public sealed class GoldPlantWork : ISaveable
    {
        public const string Reason = "processing.gold";

        private readonly Inventory _inventory;
        private readonly Func<GameId> _feed;
        private readonly Func<GameId> _vault;
        private readonly Func<GameId> _newTransactionId;
        private long _blockedGold = -1; // gold of the batch the vault could not take, or -1
        private bool _workedLastMinute; // the crusher refills the output in the same minute, so an empty feed can still mean working

        public GoldPlantWork(Inventory inventory, Func<GameId> feed, Func<GameId> vault, Func<GameId> newTransactionId,
            long kilogramsPerMinute, int recoveryPermille)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _feed = feed ?? throw new ArgumentNullException(nameof(feed));
            _vault = vault ?? throw new ArgumentNullException(nameof(vault));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            if (kilogramsPerMinute <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kilogramsPerMinute), "The plant must process some ore each minute.");
            }
            if (!GoldRecovery.IsValidRecovery(recoveryPermille))
            {
                throw new ArgumentOutOfRangeException(nameof(recoveryPermille), "Recovery must be 1 to 1,000 permille.");
            }
            BaseKilogramsPerMinute = kilogramsPerMinute;
            RecoveryPermille = recoveryPermille;
        }

        public string SaveKey => "processing.gold_plant";

        public int SaveDataVersion => 1;

        /// <summary>Crushed ore processed per game minute at most, kg.</summary>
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

        /// <summary>Gold recovery, permille (850 = 85%).</summary>
        public int RecoveryPermille { get; }

        /// <summary>Whether the plant is switched on (new game: on).</summary>
        public bool IsOn { get; private set; } = true;

        /// <summary>Gold remainder waiting for the next batch, 1/1000 mg (0–999).</summary>
        public long Carry { get; private set; }

        /// <summary>Gold put into the vault so far, mg.</summary>
        public long GoldMade { get; private set; }

        /// <summary>Crushed ore processed so far, kg.</summary>
        public long OreProcessed { get; private set; }

        /// <summary>Crushed ore the plant can take (in the crusher output), kg.</summary>
        public long FeedKilograms => _inventory.GetAmount(_feed(), ResourceType.CrushedOre);

        /// <summary>What the plant does now. Processing also while the output is empty if ore was processed in the last minute (the crusher
        /// fills the output and the plant empties it in the same minute).</summary>
        public GoldPlantState State
        {
            get
            {
                if (!IsOn)
                {
                    return GoldPlantState.Off;
                }
                if (FeedKilograms <= 0)
                {
                    return _workedLastMinute ? GoldPlantState.Processing : GoldPlantState.NoOre;
                }
                return _blockedGold >= 0 && _inventory.GetFreeSpace(_vault(), ResourceType.Gold) < _blockedGold
                    ? GoldPlantState.VaultFull : GoldPlantState.Processing;
            }
        }

        /// <summary>Switches the plant on or off. True if it changed.</summary>
        public bool SetOn(bool on)
        {
            if (IsOn == on)
            {
                return false;
            }
            IsOn = on;
            _workedLastMinute = false;
            GameLog.Info("Processing", "Gold plant switched " + (on ? "on." : "off."));
            return true;
        }

        /// <summary>One game minute of gold extraction. Returns the gold put into the vault, mg (0 when stopped or the ore had none).</summary>
        public long PassMinute()
        {
            _workedLastMinute = false;
            if (!IsOn)
            {
                return 0;
            }
            GameId feed = _feed();
            GameId vault = _vault();
            long pile = _inventory.GetAmount(feed, ResourceType.CrushedOre);
            long amount = Math.Min(KilogramsPerMinute, pile);
            if (amount <= 0)
            {
                return 0;
            }
            long oreGold = _inventory.GetOreGold(feed, ResourceType.CrushedOre);
            long share = OreBatch.GoldShare(pile, oreGold, amount);
            if (!GoldRecovery.TryRecover(share, RecoveryPermille, Carry, out long gold, out long carry))
            {
                GameLog.Warning("Processing", "Gold recovery could not be worked out for " + share + " mg.");
                return 0;
            }
            long free = _inventory.GetFreeSpace(vault, ResourceType.Gold);
            if (free < gold)
            {
                // STEP 085: process only as much ore as the vault has room for (largest kg whose recovered gold fits)
                long fits = LargestAmountThatFits(pile, oreGold, amount, free);
                if (fits <= 0)
                {
                    _blockedGold = Recover(pile, oreGold, 1, out _); // nothing is taken; the ore and its gold wait in the crusher output
                    return 0;
                }
                amount = fits;
                share = OreBatch.GoldShare(pile, oreGold, amount);
                GoldRecovery.TryRecover(share, RecoveryPermille, Carry, out gold, out carry);
            }
            InventoryResult result = _inventory.TryExtractGold(_newTransactionId(), feed, ResourceType.CrushedOre, amount, vault, gold, Reason);
            if (result != InventoryResult.Success)
            {
                if (result == InventoryResult.NotEnoughSpace)
                {
                    _blockedGold = gold;
                }
                else
                {
                    GameLog.Warning("Processing", "The gold plant could not process " + amount + " kg: " + result + ".");
                }
                return 0;
            }
            _blockedGold = -1;
            Carry = carry;
            _workedLastMinute = true;
            GoldMade += gold;
            OreProcessed += amount;
            return gold;
        }

        /// <summary>Recovered gold (mg) of taking <paramref name="kilograms"/> from a pile, or -1 if it cannot be worked out.</summary>
        private long Recover(long pile, long pileGold, long kilograms, out long carry)
        {
            long share = OreBatch.GoldShare(pile, pileGold, kilograms);
            return GoldRecovery.TryRecover(share, RecoveryPermille, Carry, out long gold, out carry) ? gold : -1;
        }

        /// <summary>The most ore (kg, 0..<paramref name="most"/>) whose recovered gold fits in <paramref name="freeGold"/> mg. The gold only
        /// grows with the amount, so a halving search finds it.</summary>
        private long LargestAmountThatFits(long pile, long pileGold, long most, long freeGold)
        {
            long low = 0, high = most;
            while (low < high)
            {
                long mid = low + (high - low + 1) / 2;
                long gold = Recover(pile, pileGold, mid, out _);
                if (gold >= 0 && gold <= freeGold)
                {
                    low = mid;
                }
                else
                {
                    high = mid - 1;
                }
            }
            return low;
        }

        // ---------- Saving (ISaveable) ----------


        public string CaptureJson() => JsonUtility.ToJson(new GoldPlantWorkSaveData
        {
            on = IsOn, carry = Carry, goldMade = GoldMade, oreProcessed = OreProcessed,
        });

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out GoldPlantWorkSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            IsOn = data.on;
            Carry = data.carry;
            GoldMade = data.goldMade;
            OreProcessed = data.oreProcessed;
            _blockedGold = -1;
            _workedLastMinute = false;
        }

        /// <summary>On, nothing made, no remainder (also used when a save has no plant section).</summary>
        public void ResetToNewGame()
        {
            IsOn = true;
            Carry = 0;
            GoldMade = 0;
            OreProcessed = 0;
            _blockedGold = -1;
            _workedLastMinute = false;
        }

        private static bool TryParse(string json, int version, out GoldPlantWorkSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported gold plant data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Gold plant data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<GoldPlantWorkSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Gold plant data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Gold plant data is missing.";
                return false;
            }
            if (data.carry < 0 || data.carry >= GoldRecovery.FullPermille)
            {
                error = "Gold remainder " + data.carry + " is outside 0 to 999.";
                return false;
            }
            if (!ResourceUnits.IsValidAmount(data.goldMade) || !ResourceUnits.IsValidAmount(data.oreProcessed))
            {
                error = "Gold plant totals are invalid.";
                return false;
            }
            error = null;
            return true;
        }
    }
}
