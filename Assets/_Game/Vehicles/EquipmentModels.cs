using System;
using System.Collections.Generic;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// The equipment models the game can buy (STEP 068): built from the equipment cards, checked once — an empty entry, an invalid card,
    /// two cards with the same key or no card at all is refused. Find a model by its card key (saves keep only the key).
    /// (구매할 수 있는 장비 모델 목록: 카드 검사 후 키로 찾기)
    /// </summary>
    public sealed class EquipmentModels
    {
        private readonly Dictionary<string, EquipmentDefinition> _cards;
        private readonly Dictionary<string, EquipmentStats> _stats;
        private readonly List<EquipmentDefinition> _order;

        private EquipmentModels(List<EquipmentDefinition> order)
        {
            _order = order;
            _cards = new Dictionary<string, EquipmentDefinition>(StringComparer.Ordinal);
            _stats = new Dictionary<string, EquipmentStats>(StringComparer.Ordinal);
            foreach (EquipmentDefinition card in order)
            {
                EquipmentStats.TryFrom(card, out EquipmentStats stats);
                _cards[card.DefinitionId] = card;
                _stats[card.DefinitionId] = stats;
            }
        }

        /// <summary>Number of models.</summary>
        public int Count => _order.Count;

        /// <summary>The cards in list (Inspector) order.</summary>
        public IReadOnlyList<EquipmentDefinition> Cards => _order;

        /// <summary>
        /// Creates the list, or returns null and fills <paramref name="errors"/> when a card entry is empty or invalid, two different cards
        /// share a key, or there is no card. The same card listed twice counts once.
        /// </summary>
        public static EquipmentModels TryCreate(IEnumerable<EquipmentDefinition> cards, List<string> errors)
        {
            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors));
            }
            int before = errors.Count;
            var order = new List<EquipmentDefinition>();
            var byKey = new Dictionary<string, EquipmentDefinition>(StringComparer.Ordinal);
            foreach (EquipmentDefinition card in cards ?? Array.Empty<EquipmentDefinition>())
            {
                if (card == null)
                {
                    errors.Add("An equipment card entry is empty.");
                    continue;
                }
                List<string> cardErrors = card.Validate();
                if (cardErrors.Count > 0)
                {
                    errors.Add("Equipment card " + card.name + ": " + string.Join(" ", cardErrors));
                    continue;
                }
                if (byKey.TryGetValue(card.DefinitionId, out EquipmentDefinition other))
                {
                    if (other != card)
                    {
                        errors.Add("Two different equipment cards use the key '" + card.DefinitionId + "'.");
                    }
                    continue;
                }
                byKey[card.DefinitionId] = card;
                order.Add(card);
            }
            if (order.Count == 0 && errors.Count == before)
            {
                errors.Add("No equipment cards.");
            }
            return errors.Count > before ? null : new EquipmentModels(order);
        }

        /// <summary>The card with this key, or null.</summary>
        public EquipmentDefinition FindCard(string modelId) =>
            modelId != null && _cards.TryGetValue(modelId, out EquipmentDefinition card) ? card : null;

        /// <summary>The numbers of the model with this key; false (invalid default) when unknown.</summary>
        public bool TryGetStats(string modelId, out EquipmentStats stats)
        {
            if (modelId != null && _stats.TryGetValue(modelId, out stats))
            {
                return true;
            }
            stats = default;
            return false;
        }
    }
}
