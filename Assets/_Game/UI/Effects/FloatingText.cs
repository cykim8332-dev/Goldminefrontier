using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// A short text that rises and fades on the screen (STEP 124-B, the "+$" of a gold sale). It runs on real time, so it still shows when
    /// the game is paused; when it ends it turns itself off and <see cref="EffectPool{T}"/> can use it again. (떠오르며 사라지는 글자)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FloatingText : MonoBehaviour
    {
        /// <summary>Seconds from showing to gone.</summary>
        public const float Seconds = 1.2f;

        /// <summary>How far it rises, in canvas units.</summary>
        public const float Rise = 90f;

        /// <summary>Part of the time it stays fully visible before fading.</summary>
        public const float SolidPart = 0.6f;

        [SerializeField] private TMP_Text _text;

        private float _age;
        private Vector2 _start;

        public TMP_Text Text => _text != null ? _text : (_text = GetComponent<TMP_Text>());

        /// <summary>Whether it is showing now.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>Shows <paramref name="text"/> starting at <paramref name="position"/> (anchored position in its layer).</summary>
        public void Play(string text, Vector2 position)
        {
            Text.text = text;
            _start = position;
            _age = 0f;
            IsRunning = true;
            gameObject.SetActive(true);
            Apply();
        }

        /// <summary>Its see-through value at a point of its life (0 = start, 1 = end): solid, then fading to nothing.</summary>
        public static float AlphaAt(float part) =>
            part <= SolidPart ? 1f : Mathf.Clamp01(1f - (part - SolidPart) / (1f - SolidPart));

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }
            _age += Time.unscaledDeltaTime;
            if (_age >= Seconds)
            {
                IsRunning = false;
                gameObject.SetActive(false);
                return;
            }
            Apply();
        }

        private void Apply()
        {
            float part = _age / Seconds;
            ((RectTransform)transform).anchoredPosition = _start + new Vector2(0f, Rise * part);
            Color color = Text.color;
            color.a = AlphaAt(part);
            Text.color = color;
        }
    }
}
