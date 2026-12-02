// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class ScreenshotTool : IClaudeTool
    {
        public string Name => "take_screenshot";
        public string Description =>
            "Capture a screenshot and return it as a base64-encoded PNG. Views: 'scene' (Scene view), " +
            "'game' (Game view, composited incl. ScreenSpaceOverlay UI, native resolution), " +
            "'editor' (the WHOLE main editor window — Hierarchy, Inspector, docked tabs, everything, " +
            "read from actual screen pixels), or 'window' (one specific EditorWindow by name, e.g. " +
            "'Inspector', 'Hierarchy', 'Console', 'Project Settings'). " +
            "Before a 'scene'/'game' capture the tool forces canvases to update and repaints the Game " +
            "View so ScreenSpaceOverlay UI (HUD, buttons) is present in EDIT-mode captures — a known " +
            "quirk where overlay canvases otherwise read back blank/stale. Because the editor's repaint " +
            "is asynchronous, the read reflects the most recently painted frame, so an overlay change " +
            "made in the SAME instant may lag by one frame; capture again if the UI looks stale. " +
            "Note: 'editor'/'window' read the screen, so the editor must not be minimised; a blocking " +
            "modal dialog freezes the editor main thread, so no tool (including this one) can run until it is dismissed. " +
            "For view='scene', optional 'frame_path' frames a scene object (or prefab-stage object) for " +
            "just this capture and then restores the user's Scene view — use the selection tool's " +
            "'frame' action instead when the view should stay on the object.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "view", PropertyDef.StringEnum(
                    "Which view to capture.",
                    "scene", "game", "editor", "window") },
                { "width",  PropertyDef.Int("Capture width in pixels (optional, default 1280; scene view only)") },
                { "height", PropertyDef.Int("Capture height in pixels (optional, default 720; scene view only)") },
                { "supersize", PropertyDef.Int(
                    "Game view + PLAY mode only: integer supersampling multiplier 1-4 (default 1) for a " +
                    "higher-resolution capture. Ignored outside Play mode and for non-game views, because " +
                    "there is no live rendered frame to supersample in Edit mode; the native-resolution " +
                    "RenderTexture read is used there instead.") },
                { "window_name", PropertyDef.String("For view='window': EditorWindow title or type name (case-insensitive contains), e.g. 'Inspector', 'Hierarchy', 'Console'.") },
                { "frame_path", PropertyDef.String(
                    "Scene view only: hierarchy path of an object to frame before capturing. The prior " +
                    "Scene view position is restored after the capture.") }
            },
            Required = new List<string> { "view" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "view", out string view);
            SimpleJson.TryGetInt(inputJson, "width",  out int width);
            SimpleJson.TryGetInt(inputJson, "height", out int height);
            SimpleJson.TryGetInt(inputJson, "supersize", out int superSize);

            if (width  <= 0) width  = 1280;
            if (height <= 0) height = 720;
            // Clamp to a sane maximum so a bad request can't allocate a multi-GB RenderTexture.
            width  = Mathf.Min(width,  8192);
            height = Mathf.Min(height, 8192);
            // Supersize: default 1, clamped to 1-4 (ScreenCapture only accepts small integer multiples).
            if (superSize <= 0) superSize = 1;
            superSize = Mathf.Clamp(superSize, 1, 4);

            SimpleJson.TryGetString(inputJson, "frame_path", out string framePath);
            if (!string.IsNullOrEmpty(framePath) && view != "scene")
                throw new ToolExecutionException("'frame_path' only applies to view='scene'.");

            byte[] png;
            switch (view)
            {
                case "game":
                    png = CaptureGameView(width, height, superSize);
                    break;
                case "editor":
                    png = CaptureMainEditorWindow();
                    break;
                case "window":
                    SimpleJson.TryGetString(inputJson, "window_name", out string windowName);
                    if (string.IsNullOrEmpty(windowName))
                        throw new ToolExecutionException("'window_name' is required for view='window'.");
                    png = CaptureEditorWindow(windowName);
                    break;
                default:
                    png = CaptureSceneView(width, height, framePath);
                    break;
            }

            if (png == null || png.Length == 0)
                throw new ToolExecutionException($"Failed to capture {view} view — make sure the view is open.");

            string base64 = Convert.ToBase64String(png);
            // Return a sentinel JSON; UnityMcpServer.BuildToolCallResult detects the top-level
            // "__image" key and emits an MCP "image" content block so the client renders the PNG.
            // Raw interpolation (no EscapeString) is safe here: base64 output is only A-Za-z0-9+/=,
            // which contains no JSON metacharacters.
            return $"{{\"__image\":true,\"base64\":\"{base64}\",\"media_type\":\"image/png\"}}";
        }

        private static byte[] CaptureSceneView(int width, int height, string framePath)
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null) return null;

            Camera cam = sv.camera;
            if (cam == null) return null;

            // Update any WorldSpace/ScreenSpaceCamera canvas geometry so canvases that the Scene
            // view camera does render are current. (ScreenSpaceOverlay UI never renders through an
            // arbitrary camera, so it will not appear in a Scene view capture regardless.)
            Canvas.ForceUpdateCanvases();

            if (string.IsNullOrEmpty(framePath))
                return RenderCameraToBytes(cam, width, height);

            GameObject target = SceneObjects.FindByPath(framePath);
            if (target == null)
                throw new ToolExecutionException($"frame_path not found: '{framePath}'");

            // Frame for this capture only, then put the user's view back. Frame(instant:true)
            // moves the view's pivot/size immediately, but the SceneView only repositions its
            // Camera during its own (asynchronous) repaint — so the pose is synced onto the
            // camera manually before rendering, and the view state is restored before any
            // repaint can show the user a moved viewport.
            Vector3    priorPivot    = sv.pivot;
            float      priorSize     = sv.size;
            Quaternion priorRotation = sv.rotation;
            try
            {
                sv.Frame(SceneObjects.ComputeBounds(target), true);
                Vector3 camPos = sv.pivot - sv.rotation * Vector3.forward * sv.cameraDistance;
                cam.transform.SetPositionAndRotation(camPos, sv.rotation);
                if (cam.orthographic)
                    cam.orthographicSize = sv.size;

                return RenderCameraToBytes(cam, width, height);
            }
            finally
            {
                sv.pivot    = priorPivot;
                sv.size     = priorSize;
                sv.rotation = priorRotation;
                sv.Repaint();
            }
        }

        private static byte[] CaptureGameView(int width, int height, int superSize)
        {
            // Overlay canvases (ScreenSpaceOverlay) rebuild their batched geometry lazily; force an
            // update so the composited frame we read below reflects up-to-date HUD/UI.
            Canvas.ForceUpdateCanvases();

            // Supersize is only meaningful in Play mode. ScreenCapture.CaptureScreenshotAsTexture
            // renders the live backbuffer (scene + overlay UI) at an integer multiple of the game
            // resolution; there is no such live frame in Edit mode, so we skip it there and fall
            // through to the native-resolution RenderTexture read below.
            if (superSize > 1 && Application.isPlaying)
            {
                byte[] scaled = TryCaptureViaScreenCapture(superSize);
                if (scaled != null)
                {
                    return scaled;
                }
            }

            // Read the Game View window's own composited render texture. This is exactly what the
            // player sees — including ScreenSpaceOverlay UI (HUD, buttons) — which a manual
            // cam.Render() omits, and which ScreenCapture.CaptureScreenshotAsTexture() does not
            // produce outside Play mode. Returns at the Game View's native resolution.
            byte[] composited = TryCaptureGameViewTexture();
            if (composited != null)
            {
                return composited;
            }

            // Fallback (e.g. no Game View window open): render the main camera. This shows the 3D
            // scene but NOT overlay UI.
            Camera cam = Camera.main;
            if (cam == null)
            {
#if UNITY_2022_2_OR_NEWER
                var cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
#else
                // FindObjectsByType/FindObjectsSortMode do not exist until 2022.2.
                var cams = UnityEngine.Object.FindObjectsOfType<Camera>();
#endif
                if (cams.Length == 0) return null;
                cam = cams[0];
            }

            return RenderCameraToBytes(cam, width, height);
        }

        /// <summary>
        /// Captures the live game frame (scene + overlay UI) via ScreenCapture at an integer
        /// supersampling multiplier. Play mode only — CaptureScreenshotAsTexture reads the current
        /// backbuffer and returns nothing usable outside Play mode. The returned texture is already
        /// top-down, so no vertical flip is needed. Returns null on any failure.
        /// </summary>
        private static byte[] TryCaptureViaScreenCapture(int superSize)
        {
            Texture2D tex = null;
            try
            {
                // NOTE: invoked synchronously from a tool call, this reads whatever is currently in
                // the backbuffer rather than waiting for end-of-frame, so a mid-frame capture can
                // occasionally be a frame behind. It remains the only path that supersamples.
                tex = ScreenCapture.CaptureScreenshotAsTexture(superSize);
                if (tex == null || tex.width < 2 || tex.height < 2)
                {
                    return null;
                }
                return tex.EncodeToPNG();
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>
        /// Grabs the Game View (PlayModeView) window's render texture via reflection, which holds
        /// the fully composited frame (scene + overlay UI). Returns null if it can't be obtained.
        /// </summary>
        private static byte[] TryCaptureGameViewTexture()
        {
            try
            {
                Type playModeViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.PlayModeView");
                if (playModeViewType == null)
                {
                    return null;
                }

                const BindingFlags ALL = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

                MethodInfo getMain = playModeViewType.GetMethod("GetMainPlayModeView", ALL);
                EditorWindow gameView = getMain?.Invoke(null, null) as EditorWindow;
                if (gameView == null)
                {
                    return null;
                }

                // Refresh overlay canvas geometry and ask the Game View (plus every other view) to
                // paint the latest frame before we read its texture. This is what makes EDIT-mode
                // ScreenSpaceOverlay UI show up instead of a blank/stale overlay layer.
                // Caveat: EditorWindow.Repaint()/RepaintAllViews() QUEUE a paint rather than
                // rendering synchronously, so the read still reflects the most recently painted
                // frame — see this tool's Description for the one-frame-lag caveat.
                Canvas.ForceUpdateCanvases();
                gameView.Repaint();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

                RenderTexture rt = null;
                PropertyInfo rtProp = playModeViewType.GetProperty("targetTexture", ALL);
                if (rtProp != null)
                {
                    rt = rtProp.GetValue(gameView) as RenderTexture;
                }
                if (rt == null)
                {
                    FieldInfo rtField = playModeViewType.GetField("m_TargetTexture", ALL);
                    rt = rtField?.GetValue(gameView) as RenderTexture;
                }
                if (rt == null || rt.width < 2 || rt.height < 2)
                {
                    return null;
                }

                RenderTexture prevActive = RenderTexture.active;
                Texture2D tex = null;
                try
                {
                    RenderTexture.active = rt;
                    tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();
                    // ReadPixels from a render texture is bottom-up vs the GameView's top-down
                    // frame, so the raw read is upside down — flip it back.
                    FlipVertically(tex);
                    return tex.EncodeToPNG();
                }
                finally
                {
                    RenderTexture.active = prevActive;
                    if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Captures the entire main editor window (Hierarchy, Inspector, all docked views) by
        /// reading actual screen pixels. The window must be visible on screen (not minimised).
        /// </summary>
        private static byte[] CaptureMainEditorWindow()
        {
            Rect rect = GetMainWindowRect();
            if (rect.width < 2 || rect.height < 2)
                throw new ToolExecutionException("Could not determine the main editor window position.");
            return ReadScreenRegion(rect);
        }

        /// <summary>
        /// Captures one specific EditorWindow (matched by title or type name) from screen pixels.
        /// Focuses the window first so it is on top of its dock group.
        /// </summary>
        private static byte[] CaptureEditorWindow(string windowName)
        {
            EditorWindow target = null;
            EditorWindow[] all = Resources.FindObjectsOfTypeAll<EditorWindow>();
            foreach (EditorWindow w in all)
            {
                if (w == null) continue;
                string title = w.titleContent != null ? w.titleContent.text : "";
                string typeName = w.GetType().Name;
                if ((title != null && title.IndexOf(windowName, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    typeName.IndexOf(windowName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    target = w;
                    break;
                }
            }
            if (target == null)
            {
                var names = new System.Text.StringBuilder();
                foreach (EditorWindow w in all)
                {
                    if (w == null) continue;
                    if (names.Length > 0) names.Append(", ");
                    names.Append(w.titleContent != null ? w.titleContent.text : w.GetType().Name);
                }
                throw new ToolExecutionException(
                    $"No EditorWindow matching '{windowName}'. Open windows: {names}");
            }

            // Bring it to the front of its dock group and force a fresh paint before reading pixels.
            target.Focus();
            target.Repaint();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();

            return ReadScreenRegion(target.position);
        }

        /// <summary>
        /// Reads a rect (in editor GUI points) from the desktop and encodes a PNG.
        /// ReadScreenPixel takes the same point-space coordinates as EditorWindow.position —
        /// it handles display DPI internally, so do NOT multiply by pixelsPerPoint
        /// (doing so over-captures and shifts docked windows off-screen on scaled displays).
        /// </summary>
        private static byte[] ReadScreenRegion(Rect pointRect)
        {
            var pixelPos = new Vector2(pointRect.x, pointRect.y);
            int w = Mathf.Min(Mathf.RoundToInt(pointRect.width),  8192);
            int h = Mathf.Min(Mathf.RoundToInt(pointRect.height), 8192);
            if (w < 2 || h < 2)
                throw new ToolExecutionException("Capture region is too small.");

            Color[] pixels = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(pixelPos, w, h);
            if (pixels == null || pixels.Length != w * h)
                throw new ToolExecutionException("ReadScreenPixel failed — is the editor visible on screen?");

            Texture2D tex = null;
            try
            {
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.SetPixels(pixels);
                tex.Apply();
                return tex.EncodeToPNG();
            }
            finally
            {
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>
        /// Main editor window rect in GUI points. Uses EditorGUIUtility.GetMainWindowPosition on
        /// 2020.1+, falling back to ContainerWindow reflection (showMode == MainWindow) on 2019.4.
        /// </summary>
        private static Rect GetMainWindowRect()
        {
            const BindingFlags ALL = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            try
            {
                MethodInfo getMain = typeof(EditorGUIUtility).GetMethod("GetMainWindowPosition", ALL);
                if (getMain != null && getMain.GetParameters().Length == 0)
                    return (Rect)getMain.Invoke(null, null);
            }
            catch (Exception) { /* fall through to ContainerWindow */ }

            try
            {
                Type containerType = typeof(EditorWindow).Assembly.GetType("UnityEditor.ContainerWindow");
                if (containerType == null) return new Rect();

                PropertyInfo windowsProp = containerType.GetProperty("windows", ALL);
                var windows = windowsProp != null ? windowsProp.GetValue(null, null) as Array : null;
                if (windows == null) return new Rect();

                PropertyInfo posProp = containerType.GetProperty("position", ALL);
                FieldInfo showModeField = containerType.GetField("m_ShowMode", ALL);
                foreach (object win in windows)
                {
                    if (win == null) continue;
                    int showMode = showModeField != null ? (int)showModeField.GetValue(win) : -1;
                    if (showMode == 4) // ShowMode.MainWindow
                        return (Rect)posProp.GetValue(win, null);
                }
            }
            catch (Exception) { }
            return new Rect();
        }

        private static void FlipVertically(Texture2D tex)
        {
            int w = tex.width;
            int h = tex.height;
            Color32[] src = tex.GetPixels32();
            Color32[] dst = new Color32[src.Length];
            for (int y = 0; y < h; y++)
            {
                Array.Copy(src, y * w, dst, (h - 1 - y) * w, w);
            }
            tex.SetPixels32(dst);
            tex.Apply();
        }

        private static byte[] RenderCameraToBytes(Camera cam, int width, int height)
        {
            RenderTexture rt   = null;
            Texture2D     tex  = null;
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;

            try
            {
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);

                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();

                return tex.EncodeToPNG();
            }
            finally
            {
                // Always restore global/camera state and release GPU resources, even on exception.
                cam.targetTexture   = prevTarget;
                RenderTexture.active = prevActive;
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
            }
        }
    }
}
