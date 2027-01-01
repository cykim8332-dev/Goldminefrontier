using System.Collections.Generic;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Work sounds in the world (STEP 125-B, developer decisions): an excavator's hydraulic hum while it digs, a truck's engine while it
    /// drives, the crusher's thumping while it crushes and pickaxes while miners dig a vein — the same things the 124-A dust follows. Each
    /// loops while its thing works, louder the nearer it is to the middle of the screen (ground distance, <see cref="AudioRules.DistanceVolume"/>)
    /// and placed left or right where it is on screen; only the <see cref="AudioRules.MaxLoops"/> nearest play. It only reads the game.
    /// World sounds stop while paused; game speed does not change the pitch; the Sound setting sets the volume.
    /// (기계·채굴 소리: 굴착기·트럭·쇄석기·곡괭이, 화면 가운데에서 가까울수록 크게, 가까운 6개만, 게임을 읽기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MachineAudio : MonoBehaviour
    {
        /// <summary>Real seconds between looks for new veins, machines and the crusher.</summary>
        public const float RescanSeconds = 1f;

        [Header("Loops (set by Tools/Gold Mine Frontier/Set Up Audio)")]
        [SerializeField] private AudioClip _excavator;
        [SerializeField] private AudioClip _truck;
        [SerializeField] private AudioClip _crusher;
        [SerializeField] private AudioClip _pickaxe;

        [Header("Volume at 100% and up close")]
        [Range(0f, 1f)] [SerializeField] private float _excavatorVolume = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float _truckVolume = 0.3f;
        [Range(0f, 1f)] [SerializeField] private float _crusherVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float _pickaxeVolume = 0.5f;

        private readonly List<OreVeinView> _veins = new List<OreVeinView>();
        private readonly List<EquipmentView> _machines = new List<EquipmentView>();
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private readonly Dictionary<Object, int> _voiceOf = new Dictionary<Object, int>();
        private AudioSource[] _voices;
        private Object[] _voiceOwner;
        private LoopSound[] _voiceSound;
        private CrusherView _crusherView;
        private float _nextRescan;
        private bool _paused;

        private struct Candidate
        {
            public Object Owner;
            public LoopSound Sound;
            public Vector3 Position;
            public float Meters;
        }

        public AudioClip ClipFor(LoopSound sound)
        {
            switch (sound)
            {
                case LoopSound.Excavator: return _excavator;
                case LoopSound.Truck: return _truck;
                case LoopSound.Crusher: return _crusher;
                default: return _pickaxe;
            }
        }

        /// <summary>Whether the world sounds are paused now (the game is paused).</summary>
        public bool IsPaused => _paused;

        /// <summary>Tests: a ground point to listen from in place of the middle of the screen (null: the screen).</summary>
        public Vector3? ListenAt { get; set; }

        /// <summary>Work loops playing now (tests).</summary>
        public int PlayingCount
        {
            get
            {
                int count = 0;
                if (_voices != null)
                {
                    for (int i = 0; i < _voices.Length; i++)
                    {
                        if (!ReferenceEquals(_voiceOwner[i], null))
                        {
                            count++;
                        }
                    }
                }
                return count;
            }
        }

        /// <summary>Whether a <paramref name="sound"/> loop plays now for <paramref name="owner"/> (a vein, machine or the crusher view; tests).</summary>
        public bool IsPlaying(Object owner, LoopSound sound) =>
            owner != null && _voiceOf.TryGetValue(owner, out int i) && _voiceSound[i] == sound;

        /// <summary>The volume of <paramref name="owner"/>'s loop now, 0 when it has none (tests).</summary>
        public float VolumeOf(Object owner) => owner != null && _voiceOf.TryGetValue(owner, out int i) ? _voices[i].volume : 0f;

        private void Awake()
        {
            _voices = new AudioSource[AudioRules.MaxLoops];
            _voiceOwner = new Object[AudioRules.MaxLoops];
            _voiceSound = new LoopSound[AudioRules.MaxLoops];
            for (int i = 0; i < _voices.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                _voices[i] = source;
            }
        }

        private void Update()
        {
            bool paused = Time.timeScale <= 0f;
            if (paused != _paused)
            {
                _paused = paused;
                foreach (AudioSource voice in _voices)
                {
                    if (paused)
                    {
                        voice.Pause();
                    }
                    else
                    {
                        voice.UnPause();
                    }
                }
            }
            if (_paused)
            {
                return;
            }
            if (Time.unscaledTime >= _nextRescan)
            {
                Rescan();
            }
            Refresh();
        }

        /// <summary>Looks for veins, machines and the crusher now (public for tests; also every second).</summary>
        public void Rescan()
        {
            _nextRescan = Time.unscaledTime + RescanSeconds;
            _veins.Clear();
            _veins.AddRange(FindObjectsByType<OreVeinView>(FindObjectsSortMode.None));
            _machines.Clear();
            _machines.AddRange(FindObjectsByType<EquipmentView>(FindObjectsSortMode.None));
            if (_crusherView == null)
            {
                _crusherView = FindAnyObjectByType<CrusherView>();
            }
        }

        private float[] _meters = new float[16];
        private readonly List<int> _chosen = new List<int>();
        private readonly HashSet<Object> _keep = new HashSet<Object>();

        /// <summary>Chooses and updates the playing loops now (public for tests; also every frame while the game runs).</summary>
        public void Refresh()
        {
            Camera camera = Camera.main;
            Vector3 middle = ListenAt ?? (camera != null ? GroundMiddle(camera) : Vector3.zero);
            Collect(middle);

            // STEP 130: the lists are kept and refilled, so choosing the loops every frame makes no garbage
            if (_meters.Length < _candidates.Count)
            {
                _meters = new float[Mathf.Max(_candidates.Count, _meters.Length * 2)];
            }
            for (int i = 0; i < _candidates.Count; i++)
            {
                _meters[i] = _candidates[i].Meters;
            }
            List<int> chosen = _chosen;
            if (SoundSettings.SoundLevel > 0)
            {
                AudioRules.Nearest(_meters, _candidates.Count, AudioRules.MaxLoops, chosen);
            }
            else
            {
                chosen.Clear();
            }
            HashSet<Object> keep = _keep;
            keep.Clear();
            foreach (int c in chosen)
            {
                keep.Add(_candidates[c].Owner);
            }

            // stop the loops no longer chosen (or whose sound changed), then start or update the chosen ones
            for (int i = 0; i < _voices.Length; i++)
            {
                Object owner = _voiceOwner[i];
                // a destroyed owner (a sold truck) reads as null in Unity but still holds its slot: stop it too
                if (!ReferenceEquals(owner, null) && (owner == null || !keep.Contains(owner) || !SameSound(owner, _voiceSound[i], chosen)))
                {
                    StopVoice(i);
                }
            }
            float level = AudioRules.Volume(SoundSettings.SoundLevel);
            foreach (int c in chosen)
            {
                Candidate candidate = _candidates[c];
                if (!_voiceOf.TryGetValue(candidate.Owner, out int voice))
                {
                    voice = StartVoice(candidate);
                    if (voice < 0)
                    {
                        continue;
                    }
                }
                AudioSource source = _voices[voice];
                source.volume = BaseVolume(candidate.Sound) * level * AudioRules.DistanceVolume(candidate.Meters);
                source.panStereo = camera != null ? AudioRules.Pan(camera.WorldToViewportPoint(candidate.Position).x) : 0f;
            }
        }

        private bool SameSound(Object owner, LoopSound sound, List<int> chosen)
        {
            foreach (int c in chosen)
            {
                if (_candidates[c].Owner == owner)
                {
                    return _candidates[c].Sound == sound;
                }
            }
            return false;
        }

        private void Collect(Vector3 middle)
        {
            _candidates.Clear();
            MiningSystem mining = MiningSystem.Current;
            if (mining != null && mining.Veins != null && mining.Production != null)
            {
                foreach (OreVeinView view in _veins)
                {
                    if (view != null && mining.Veins.TryGet(view.VeinId, out OreVeinState vein) && vein.CanMine
                        && !mining.Production.IsStorageFull && mining.Production.CountWorking(vein) > 0)
                    {
                        Add(view, LoopSound.Pickaxe, view.transform.position, middle);
                    }
                }
            }
            foreach (EquipmentView machine in _machines)
            {
                EquipmentState state = machine != null ? machine.State : null;
                if (state == null || state.Model == null)
                {
                    continue;
                }
                if (state.Model.Category == EquipmentCategory.Excavator && state.WorkState == EquipmentWorkState.Working)
                {
                    Add(machine, LoopSound.Excavator, machine.transform.position, middle);
                }
                else if (state.Model.Category == EquipmentCategory.DumpTruck && state.WorkState == EquipmentWorkState.Moving)
                {
                    Add(machine, LoopSound.Truck, machine.transform.position, middle);
                }
            }
            ProcessingSystem processing = ProcessingSystem.Current;
            if (_crusherView != null && processing != null && processing.Crusher != null && processing.Crusher.State == CrusherState.Crushing)
            {
                Add(_crusherView, LoopSound.Crusher, _crusherView.transform.position, middle);
            }
        }

        private void Add(Object owner, LoopSound sound, Vector3 position, Vector3 middle)
        {
            if (ClipFor(sound) == null)
            {
                return;
            }
            var flat = new Vector2(position.x - middle.x, position.z - middle.z);
            _candidates.Add(new Candidate { Owner = owner, Sound = sound, Position = position, Meters = flat.magnitude });
        }

        private int StartVoice(Candidate candidate)
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!ReferenceEquals(_voiceOwner[i], null))
                {
                    continue;
                }
                AudioSource source = _voices[i];
                AudioClip clip = ClipFor(candidate.Sound);
                source.clip = clip;
                source.volume = 0f;
                source.time = Random.Range(0f, clip.length * 0.9f); // two veins or trucks do not sound in step
                source.Play();
                _voiceOwner[i] = candidate.Owner;
                _voiceSound[i] = candidate.Sound;
                _voiceOf[candidate.Owner] = i;
                return i;
            }
            return -1;
        }

        private void StopVoice(int i)
        {
            _voices[i].Stop();
            _voiceOf.Remove(_voiceOwner[i]);
            _voiceOwner[i] = null;
        }

        private float BaseVolume(LoopSound sound)
        {
            switch (sound)
            {
                case LoopSound.Excavator: return _excavatorVolume;
                case LoopSound.Truck: return _truckVolume;
                case LoopSound.Crusher: return _crusherVolume;
                default: return _pickaxeVolume;
            }
        }

        // where the middle of the screen meets the ground (y = 0); the camera's own spot when it looks above the horizon
        private static Vector3 GroundMiddle(Camera camera)
        {
            Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (ray.direction.y < -0.01f)
            {
                float t = -ray.origin.y / ray.direction.y;
                return ray.origin + ray.direction * t;
            }
            return camera.transform.position;
        }
    }
}
