using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 124-A production effects: makes the soft particle material and the four effect prefabs with Unity's own particle system (no
    /// downloaded art), puts an "Effects" object with <see cref="GameEffects"/> in TestMine, and adds the "Effects: High" button to the
    /// Stats window (grey theme button, 96 tall, bottom right). STEP 124-B: the building dust and hit spark prefabs, <see cref="ActionEffects"/> on
    /// the same object, and a full-screen text layer on the HUD with the inactive green "+$" sale text. Running it again changes nothing.
    /// (효과 준비: 재질·효과 프리팹·장면 물체·통계 창 버튼·판매 글자 층)
    /// </summary>
    public static class EffectsSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Effects";
        public const string PrefabFolder = "Assets/_Game/Prefabs/Effects";
        public const string MaterialFolder = "Assets/_Game/Art/Materials/Effects";
        public const string MaterialPath = MaterialFolder + "/M_EffectParticle.mat";
        public const string MiningDustPath = PrefabFolder + "/FX_MiningDust.prefab";
        public const string CrusherDustPath = PrefabFolder + "/FX_CrusherDust.prefab";
        public const string OreChipsPath = PrefabFolder + "/FX_OreChips.prefab";
        public const string GoldSparklePath = PrefabFolder + "/FX_GoldSparkle.prefab";
        public const string BuildDustPath = PrefabFolder + "/FX_BuildDust.prefab";
        public const string HitSparkPath = PrefabFolder + "/FX_HitSpark.prefab";
        public const string TextLayerName = "EffectTextLayer";
        public const string SaleTextName = "SaleText";
        public const float SaleTextSize = 64f;
        public const string EffectsObjectName = "Effects";
        public const string ButtonName = "EffectsButton";
        public const float ButtonWidth = 340f;
        public const float ButtonHeight = 96f;

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log("[Effects] Set Up Effects: " + (changes.Count == 0 ? "nothing to change" : string.Join(", ", changes)));
        }

        /// <summary>Makes or updates the effects (TestMine must be open); returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = SceneManager.GetSceneByPath(SiteModelSetup.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException("Open " + SiteModelSetup.ScenePath + " first.");
            }
            var changes = new List<string>();
            Folder(PrefabFolder);
            Folder(MaterialFolder);
            Material material = ParticleMaterial(changes);
            ParticleSystem mining = Prefab(MiningDustPath, ps => MiningDust(ps, material), changes);
            ParticleSystem crusher = Prefab(CrusherDustPath, ps => CrusherDust(ps, material), changes);
            ParticleSystem chips = Prefab(OreChipsPath, ps => OreChips(ps, material), changes);
            ParticleSystem sparkle = Prefab(GoldSparklePath, ps => GoldSparkle(ps, material), changes);
            ParticleSystem buildDust = Prefab(BuildDustPath, ps => BuildDust(ps, material), changes);
            ParticleSystem hitSpark = Prefab(HitSparkPath, ps => HitSpark(ps, material), changes);
            AssetDatabase.SaveAssets();

            bool sceneChanged = EffectsObject(scene, mining, crusher, chips, sparkle, changes);
            sceneChanged |= StatsButton(scene, changes);
            sceneChanged |= ActionObject(scene, buildDust, chips, hitSpark, changes);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return changes;
        }

        // ------------------------------------------------------------------ material

        private static Material ParticleMaterial(List<string> changes)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            bool made = material == null;
            if (made)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? throw new InvalidOperationException("URP particle shader is missing");
                material = new Material(shader) { name = "M_EffectParticle" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            string before = EditorJsonUtility.ToJson(material) + string.Join(",", material.shaderKeywords);
            var texture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            // see-through, normal alpha blending, no depth writes (URP particle "Transparent / Alpha")
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = false;
            string after = EditorJsonUtility.ToJson(material) + string.Join(",", material.shaderKeywords);
            if (made || before != after)
            {
                EditorUtility.SetDirty(material);
                changes.Add(made ? "effect material made" : "effect material updated");
            }
            return material;
        }

        // ------------------------------------------------------------------ prefabs

        private static ParticleSystem Prefab(string path, Action<ParticleSystem> configure, List<string> changes)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                var temp = new GameObject(name);
                configure(temp.AddComponent<ParticleSystem>());
                PrefabUtility.SaveAsPrefabAsset(temp, path);
                UnityEngine.Object.DestroyImmediate(temp);
                changes.Add(name + " made");
            }
            else
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var ps = root.GetComponent<ParticleSystem>();
                    string before = Describe(ps, root.transform);
                    configure(ps);
                    if (Describe(ps, root.transform) != before)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        changes.Add(name + " updated");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ParticleSystem>();
        }

        private static string Describe(ParticleSystem ps, Transform t) =>
            EditorJsonUtility.ToJson(ps) + EditorJsonUtility.ToJson(ps.GetComponent<ParticleSystemRenderer>()) + t.localEulerAngles;

        /// <summary>Settings shared by every effect: world space, game time, no play on start, fade out, soft round bits, no shadows.</summary>
        private static void Common(ParticleSystem ps, Material material, bool loop, int maxParticles, Color color, float endSize)
        {
            ps.transform.localEulerAngles = new Vector3(-90f, 0f, 0f); // the shape points up
            ParticleSystem.MainModule main = ps.main;
            main.loop = loop;
            main.duration = loop ? 2f : 1f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = maxParticles;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            main.useUnscaledTime = false;
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endSize));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 0.25f;
        }

        // dirt-coloured dust low over the vein, about 10 a second (steady)
        private static void MiningDust(ParticleSystem ps, Material material)
        {
            Common(ps, material, true, 36, new Color(0.88f, 0.8f, 0.66f, 0.75f), 1.8f); // lighter than the ground so it shows
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.gravityModifier = -0.02f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 10f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3f, 3f, 0.2f);
        }

        // grey dust rising over the crusher, about 12 a second (steady)
        private static void CrusherDust(ParticleSystem ps, Material material)
        {
            Common(ps, material, true, 30, new Color(0.88f, 0.88f, 0.85f, 0.7f), 2.2f);
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 12f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            shape.radius = 0.8f;
            shape.scale = Vector3.one;
        }

        // grey-brown stone chips thrown up and falling back (one burst, the code chooses how many)
        private static void OreChips(ParticleSystem ps, Material material)
        {
            Common(ps, material, false, 24, new Color(0.32f, 0.29f, 0.27f, 1f), 0.8f); // dark, so it shows on the yellow truck and the ground
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
            main.gravityModifier = 1.5f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.6f;
            shape.scale = Vector3.one;
        }

        // golden sparkle drifting up and shrinking (one burst, the code chooses how many)
        private static void GoldSparkle(ParticleSystem ps, Material material)
        {
            Common(ps, material, false, 20, new Color(1f, 0.88f, 0.35f, 1f), 0.2f);
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.5f);
            main.gravityModifier = -0.2f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1f;
            shape.scale = Vector3.one;
        }

        // light dirt dust spreading low around a building (one burst; the code sets the area and how many)
        private static void BuildDust(ParticleSystem ps, Material material)
        {
            Common(ps, material, false, 40, new Color(0.9f, 0.82f, 0.68f, 0.9f), 1.8f); // lighter than the ground so it shows
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
            main.gravityModifier = 0.05f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(4f, 4f, 0.2f);
        }

        // a quick orange-white spark where a fighter is hit (one burst; the code chooses how many)
        private static void HitSpark(ParticleSystem ps, Material material)
        {
            Common(ps, material, false, 12, new Color(1f, 0.8f, 0.4f, 1f), 0.6f);
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.5f); // a character is under 2 m, so smaller sparks are a few pixels
            main.gravityModifier = 0.5f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            shape.scale = Vector3.one;
        }

        // ------------------------------------------------------------------ scene

        private static bool EffectsObject(Scene scene, ParticleSystem mining, ParticleSystem crusher, ParticleSystem chips,
            ParticleSystem sparkle, List<string> changes)
        {
            bool changed = false;
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == EffectsObjectName);
            if (root == null)
            {
                root = new GameObject(EffectsObjectName);
                SceneManager.MoveGameObjectToScene(root, scene);
                changed = true;
            }
            var effects = root.GetComponent<GameEffects>() ?? root.AddComponent<GameEffects>();
            var so = new SerializedObject(effects);
            changed |= UiThemeSetup.SetRef(so, "_miningDust", mining);
            changed |= UiThemeSetup.SetRef(so, "_crusherDust", crusher);
            changed |= UiThemeSetup.SetRef(so, "_oreChips", chips);
            changed |= UiThemeSetup.SetRef(so, "_goldSparkle", sparkle);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("Effects object in the scene");
            }
            return changed;
        }

        private static bool StatsButton(Scene scene, List<string> changes)
        {
            Transform safe = scene.GetRootGameObjects().Select(r => r.transform.Find("SafeArea")).FirstOrDefault(t => t != null)
                ?? throw new InvalidOperationException("HUD/SafeArea is missing");
            Transform panel = WorkerUiSetup.Find(safe, "StatsPanel");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeSetup.ThemePath)
                ?? throw new InvalidOperationException("Run Set Up UI Theme first");
            bool changed = false;
            Transform button = panel.Find(ButtonName);
            if (button == null)
            {
                // a copy of an existing grey theme button (the crusher's Auto button), without its layout size or click wiring
                Transform source = WorkerUiSetup.Find(safe, "CrusherPanel/AutoRow/AutoButton");
                button = UnityEngine.Object.Instantiate(source.gameObject, panel).transform;
                button.name = ButtonName;
                var layout = button.GetComponent<LayoutElement>();
                if (layout != null)
                {
                    UnityEngine.Object.DestroyImmediate(layout);
                }
                button.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
                changed = true;
            }
            var rt = (RectTransform)button;
            var anchor = new Vector2(1f, 0f);
            var position = new Vector2(-32f, 24f);
            var size = new Vector2(ButtonWidth, ButtonHeight);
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
            string text = EffectRules.Label(EffectQuality.High);
            if (label.text != text)
            {
                label.text = text;
                EditorUtility.SetDirty(label);
                changed = true;
            }
            var stats = panel.GetComponentInParent<StatsPanel>(true) ?? UnityEngine.Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include);
            var so = new SerializedObject(stats);
            changed |= UiThemeSetup.SetRef(so, "_effectsButton", button.GetComponent<Button>());
            changed |= UiThemeSetup.SetRef(so, "_effectsText", label);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("Effects button in the Stats window");
            }
            return changed;
        }

        private static bool ActionObject(Scene scene, ParticleSystem buildDust, ParticleSystem rubble, ParticleSystem hitSpark,
            List<string> changes)
        {
            GameObject root = scene.GetRootGameObjects().First(g => g.name == EffectsObjectName);
            bool changed = false;
            var effects = root.GetComponent<ActionEffects>();
            if (effects == null)
            {
                effects = root.AddComponent<ActionEffects>();
                changed = true;
            }
            Transform hud = scene.GetRootGameObjects().Select(r => r.transform).FirstOrDefault(t => t.Find("SafeArea") != null)
                ?? throw new InvalidOperationException("HUD/SafeArea is missing");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeSetup.ThemePath)
                ?? throw new InvalidOperationException("Run Set Up UI Theme first");

            // a full-screen layer drawn after the HUD and the windows, so the text shows over an open window; it takes no taps
            var layer = hud.Find(TextLayerName) as RectTransform;
            if (layer == null)
            {
                var go = new GameObject(TextLayerName, typeof(RectTransform));
                layer = (RectTransform)go.transform;
                layer.SetParent(hud, false);
                layer.SetAsLastSibling();
                changed = true;
            }
            if (layer.anchorMin != Vector2.zero || layer.anchorMax != Vector2.one || layer.pivot != new Vector2(0.5f, 0.5f)
                || layer.offsetMin != Vector2.zero || layer.offsetMax != Vector2.zero)
            {
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                layer.pivot = new Vector2(0.5f, 0.5f);
                layer.offsetMin = Vector2.zero;
                layer.offsetMax = Vector2.zero;
                EditorUtility.SetDirty(layer);
                changed = true;
            }

            var textRt = layer.Find(SaleTextName) as RectTransform;
            if (textRt == null)
            {
                var go = new GameObject(SaleTextName, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(FloatingText));
                textRt = (RectTransform)go.transform;
                textRt.SetParent(layer, false);
                changed = true;
            }
            var center = new Vector2(0.5f, 0.5f);
            var size = new Vector2(700f, 100f);
            if (textRt.anchorMin != center || textRt.anchorMax != center || textRt.pivot != center || textRt.sizeDelta != size)
            {
                textRt.anchorMin = center;
                textRt.anchorMax = center;
                textRt.pivot = center;
                textRt.sizeDelta = size;
                EditorUtility.SetDirty(textRt);
                changed = true;
            }
            var text = textRt.GetComponent<TextMeshProUGUI>();
            Color green = theme.ColorOf(UiColorRole.Money);
            if (text.font != theme.HeadingFont || text.fontSize != SaleTextSize || text.color != green || text.alignment != TextAlignmentOptions.Center
                || text.raycastTarget || text.enableWordWrapping || text.text != "+$0")
            {
                text.font = theme.HeadingFont;
                text.fontSize = SaleTextSize;
                text.color = green;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                text.enableWordWrapping = false;
                text.text = "+$0";
                EditorUtility.SetDirty(text);
                changed = true;
            }
            if (textRt.gameObject.activeSelf)
            {
                textRt.gameObject.SetActive(false);
                changed = true;
            }
            var floating = textRt.GetComponent<FloatingText>();
            var floatingSo = new SerializedObject(floating);
            changed |= UiThemeSetup.SetRef(floatingSo, "_text", text);
            floatingSo.ApplyModifiedPropertiesWithoutUndo();

            // the vault building the gold vault window belongs to
            var vaultPanel = UnityEngine.Object.FindAnyObjectByType<GoldVaultPanel>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("GoldVaultPanel is missing");
            var vault = new SerializedObject(vaultPanel).FindProperty("_vault").objectReferenceValue as Component
                ?? throw new InvalidOperationException("GoldVaultPanel has no vault");

            var so = new SerializedObject(effects);
            changed |= UiThemeSetup.SetRef(so, "_buildDust", buildDust);
            changed |= UiThemeSetup.SetRef(so, "_rubble", rubble);
            changed |= UiThemeSetup.SetRef(so, "_hitSpark", hitSpark);
            changed |= UiThemeSetup.SetRef(so, "_saleText", floating);
            changed |= UiThemeSetup.SetRef(so, "_textLayer", layer);
            changed |= UiThemeSetup.SetRef(so, "_vault", vault.transform);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("action effects and the sale text in the scene");
            }
            return changed;
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
