using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Description of a storage to create (STEP 042): name, and for each resource it holds a capacity and a starting amount
    /// (base units). Used for the storages a new game starts with and, later, for constructed buildings.
    /// (만들 저장소 설명: 이름, 자원별 용량과 처음 수량)
    /// </summary>
    public sealed class StorageSetup
    {
        private readonly List<ResourceType> _resources = new List<ResourceType>();
        private readonly Dictionary<ResourceType, long> _capacity = new Dictionary<ResourceType, long>();
        private readonly Dictionary<ResourceType, long> _starting = new Dictionary<ResourceType, long>();

        public StorageSetup(string name)
        {
            Name = name;
        }

        public string Name { get; }

        /// <summary>Resources in the order they were added.</summary>
        public IReadOnlyList<ResourceType> Resources => _resources;

        public long CapacityOf(ResourceType type) => _capacity.TryGetValue(type, out long c) ? c : 0;

        public long StartingAmountOf(ResourceType type) => _starting.TryGetValue(type, out long a) ? a : 0;

        /// <summary>Lets the storage hold <paramref name="type"/>. Returns this setup so calls can be chained.</summary>
        public StorageSetup Holds(ResourceType type, long capacity, long startingAmount = 0)
        {
            if (_capacity.ContainsKey(type))
            {
                throw new ArgumentException(type + " was already added to storage '" + Name + "'.", nameof(type));
            }
            _resources.Add(type);
            _capacity[type] = capacity;
            _starting[type] = startingAmount;
            return this;
        }

        /// <summary>Every problem with this setup (empty = valid).</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Name))
            {
                errors.Add("Storage name is empty.");
            }
            if (_resources.Count == 0)
            {
                errors.Add("Storage '" + Name + "' holds no resource.");
            }
            foreach (ResourceType type in _resources)
            {
                if (!Inventory.IsKnownResource(type))
                {
                    errors.Add("Storage '" + Name + "': unknown resource " + type + ".");
                    continue;
                }
                long capacity = _capacity[type];
                long start = _starting[type];
                if (capacity <= 0 || !ResourceUnits.IsValidAmount(capacity))
                {
                    errors.Add("Storage '" + Name + "': " + type + " capacity must be above 0 and at most the limit (is " + capacity + ").");
                }
                if (!ResourceUnits.IsValidAmount(start) || start > capacity)
                {
                    errors.Add("Storage '" + Name + "': " + type + " starting amount must be 0 to the capacity (is " + start + ").");
                }
            }
            return errors;
        }
    }
}
