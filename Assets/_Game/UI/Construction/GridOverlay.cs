using GoldMineFrontier.Construction;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Development view of the hidden build grid (STEP 091, developer decision: a "Grid" button in development builds only, the
    /// cells coloured on the ground by what takes them up). Builds a see-through texture (8 pixels per cell, thin lines on free cells)
    /// from <see cref="ConstructionSystem.Grid"/> each time it is shown, laid on a flat quad just above the ground. Read only.
    /// (개발용 격자 보기: 칸을 점유 종류별 색으로 땅 위에 표시, 개발 빌드에서만)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GridOverlay : MonoBehaviour
    {
        public const int PixelsPerCell = 8;
        private const float Height = 0.06f;

        [Tooltip("The Grid button (shown in development builds only).")]
        [SerializeField] private Button _toggleButton;

        [Tooltip("See-through unlit material for the overlay (its texture is set at run time).")]
        [SerializeField] private Material _material;

        private GameObject _quad;
        private Texture2D _texture;
        private Material _instance;

        public bool IsShown => _quad != null && _quad.activeSelf;

        public Button ToggleButton => _toggleButton;

        /// <summary>The colour of a cell kind (alpha = how strongly it shows).</summary>
        public static Color ColorOf(CellUse use)
        {
            switch (use)
            {
                case CellUse.Building: return new Color(0.90f, 0.20f, 0.20f, 0.55f);
                case CellUse.Vein: return new Color(0.55f, 0.35f, 0.15f, 0.60f);
                case CellUse.VeinWork: return new Color(1.00f, 0.60f, 0.10f, 0.50f);
                case CellUse.Road: return new Color(0.55f, 0.55f, 0.55f, 0.55f);
                case CellUse.Parking: return new Color(0.25f, 0.45f, 0.95f, 0.50f);
                case CellUse.TransportSpot: return new Color(0.20f, 0.85f, 0.30f, 0.55f);
                case CellUse.TestSpace: return new Color(0.65f, 0.30f, 0.85f, 0.45f);
                default: return new Color(0f, 0f, 0f, 0f);
            }
        }

        private static readonly Color Line = new Color(0.05f, 0.05f, 0.05f, 0.35f);

        private void Start()
        {
            if (_toggleButton != null)
            {
                _toggleButton.gameObject.SetActive(Debug.isDebugBuild);
                _toggleButton.onClick.AddListener(Toggle);
            }
        }

        private void OnDestroy()
        {
            if (_toggleButton != null)
            {
                _toggleButton.onClick.RemoveListener(Toggle);
            }
            if (_quad != null)
            {
                Destroy(_quad);
            }
            if (_texture != null)
            {
                Destroy(_texture);
            }
            if (_instance != null)
            {
                Destroy(_instance);
            }
        }

        public void Toggle() => SetShown(!IsShown);

        /// <summary>Shows the grid as it is now (drawn again each time) or hides it.</summary>
        public void SetShown(bool shown)
        {
            if (!shown)
            {
                if (_quad != null)
                {
                    _quad.SetActive(false);
                }
                return;
            }
            BuildGrid grid = ConstructionSystem.Current != null ? ConstructionSystem.Current.Grid : null;
            if (grid == null)
            {
                return;
            }
            Draw(grid);
            _quad.SetActive(true);
        }

        private void Draw(BuildGrid grid)
        {
            int w = grid.Size.x * PixelsPerCell;
            int h = grid.Size.y * PixelsPerCell;
            if (_texture == null || _texture.width != w || _texture.height != h)
            {
                if (_texture != null)
                {
                    Destroy(_texture);
                }
                _texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "BuildGridOverlay" };
            }
            var pixels = new Color32[w * h];
            for (int cz = 0; cz < grid.Size.y; cz++)
            {
                for (int cx = 0; cx < grid.Size.x; cx++)
                {
                    Color fill = ColorOf(grid.Get(grid.MinCell + new Vector2Int(cx, cz)).Use);
                    for (int pz = 0; pz < PixelsPerCell; pz++)
                    {
                        for (int px = 0; px < PixelsPerCell; px++)
                        {
                            bool edge = px == 0 || pz == 0;
                            Color c = edge ? (fill.a > 0f ? Color.Lerp(fill, Line, 0.5f) : Line) : fill;
                            pixels[(cz * PixelsPerCell + pz) * w + cx * PixelsPerCell + px] = c;
                        }
                    }
                }
            }
            _texture.SetPixels32(pixels);
            _texture.Apply(false);

            if (_quad == null)
            {
                _quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _quad.name = "BuildGridOverlay";
                Collider c = _quad.GetComponent<Collider>();
                if (c != null)
                {
                    DestroyImmediate(c); // not tappable (at once, so a tap in the same frame cannot hit it)
                }
                Renderer r = _quad.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (_material != null)
                {
                    _instance = new Material(_material);
                    r.sharedMaterial = _instance;
                }
            }
            Vector3 low = BuildGrid.CellCenter(grid.MinCell);
            Vector3 high = BuildGrid.CellCenter(grid.MaxCell);
            float cell = Core.WorldScale.CellSize;
            _quad.transform.position = new Vector3((low.x + high.x) / 2f, Height, (low.z + high.z) / 2f);
            _quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lies flat, texture up = north
            _quad.transform.localScale = new Vector3(grid.Size.x * cell, grid.Size.y * cell, 1f);
            if (_instance != null)
            {
                _instance.SetTexture("_BaseMap", _texture);
                _instance.mainTexture = _texture;
            }
        }
    }
}
