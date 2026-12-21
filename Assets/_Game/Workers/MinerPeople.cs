using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The people miners can look like (STEP 114, developer decision: miners of one type are different people and only share the hard
    /// hat colour; technicians are always women). Any person can be any type. Looks only — no effect on stats or wages.
    /// (광부 인물 목록과 고르는 규칙: 겹치지 않게, 장비 전문가는 여성, 다른 유형은 이름의 성별대로)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Miner People", fileName = "MinerPeople_New")]
    public sealed class MinerPeople : ScriptableObject
    {
        /// <summary>"Not chosen yet" (also what saves from before STEP 114 hold).</summary>
        public const int None = 0;

        /// <summary>Largest person number a save may hold.</summary>
        public const int MaxNumber = 999;

        [SerializeField] private List<MinerPerson> _people = new List<MinerPerson>();

        public IReadOnlyList<MinerPerson> People => _people;

        /// <summary>The person with this number, or null.</summary>
        public MinerPerson Find(int number)
        {
            foreach (MinerPerson person in _people)
            {
                if (person.Number == number && person.Model != null)
                {
                    return person;
                }
            }
            return null;
        }

        /// <summary>
        /// The person a miner should look like. Keeps <paramref name="current"/> when it still fits. Otherwise somebody nobody else
        /// looks like, or the least used person when all are taken. <paramref name="woman"/>: true takes women only, false men only
        /// (the other ones while there is nobody of that kind yet), null anybody, men first. <paramref name="seed"/> varies who comes first.
        /// </summary>
        /// <param name="others">Person numbers of the other miners, one entry a miner.</param>
        public int Choose(int current, bool? woman, IReadOnlyCollection<int> others, long seed)
        {
            var women = new List<MinerPerson>();
            var men = new List<MinerPerson>();
            foreach (MinerPerson person in _people)
            {
                if (person.Model != null)
                {
                    (person.IsWoman ? women : men).Add(person);
                }
            }
            List<MinerPerson> first = woman == true ? women : men;
            List<MinerPerson> second = woman == true ? men : women;
            if (woman != null && first.Count > 0)
            {
                second = null;
            }
            MinerPerson now = Find(current);
            if (now != null && (second != null || now.IsWoman == woman))
            {
                return current;
            }
            int best = None, bestUses = int.MaxValue;
            foreach (List<MinerPerson> group in new[] { first, second })
            {
                for (int i = 0; group != null && i < group.Count; i++)
                {
                    int number = group[(int)((i + (seed & int.MaxValue)) % group.Count)].Number;
                    int uses = 0;
                    foreach (int other in others)
                    {
                        uses += other == number ? 1 : 0;
                    }
                    if (uses < bestUses)
                    {
                        best = number;
                        bestUses = uses;
                    }
                }
            }
            return best;
        }
    }
}
