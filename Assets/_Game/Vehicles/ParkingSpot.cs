using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// A parking place where bought equipment is put (STEP 070, developer decision: fixed places near the ore storage, filled in order).
    /// Ground position x, z in metres and heading in degrees.
    /// (주차 칸: 위치 x·z(m)와 방향(도))
    /// </summary>
    [Serializable]
    public sealed class ParkingSpot
    {
        [SerializeField] private float _x;
        [SerializeField] private float _z;
        [Range(0f, 359.9f)] [SerializeField] private float _heading;

        public ParkingSpot(float x, float z, float heading)
        {
            _x = x;
            _z = z;
            _heading = heading;
        }

        public float X => _x;
        public float Z => _z;
        public float Heading => _heading;

        /// <summary>Adds a problem to <paramref name="errors"/> when the place is outside the map or the heading is not 0..360.</summary>
        public void Validate(List<string> errors, int index)
        {
            if (!EquipmentFleet.IsValidPosition(_x, _z, _heading))
            {
                errors.Add("Parking spot " + index + " (" + _x + ", " + _z + ", " + _heading + "°) is invalid.");
            }
        }

        public override string ToString() => "(" + _x + ", " + _z + ", " + _heading + "°)";
    }
}
