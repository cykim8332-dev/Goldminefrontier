using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// Lays a character's body parts (the root's children) on their back on the ground and stands them up again (STEP 101: a down
    /// guard or a caught thief). The root keeps its place and turning, so walking parts are not disturbed.
    /// (캐릭터 몸을 바닥에 눕히고 다시 세움)
    /// </summary>
    public sealed class LyingBody
    {
        /// <summary>How high the lying body is lifted so it rests on the ground, metres.</summary>
        public const float Lift = 0.3f;

        /// <summary>How high a character model is raised when lying (STEP 115): its back is about 20 cm behind its middle.</summary>
        public const float ModelLift = 0.2f;

        private readonly float _lift;

        private readonly Transform _root;
        private readonly List<Transform> _parts = new List<Transform>();
        private readonly List<Vector3> _standPositions = new List<Vector3>();
        private readonly List<Quaternion> _standRotations = new List<Quaternion>();

        public LyingBody(Transform root, float lift = Lift)
        {
            _root = root;
            _lift = lift;
        }

        public bool IsLying { get; private set; }

        public void Set(bool lying)
        {
            if (lying == IsLying || _root == null)
            {
                return;
            }
            if (_parts.Count == 0)
            {
                foreach (Transform child in _root)
                {
                    _parts.Add(child);
                    _standPositions.Add(child.localPosition);
                    _standRotations.Add(child.localRotation);
                }
            }
            Quaternion tilt = Quaternion.Euler(-90f, 0f, 0f);
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i] == null)
                {
                    continue;
                }
                _parts[i].localPosition = lying ? tilt * _standPositions[i] + Vector3.up * _lift : _standPositions[i];
                _parts[i].localRotation = lying ? tilt * _standRotations[i] : _standRotations[i];
            }
            IsLying = lying;
        }
    }
}
