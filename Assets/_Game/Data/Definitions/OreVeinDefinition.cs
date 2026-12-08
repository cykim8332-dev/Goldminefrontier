using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed properties of an ore vein type (GAME_DESIGN 5 "광맥과 채굴", STEP 045).
    /// Every vein card can have its own reserve, grade, hardness, difficulty and worker limit;
    /// <see cref="GameDefinition.Validate"/> reports any value outside the allowed range.
    /// (광맥 설정 카드: 매장량, 금 품위, 암석 경도, 채굴 난이도, 최대 작업 인원과 범위 검사)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Ore Vein Definition", fileName = "Vein_New")]
    public sealed class OreVeinDefinition : GameDefinition
    {
        /// <summary>Smallest and largest reserve a vein card may have, in tonnes.</summary>
        public const float MinReserveTons = 1f;
        public const float MaxReserveTons = 100000f;

        /// <summary>Smallest grade: grades are stored to 0.001 g/t (STEP 041).</summary>
        public const float MinGradeGramsPerTon = 0.001f;
        public const float MaxGradeGramsPerTon = 1000f;

        /// <summary>Hardness and difficulty both run from 1 (easiest) to 10 (hardest).</summary>
        public const int MinLevel = 1;
        public const int MaxHardness = 10;
        public const int MaxDifficulty = 10;

        public const int MaxWorkersLimit = 20;

        [Tooltip("Total ore in the vein at the start, in tonnes (1 to 100,000).")]
        [Min(0)] [SerializeField] private float _totalReserveTons = 1000f;

        [Tooltip("Gold content in grams per tonne of ore (g/t), 0.001 to 1,000.")]
        [Min(0)] [SerializeField] private float _goldGradeGramsPerTon = 5f;

        [Tooltip("Rock hardness 1 (soft) to 10 (very hard). Harder rock mines slower (used from STEP 049).")]
        [Range(MinLevel, MaxHardness)] [SerializeField] private int _rockHardness = 3;

        [Tooltip("Mining difficulty 1 (easy) to 10 (very hard): how demanding the work is (used from STEP 049).")]
        [Range(MinLevel, MaxDifficulty)] [SerializeField] private int _miningDifficulty = 3;

        [Tooltip("How many workers can mine this vein at once (1 to 20).")]
        [Range(1, MaxWorkersLimit)] [SerializeField] private int _maxWorkers = 3;

        public float TotalReserveTons => _totalReserveTons;
        public float GoldGradeGramsPerTon => _goldGradeGramsPerTon;

        /// <summary>Reserve in kilograms (STEP 041 base unit), nearest kg. 0 if the value is invalid.</summary>
        public long TotalReserveKilograms => ResourceUnits.TryFromDisplayNearest(_totalReserveTons, out long kg) ? kg : 0;

        /// <summary>Grade as an exact <see cref="OreGrade"/> (nearest 0.001 g/t). Zero if the value is invalid.</summary>
        public OreGrade GoldGrade => OreGrade.TryFromGramsPerTonne(_goldGradeGramsPerTon, out OreGrade grade) ? grade : OreGrade.Zero;

        /// <summary>All the gold in the full reserve, in milligrams (rounded down). 0 if a value is invalid.</summary>
        public long TotalGoldMilligrams => GoldGrade.TryGoldIn(TotalReserveKilograms, out long mg) ? mg : 0;

        public int RockHardness => _rockHardness;
        public int MiningDifficulty => _miningDifficulty;
        public int MaxWorkers => _maxWorkers;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.InRange(errors, "Total reserve (t)", _totalReserveTons, MinReserveTons, MaxReserveTons);
            DefinitionChecks.ResourceAmount(errors, "Total reserve (t)", _totalReserveTons);
            DefinitionChecks.InRange(errors, "Gold grade (g/t)", _goldGradeGramsPerTon, MinGradeGramsPerTon, MaxGradeGramsPerTon);
            DefinitionChecks.InRange(errors, "Rock hardness", _rockHardness, MinLevel, MaxHardness);
            DefinitionChecks.InRange(errors, "Mining difficulty", _miningDifficulty, MinLevel, MaxDifficulty);
            DefinitionChecks.InRange(errors, "Max workers", _maxWorkers, 1, MaxWorkersLimit);
        }
    }
}
