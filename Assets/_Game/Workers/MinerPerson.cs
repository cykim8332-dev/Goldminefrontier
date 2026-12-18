using System;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>One of the people a miner can look like (STEP 114). (광부로 나올 수 있는 인물 한 명)</summary>
    [Serializable]
    public sealed class MinerPerson
    {
        [Tooltip("Number kept in the save file. Never change or reuse it.")]
        [SerializeField, Min(1)] private int _number = 1;

        [Tooltip("Model prefab (Prefabs/Characters).")]
        [SerializeField] private GameObject _model;

        [SerializeField] private bool _isWoman;

        public MinerPerson()
        {
        }

        public MinerPerson(int number, GameObject model, bool isWoman)
        {
            _number = number;
            _model = model;
            _isWoman = isWoman;
        }

        public int Number => _number;

        public GameObject Model => _model;

        public bool IsWoman => _isWoman;
    }
}
