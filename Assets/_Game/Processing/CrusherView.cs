using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Shows the crusher working (STEP 083, developer decision: a turning part). Put it on the crusher prefab: the rotor turns around its
    /// own X axis while the crusher is <see cref="CrusherState.Crushing"/> and stands still otherwise. Uses game time, so it stops while
    /// the game is paused and turns faster at 3x. (쇄석기 작동 표시: 작동 중이면 롤러가 돎)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrusherView : MonoBehaviour
    {
        [Tooltip("The part that turns while crushing.")]
        [SerializeField] private Transform _rotor;

        [Tooltip("Turning speed while crushing, degrees per second at 1x.")]
        [Range(10f, 1000f)] [SerializeField] private float _degreesPerSecond = 180f;

        public Transform Rotor => _rotor;

        /// <summary>True while the rotor turns (last frame).</summary>
        public bool IsTurning { get; private set; }

        private void Update()
        {
            ProcessingSystem processing = ProcessingSystem.Current;
            IsTurning = processing != null && processing.Crusher != null && processing.Crusher.State == CrusherState.Crushing;
            if (IsTurning && _rotor != null)
            {
                _rotor.Rotate(_degreesPerSecond * Time.deltaTime, 0f, 0f, Space.Self);
            }
        }
    }
}
