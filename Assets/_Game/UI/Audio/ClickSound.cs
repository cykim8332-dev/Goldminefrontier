using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Plays the button click (STEP 125-A) when the button on the same object is pressed and can be pressed. Tools/Gold Mine Frontier/Set Up
    /// Audio puts it on every button in the scene; copies made from those buttons (worker cards, list rows) carry it along.
    /// (버튼 소리: 누를 수 있는 버튼을 누르면 딸깍)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ClickSound : MonoBehaviour, IPointerClickHandler
    {
        private Button _button;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }
            if (_button != null && !_button.IsInteractable())
            {
                return;
            }
            if (GameAudio.Current != null)
            {
                GameAudio.Current.Play(SoundCue.Click);
            }
        }
    }
}
