using System;
using System.Collections.Generic;
using GoldMineFrontier.Input;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Tells the input system which screen points are covered by UI, so touching a button never moves
    /// the map or selects what is behind it. Put it on the EventSystem object of each scene.
    /// (화면 버튼 위를 누르면 맵 조작·선택이 되지 않게 입력 시스템에 알려 준다)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiPointerFilter : MonoBehaviour
    {
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _eventData;
        private EventSystem _eventDataOwner;
        private Func<Vector2, bool> _hitTest;
        private GameInput _registeredWith;

        private void OnEnable()
        {
            _hitTest = IsOverUi;
            TryRegister();
        }

        private void Update()
        {
            // GameInput may start after this scene object, or be replaced after a scene change.
            TryRegister();
        }

        private void OnDisable()
        {
            if (_registeredWith != null)
            {
                _registeredWith.ClearUiHitTest(_hitTest);
                _registeredWith = null;
            }
        }

        /// <summary>True if any UI element that receives raycasts is under this screen point.</summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }
            if (_eventData == null || _eventDataOwner != eventSystem)
            {
                _eventData = new PointerEventData(eventSystem);
                _eventDataOwner = eventSystem;
            }
            _eventData.position = screenPosition;
            _hits.Clear();
            eventSystem.RaycastAll(_eventData, _hits);
            return _hits.Count > 0;
        }

        private void TryRegister()
        {
            GameInput input = GameInput.Current;
            if (input != null && (input != _registeredWith || !input.UsesUiHitTest(_hitTest)))
            {
                input.SetUiHitTest(_hitTest);
                _registeredWith = input;
            }
        }
    }
}
