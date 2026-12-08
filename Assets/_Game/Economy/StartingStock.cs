using System;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Amount of one resource a starting storage already holds at the start of a new game (STEP 042), in screen units
    /// (t, g or L). Edited in the Inspector of <see cref="InventorySystem"/>.
    /// (새 게임 시작 시 저장소에 처음 들어 있는 자원 양, 화면 단위)
    /// </summary>
    [Serializable]
    public sealed class StartingStock
    {
        [SerializeField] private ResourceType _resource = ResourceType.Fuel;

        [Tooltip("Amount in screen units: tonnes (ore), grams (gold) or litres (fuel).")]
        [Min(0)] [SerializeField] private float _amount;

        public StartingStock()
        {
        }

        public StartingStock(ResourceType resource, float amount)
        {
            _resource = resource;
            _amount = amount;
        }

        public ResourceType Resource => _resource;

        public float Amount => _amount;
    }
}
