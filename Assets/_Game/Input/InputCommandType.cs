namespace GoldMineFrontier.Input
{
    /// <summary>The common commands every device is translated into. (공통 입력 명령 종류)</summary>
    public enum InputCommandType
    {
        /// <summary>Drag the map: one finger / left mouse drag. Delta is in screen pixels.</summary>
        Pan = 0,

        /// <summary>Zoom: pinch / mouse wheel. Value is a factor, above 1 = zoom in (closer).</summary>
        Zoom = 1,

        /// <summary>Rotate the view: two-finger twist / right mouse drag. Value is degrees.</summary>
        Rotate = 2,

        /// <summary>Short touch or click without dragging: select. Position is where it happened.</summary>
        Tap = 3,
        /// <summary>One-finger / left mouse drag that started on something that can be grabbed (STEP 092, e.g. a building preview)
        /// instead of the map: the camera ignores it. Position is the finger now, Delta the movement since the last Drag.</summary>
        Drag = 4,
    }
}
