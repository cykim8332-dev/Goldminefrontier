using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Basic mining numbers (STEP 049, developer decisions: 0.5 t per worker per game hour on the softest rock;
    /// efficiency falls in a straight line from 100% at hardness 1 to 40% at hardness 10).
    /// STEP 065 (developer decision: strength softens the hardness loss): a miner with strength 100 is spared
    /// <see cref="StrengthReliefPercent"/>% of what hard rock takes away; strength 0 suffers all of it.
    /// (기본 채굴 설정: 광부 1명·경도 1 기준 시간당 채굴량, 경도에 따른 효율(가장 무른 암석 ~ 가장 단단한 암석), 근력이 경도 감소를 줄이는 비율)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Mining Definition", fileName = "Mining_New")]
    public sealed class MiningDefinition : GameDefinition
    {
        public const float MaxTonsPerWorkerHour = 100f;

        [Tooltip("Ore one worker mines in one game hour on the softest rock (hardness 1), in tonnes.")]
        [Min(0)] [SerializeField] private float _baseTonsPerWorkerHour = 0.5f;

        [Tooltip("Mining efficiency on the softest rock (hardness 1), percent.")]
        [Range(1, 100)] [SerializeField] private int _softestEfficiencyPercent = 100;

        [Tooltip("Mining efficiency on the hardest rock (hardness 10), percent. Hardness in between is a straight line.")]
        [Range(1, 100)] [SerializeField] private int _hardestEfficiencyPercent = 40;

        [Tooltip("STEP 065: part of the hardness loss a miner with strength 100 is spared, percent (strength 50 = half of it).")]
        [Range(0, 100)] [SerializeField] private int _strengthReliefPercent = 50;

        public float BaseTonsPerWorkerHour => _baseTonsPerWorkerHour;

        /// <summary>Base rate in kg per worker per game hour (nearest kg). 0 if the value is invalid.</summary>
        public long BaseKilogramsPerWorkerHour => ResourceUnits.TryFromDisplayNearest(_baseTonsPerWorkerHour, out long kg) ? kg : 0;

        public int SoftestEfficiencyPercent => _softestEfficiencyPercent;
        public int HardestEfficiencyPercent => _hardestEfficiencyPercent;
        public int StrengthReliefPercent => _strengthReliefPercent;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.InRange(errors, "Base tonnes per worker hour", _baseTonsPerWorkerHour, 0.001, MaxTonsPerWorkerHour);
            DefinitionChecks.InRange(errors, "Softest efficiency (%)", _softestEfficiencyPercent, 1, 100);
            DefinitionChecks.InRange(errors, "Hardest efficiency (%)", _hardestEfficiencyPercent, 1, 100);
            DefinitionChecks.MinNotAboveMax(errors, "Hardest vs softest efficiency", _hardestEfficiencyPercent, _softestEfficiencyPercent);
            DefinitionChecks.InRange(errors, "Strength relief (%)", _strengthReliefPercent, 0, 100);
        }
    }
}
