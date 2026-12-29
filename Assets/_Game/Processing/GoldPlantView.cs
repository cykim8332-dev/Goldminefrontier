using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Shows the gold plant working. Put it on the gold plant prefab.
    /// STEP 084: a drum turned while processing. STEP 118 (developer decision: the bought furnace model): while the plant is
    /// <see cref="GoldPlantState.Processing"/> the molten metal glows and every few seconds the furnace tilts over its spout side to pour,
    /// then rocks back; otherwise it rests level and dark. Only reads the game. Uses game time (stops while paused, faster at 3x).
    /// (금 가공 시설 작동 표시: 작동 중이면 쇳물이 빛나고, 몇 초마다 노가 기울어 쏟은 뒤 돌아옴)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GoldPlantView : MonoBehaviour
    {
        /// <summary>One pour: tilt, hold, rock back, wait — seconds.</summary>
        public const float PourCycleSeconds = 8f;

        /// <summary>How far the furnace tilts to pour, degrees.</summary>
        public const float PourDegrees = 14f;

        [Tooltip("The furnace that tilts to pour (its spout on the plant's -X side).")]
        [SerializeField] private Transform _furnace;

        [Tooltip("The molten metal inside, shown only while processing.")]
        [SerializeField] private GameObject _molten;

        [Tooltip("The point the furnace rocks over, in the plant's space (under its spout side).")]
        [SerializeField] private Vector3 _pivot = new Vector3(-2.2f, 0.4f, 0f);

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private bool _hasRest;
        private float _cycle;

        public Transform Furnace => _furnace;
        public GameObject Molten => _molten;

        /// <summary>True while the plant processes (last frame).</summary>
        public bool IsWorking { get; private set; }

        /// <summary>The furnace's tilt now, degrees (0 = level).</summary>
        public float PourAngle { get; private set; }

        /// <summary>How far into a pour the furnace is at a moment of the cycle, 0 (level) to 1 (fully tilted).</summary>
        public static float PourAmount(float seconds)
        {
            float t = Mathf.Repeat(seconds, PourCycleSeconds);
            if (t < 2f)
            {
                return Mathf.SmoothStep(0f, 1f, t / 2f);        // tilts over
            }
            if (t < 4f)
            {
                return 1f;                                      // pours
            }
            if (t < 6f)
            {
                return Mathf.SmoothStep(1f, 0f, (t - 4f) / 2f); // rocks back
            }
            return 0f;                                          // melts the next batch
        }

        private void Awake()
        {
            RememberRest();
        }

        private void RememberRest()
        {
            if (_furnace != null && !_hasRest)
            {
                _restPosition = _furnace.localPosition;
                _restRotation = _furnace.localRotation;
                _hasRest = true;
            }
        }

        private void Update()
        {
            ProcessingSystem processing = ProcessingSystem.Current;
            IsWorking = processing != null && processing.GoldPlant != null && processing.GoldPlant.State == GoldPlantState.Processing;
            if (_molten != null && _molten.activeSelf != IsWorking)
            {
                _molten.SetActive(IsWorking);
            }
            if (_furnace == null)
            {
                return;
            }
            RememberRest();
            float target;
            if (IsWorking)
            {
                _cycle += Time.deltaTime;
                target = PourAmount(_cycle) * PourDegrees;
            }
            else
            {
                _cycle = 0f;
                target = 0f;
            }
            PourAngle = IsWorking ? target : Mathf.MoveTowards(PourAngle, 0f, PourDegrees * Time.deltaTime);
            // turning round Z lowers the -X side (the spout); the furnace rocks over the pivot, so it never sinks into the deck
            Quaternion tilt = Quaternion.Euler(0f, 0f, PourAngle);
            _furnace.localRotation = tilt * _restRotation;
            _furnace.localPosition = _pivot + tilt * (_restPosition - _pivot);
        }
    }
}
