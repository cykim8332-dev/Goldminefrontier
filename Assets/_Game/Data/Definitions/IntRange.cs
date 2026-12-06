using System;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Inclusive whole-number range shown as two fields in the Inspector (e.g. strength 40-70).
    /// (최소~최대 정수 범위)
    /// </summary>
    [Serializable]
    public struct IntRange
    {
        [SerializeField] private int _min;
        [SerializeField] private int _max;

        public IntRange(int min, int max)
        {
            _min = min;
            _max = max;
        }

        public int Min => _min;

        public int Max => _max;

        public bool Contains(int value) => value >= _min && value <= _max;

        public override string ToString() => _min + "-" + _max;
    }
}
