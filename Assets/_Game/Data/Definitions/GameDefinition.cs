using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Base class for all read-only balance/config assets (ScriptableObject).
    /// Runtime state never goes here (PROJECT_STRUCTURE 4.4-5); systems copy what they need.
    /// (모든 설정 카드의 공통 틀: 고유 키, 표시 이름, 값 검사)
    /// </summary>
    public abstract class GameDefinition : ScriptableObject
    {
        [Tooltip("Stable key used by save files, e.g. vein.test_a. Lowercase letters, digits, '_' and '.'. Never change after release.")]
        [SerializeField] private string _definitionId;

        [Tooltip("Name shown to the player (English first; localization later).")]
        [SerializeField] private string _displayName;

        /// <summary>Stable key that save files use to refer to this definition.</summary>
        public string DefinitionId => _definitionId;

        public string DisplayName => _displayName;

        /// <summary>Returns every problem found. An empty list means the asset is valid.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            DefinitionChecks.DefinitionIdFormat(errors, _definitionId);
            if (string.IsNullOrWhiteSpace(_displayName))
            {
                errors.Add("Display name is empty.");
            }
            ValidateValues(errors);
            return errors;
        }

        /// <summary>Add one message per invalid value. Use the helpers in <see cref="DefinitionChecks"/>.</summary>
        protected abstract void ValidateValues(List<string> errors);

#if UNITY_EDITOR
        // Runs when a value is edited in the Inspector: warn immediately instead of silently fixing.
        protected virtual void OnValidate()
        {
            List<string> errors = Validate();
            if (errors.Count > 0)
            {
                Debug.LogWarning("[Data] " + name + ": " + string.Join(" / ", errors), this);
            }
        }
#endif
    }
}
