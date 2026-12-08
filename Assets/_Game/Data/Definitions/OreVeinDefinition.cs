using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed properties of an ore vein type (GAME_DESIGN 5 "광맥과 채굴"). Detailed in STEP 045.
    /// (광맥 설정: 매장량, 금 품위, 경도, 채굴 난이도, 최대 작업 인원)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Ore Vein Definition", fileName = "Vein_New")]
    public sealed class OreVeinDefinition : GameDefinition
    {
        /// <summary>Smallest grade: grades are stored to 0.001 g/t (STEP 041).</summary>
        public const float MinGradeGramsPerTon = 0.001f;
        public const float MaxGradeGramsPerTon = 1000f;
        public const int MaxHardness = 10;
        public const int MaxDifficulty = 10;
        public const int MaxWorkersLimit = 20;

        [Tooltip("Total ore in the vein at the start, in tonnes.")]
        [Min(0)] [SerializeField] private float _totalReserveTons = 1000f;

        [Tooltip("Gold content in grams per tonne of ore (g/t).")]
        [Min(0)] [SerializeField] private float _goldGradeGramsPerTon = 5f;

        [Tooltip("Rock hardness 1 (soft) to 10 (very hard). Harder rock mines slower.")]
        [Range(1, MaxHardness)] [SerializeField] private int _rockHardness = 3;

        [Tooltip("Mining difficulty 1 (easy) to 10 (very hard).")]
        [Range(1, MaxDifficulty)] [SerializeField] private int _miningDifficulty = 3;

        [Tooltip("How many workers can mine this vein at once.")]
        [Range(1, MaxWorkersLimit)] [SerializeField] private int _maxWorkers = 3;

        public float TotalReserveTons => _totalReserveTons;
        public float GoldGradeGramsPerTon => _goldGradeGramsPerTon;

        /// <summary>Reserve in kilograms (STEP 041 base unit), nearest kg. 0 if the value is invalid.</summary>
        public long TotalReserveKilograms => ResourceUnits.TryFromDisplayNearest(_totalReserveTons, out long kg) ? kg : 0;

        /// <summary>Grade as an exact <see cref="OreGrade"/> (nearest 0.001 g/t). Zero if the value is invalid.</summary>
        public OreGrade GoldGrade => OreGrade.TryFromGramsPerTonne(_goldGradeGramsPerTon, out OreGrade grade) ? grade : OreGrade.Zero;

        public int RockHardness => _rockHardness;
        public int MiningDifficulty => _miningDifficulty;
        public int MaxWorkers => _maxWorkers;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.Positive(errors, "Total reserve (t)", _totalReserveTons);
            DefinitionChecks.ResourceAmount(errors, "Total reserve (t)", _totalReserveTons);
            DefinitionChecks.InRange(errors, "Gold grade (g/t)", _goldGradeGramsPerTon, MinGradeGramsPerTon, MaxGradeGramsPerTon);
            DefinitionChecks.InRange(errors, "Rock hardness", _rockHardness, 1, MaxHardness);
            DefinitionChecks.InRange(errors, "Mining difficulty", _miningDifficulty, 1, MaxDifficulty);
            DefinitionChecks.InRange(errors, "Max workers", _maxWorkers, 1, MaxWorkersLimit);
        }
    }
}
