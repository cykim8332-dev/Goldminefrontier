using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Production effects in the world (STEP 124-A, developer decisions): dust at a vein while miners or an excavator dig it, grey dust over
    /// the crusher while it crushes, stone chips when a truck starts loading or unloading, and a gold sparkle at the gold plant each time it
    /// makes gold. It only reads the game (nothing here changes it). The steady dust follows <see cref="EffectRules.ShowsSteadyDust"/>, the
    /// bursts <see cref="EffectRules.BurstCount"/>; bursts come from <see cref="EffectPool{T}"/>. Particles run on game time, so they stop
    /// while paused and speed up at 2x / 3x. (생산 효과: 채굴 먼지·쇄석기 먼지·적재 부스러기·금 반짝임, 게임을 읽기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameEffects : MonoBehaviour
    {
        /// <summary>Real seconds between looks for new veins, machines and buildings.</summary>
        public const float RescanSeconds = 1f;

        [Header("Effect prefabs (made by Tools/Gold Mine Frontier/Set Up Effects)")]
        [SerializeField] private ParticleSystem _miningDust;
        [SerializeField] private ParticleSystem _crusherDust;
        [SerializeField] private ParticleSystem _oreChips;
        [SerializeField] private ParticleSystem _goldSparkle;

        [Header("Bits in one burst at High")]
        [Range(1, 60)] [SerializeField] private int _chipCount = 20;
        [Range(1, 60)] [SerializeField] private int _sparkleCount = 15;

        [Tooltip("Most copies of one burst effect.")]
        [Range(1, 16)] [SerializeField] private int _poolSize = 8;

        private readonly Dictionary<OreVeinView, ParticleSystem> _veinDust = new Dictionary<OreVeinView, ParticleSystem>();
        private readonly Dictionary<GameId, HaulState> _lastHaul = new Dictionary<GameId, HaulState>();
        private readonly List<EquipmentView> _machines = new List<EquipmentView>();
        private CrusherView _crusher;
        private ParticleSystem _crusherEmitter;
        private GoldPlantView _plant;
        private EffectPool<ParticleSystem> _chips;
        private EffectPool<ParticleSystem> _sparkles;
        private EventBus _events;
        private long _lastGoldMade = -1;
        private float _nextRescan;

        public ParticleSystem MiningDustPrefab => _miningDust;
        public ParticleSystem CrusherDustPrefab => _crusherDust;
        public ParticleSystem OreChipsPrefab => _oreChips;
        public ParticleSystem GoldSparklePrefab => _goldSparkle;
        public int ChipCount => _chipCount;
        public int SparkleCount => _sparkleCount;
        public EffectPool<ParticleSystem> ChipPool => _chips;
        public EffectPool<ParticleSystem> SparklePool => _sparkles;

        /// <summary>Ore chip bursts played so far.</summary>
        public int ChipBursts { get; private set; }

        /// <summary>Gold sparkle bursts played so far.</summary>
        public int SparkleBursts { get; private set; }

        /// <summary>Bits in the last burst.</summary>
        public int LastBurstBits { get; private set; }

        /// <summary>Whether the crusher's dust is on now.</summary>
        public bool IsCrusherDustOn => _crusherEmitter != null && _crusherEmitter.isEmitting;

        /// <summary>Whether a vein's dust is on now.</summary>
        public bool IsVeinDustOn(GameId veinId)
        {
            foreach (KeyValuePair<OreVeinView, ParticleSystem> pair in _veinDust)
            {
                if (pair.Key != null && pair.Key.VeinId == veinId)
                {
                    return pair.Value != null && pair.Value.isEmitting;
                }
            }
            return false;
        }

        /// <summary>Whether a vein is being dug now: it can be mined, ore storage has room and a miner or excavator works it.</summary>
        public static bool IsMining(OreVeinState vein, MiningProduction production) =>
            vein != null && production != null && vein.CanMine && !production.IsStorageFull
            && (production.CountWorking(vein) > 0 || production.EquipmentRate(vein) > 0);

        private void Start()
        {
            if (_oreChips != null)
            {
                _chips = new EffectPool<ParticleSystem>(_oreChips, transform, _poolSize, IsBusy);
                _chips.Prewarm(2);
            }
            if (_goldSparkle != null)
            {
                _sparkles = new EffectPool<ParticleSystem>(_goldSparkle, transform, _poolSize, IsBusy);
                _sparkles.Prewarm(2);
            }
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GameStateRestoredEvent>(OnRestored);
            Rescan();
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
        }

        // a loaded game's gold count is not new gold
        private void OnRestored(GameStateRestoredEvent e) => _lastGoldMade = -1;

        private void Update()
        {
            if (Time.unscaledTime >= _nextRescan)
            {
                Rescan();
            }
            EffectQuality quality = EffectSettings.Quality;
            bool steady = EffectRules.ShowsSteadyDust(quality);
            UpdateVeins(steady);
            UpdateCrusher(steady);
            UpdateTrucks(quality);
            UpdateGold(quality);
        }

        /// <summary>Looks for veins, machines, the crusher and the gold plant now (public for tests; also every second).</summary>
        public void Rescan()
        {
            _nextRescan = Time.unscaledTime + RescanSeconds;
            if (_miningDust != null)
            {
                foreach (OreVeinView vein in FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
                {
                    if (!_veinDust.ContainsKey(vein))
                    {
                        _veinDust.Add(vein, MakeSteady(_miningDust, vein.transform, false));
                    }
                }
            }
            if (_crusher == null || _crusherEmitter == null)
            {
                _crusher = FindAnyObjectByType<CrusherView>();
                if (_crusher != null && _crusherDust != null)
                {
                    _crusherEmitter = MakeSteady(_crusherDust, _crusher.transform, true);
                }
            }
            if (_plant == null)
            {
                _plant = FindAnyObjectByType<GoldPlantView>();
            }
            _machines.Clear();
            _machines.AddRange(FindObjectsByType<EquipmentView>(FindObjectsSortMode.None));
        }

        private void UpdateVeins(bool steady)
        {
            MiningSystem mining = MiningSystem.Current;
            foreach (KeyValuePair<OreVeinView, ParticleSystem> pair in _veinDust)
            {
                bool on = false;
                if (steady && pair.Key != null && mining != null && mining.Veins != null
                    && mining.Veins.TryGet(pair.Key.VeinId, out OreVeinState vein))
                {
                    on = IsMining(vein, mining.Production);
                }
                SetSteady(pair.Value, on);
            }
        }

        private void UpdateCrusher(bool steady)
        {
            ProcessingSystem processing = ProcessingSystem.Current;
            bool on = steady && processing != null && processing.Crusher != null && processing.Crusher.State == CrusherState.Crushing;
            SetSteady(_crusherEmitter, on);
        }

        private void UpdateTrucks(EffectQuality quality)
        {
            TruckHauling hauling = WorkerSystem.Current != null ? WorkerSystem.Current.TruckHauling : null;
            if (hauling == null)
            {
                return;
            }
            foreach (EquipmentView machine in _machines)
            {
                if (machine == null)
                {
                    continue;
                }
                GameId id = machine.EquipmentId;
                HaulState now = hauling.StateOf(id);
                bool known = _lastHaul.TryGetValue(id, out HaulState before);
                _lastHaul[id] = now;
                if (known && now != before && (now == HaulState.Loading || now == HaulState.Unloading))
                {
                    if (Burst(_chips, Top(machine.transform), _chipCount, quality))
                    {
                        ChipBursts++;
                    }
                }
            }
        }

        private void UpdateGold(EffectQuality quality)
        {
            ProcessingSystem processing = ProcessingSystem.Current;
            if (processing == null || processing.GoldPlant == null)
            {
                return;
            }
            long made = processing.GoldPlant.GoldMade;
            bool newGold = _lastGoldMade >= 0 && made > _lastGoldMade;
            _lastGoldMade = made;
            if (newGold && _plant != null && Burst(_sparkles, Top(_plant.transform), _sparkleCount, quality))
            {
                SparkleBursts++;
            }
        }

        private bool Burst(EffectPool<ParticleSystem> pool, Vector3 position, int full, EffectQuality quality)
        {
            int bits = EffectRules.BurstCount(full, quality);
            if (pool == null || bits <= 0)
            {
                return false;
            }
            ParticleSystem effect = pool.Get();
            effect.transform.position = position;
            effect.Play();
            effect.Emit(bits);
            LastBurstBits = bits;
            return true;
        }

        private static bool IsBusy(ParticleSystem effect) => effect.particleCount > 0;

        // a steady emitter as a child of the thing it belongs to: over the whole vein from its middle height (dust from the base hides
        // inside the rock), or on top of the crusher
        private static ParticleSystem MakeSteady(ParticleSystem prefab, Transform owner, bool onTop)
        {
            ParticleSystem effect = Instantiate(prefab, owner);
            effect.name = prefab.name;
            Bounds bounds = BoundsOf(owner);
            Vector3 point = bounds.center;
            point.y = onTop ? bounds.max.y : bounds.center.y;
            effect.transform.position = point;
            effect.transform.rotation = prefab.transform.rotation;
            if (!onTop)
            {
                ParticleSystem.ShapeModule shape = effect.shape;
                shape.scale = new Vector3(Mathf.Max(1f, bounds.size.x * 1.1f), Mathf.Max(1f, bounds.size.z * 1.1f), 0.2f);
            }
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return effect;
        }

        private static void SetSteady(ParticleSystem effect, bool on)
        {
            if (effect == null)
            {
                return;
            }
            if (on && !effect.isEmitting)
            {
                effect.Play();
            }
            else if (!on && effect.isEmitting)
            {
                effect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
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
