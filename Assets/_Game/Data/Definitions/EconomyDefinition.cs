using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Global economy numbers. Money unit and limits are finalized in STEP 039; gold price in STEP 086.
    /// Gold produced (g) = ore processed (t) x grade (g/t) x recovery rate (GAME_DESIGN).
    /// (경제 설정: 시작 자금, 최대 자금, 금 가격, 금 회수율)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Economy Definition", fileName = "Economy_New")]
    public sealed class EconomyDefinition : GameDefinition
    {
        [Tooltip("Money at the start of a new game.")]
        [Min(0)] [SerializeField] private long _startingMoney = 10000;

        [Tooltip("Upper limit for money, to keep calculations safe.")]
        [Min(0)] [SerializeField] private long _maxMoney = 999_999_999_999;

        [Tooltip("Selling price per gram of gold.")]
        [Min(0)] [SerializeField] private long _goldPricePerGram = 60;

        [Tooltip("Share of the gold in the ore that processing recovers (0-1). 0.9 = 90%.")]
        [Range(0, 1)] [SerializeField] private float _goldRecoveryRate = 0.9f;

        public long StartingMoney => _startingMoney;
        public long MaxMoney => _maxMoney;
        public long GoldPricePerGram => _goldPricePerGram;
        public float GoldRecoveryRate => _goldRecoveryRate;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.NonNegative(errors, "Starting money", _startingMoney);
            DefinitionChecks.Positive(errors, "Max money", _maxMoney);
            DefinitionChecks.MinNotAboveMax(errors, "Starting money vs max money", _startingMoney, _maxMoney);
            DefinitionChecks.Positive(errors, "Gold price per gram", _goldPricePerGram);
            DefinitionChecks.InRange(errors, "Gold recovery rate", _goldRecoveryRate, 0.0001, 1);
        }
    }
}
