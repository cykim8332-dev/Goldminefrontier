using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Shows the gold plant working (STEP 084, developer decision: a turning part). Put it on the gold plant prefab: the drum turns around
    /// its own Y axis while the plant is <see cref="GoldPlantState.Processing"/>. Uses game time (stops while paused, faster at 3x).
    /// (금 가공 시설 작동 표시: 작동 중이면 통이 돎)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GoldPlantView : MonoBehaviour
    {
        [Tooltip("The part that turns while processing.")]
        [SerializeField] private Transform _drum;

        [Tooltip("Turning speed while processing, degrees per second at 1x.")]
        [Range(10f, 1000f)] [SerializeField] private float _degreesPerSecond = 90f;

        public Transform Drum => _drum;

        /// <summary>True while the drum turns (last frame).</summary>
        public bool IsTurning { get; private set; }

        private void Update()
        {
            ProcessingSystem processing = ProcessingSystem.Current;
            IsTurning = processing != null && processing.GoldPlant != null && processing.GoldPlant.State == GoldPlantState.Processing;
            if (IsTurning && _drum != null)
            {
                _drum.Rotate(0f, _degreesPerSecond * Time.deltaTime, 0f, Space.Self);
            }
        }
    }
}
