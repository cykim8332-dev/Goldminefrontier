using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 125-A sound: sets the import settings of the sound files in Assets/_Game/Audio (short sounds mono, loaded in memory; the music
    /// streamed), puts an "Audio" object with <see cref="GameAudio"/> in TestMine, gives every button in the scene a <see cref="ClickSound"/>,
    /// and adds the "Sound: 100%" and "Music: 100%" buttons left of the Effects button in the Stats window. STEP 125-B: the four work loops
    /// (mono, kept compressed in memory) and <see cref="MachineAudio"/> on the same Audio object. Running it again changes nothing.
    /// (소리 준비: 소리 파일 설정·장면 물체·버튼 소리·통계 창 음량 버튼)
    /// </summary>
    public static class AudioSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Audio";
        public const string SfxFolder = "Assets/_Game/Audio/Sfx";
        public const string MusicFolder = "Assets/_Game/Audio/Music";
        public const string ClickPath = SfxFolder + "/sfx_ui_click.ogg";
        public const string RaidWarningPath = SfxFolder + "/sfx_raid_warning.wav";
        public const string RaidAlarmPath = SfxFolder + "/sfx_raid_alarm.ogg";
        public const string RifleShotPath = SfxFolder + "/sfx_shot_rifle.wav";
        public const string PistolShotPath = SfxFolder + "/sfx_shot_pistol.wav";
        public const string MusicPath = MusicFolder + "/mus_desert_settlement.mp3";
        public const string ExcavatorLoopPath = SfxFolder + "/sfx_loop_excavator.ogg";
        public const string TruckLoopPath = SfxFolder + "/sfx_loop_truck.ogg";
        public const string CrusherLoopPath = SfxFolder + "/sfx_loop_crusher.ogg";
        public const string PickaxeLoopPath = SfxFolder + "/sfx_loop_pickaxe.wav";
        public const string AudioObjectName = "Audio";
        public const string SoundButtonName = "SoundButton";
        public const string MusicButtonName = "MusicButton";
        public const float Gap = 16f;

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log("[Audio] Set Up Audio: " + (changes.Count == 0 ? "nothing to change" : string.Join(", ", changes)));
        }

        /// <summary>Makes or updates the sound setup (TestMine must be open; run Set Up Effects first); returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = SceneManager.GetSceneByPath(SiteModelSetup.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException("Open " + SiteModelSetup.ScenePath + " first.");
            }
            var changes = new List<string>();
            foreach (string path in new[] { ClickPath, RaidWarningPath, RaidAlarmPath, RifleShotPath, PistolShotPath })
            {
                Import(path, Kind.Short, changes);
            }
            foreach (string path in new[] { ExcavatorLoopPath, TruckLoopPath, CrusherLoopPath, PickaxeLoopPath })
            {
                Import(path, Kind.Loop, changes);
            }
            Import(MusicPath, Kind.Music, changes);

            bool sceneChanged = AudioObject(scene, changes);
            sceneChanged |= ClickSounds(scene, changes);
            sceneChanged |= VolumeButtons(scene, changes);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return changes;
        }

        private enum Kind
        {
            Short,
            Loop,
            Music,
        }

        // short sounds: mono, 44.1 kHz, decompressed on load (no delay on a shot); work loops: mono, kept compressed in memory (the 20 s
        // pickaxe loop would take 3.6 MB decompressed); music: stereo, streamed from the file, lower quality
        private static void Import(string path, Kind kind, List<string> changes)
        {
            bool music = kind == Kind.Music;
            var importer = AssetImporter.GetAtPath(path) as AudioImporter
                ?? throw new InvalidOperationException("Sound file missing: " + path);
            bool changed = false;
            if (importer.forceToMono != !music)
            {
                importer.forceToMono = !music;
                changed = true;
            }
            if (importer.loadInBackground != music)
            {
                importer.loadInBackground = music;
                changed = true;
            }
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            AudioClipLoadType load = music ? AudioClipLoadType.Streaming
                : kind == Kind.Loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            float quality = music ? 0.3f : kind == Kind.Loop ? 0.5f : 0.6f;
            if (settings.loadType != load || settings.compressionFormat != AudioCompressionFormat.Vorbis
                || Mathf.Abs(settings.quality - quality) > 0.001f || settings.sampleRateSetting != AudioSampleRateSetting.OverrideSampleRate
                || settings.sampleRateOverride != 44100 || settings.preloadAudioData == music)
            {
                settings.loadType = load;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = quality;
                settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                settings.sampleRateOverride = 44100;
                settings.preloadAudioData = !music;
                importer.defaultSampleSettings = settings;
                changed = true;
            }
            if (changed)
            {
                importer.SaveAndReimport();
                changes.Add("import " + System.IO.Path.GetFileName(path));
            }
        }

        private static bool AudioObject(Scene scene, List<string> changes)
        {
            bool changed = false;
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == AudioObjectName);
            if (root == null)
            {
                root = new GameObject(AudioObjectName);
                SceneManager.MoveGameObjectToScene(root, scene);
                changed = true;
            }
            var audio = root.GetComponent<GameAudio>();
            if (audio == null)
            {
                audio = root.AddComponent<GameAudio>();
                changed = true;
            }
            var so = new SerializedObject(audio);
            changed |= UiThemeSetup.SetRef(so, "_click", Clip(ClickPath));
            changed |= UiThemeSetup.SetRef(so, "_raidWarning", Clip(RaidWarningPath));
            changed |= UiThemeSetup.SetRef(so, "_raidAlarm", Clip(RaidAlarmPath));
            changed |= UiThemeSetup.SetRef(so, "_rifleShot", Clip(RifleShotPath));
            changed |= UiThemeSetup.SetRef(so, "_pistolShot", Clip(PistolShotPath));
            changed |= UiThemeSetup.SetRef(so, "_music", Clip(MusicPath));
            so.ApplyModifiedPropertiesWithoutUndo();

            var machines = root.GetComponent<MachineAudio>();
            if (machines == null)
            {
                machines = root.AddComponent<MachineAudio>();
                changed = true;
            }
            var mo = new SerializedObject(machines);
            changed |= UiThemeSetup.SetRef(mo, "_excavator", Clip(ExcavatorLoopPath));
            changed |= UiThemeSetup.SetRef(mo, "_truck", Clip(TruckLoopPath));
            changed |= UiThemeSetup.SetRef(mo, "_crusher", Clip(CrusherLoopPath));
            changed |= UiThemeSetup.SetRef(mo, "_pickaxe", Clip(PickaxeLoopPath));
            mo.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("Audio object in the scene");
            }
            return changed;
        }

        private static bool ClickSounds(Scene scene, List<string> changes)
        {
            int added = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    if (button.GetComponent<ClickSound>() == null)
                    {
                        button.gameObject.AddComponent<ClickSound>();
                        EditorUtility.SetDirty(button.gameObject);
                        added++;
                    }
                }
            }
            if (added > 0)
            {
                changes.Add("click sound on " + added + " buttons");
            }
            return added > 0;
        }

        private static bool VolumeButtons(Scene scene, List<string> changes)
        {
            Transform safe = scene.GetRootGameObjects().Select(r => r.transform.Find("SafeArea")).FirstOrDefault(t => t != null)
                ?? throw new InvalidOperationException("HUD/SafeArea is missing");
            Transform panel = WorkerUiSetup.Find(safe, "StatsPanel");
            Transform effects = panel.Find(EffectsSetup.ButtonName) ?? throw new InvalidOperationException("Run Set Up Effects first");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeSetup.ThemePath)
                ?? throw new InvalidOperationException("Run Set Up UI Theme first");
            var stats = panel.GetComponentInParent<StatsPanel>(true) ?? UnityEngine.Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include);
            var so = new SerializedObject(stats);
            float step = EffectsSetup.ButtonWidth + Gap;
            bool changed = Button(panel, effects, theme, SoundButtonName, -32f - step, AudioRules.SoundLabel(100), so, "_soundButton", "_soundText");
            changed |= Button(panel, effects, theme, MusicButtonName, -32f - 2f * step, AudioRules.MusicLabel(100), so, "_musicButton", "_musicText");
            so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("Sound and Music buttons in the Stats window");
            }
            return changed;
        }

        // a copy of the Effects button (grey theme button, 96 tall) placed to its left, without its click wiring
        private static bool Button(Transform panel, Transform source, UiTheme theme, string name, float x, string text, SerializedObject stats,
            string buttonField, string textField)
        {
            bool changed = false;
            Transform button = panel.Find(name);
            if (button == null)
            {
                button = UnityEngine.Object.Instantiate(source.gameObject, panel).transform;
                button.name = name;
                button.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
                changed = true;
            }
            var rt = (RectTransform)button;
            var anchor = new Vector2(1f, 0f);
            var position = new Vector2(x, 24f);
            var size = new Vector2(EffectsSetup.ButtonWidth, EffectsSetup.ButtonHeight);
            if (rt.anchorMin != anchor || rt.anchorMax != anchor || rt.pivot != anchor || rt.anchoredPosition != position || rt.sizeDelta != size)
            {
                rt.anchorMin = anchor;
                rt.anchorMax = anchor;
                rt.pivot = anchor;
                rt.anchoredPosition = position;
                rt.sizeDelta = size;
                EditorUtility.SetDirty(rt);
                changed = true;
            }
            changed |= UiThemeSetup.Button(button, theme, ButtonRole.Secondary);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label.text != text)
            {
                label.text = text;
                EditorUtility.SetDirty(label);
                changed = true;
            }
            changed |= UiThemeSetup.SetRef(stats, buttonField, button.GetComponent<Button>());
            changed |= UiThemeSetup.SetRef(stats, textField, label);
            return changed;
        }

        private static AudioClip Clip(string path) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new InvalidOperationException("Sound file missing: " + path);
    }
}
