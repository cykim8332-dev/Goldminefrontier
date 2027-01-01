using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// STEP 131: picks how the HUD canvas scales with the screen shape. As wide as the reference (16:9) or wider → fit the height
    /// (the layout the game was made for: wider screens get more room across, text the same size). Narrower (16:10, 4:3 tablets) →
    /// fit the width, so the whole reference width still fits and nothing (the speed buttons) is pushed off the right edge; the
    /// UI is drawn a little smaller instead. Re-checks when the screen size changes.
    /// Put it next to the <see cref="CanvasScaler"/> (Scale With Screen Size).
    /// (화면 비율에 따라 UI 맞춤: 16:9 이상은 높이, 더 좁으면 너비에 맞춰 버튼이 밖으로 나가지 않게)
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    [DisallowMultipleComponent]
    public sealed class CanvasAspectMatch : MonoBehaviour
    {
        /// <summary>CanvasScaler value for "fit the height".</summary>
        public const float MatchHeight = 1f;

        /// <summary>CanvasScaler value for "fit the width".</summary>
        public const float MatchWidth = 0f;

        private CanvasScaler _scaler;
        private Vector2Int _appliedScreen;

        /// <summary>
        /// The match for a screen of <paramref name="width"/> × <paramref name="height"/> pixels: height when the screen is at
        /// least as wide (for its height) as <paramref name="reference"/>, otherwise width. Height for a screen with no size.
        /// </summary>
        public static float MatchFor(int width, int height, Vector2 reference)
        {
            if (width <= 0 || height <= 0 || reference.x <= 0f || reference.y <= 0f)
            {
                return MatchHeight;
            }
            // width / height >= reference.x / reference.y, without dividing
            return (double)width * reference.y >= (double)reference.x * height ? MatchHeight : MatchWidth;
        }

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
        }

        private void OnEnable()
        {
            Apply(true);
        }

        private void Update()
        {
            Apply(false);
        }

        /// <summary>Sets the scaler now (also called every frame; does nothing when the screen size did not change).</summary>
        public void Apply(bool force)
        {
            if (_scaler == null)
            {
                _scaler = GetComponent<CanvasScaler>();
            }
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && screen == _appliedScreen)
            {
                return;
            }
            _appliedScreen = screen;
            _scaler.matchWidthOrHeight = MatchFor(screen.x, screen.y, _scaler.referenceResolution);
        }
    }
}
