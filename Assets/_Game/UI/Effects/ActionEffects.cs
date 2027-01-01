using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Workers;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Effects for the player's and the fighters' actions (STEP 124-B, developer decisions): a green "+$" text over the gold vault when gold
    /// is sold (shown at every quality, Off included), a dust puff around a building when it is built, moved or upgraded, dust and stone
    /// bits when one is demolished, a short spark where a guard or thief is hit and a little dust at the feet of one who falls. It only
    /// listens to the game's events and reads the combat roster (nothing here changes the game). Bursts follow
    /// <see cref="EffectRules.BurstCount"/> and come from <see cref="EffectPool{T}"/>. (행동 효과: 판매 글자·건설 먼지·철거·타격 불꽃·쓰러짐 먼지)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActionEffects : MonoBehaviour
    {
        /// <summary>Real seconds between looks for guards and thieves.</summary>
        public const float RescanSeconds = 1f;

        /// <summary>Part of the screen kept free at each edge for the sale text.</summary>
        public const float ScreenMargin = 0.1f;

        [Header("Effect prefabs (made by Tools/Gold Mine Frontier/Set Up Effects)")]
        [SerializeField] private ParticleSystem _buildDust;
        [SerializeField] private ParticleSystem _rubble;
        [SerializeField] private ParticleSystem _hitSpark;

        [Header("Sale text")]
        [Tooltip("The inactive text that is copied for each sale.")]
        [SerializeField] private FloatingText _saleText;
        [Tooltip("The full-screen layer the sale text moves in.")]
        [SerializeField] private RectTransform _textLayer;
        [Tooltip("The gold vault building (the text starts over it).")]
        [SerializeField] private Transform _vault;

        [Header("Bits in one burst at High")]
        [Range(1, 60)] [SerializeField] private int _buildDustCount = 25;
        [Range(1, 60)] [SerializeField] private int _rubbleCount = 12;
        [Range(1, 30)] [SerializeField] private int _sparkCount = 8;
        [Range(1, 30)] [SerializeField] private int _downDustCount = 10;

        [Tooltip("Most copies of one effect.")]
        [Range(1, 16)] [SerializeField] private int _poolSize = 8;

        private readonly Dictionary<GameId, double> _lastHit = new Dictionary<GameId, double>();
        private readonly Dictionary<GameId, Transform> _fighters = new Dictionary<GameId, Transform>();
        private EffectPool<ParticleSystem> _dust;
        private EffectPool<ParticleSystem> _bits;
        private EffectPool<ParticleSystem> _sparks;
        private EffectPool<FloatingText> _texts;
        private EventBus _events;
        private float _nextRescan;

        public ParticleSystem BuildDustPrefab => _buildDust;
        public ParticleSystem RubblePrefab => _rubble;
        public ParticleSystem HitSparkPrefab => _hitSpark;
        public FloatingText SaleTextTemplate => _saleText;
        public RectTransform TextLayer => _textLayer;
        public Transform Vault => _vault;
        public int BuildDustCount => _buildDustCount;
        public int RubbleCount => _rubbleCount;
        public int SparkCount => _sparkCount;
        public int DownDustCount => _downDustCount;
        public EffectPool<FloatingText> TextPool => _texts;

        /// <summary>Sale texts shown so far.</summary>
        public int SaleTexts { get; private set; }

        /// <summary>The last sale text, e.g. "+$1,234".</summary>
        public string LastSaleText { get; private set; } = "";

        /// <summary>Dust puffs for a built, moved or upgraded building so far.</summary>
        public int BuildBursts { get; private set; }

        /// <summary>Demolish effects so far.</summary>
        public int DemolishBursts { get; private set; }

        /// <summary>Hit sparks so far.</summary>
        public int HitSparks { get; private set; }

        /// <summary>Dust puffs for a fighter falling so far.</summary>
        public int DownDusts { get; private set; }

        /// <summary>Bits in the last burst.</summary>
        public int LastBurstBits { get; private set; }

        private void Start()
        {
            _dust = MakePool(_buildDust);
            _bits = MakePool(_rubble);
            _sparks = MakePool(_hitSpark);
            if (_saleText != null)
            {
                _saleText.gameObject.SetActive(false);
                _texts = new EffectPool<FloatingText>(_saleText, _textLayer != null ? _textLayer : (RectTransform)_saleText.transform.parent,
                    _poolSize, t => t.IsRunning);
            }
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (_events != null)
            {
                _events.Subscribe<MoneyChangedEvent>(OnMoney);
                _events.Subscribe<BuildingBuiltEvent>(OnBuilt);
                _events.Subscribe<BuildingMovedEvent>(OnMoved);
                _events.Subscribe<BuildingUpgradedEvent>(OnUpgraded);
                _events.Subscribe<BuildingDemolishedEvent>(OnDemolished);
                _events.Subscribe<CombatUnitDownEvent>(OnDown);
                _events.Subscribe<GameStateRestoredEvent>(OnRestored);
            }
            RescanFighters();
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Unsubscribe<MoneyChangedEvent>(OnMoney);
                _events.Unsubscribe<BuildingBuiltEvent>(OnBuilt);
                _events.Unsubscribe<BuildingMovedEvent>(OnMoved);
                _events.Unsubscribe<BuildingUpgradedEvent>(OnUpgraded);
                _events.Unsubscribe<BuildingDemolishedEvent>(OnDemolished);
                _events.Unsubscribe<CombatUnitDownEvent>(OnDown);
                _events.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            }
        }

        private EffectPool<ParticleSystem> MakePool(ParticleSystem prefab)
        {
            if (prefab == null)
            {
                return null;
            }
            var pool = new EffectPool<ParticleSystem>(prefab, transform, _poolSize, p => p.particleCount > 0);
            pool.Prewarm(1);
            return pool;
        }

        // a loaded game's hits are not new hits
        private void OnRestored(GameStateRestoredEvent e) => _lastHit.Clear();

        private void Update()
        {
            if (Time.unscaledTime >= _nextRescan)
            {
                RescanFighters();
            }
            UpdateHits();
        }

        // ------------------------------------------------------------------ gold sale

        private void OnMoney(MoneyChangedEvent e)
        {
            if (EffectRules.IsGoldSale(e.Reason, e.Delta))
            {
                ShowSale(e.Delta);
            }
        }

        /// <summary>Shows the "+$" text of a sale over the vault (public for tests; the game calls it on each gold sale).</summary>
        public void ShowSale(long dollars)
        {
            if (_texts == null)
            {
                return;
            }
            string text = EffectRules.SaleText(dollars);
            RectTransform layer = _textLayer != null ? _textLayer : (RectTransform)_saleText.transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, SaleScreenPoint(), null, out Vector2 local);
            _texts.Get().Play(text, local);
            LastSaleText = text;
            SaleTexts++;
        }

        // over the vault, kept inside the screen; the upper middle of the screen when the vault is behind the camera or missing
        private Vector2 SaleScreenPoint()
        {
            var point = new Vector2(Screen.width * 0.5f, Screen.height * 0.7f);
            Camera camera = Camera.main;
            if (_vault != null && camera != null)
            {
                Vector3 screen = camera.WorldToScreenPoint(Top(_vault));
                if (screen.z > 0f)
                {
                    point = screen;
                }
            }
            point.x = Mathf.Clamp(point.x, Screen.width * ScreenMargin, Screen.width * (1f - ScreenMargin));
            point.y = Mathf.Clamp(point.y, Screen.height * ScreenMargin, Screen.height * (1f - ScreenMargin));
            return point;
        }

        // ------------------------------------------------------------------ buildings

        private void OnBuilt(BuildingBuiltEvent e) => BuildingDust(e.BuildingId, e.Cell);

        private void OnMoved(BuildingMovedEvent e) => BuildingDust(e.BuildingId, e.ToCell);

        private void OnUpgraded(BuildingUpgradedEvent e) => BuildingDust(e.BuildingId, null);

        private void OnDemolished(BuildingDemolishedEvent e)
        {
            EffectQuality quality = EffectSettings.Quality;
            Bounds bounds = BuildingBounds(e.BuildingId, e.Cell);
            bool dust = Dust(bounds, _buildDustCount, quality);
            bool bits = Burst(_bits, new Vector3(bounds.center.x, bounds.min.y + 0.5f, bounds.center.z), _rubbleCount, quality);
            if (dust || bits)
            {
                DemolishBursts++;
            }
        }

        private void BuildingDust(GameId buildingId, Vector2Int? cell)
        {
            if (Dust(BuildingBounds(buildingId, cell), _buildDustCount, EffectSettings.Quality))
            {
                BuildBursts++;
            }
        }

        // the building's own shape when it is in the scene, otherwise a 4 m square at its grid cell
        private static Bounds BuildingBounds(GameId buildingId, Vector2Int? cell)
        {
            foreach (PlacedBuilding building in FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None))
            {
                if (building.Id == buildingId)
                {
                    return BoundsOf(building.transform);
                }
            }
            Vector3 center = cell.HasValue ? BuildGrid.CellCenter(cell.Value) : Vector3.zero;
            return new Bounds(center, new Vector3(4f, 0.5f, 4f));
        }

        // a ring of dust over the ground the bounds stand on
        private bool Dust(Bounds bounds, int full, EffectQuality quality)
        {
            ParticleSystem effect = Burst(_dust, new Vector3(bounds.center.x, bounds.min.y + 0.2f, bounds.center.z), full, quality,
                new Vector3(Mathf.Max(1f, bounds.size.x * 1.1f), Mathf.Max(1f, bounds.size.z * 1.1f), 0.2f));
            return effect != null;
        }

        // ------------------------------------------------------------------ combat

        private void UpdateHits()
        {
            CombatSystem combat = CombatSystem.Current;
            if (combat == null || combat.Roster == null)
            {
                return;
            }
            for (int nUnit = 0; nUnit < combat.Roster.All.Count; nUnit++)
            {
                CombatUnit unit = combat.Roster.All[nUnit];
                bool known = _lastHit.TryGetValue(unit.Id, out double before);
                _lastHit[unit.Id] = unit.LastHitTime;
                if (known && unit.LastHitTime > before && unit.LastHitTime >= 0d)
                {
                    Spark(unit.Id);
                }
            }
        }

        private void Spark(GameId unitId)
        {
            Transform fighter = Fighter(unitId);
            if (fighter != null && Burst(_sparks, BoundsOf(fighter).center, _sparkCount, EffectSettings.Quality))
            {
                HitSparks++;
            }
        }

        private void OnDown(CombatUnitDownEvent e)
        {
            Transform fighter = Fighter(e.UnitId);
            if (fighter == null)
            {
                return;
            }
            ParticleSystem effect = Burst(_dust, fighter.position + new Vector3(0f, 0.1f, 0f), _downDustCount, EffectSettings.Quality,
                new Vector3(1.2f, 1.2f, 0.2f));
            if (effect != null)
            {
                DownDusts++;
            }
        }

        private Transform Fighter(GameId unitId)
        {
            if (!_fighters.TryGetValue(unitId, out Transform fighter) || fighter == null)
            {
                RescanFighters();
                _fighters.TryGetValue(unitId, out fighter);
            }
            return fighter;
        }

        /// <summary>Looks for guards and thieves now (public for tests; also every second and when a fighter is not known yet).</summary>
        public void RescanFighters()
        {
            _nextRescan = Time.unscaledTime + RescanSeconds;
            _fighters.Clear();
            foreach (GuardView guard in FindObjectsByType<GuardView>(FindObjectsSortMode.None))
            {
                if (guard.GuardId.IsValid)
                {
                    _fighters[guard.GuardId] = guard.transform;
                }
            }
            foreach (ThiefView thief in FindObjectsByType<ThiefView>(FindObjectsSortMode.None))
            {
                if (thief.UnitId.IsValid)
                {
                    _fighters[thief.UnitId] = thief.transform;
                }
            }
        }

        // ------------------------------------------------------------------ shared

        private bool Burst(EffectPool<ParticleSystem> pool, Vector3 position, int full, EffectQuality quality) =>
            Burst(pool, position, full, quality, null) != null;

        private ParticleSystem Burst(EffectPool<ParticleSystem> pool, Vector3 position, int full, EffectQuality quality, Vector3? area)
        {
            int bits = EffectRules.BurstCount(full, quality);
            if (pool == null || bits <= 0)
            {
                return null;
            }
            ParticleSystem effect = pool.Get();
            effect.transform.position = position;
            if (area.HasValue)
            {
                ParticleSystem.ShapeModule shape = effect.shape;
                shape.scale = area.Value;
            }
            effect.Play();
            effect.Emit(bits);
            LastBurstBits = bits;
            return effect;
        }

        private static Vector3 Top(Transform t)
        {
            Bounds bounds = BoundsOf(t);
            Vector3 point = bounds.center;
            point.y = bounds.max.y;
            return point;
        }

        private static Bounds BoundsOf(Transform t)
        {
            var bounds = new Bounds(t.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy)
                {
                    continue;
                }
                if (any)
                {
                    bounds.Encapsulate(r.bounds);
                }
                else
                {
                    bounds = r.bounds;
                    any = true;
                }
            }
            return bounds;
        }
    }
}
