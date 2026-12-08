using System;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// A lot of ore that moves as one piece (STEP 050): its own OreBatch id, weight (kg), gold content (mg) and the vein it
    /// came from (None when it is a mix of several veins). It carries gold CONTENT, not a grade (rule 37), so splitting
    /// and mixing never create or lose gold: a part gets its share of the gold rounded down and the rest keeps the remainder;
    /// a mix adds weights and gold. Grade is calculated from the content when needed.
    /// Inside a storage, ore is one mixed pile (developer decision); batches are what leaves or enters it.
    /// (광석 배치: 고유 ID·무게·금 함유량·출처 광맥. 나누면 금도 무게 비율로(내림, 나머지는 남는 쪽), 섞으면 더함 → 금 총량 보존)
    /// </summary>
    public readonly struct OreBatch : IEquatable<OreBatch>
    {
        /// <summary>Most gold one kg of ore can hold: pure gold (1 kg = 1,000,000 mg), the same limit as OreGrade.</summary>
        public const long MaxGoldMilligramsPerKilogram = 1_000_000;

        private OreBatch(GameId id, long kilograms, long goldMilligrams, GameId sourceVeinId)
        {
            Id = id;
            Kilograms = kilograms;
            GoldMilligrams = goldMilligrams;
            SourceVeinId = sourceVeinId;
        }

        /// <summary>Batch id (EntityKind.OreBatch).</summary>
        public GameId Id { get; }

        /// <summary>Ore weight, kg (above 0).</summary>
        public long Kilograms { get; }

        /// <summary>Gold in this ore, mg.</summary>
        public long GoldMilligrams { get; }

        /// <summary>Vein the ore came from, or None for a mix of several veins.</summary>
        public GameId SourceVeinId { get; }

        /// <summary>False for the default value.</summary>
        public bool IsValid => Id.IsValid && Kilograms > 0;

        /// <summary>Grade from the content (rounded down to 0.001 g/t).</summary>
        public OreGrade Grade => OreGrade.TryFromContent(Kilograms, GoldMilligrams, out OreGrade grade) ? grade : OreGrade.Zero;

        /// <summary>True when <paramref name="goldMilligrams"/> of gold can be in <paramref name="kilograms"/> of ore (0 ore holds 0 gold).</summary>
        public static bool IsValidContent(long kilograms, long goldMilligrams)
        {
            if (!ResourceUnits.IsValidAmount(kilograms) || !ResourceUnits.IsValidAmount(goldMilligrams))
            {
                return false;
            }
            return (decimal)goldMilligrams <= (decimal)kilograms * MaxGoldMilligramsPerKilogram;
        }

        /// <summary>
        /// Gold that goes with <paramref name="takeKilograms"/> out of a lot of <paramref name="kilograms"/> holding
        /// <paramref name="goldMilligrams"/>: the weight share, rounded down (the rest stays with the remaining ore). 0 for invalid input.
        /// </summary>
        public static long GoldShare(long kilograms, long goldMilligrams, long takeKilograms)
        {
            if (kilograms <= 0 || takeKilograms <= 0 || takeKilograms > kilograms || goldMilligrams <= 0)
            {
                return 0;
            }
            if (takeKilograms == kilograms)
            {
                return goldMilligrams;
            }
            return (long)decimal.Floor((decimal)goldMilligrams * takeKilograms / kilograms);
        }

        /// <summary>Creates a batch. False for an id that is not an OreBatch id, no ore, or impossible gold content.</summary>
        public static bool TryCreate(GameId id, long kilograms, long goldMilligrams, GameId sourceVeinId, out OreBatch batch)
        {
            batch = default;
            if (!id.IsValid || id.Kind != EntityKind.OreBatch || kilograms <= 0 || !IsValidContent(kilograms, goldMilligrams)
                || (sourceVeinId != GameId.None && (!sourceVeinId.IsValid || sourceVeinId.Kind != EntityKind.OreVein)))
            {
                return false;
            }
            batch = new OreBatch(id, kilograms, goldMilligrams, sourceVeinId);
            return true;
        }

        /// <summary>
        /// Splits off <paramref name="takeKilograms"/> as a new batch with <paramref name="takenId"/>; the rest keeps this id.
        /// Taken gold = weight share rounded down; the rest keeps the remainder, so taken + rest = this exactly.
        /// False (nothing made) unless 0 &lt; take &lt; weight and the id is a new OreBatch id.
        /// </summary>
        public bool TrySplit(long takeKilograms, GameId takenId, out OreBatch taken, out OreBatch rest)
        {
            taken = default;
            rest = default;
            if (!IsValid || takeKilograms <= 0 || takeKilograms >= Kilograms || takenId == Id)
            {
                return false;
            }
            long takenGold = GoldShare(Kilograms, GoldMilligrams, takeKilograms);
            if (!TryCreate(takenId, takeKilograms, takenGold, SourceVeinId, out taken))
            {
                return false;
            }
            rest = new OreBatch(Id, Kilograms - takeKilograms, GoldMilligrams - takenGold, SourceVeinId);
            return true;
        }

        /// <summary>
        /// Mixes two batches into one with <paramref name="mixedId"/>: weights and gold add up exactly. The source stays only
        /// when both came from the same vein; otherwise it is None. False for invalid batches or a total above the limits.
        /// </summary>
        public static bool TryMix(OreBatch a, OreBatch b, GameId mixedId, out OreBatch mixed)
        {
            mixed = default;
            if (!a.IsValid || !b.IsValid || a.Id == b.Id
                || !ResourceUnits.TryAdd(a.Kilograms, b.Kilograms, out long kg)
                || !ResourceUnits.TryAdd(a.GoldMilligrams, b.GoldMilligrams, out long gold))
            {
                return false;
            }
            GameId source = a.SourceVeinId == b.SourceVeinId ? a.SourceVeinId : GameId.None;
            return TryCreate(mixedId, kg, gold, source, out mixed);
        }

        public bool Equals(OreBatch other) => Id == other.Id && Kilograms == other.Kilograms
            && GoldMilligrams == other.GoldMilligrams && SourceVeinId == other.SourceVeinId;

        public override bool Equals(object obj) => obj is OreBatch other && Equals(other);

        public override int GetHashCode() => Id.GetHashCode() ^ Kilograms.GetHashCode() ^ GoldMilligrams.GetHashCode();

        public override string ToString() => Id + " " + ResourceUnits.Format(ResourceType.RawOre, Kilograms) + ", gold "
            + ResourceUnits.Format(ResourceType.Gold, GoldMilligrams) + " (" + Grade + ") from " + SourceVeinId;
    }
}
