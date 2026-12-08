using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// One place on the map where a new game has an ore vein (STEP 047): a site key plus the vein card.
    /// The site key links the vein's state (OreVeinState.SiteKey) with the vein object in the scene (OreVeinView.SiteKey),
    /// and is saved, so it must not change once players have saves.
    /// (지도 위 광맥 자리: 자리 이름 + 광맥 카드. 자리 이름으로 광맥 상태와 장면 물체를 연결)
    /// </summary>
    [Serializable]
    public sealed class VeinSite
    {
        private static readonly Regex KeyPattern = new Regex(@"^[a-z0-9_]+$");

        [Tooltip("Unique name of this place on the map, e.g. test_a (lowercase, digits, '_'). Same as on the vein object.")]
        [SerializeField] private string _siteKey = "";

        [Tooltip("Vein card used for this place.")]
        [SerializeField] private OreVeinDefinition _definition;

        public VeinSite()
        {
        }

        public VeinSite(string siteKey, OreVeinDefinition definition)
        {
            _siteKey = siteKey;
            _definition = definition;
        }

        public string SiteKey => _siteKey;

        public OreVeinDefinition Definition => _definition;

        /// <summary>True for a usable site key (not empty, lowercase letters, digits and '_').</summary>
        public static bool IsValidKey(string siteKey) => !string.IsNullOrEmpty(siteKey) && KeyPattern.IsMatch(siteKey);

        /// <summary>Adds a readable message for each problem.</summary>
        public void Validate(List<string> errors)
        {
            if (!IsValidKey(_siteKey))
            {
                errors.Add("Vein site key '" + _siteKey + "' must use lowercase letters, digits and '_'.");
            }
            if (_definition == null)
            {
                errors.Add("Vein site '" + _siteKey + "' has no vein card.");
            }
            else
            {
                List<string> cardErrors = _definition.Validate();
                if (cardErrors.Count > 0)
                {
                    errors.Add("Vein site '" + _siteKey + "' card " + _definition.name + ": " + string.Join(" ", cardErrors));
                }
            }
        }
    }
}
