using UnityEngine;

namespace GoldMineFrontier.Input
{
    /// <summary>
    /// One translated input command for this frame. Consumers (camera, selection) read
    /// <see cref="GameInput.Commands"/> and never touch mouse/touch devices directly.
    /// (이번 프레임의 공통 입력 명령 하나)
    /// </summary>
    public readonly struct InputCommand
    {
        public InputCommand(InputCommandType type, Vector2 screenPosition, Vector2 delta, float value)
        {
            Type = type;
            ScreenPosition = screenPosition;
            Delta = delta;
            Value = value;
        }

        public InputCommandType Type { get; }

        /// <summary>Tap point, or the center of a pinch/twist, or the mouse position (pixels).</summary>
        public Vector2 ScreenPosition { get; }

        /// <summary>Pan movement in pixels since the last Pan command (zero for other types).</summary>
        public Vector2 Delta { get; }

        /// <summary>Zoom factor (above 1 = closer) or rotation degrees (positive = counter-clockwise on screen).</summary>
        public float Value { get; }

        public static InputCommand Pan(Vector2 position, Vector2 delta) => new InputCommand(InputCommandType.Pan, position, delta, 0f);

        public static InputCommand Zoom(Vector2 center, float factor) => new InputCommand(InputCommandType.Zoom, center, Vector2.zero, factor);

        public static InputCommand Rotate(Vector2 center, float degrees) => new InputCommand(InputCommandType.Rotate, center, Vector2.zero, degrees);

        public static InputCommand Tap(Vector2 position) => new InputCommand(InputCommandType.Tap, position, Vector2.zero, 0f);

        public static InputCommand Drag(Vector2 position, Vector2 delta) => new InputCommand(InputCommandType.Drag, position, delta, 0f);

        public override string ToString()
        {
            switch (Type)
            {
                case InputCommandType.Pan: return "Pan " + Delta;
                case InputCommandType.Zoom: return "Zoom x" + Value.ToString("0.000");
                case InputCommandType.Rotate: return "Rotate " + Value.ToString("0.0") + " deg";
                case InputCommandType.Drag: return "Drag " + Delta + " at " + ScreenPosition;
                default: return "Tap " + ScreenPosition;
            }
        }
    }
}
