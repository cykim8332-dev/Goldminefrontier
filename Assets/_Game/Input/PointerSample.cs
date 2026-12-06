using UnityEngine;

namespace GoldMineFrontier.Input
{
    /// <summary>One finger (or the left mouse button) that is currently down, with its screen position. (눌려 있는 손가락 하나)</summary>
    public readonly struct PointerSample
    {
        public PointerSample(int id, Vector2 position)
        {
            Id = id;
            Position = position;
        }

        /// <summary>Stable id while the finger stays down (touch id; mouse uses <see cref="GestureRecognizer.MousePointerId"/>).</summary>
        public int Id { get; }

        public Vector2 Position { get; }
    }
}
