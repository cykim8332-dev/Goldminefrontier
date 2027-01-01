using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// STEP 128 measuring tool, only in development builds on the phone (never in the editor or a normal build): reads
    /// <c>perf.txt</c> next to the save every second and applies the drawing settings written there, so one profiling build can compare
    /// them. One "key=value" a line: shadowDistance, shadowRes, surroundShadows (0/1: the trees, rocks and fence outside the mine cast
    /// shadows), hdr (0/1), post (0/1: all screen effects), bloom (0/1: strength as designed or 0), bloomHQ (0/1), bloomQuarter (0/1:
    /// quarter instead of half size), bloomIterations, vignette (0/1), tonemap (0/1), renderScale, upscale (0 auto, 1 linear, 2 point, 3 FSR), far (camera draw distance in m),
    /// lodBias; STEP 130: crowd (fills the mine through <see cref="DevCrowd"/>: 0 or less nothing, otherwise the workers wanted — 8 is the
    /// rules card's limit, more raises it in memory only) and raid (a new number starts a raid); STEP 131: build (a new number fills the free
    /// places with buildings) and thieves (a new number brings thieves up to the limit). These act once when their number changes.
    /// Unknown keys and bad numbers are ignored; a key that is not written keeps its last value. The URP asset is only changed in
    /// memory on the phone, never saved. (개발용: 휴대폰 파일로 그리기 설정을 바꿔 비교)
    /// </summary>
    public sealed class DevRenderSwitches : MonoBehaviour
    {
        public const string FileName = "perf.txt";
        private const string LogCategory = "Perf";

        private static float BloomIntensity = -1f;
        private float _crowd;
        private float _raid;
        private float _build;
        private float _thieves;

        private string _path;
        private DateTime _lastWrite;
        private float _nextCheck;

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("DevRenderSwitches");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<DevRenderSwitches>();
        }
#endif

        private void Awake() => _path = Path.Combine(Application.persistentDataPath, FileName);

        private void Update()
        {
            if (Time.unscaledTime < _nextCheck)
            {
                return;
            }
            _nextCheck = Time.unscaledTime + 1f;
            if (!File.Exists(_path))
            {
                return;
            }
            DateTime write = File.GetLastWriteTimeUtc(_path);
            if (write == _lastWrite)
            {
                return;
            }
            _lastWrite = write;
            Dictionary<string, float> values = Parse(File.ReadAllText(_path));
            Debug.Log("[" + LogCategory + "] " + Apply(values));
            if (values.TryGetValue("crowd", out float crowd) && crowd != _crowd)
            {
                _crowd = crowd;
                if (crowd > 0)
                {
                    Debug.Log("[" + LogCategory + "] crowd " + crowd + " started: " + DevCrowd.Fill((int)crowd));
                }
            }
            if (values.TryGetValue("raid", out float raid) && raid != _raid)
            {
                _raid = raid;
                if (raid > 0)
                {
                    Debug.Log("[" + LogCategory + "] raid started: " + DevCrowd.Raid());
                }
            }
            if (values.TryGetValue("build", out float build) && build != _build)
            {
                _build = build;
                if (build > 0)
                {
                    Debug.Log("[" + LogCategory + "] build started: " + DevCrowd.Build());
                }
            }
            if (values.TryGetValue("thieves", out float thieves) && thieves != _thieves)
            {
                _thieves = thieves;
                if (thieves > 0)
                {
                    Debug.Log("[" + LogCategory + "] thieves came: " + DevCrowd.Thieves());
                }
            }
        }

        /// <summary>"key=value" lines to numbers (keys lower case); lines without '=' or with a bad number are skipped.</summary>
        public static Dictionary<string, float> Parse(string text)
        {
            var values = new Dictionary<string, float>();
            if (string.IsNullOrEmpty(text))
            {
                return values;
            }
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }
                if (float.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                {
                    values[line.Substring(0, eq).Trim().ToLowerInvariant()] = value;
                }
            }
            return values;
        }

        private static string Apply(Dictionary<string, float> v)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                if (v.TryGetValue("shadowdistance", out float d)) urp.shadowDistance = d;
                if (v.TryGetValue("shadowres", out float r)) urp.mainLightShadowmapResolution = (int)r;
                if (v.TryGetValue("hdr", out float h)) urp.supportsHDR = h > 0.5f;
                if (v.TryGetValue("renderscale", out float s)) urp.renderScale = s;
                if (v.TryGetValue("upscale", out float up)) urp.upscalingFilter = (UpscalingFilterSelection)(int)up; // 0 auto, 1 linear, 2 point, 3 FSR
            }
            if (v.TryGetValue("lodbias", out float lod)) QualitySettings.lodBias = lod;
            Camera cam = Camera.main;
            if (cam != null)
            {
                if (v.TryGetValue("far", out float far)) cam.farClipPlane = far;
                if (v.TryGetValue("post", out float post) && cam.TryGetComponent(out UniversalAdditionalCameraData data))
                {
                    data.renderPostProcessing = post > 0.5f;
                }
            }
            string effects = "";
            foreach (Volume volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                VolumeProfile profile = volume.sharedProfile; // changed in memory only; a player never writes assets
                if (profile == null)
                {
                    continue;
                }
                if (profile.TryGet(out Bloom bloom))
                {
                    if (BloomIntensity < 0) BloomIntensity = bloom.intensity.value; // remember the designed strength
                    if (v.TryGetValue("bloom", out float b)) bloom.intensity.Override(b > 0.5f ? BloomIntensity : 0f); // intensity 0 = Bloom pass skipped
                    if (v.TryGetValue("bloomhq", out float hq)) bloom.highQualityFiltering.Override(hq > 0.5f);
                    if (v.TryGetValue("bloomquarter", out float q)) bloom.downscale.Override(q > 0.5f ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
                    if (v.TryGetValue("bloomiterations", out float it)) bloom.maxIterations.Override((int)it);
                    effects += " bloom " + bloom.intensity.value + " hq " + bloom.highQualityFiltering.value + " " + bloom.downscale.value + " it " + bloom.maxIterations.value;
                }
                if (profile.TryGet(out Vignette vignette))
                {
                    if (v.TryGetValue("vignette", out float vg)) vignette.active = vg > 0.5f;
                    effects += " vignette " + vignette.active;
                }
                if (profile.TryGet(out Tonemapping tonemap))
                {
                    if (v.TryGetValue("tonemap", out float tm)) tonemap.active = tm > 0.5f;
                    effects += " tonemap " + tonemap.active;
                }
            }
            if (v.TryGetValue("surroundshadows", out float ss))
            {
                SetShadows("Map/Surroundings", ss > 0.5f);
                SetShadows("Map/BoundaryFence", ss > 0.5f);
            }
            return "applied " + string.Join(", ", Describe(v)) + " |" + effects + (urp != null ? " | urp shadow " + urp.shadowDistance + " res " + urp.mainLightShadowmapResolution
                + " hdr " + urp.supportsHDR + " scale " + urp.renderScale + " upscale " + urp.upscalingFilter : " | no URP asset");
        }

        private static void SetShadows(string path, bool on)
        {
            GameObject root = GameObject.Find(path);
            if (root == null)
            {
                return;
            }
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        private static IEnumerable<string> Describe(Dictionary<string, float> v)
        {
            foreach (KeyValuePair<string, float> pair in v)
            {
                yield return pair.Key + "=" + pair.Value.ToString(CultureInfo.InvariantCulture);
            }
        }
    }
}
