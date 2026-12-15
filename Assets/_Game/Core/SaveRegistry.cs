using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Every part of the game that goes into the save file (STEP 107). Systems add their <see cref="ISaveable"/> parts when they
    /// start (one per save key — adding the same key again replaces the old one) and take them out when they stop; the save code
    /// turns <see cref="All"/> into one save text and back. (저장 대상 목록: 시스템이 시작할 때 등록, 저장·복원은 이 목록 전체로)
    /// </summary>
    public sealed class SaveRegistry
    {
        private readonly SortedDictionary<string, ISaveable> _byKey = new SortedDictionary<string, ISaveable>(StringComparer.Ordinal);

        /// <summary>The parts in save-key order.</summary>
        public IEnumerable<ISaveable> All => _byKey.Values;

        public int Count => _byKey.Count;

        /// <summary>The save keys in order (for logs and tests).</summary>
        public IEnumerable<string> Keys => _byKey.Keys;

        public bool Contains(string key) => key != null && _byKey.ContainsKey(key);

        public bool TryGet(string key, out ISaveable part) => _byKey.TryGetValue(key ?? "", out part);

        /// <summary>Adds the parts (null ones are skipped); a part with a key already listed replaces it.</summary>
        public void Register(params ISaveable[] parts)
        {
            foreach (ISaveable part in parts)
            {
                if (part != null && !string.IsNullOrEmpty(part.SaveKey))
                {
                    _byKey[part.SaveKey] = part;
                }
            }
        }

        /// <summary>Takes the parts out (only if they are the ones listed under their keys).</summary>
        public void Unregister(params ISaveable[] parts)
        {
            foreach (ISaveable part in parts)
            {
                if (part != null && _byKey.TryGetValue(part.SaveKey, out ISaveable listed) && ReferenceEquals(listed, part))
                {
                    _byKey.Remove(part.SaveKey);
                }
            }
        }
    }
}
