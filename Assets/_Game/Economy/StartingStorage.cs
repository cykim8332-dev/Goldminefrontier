using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// A storage the mine owns at the start of a new game (STEP 042): its name, the building settings card that gives
    /// what it holds and how much (capacity per resource), and what is already inside. Edited in the Inspector of
    /// <see cref="InventorySystem"/>. Linking to a placed building object comes with construction (STEP 090+).
    /// (새 게임 시작 저장소: 이름, 건물 설정 카드(담는 자원·용량), 처음 재고)
    /// </summary>
    [Serializable]
    public sealed class StartingStorage
    {
        [Tooltip("Name shown to the player, e.g. Gold Vault.")]
        [SerializeField] private string _name;

        [Tooltip("Building settings card: its category decides the resources, its storage capacity applies to each.")]
        [SerializeField] private BuildingDefinition _building;

        [Tooltip("Resources already inside at the start (screen units). Must fit the capacity.")]
        [SerializeField] private List<StartingStock> _startingStock = new List<StartingStock>();

        public StartingStorage()
        {
        }

        public StartingStorage(string name, BuildingDefinition building, params StartingStock[] startingStock)
        {
            _name = name;
            _building = building;
            _startingStock = new List<StartingStock>(startingStock ?? new StartingStock[0]);
        }

        public string Name => _name;

        public BuildingDefinition Building => _building;

        public IReadOnlyList<StartingStock> Stock => _startingStock;

        /// <summary>Converts to a <see cref="StorageSetup"/> in base units. Null (with reasons in errors) if invalid.</summary>
        public StorageSetup ToSetup(List<string> errors)
        {
            int before = errors.Count;
            if (_building == null)
            {
                errors.Add("Starting storage '" + _name + "' has no building settings card.");
                return null;
            }
            IReadOnlyList<ResourceType> resources = _building.StoredResources;
            if (resources.Count == 0)
            {
                errors.Add("Starting storage '" + _name + "': building '" + _building.name + "' stores nothing.");
                return null;
            }
            long capacity = _building.StorageCapacityBaseUnits;
            var setup = new StorageSetup(_name);
            var starting = new Dictionary<ResourceType, long>();
            foreach (StartingStock stock in _startingStock)
            {
                if (stock == null)
                {
                    continue;
                }
                if (!ResourceUnits.TryFromDisplayNearest(stock.Amount, out long amount))
                {
                    errors.Add("Starting storage '" + _name + "': " + stock.Resource + " amount " + stock.Amount + " is invalid.");
                    continue;
                }
                if (!ContainsResource(resources, stock.Resource))
                {
                    errors.Add("Starting storage '" + _name + "' cannot hold " + stock.Resource + ".");
                    continue;
                }
                if (starting.ContainsKey(stock.Resource))
                {
                    errors.Add("Starting storage '" + _name + "' lists " + stock.Resource + " twice.");
                    continue;
                }
                starting[stock.Resource] = amount;
            }
            foreach (ResourceType type in resources)
            {
                setup.Holds(type, capacity, starting.TryGetValue(type, out long start) ? start : 0);
            }
            errors.AddRange(setup.Validate());
            return errors.Count == before ? setup : null;
        }

        private static bool ContainsResource(IReadOnlyList<ResourceType> list, ResourceType type)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == type)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
