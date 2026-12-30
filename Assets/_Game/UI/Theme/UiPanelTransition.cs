using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Opening and closing of a window (STEP 120, UI_GUIDE.md 7): it fades in while growing from <see cref="UiTheme.OpenStartScale"/>
    /// and fades out before it is switched off. Runs on real time, so it is the same when the game is paused or fast. While it
    /// closes it no longer takes taps.
    /// (창 열기: 흐렸다가 나타나며 살짝 커짐, 닫기: 흐려진 뒤 꺼짐 — 일시정지·배속과 관계없이 같은 속도)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiPanelTransition : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;

        private CanvasGroup _group;
        private float _time;
        private bool _closing;

        public UiTheme Theme => _theme;

        /// <summary>True while the window fades out (it still exists but counts as closed).</summary>
        public bool IsClosing => _closing && gameObject.activeSelf;

        /// <summary>True while the window fades in.</summary>
        public bool IsOpening => !_closing && gameObject.activeSelf && _time < OpenSeconds;

        private float OpenSeconds => _theme != null ? _theme.OpenSeconds : 0.15f;
        private float CloseSeconds => _theme != null ? _theme.CloseSeconds : 0.1f;
        private float StartScale => _theme != null ? _theme.OpenStartScale : 0.96f;

        public void Set(UiTheme theme) => _theme = theme;

        /// <summary>Switches the window on (or stops it closing) and plays the opening.</summary>
        public void Show()
        {
            if (gameObject.activeSelf && !_closing)
            {
                return;
            }
            _closing = false;
            _time = 0f;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true); // OnEnable starts the opening
            }
            else
            {
                Step(0f);
            }
        }

        /// <summary>Plays the closing and then switches the window off.</summary>
        public void Hide()
        {
            if (!gameObject.activeSelf || _closing)
            {
                return;
            }
            _closing = true;
            _time = 0f;
            Group.blocksRaycasts = false;
            Group.interactable = false;
        }

        /// <summary>Ends any opening or closing at once (tests and screens that must not wait).</summary>
        public void Finish()
        {
            if (_closing)
            {
                EndClosing();
                return;
            }
            _time = OpenSeconds;
            Step(0f);
        }

        private CanvasGroup Group => _group != null ? _group : (_group = GetComponent<CanvasGroup>());

        private void OnEnable()
        {
            _closing = false;
            _time = 0f;
            Step(0f);
        }

        private void OnDisable()
        {
            _closing = false;
            Group.alpha = 1f;
            Group.blocksRaycasts = true;
            Group.interactable = true;
            transform.localScale = Vector3.one;
        }

        private void Update() => Step(Time.unscaledDeltaTime);

        private void Step(float dt)
        {
            _time += dt;
            if (_closing)
            {
                float k = CloseSeconds <= 0f ? 1f : Mathf.Clamp01(_time / CloseSeconds);
                Group.alpha = 1f - k;
                if (k >= 1f)
                {
                    EndClosing();
                }
                return;
            }
            float t = OpenSeconds <= 0f ? 1f : Mathf.Clamp01(_time / OpenSeconds);
            float eased = 1f - (1f - t) * (1f - t);
            Group.alpha = eased;
            Group.blocksRaycasts = true;
            Group.interactable = true;
            transform.localScale = Vector3.one * Mathf.Lerp(StartScale, 1f, eased);
        }

        private void EndClosing()
        {
            _closing = false;
            gameObject.SetActive(false);
        }
    }
}
