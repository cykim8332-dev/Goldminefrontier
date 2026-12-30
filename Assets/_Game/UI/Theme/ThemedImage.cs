using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>Gives a panel, header or line its colour from the <see cref="UiTheme"/> (STEP 120). (패널·머리줄·선에 테마 색을 줌)</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class ThemedImage : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private UiColorRole _color = UiColorRole.Panel;

        public UiTheme Theme => _theme;
        public UiColorRole ColorRole => _color;

        public void Set(UiTheme theme, UiColorRole color)
        {
            _theme = theme;
            _color = color;
            Apply();
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            var image = GetComponent<Image>();
            if (_theme != null && image != null)
            {
                image.color = _theme.ColorOf(_color);
            }
        }
    }
}
