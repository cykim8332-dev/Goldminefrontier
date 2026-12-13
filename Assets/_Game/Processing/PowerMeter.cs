using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Power used by the crusher and the gold plant (STEP 087; developer decision: by the tonnes processed — crusher $2 a tonne, gold
    /// plant $3 a tonne). <see cref="AddCrushed"/> / <see cref="AddProcessed"/> count each minute's work in thousandths of a dollar; at
    /// midnight the central ledger takes the whole dollars and the part of a dollar is carried to the next day, so nothing is lost or
    /// billed twice. Saved as "processing.power". (전력비: 처리한 t만큼 쌓아 두었다가 자정에 청구, $1 미만은 다음 날로)
    /// </summary>
    public sealed class PowerMeter : IOperatingCostSource, ISaveable
    {
        public PowerMeter(long crushDollarsPerTonne, long plantDollarsPerTonne)
        {
            if (crushDollarsPerTonne < 0 || plantDollarsPerTonne < 0 || crushDollarsPerTonne > 1000 || plantDollarsPerTonne > 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(crushDollarsPerTonne), "Power prices must be $0 to $1,000 a tonne.");
            }
            CrushDollarsPerTonne = crushDollarsPerTonne;
            PlantDollarsPerTonne = plantDollarsPerTonne;
        }

        public OperatingCostKind Kind => OperatingCostKind.Power;

        public string SaveKey => "processing.power";

        public int SaveDataVersion => 1;

        public long CrushDollarsPerTonne { get; }

        public long PlantDollarsPerTonne { get; }

        /// <summary>Power used and not billed yet, thousandths of a dollar ($1 = 1,000; 1 kg crushed at $2/t = 2).</summary>
        public long MilliDollars { get; private set; }

        /// <summary>Whole dollars due now (the part of a dollar stays).</summary>
        public long DueDollars => MilliDollars / 1000;

        /// <summary>Counts raw ore crushed, kg.</summary>
        public void AddCrushed(long kilograms) => Add(kilograms, CrushDollarsPerTonne);

        /// <summary>Counts crushed ore processed by the gold plant, kg.</summary>
        public void AddProcessed(long kilograms) => Add(kilograms, PlantDollarsPerTonne);

        private void Add(long kilograms, long dollarsPerTonne)
        {
            if (kilograms <= 0)
            {
                return;
            }
            long add = kilograms * dollarsPerTonne; // kg x $/t = thousandths of a dollar; a minute is at most 10 t
            MilliDollars = MilliDollars > long.MaxValue - add ? long.MaxValue : MilliDollars + add;
        }

        /// <summary>The whole dollars of power used since the last bill (any number of days); the part of a dollar is kept.</summary>
        public long TakeDueCost(int days)
        {
            long due = Math.Min(DueDollars, Money.MaxAmount);
            MilliDollars -= due * 1000;
            return due;
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson() => JsonUtility.ToJson(new PowerMeterSaveData { milliDollars = MilliDollars });

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out PowerMeterSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            MilliDollars = data.milliDollars;
        }

        /// <summary>Nothing used yet.</summary>
        public void ResetToNewGame() => MilliDollars = 0;

        private static bool TryParse(string json, int version, out PowerMeterSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported power meter data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Power meter data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<PowerMeterSaveData>(json);
            }
            catch (Exception e)
            {
                error = "Power meter data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null || data.milliDollars < 0)
            {
                error = "Power meter data is missing or negative.";
                data = null;
                return false;
            }
            error = null;
            return true;
        }
    }
}
