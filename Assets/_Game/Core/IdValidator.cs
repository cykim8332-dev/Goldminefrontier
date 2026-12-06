using System.Collections.Generic;
using System.Linq;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Checks a set of ids (for example everything loaded from a save file) for problems.
    /// (불러온 ID 목록에서 중복·잘못된 ID를 찾는다)
    /// </summary>
    public static class IdValidator
    {
        /// <summary>Ids that appear more than once.</summary>
        public static List<GameId> FindDuplicates(IEnumerable<GameId> ids)
        {
            return ids.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        }

        /// <summary>
        /// Returns null when all ids are valid and unique, otherwise a readable problem description.
        /// </summary>
        public static string Check(IEnumerable<GameId> ids)
        {
            List<GameId> list = ids.ToList();

            int invalid = list.Count(id => !id.IsValid);
            if (invalid > 0)
            {
                return invalid + " invalid id(s) (None or non-positive number).";
            }

            List<GameId> duplicates = FindDuplicates(list);
            if (duplicates.Count > 0)
            {
                return "Duplicate id(s): " + string.Join(", ", duplicates) + ".";
            }

            return null;
        }
    }
}
