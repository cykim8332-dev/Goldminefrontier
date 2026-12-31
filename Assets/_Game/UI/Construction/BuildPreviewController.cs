using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The building preview on the map (STEP 092, developer decisions): a see-through box the size of the building (and a small mark on
    /// its entrance cell), green when the placement check passes (STEP 093: cells, entrance, road, others' ways, money — checked again when
    /// the money changes), red otherwise with the reason; the coloured grid is shown meanwhile. Drag
    /// the box with a finger to move it cell by cell (dragging elsewhere still moves the map), tap empty ground to bring it there, and
    /// use Rotate (90°), Cancel and Build ("Build $4,000", only while green; STEP 094: builds through ConstructionSystem.TryBuild and
    /// closes). STEP 096: the same preview moves a built building (<see cref="BeginMove"/>, "Move here"). Selection rests while
    /// previewing; game time keeps running.
    /// (건설 미리보기: 반투명 상자, 초록/빨강, 끌기·누르기로 칸 이동, 회전·취소·짓기 — 초록일 때만 짓기, 지으면 닫힘)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildPreviewController : MonoBehaviour
    {
        private const string LogCategory = "Construction";
        private const float BoxHeight = 2f;
        private const float GrabMarginCells = 0.5f;

        /// <summary>Touches starting this soon after the preview opened are the "Place" touch itself (seconds, unscaled).</summary>
        public const float PlaceTouchSeconds = 0.15f;

        public static readonly Color CanPlaceColor = new Color(0.20f, 0.90f, 0.30f, 0.45f);
        public static readonly Color BlockedColor = new Color(0.95f, 0.20f, 0.20f, 0.45f);

        [Tooltip("Camera the fingers are measured from. Empty = Camera.main.")]
        [SerializeField] private Camera _camera;

        [Tooltip("See-through unlit material for the box (its colour is set at run time).")]
        [SerializeField] private Material _material;

        [SerializeField] private GridOverlay _gridOverlay;
        [SerializeField] private SelectionController _selection;

        [Header("Controls shown while previewing")]
        [SerializeField] private GameObject _controls;
        [SerializeField] private Button _rotateButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _buildButton;
        [SerializeField] private TMP_Text _statusText;

        [Tooltip("Hidden while previewing (shown again as they were).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];

        // STEP 123-A: the status line colours (the theme setup fills them with the theme's green and red)
        [SerializeField] private Color _canPlaceTextColor = new Color(0.45f, 1f, 0.5f);
        [SerializeField] private Color _blockedTextColor = new Color(1f, 0.45f, 0.4f);

        private readonly HiddenWhileOpen _hidden = new HiddenWhileOpen();
        private System.Func<Vector2, bool> _grabTest;
        private GameObject _root;
        private Transform _box;
        private Transform _entrance;
        private Material _boxMaterial;
        private Material _entranceMaterial;
        private bool _gridWasShown;
        private bool _dragging;
        private Vector3 _grabOffset;
        private float _beganAt = float.NegativeInfinity;
        private long _balance;

        /// <summary>The building being previewed, or null.</summary>
        public BuildPreview Preview { get; private set; }

        public bool IsActive => Preview != null;
        public Button RotateButton => _rotateButton;
        public Button CancelButton => _cancelButton;
        public Button BuildButton => _buildButton;
        public TMP_Text StatusText => _statusText;

        /// <summary>The see-through box (null when not previewing).</summary>
        public Transform Box => _box;

        /// <summary>The box colour now.</summary>
        public Color BoxColor => _boxMaterial != null ? _boxMaterial.color : Color.clear;

        private void Awake()
        {
            _grabTest = IsOnPreview;
            if (_rotateButton != null)
            {
                _rotateButton.onClick.AddListener(Rotate);
            }
            if (_cancelButton != null)
            {
                _cancelButton.onClick.AddListener(Cancel);
            }
            if (_buildButton != null)
            {
                _buildButton.onClick.AddListener(PressBuild);
                _buildButton.interactable = false; // until a preview passes the placement check
            }
            if (_controls != null)
            {
                _controls.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_rotateButton != null)
            {
                _rotateButton.onClick.RemoveListener(Rotate);
            }
            if (_cancelButton != null)
            {
                _cancelButton.onClick.RemoveListener(Cancel);
            }
            if (_buildButton != null)
            {
                _buildButton.onClick.RemoveListener(PressBuild);
            }
            End(false);
            if (_boxMaterial != null)
            {
                Destroy(_boxMaterial);
            }
            if (_entranceMaterial != null)
            {
                Destroy(_entranceMaterial);
            }
        }

        /// <summary>Starts previewing a building near the middle of the screen (ends any earlier preview).</summary>
        public bool Begin(BuildingDefinition card)
        {
            BuildGrid grid = ConstructionSystem.Current != null ? ConstructionSystem.Current.Grid : null;
            if (card == null || grid == null)
            {
                return false;
            }
            End(false);
            Camera cam = Cam;
            Vector3 start = Vector3.zero;
            if (cam != null)
            {
                QuarterViewMath.TryRayToGround(cam.ScreenPointToRay(new Vector2(Screen.width / 2f, Screen.height / 2f)), 0f, out start);
            }
            Vector2Int size = card.FootprintCells;
            Preview = new BuildPreview(ConstructionSystem.Current.CheckPlacement, card, BuildingFootprint.OriginCellAt(new Vector2(start.x, start.z), size));
            _balance = Balance;
            Preview.MoveTo(ClampInside(grid, Preview.OriginCell, Preview.Size));
            Open();
            return true;
        }

        /// <summary>The building being moved, or None while previewing a new building or closed (STEP 096).</summary>
        public GameId MovingId { get; private set; }

        public bool IsMoving => Preview != null && MovingId.IsValid;

        /// <summary>The answer of the last "Move here" press (STEP 096).</summary>
        public BuildingChangeResult LastMoveResult { get; private set; } = BuildingChangeResult.NotReady;

        /// <summary>
        /// Starts moving a building (STEP 096, the building window's Move): the same preview, starting where the building stands, checked
        /// with its own cells free and no money rule; the confirm button reads "Move here". False when it may not be moved.
        /// </summary>
        public bool BeginMove(GameId buildingId)
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            if (construction == null || construction.Buildings == null || construction.CanMove(buildingId) != BuildingChangeResult.Success
                || !construction.Buildings.TryGet(buildingId, out BuildingState building))
            {
                return false;
            }
            End(false);
            Preview = new BuildPreview((card, origin, rotation) => construction.CheckMove(buildingId, origin, rotation), building.Card,
                building.Cell, building.Rotation);
            MovingId = buildingId;
            _balance = Balance;
            Open();
            return true;
        }

        private void Open()
        {
            CreateVisual();
            GameInput input = GameInput.Current;
            _beganAt = Time.unscaledTime;
            input?.SetGrabTest(_grabTest);
            if (_selection != null)
            {
                _selection.SetSelection(null);
                _selection.IsPaused = true;
            }
            if (_gridOverlay != null)
            {
                _gridWasShown = _gridOverlay.IsShown;
                _gridOverlay.SetShown(true);
            }
            _hidden.Hide(null, _hideWhileOpen);
            if (_controls != null)
            {
                _controls.SetActive(true);
            }
            _dragging = false;
            UpdateVisual();
            GameLog.Info(LogCategory, (MovingId.IsValid ? "Move preview started: " : "Preview started: ") + Preview + ".", this);
        }

        /// <summary>Turns the preview 90° (Rotate button).</summary>
        public void Rotate()
        {
            if (Preview == null)
            {
                return;
            }
            Preview.Rotate();
            UpdateVisual();
        }

        /// <summary>Ends the preview without building (Cancel button).</summary>
        public void Cancel() => End(true);

        /// <summary>The answer of the last Build press (Success, or why nothing was built).</summary>
        public BuildResult LastBuildResult { get; private set; } = BuildResult.NotReady;

        private void PressBuild()
        {
            if (IsMoving)
            {
                ConfirmMove();
            }
            else
            {
                Build();
            }
        }

        /// <summary>
        /// Moves the building being moved to where the preview is ("Move here", STEP 096). Success closes the preview (the notice tells
        /// it moved); anything else keeps it open and shows the reason again.
        /// </summary>
        public BuildingChangeResult ConfirmMove()
        {
            if (!IsMoving || ConstructionSystem.Current == null)
            {
                return LastMoveResult = BuildingChangeResult.NotReady;
            }
            GameId id = MovingId;
            BuildingChangeResult result = ConstructionSystem.Current.TryMove(id, Preview.OriginCell, Preview.Rotation, out _);
            LastMoveResult = result;
            if (result == BuildingChangeResult.Success)
            {
                GameLog.Info(LogCategory, "Move preview ended: moved " + id + ".", this);
                End(false);
            }
            else
            {
                GameLog.Info(LogCategory, "Move refused: " + id + " " + result + ".", this);
                RefreshCheck();
            }
            return result;
        }

        /// <summary>
        /// Builds the previewed building where it is (Build button, STEP 094). Success closes the preview (the notice tells what was
        /// built); anything else keeps it open and shows the reason again.
        /// </summary>
        public BuildResult Build()
        {
            if (Preview == null || IsMoving || ConstructionSystem.Current == null)
            {
                return LastBuildResult = BuildResult.NotReady;
            }
            BuildingDefinition card = Preview.Card;
            BuildResult result = ConstructionSystem.Current.TryBuild(card, Preview.OriginCell, Preview.Rotation, out GameId id, out _);
            LastBuildResult = result;
            if (result == BuildResult.Success)
            {
                GameLog.Info(LogCategory, "Preview ended: built " + card.DisplayName + " (" + id + ").", this);
                End(false);
            }
            else
            {
                GameLog.Info(LogCategory, "Build refused: " + card.DisplayName + " " + result + ".", this);
                RefreshCheck();
            }
            return result;
        }

        /// <summary>Moves the preview so its centre is as near as the cells allow to a world point (public for tests).</summary>
        public void MoveCenterTo(Vector3 world)
        {
            if (Preview == null)
            {
                return;
            }
            Preview.MoveCenterTo(world);
            UpdateVisual();
        }

        /// <summary>True when a screen point is on the preview box (the grab check given to the input system).</summary>
        public bool IsOnPreview(Vector2 screenPosition)
        {
            if (Preview == null || !TryGround(screenPosition, out Vector3 ground))
            {
                return false;
            }
            float margin = GrabMarginCells * WorldScale.CellSize;
            Vector2 low = new Vector2(WorldScale.CellsToMeters(Preview.OriginCell.x), WorldScale.CellsToMeters(Preview.OriginCell.y));
            Vector2 high = low + new Vector2(WorldScale.CellsToMeters(Preview.Size.x), WorldScale.CellsToMeters(Preview.Size.y));
            return ground.x >= low.x - margin && ground.x <= high.x + margin && ground.z >= low.y - margin && ground.z <= high.y + margin;
        }

        private void LateUpdate()
        {
            if (Preview != null && (Balance != _balance || Time.unscaledTime >= _nextRecheckAt))
            {
                RefreshCheck(); // money came in or went out, or miners and machines moved (STEP 095): the colour may change
            }
            GameInput input = GameInput.Current;
            if (Preview == null || input == null)
            {
                return;
            }
            if (input.ActivePointerCount == 0)
            {
                _dragging = false;
            }
            if (!input.IsEnabled)
            {
                return;
            }
            if (input.GestureStartTime <= _beganAt + PlaceTouchSeconds)
            {
                return; // the touch that pressed "Place" (seen here only after the menu closed) is not a tap on the map
            }
            foreach (InputCommand command in input.Commands)
            {
                if (command.Type == InputCommandType.Drag)
                {
                    OnDrag(command.ScreenPosition, command.Delta);
                }
                else if (command.Type == InputCommandType.Tap && !IsOnPreview(command.ScreenPosition) && TryGround(command.ScreenPosition, out Vector3 ground))
                {
                    MoveCenterTo(ground);
                }
            }
        }

        /// <summary>One drag step: the box keeps the same offset from the finger it had where the drag started (public for tests).</summary>
        public void OnDrag(Vector2 screenPosition, Vector2 delta)
        {
            if (Preview == null || !TryGround(screenPosition, out Vector3 ground))
            {
                return;
            }
            if (!_dragging)
            {
                _dragging = true;
                _grabOffset = TryGround(screenPosition - delta, out Vector3 start) ? Preview.WorldCenter - start : Vector3.zero;
                _grabOffset.y = 0f;
            }
            MoveCenterTo(ground + _grabOffset);
        }

        /// <summary>Checks the preview again where it is (after the money or the mine changed; public for tests).</summary>
        public void RefreshCheck()
        {
            if (Preview == null)
            {
                return;
            }
            _balance = Balance;
            _nextRecheckAt = Time.unscaledTime + RecheckSeconds;
            Preview.Refresh();
            UpdateVisual();
        }

        /// <summary>The preview checks again this often while open (real seconds): miners and machines walk in and out (STEP 095).</summary>
        public const float RecheckSeconds = 0.25f;

        private float _nextRecheckAt;

        private static long Balance => EconomySystem.Current != null && EconomySystem.Current.Wallet != null ? EconomySystem.Current.Wallet.Balance : 0;

        /// <summary>Lets go of the current drag (the next Drag starts a new grab; public for tests).</summary>
        public void ReleaseDrag() => _dragging = false;

        private void End(bool log)
        {
            if (Preview == null)
            {
                return;
            }
            if (log)
            {
                GameLog.Info(LogCategory, "Preview cancelled: " + Preview.Card.DisplayName + ".", this);
            }
            Preview = null;
            MovingId = GameId.None;
            _dragging = false;
            GameInput.Current?.ClearGrabTest(_grabTest);
            if (_selection != null)
            {
                _selection.IsPaused = false;
            }
            if (_gridOverlay != null && !_gridWasShown)
            {
                _gridOverlay.SetShown(false);
            }
            if (_controls != null)
            {
                _controls.SetActive(false);
            }
            _hidden.Restore();
            if (_root != null)
            {
                Destroy(_root);
                _root = null;
                _box = null;
                _entrance = null;
            }
        }

        private void CreateVisual()
        {
            _root = new GameObject("BuildPreview");
            _box = MakePart(PrimitiveType.Cube, "Box", ref _boxMaterial).transform;
            _entrance = MakePart(PrimitiveType.Quad, "Entrance", ref _entranceMaterial).transform;
            _entrance.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _entranceMaterial.color = new Color(1f, 1f, 1f, 0.6f);
        }

        private GameObject MakePart(PrimitiveType type, string name, ref Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Collider c = part.GetComponent<Collider>();
            if (c != null)
            {
                DestroyImmediate(c); // never tappable or in the way
            }
            part.transform.SetParent(_root.transform, false);
            Renderer r = part.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (material == null && _material != null)
            {
                material = new Material(_material);
            }
            if (material != null)
            {
                r.sharedMaterial = material;
            }
            return part;
        }

        private void UpdateVisual()
        {
            if (Preview == null || _box == null)
            {
                return;
            }
            float cell = WorldScale.CellSize;
            Vector3 center = Preview.WorldCenter;
            _box.position = new Vector3(center.x, BoxHeight / 2f + 0.02f, center.z);
            _box.localScale = new Vector3(Preview.Size.x * cell, BoxHeight, Preview.Size.y * cell);
            Vector3 door = BuildGrid.CellCenter(Preview.EntranceCell);
            _entrance.position = new Vector3(door.x, 0.08f, door.z);
            _entrance.localScale = new Vector3(cell * 0.8f, cell * 0.8f, 1f);
            if (_boxMaterial != null)
            {
                Color color = Preview.CanPlace ? CanPlaceColor : BlockedColor;
                _boxMaterial.color = color;
                if (_boxMaterial.HasProperty("_BaseColor"))
                {
                    _boxMaterial.SetColor("_BaseColor", color);
                }
            }
            if (_entranceMaterial != null && _entranceMaterial.HasProperty("_BaseColor"))
            {
                _entranceMaterial.SetColor("_BaseColor", _entranceMaterial.color);
            }
            if (_statusText != null)
            {
                _statusText.text = BuildFormat.StatusText(Preview);
                _statusText.color = Preview.CanPlace ? _canPlaceTextColor : _blockedTextColor;
            }
            if (_buildButton != null)
            {
                _buildButton.interactable = Preview.CanPlace;
                TMP_Text label = _buildButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = IsMoving ? Loc.T(BuildFormat.MoveButtonText) : BuildFormat.BuildButtonText(Preview.Card);
                }
            }
        }

        private Camera Cam => _camera != null ? _camera : Camera.main;

        private bool TryGround(Vector2 screenPosition, out Vector3 ground)
        {
            ground = default;
            Camera cam = Cam;
            return cam != null && QuarterViewMath.TryRayToGround(cam.ScreenPointToRay(screenPosition), 0f, out ground);
        }

        // Keeps a start position inside the mine when the screen middle is near the edge.
        private static Vector2Int ClampInside(BuildGrid grid, Vector2Int origin, Vector2Int size) => new Vector2Int(
            Mathf.Clamp(origin.x, grid.MinCell.x, grid.MaxCell.x - size.x + 1),
            Mathf.Clamp(origin.y, grid.MinCell.y, grid.MaxCell.y - size.y + 1));
    }
}
