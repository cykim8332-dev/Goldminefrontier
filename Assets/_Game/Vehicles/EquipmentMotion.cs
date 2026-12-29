using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Moves the parts of a machine's model to match what the game says it does (STEP 118, developer decision: bought models,
    /// the game logic unchanged). Put it on the model under an <see cref="EquipmentView"/>; it finds the parts by name:
    /// a truck rolls its wheels (WheelFL/FR/RL/RR) as fast as it really moved, shows its load (Load) while it carries ore and tips its
    /// bed (Bed) while <see cref="Tipping"/>; an excavator (Upper > Boom > Stick > Bucket) digs, lifts, swings and empties its bucket
    /// over and over while it is Working, and folds back to rest otherwise. Only reads the game; never changes it. Uses Unity's scaled
    /// time, so it stops while paused and is faster at 2x/3x.
    /// (장비 모델 움직임: 트럭 바퀴·적재물·적재함, 굴착기 몸체·팔·버킷 — 게임 상태를 읽기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentMotion : MonoBehaviour
    {
        /// <summary>How far the bed tips up, degrees.</summary>
        public const float TipDegrees = 50f;

        /// <summary>How fast the bed tips and comes down, degrees per second.</summary>
        public const float TipSpeed = 25f;

        /// <summary>One dig: down, lift, swing, empty, swing back — seconds.</summary>
        public const float DigCycleSeconds = 8f;

        /// <summary>How fast an idle excavator folds back to rest, degrees per second.</summary>
        public const float RestSpeed = 30f;

        // the dig, as (time, swing, boom, stick, bucket) in degrees; positive boom lowers the boom, positive stick pulls the stick in,
        // positive bucket curls the bucket shut, positive swing turns the upper body to its left
        private static readonly float[,] Dig =
        {
            { 0.0f, 0f, 0f, 0f, 0f },
            { 1.5f, 0f, 8f, 22f, 35f },
            { 3.0f, 0f, -20f, 10f, 45f },
            { 4.5f, 70f, -20f, 4f, 45f },
            { 5.5f, 70f, -18f, -6f, -25f },
            { 7.0f, 0f, 0f, 0f, 0f },
            { 8.0f, 0f, 0f, 0f, 0f },
        };

        private Transform[] _wheels = new Transform[0];
        private float[] _wheelRadius = new float[0];
        private Transform _bed, _load, _upper, _boom, _stick, _bucket;
        private Quaternion _bedRest, _upperRest, _boomRest, _stickRest, _bucketRest;
        private EquipmentView _view;
        private Vector3 _lastPosition;
        private bool _hasLast;
        private float _digTime;
        private readonly float[] _pose = new float[4];

        /// <summary>True for a truck model (it has a bed), false for an excavator.</summary>
        public bool IsTruck => _bed != null;

        /// <summary>True for an excavator model (it has a boom).</summary>
        public bool IsExcavator => _boom != null;

        /// <summary>Set by the haul code: true while the truck empties its load at the unloading spot.</summary>
        public bool Tipping { get; set; }

        /// <summary>The bed's tip now, degrees (0 = down).</summary>
        public float BedAngle { get; private set; }

        /// <summary>True while the excavator goes through its dig.</summary>
        public bool Digging { get; private set; }

        /// <summary>Forward speed measured last frame, m/s (negative when reversing).</summary>
        public float Speed { get; private set; }

        public Transform Bed => _bed;
        public Transform Load => _load;
        public Transform Upper => _upper;
        public Transform Boom => _boom;
        public Transform Stick => _stick;
        public Transform Bucket => _bucket;
        public Transform[] Wheels => _wheels;

        private void Awake()
        {
            FindParts();
        }

        /// <summary>Looks up the moving parts by name (Awake does it; edit-mode code may call it again).</summary>
        public void FindParts()
        {
            var wheels = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "WheelFL":
                    case "WheelFR":
                    case "WheelRL":
                    case "WheelRR":
                        wheels.Add(t);
                        break;
                    case "Bed": _bed = t; break;
                    case "Load": _load = t; break;
                    case "Upper": _upper = t; break;
                    case "Boom": _boom = t; break;
                    case "Stick": _stick = t; break;
                    case "Bucket": _bucket = t; break;
                }
            }
            _wheels = wheels.ToArray();
            _wheelRadius = new float[_wheels.Length];
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheelRadius[i] = Mathf.Max(0.2f, _wheels[i].position.y - transform.position.y);
            }
            _bedRest = _bed != null ? _bed.localRotation : Quaternion.identity;
            _upperRest = _upper != null ? _upper.localRotation : Quaternion.identity;
            _boomRest = _boom != null ? _boom.localRotation : Quaternion.identity;
            _stickRest = _stick != null ? _stick.localRotation : Quaternion.identity;
            _bucketRest = _bucket != null ? _bucket.localRotation : Quaternion.identity;
            _view = GetComponentInParent<EquipmentView>();
        }

        /// <summary>The excavator's pose at a moment of its dig: swing, boom, stick, bucket (degrees).</summary>
        public static void DigPose(float seconds, float[] pose)
        {
            float t = Mathf.Repeat(seconds, DigCycleSeconds);
            int last = Dig.GetLength(0) - 1;
            int k = 0;
            while (k < last - 1 && t > Dig[k + 1, 0])
            {
                k++;
            }
            float span = Dig[k + 1, 0] - Dig[k, 0];
            float f = span > 0f ? Mathf.SmoothStep(0f, 1f, (t - Dig[k, 0]) / span) : 1f;
            for (int j = 0; j < 4; j++)
            {
                pose[j] = Mathf.Lerp(Dig[k, j + 1], Dig[k + 1, j + 1], f);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            MeasureSpeed(dt);
            RollWheels(dt);
            if (_bed != null)
            {
                BedAngle = Mathf.MoveTowards(BedAngle, Tipping ? TipDegrees : 0f, TipSpeed * dt);
                _bed.localRotation = _bedRest * Quaternion.Euler(-BedAngle, 0f, 0f);
            }
            if (_load != null)
            {
                bool loaded = IsLoaded();
                if (_load.gameObject.activeSelf != loaded)
                {
                    _load.gameObject.SetActive(loaded);
                }
            }
            if (_boom != null)
            {
                MoveArm(dt);
            }
        }

        private void MeasureSpeed(float dt)
        {
            Vector3 now = transform.position;
            if (_hasLast && dt > 0f)
            {
                Vector3 moved = now - _lastPosition;
                float measured = Vector3.Dot(moved, transform.forward) / dt;
                Speed = moved.magnitude > 10f * dt ? 0f : Mathf.Lerp(Speed, measured, Mathf.Clamp01(dt * 10f)); // a jump is not driving
            }
            _lastPosition = now;
            _hasLast = true;
        }

        private void RollWheels(float dt)
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                float degrees = Speed * dt / _wheelRadius[i] * Mathf.Rad2Deg;
                _wheels[i].Rotate(degrees, 0f, 0f, Space.Self);
            }
        }

        private bool IsLoaded()
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            return _view != null && vehicles != null && vehicles.Fleet != null && vehicles.Fleet.LoadKilograms(_view.EquipmentId) > 0
                   && BedAngle < TipDegrees * 0.5f;
        }

        private void MoveArm(float dt)
        {
            EquipmentState state = _view != null ? _view.State : null;
            Digging = state != null && state.WorkState == EquipmentWorkState.Working;
            if (Digging)
            {
                _digTime += dt;
                DigPose(_digTime, _pose);
            }
            else
            {
                _digTime = 0f;
                for (int j = 0; j < 4; j++)
                {
                    _pose[j] = Mathf.MoveTowards(_pose[j], 0f, RestSpeed * dt);
                }
            }
            if (_upper != null)
            {
                _upper.localRotation = _upperRest * Quaternion.Euler(0f, -_pose[0], 0f);
            }
            _boom.localRotation = _boomRest * Quaternion.Euler(_pose[1], 0f, 0f);
            if (_stick != null)
            {
                _stick.localRotation = _stickRest * Quaternion.Euler(_pose[2], 0f, 0f);
            }
            if (_bucket != null)
            {
                _bucket.localRotation = _bucketRest * Quaternion.Euler(_pose[3], 0f, 0f);
            }
        }
    }
}
