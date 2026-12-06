using System.Collections.Generic;
using System.Linq;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Finds config assets by their DefinitionId (e.g. when a save file says "this vein came from vein.test_a").
    /// Built from a list of definitions; refuses null entries and duplicate ids.
    /// (설정 카드 키로 카드를 찾는 목록)
    /// </summary>
    public sealed class DefinitionCatalog
    {
        private readonly Dictionary<string, GameDefinition> _byId;

        private DefinitionCatalog(Dictionary<string, GameDefinition> byId)
        {
            _byId = byId;
        }

        public int Count => _byId.Count;

        /// <summary>Creates a catalog, or returns null with an error when the list is invalid.</summary>
        public static DefinitionCatalog TryCreate(IEnumerable<GameDefinition> definitions, out string error)
        {
            var list = definitions?.ToList() ?? new List<GameDefinition>();

            if (list.Any(d => d == null))
            {
                error = "Definition list contains an empty entry.";
                return null;
            }

            var missingId = list.FirstOrDefault(d => string.IsNullOrWhiteSpace(d.DefinitionId));
            if (missingId != null)
            {
                error = "Definition '" + missingId.name + "' has no id.";
                return null;
            }

            var duplicate = list.GroupBy(d => d.DefinitionId).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null)
            {
                error = "Duplicate definition id '" + duplicate.Key + "'.";
                return null;
            }

            error = null;
            return new DefinitionCatalog(list.ToDictionary(d => d.DefinitionId));
        }

        /// <summary>Finds a definition of the given type. False if missing or of another type.</summary>
        public bool TryGet<T>(string definitionId, out T definition) where T : GameDefinition
        {
            if (definitionId != null && _byId.TryGetValue(definitionId, out GameDefinition found) && found is T typed)
            {
                definition = typed;
                return true;
            }
            definition = null;
            return false;
        }
    }
}
