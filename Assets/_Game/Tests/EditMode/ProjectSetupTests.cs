using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// Guards the project settings decided in STEP 004, 011-014 and the Input System switch.
    /// If someone changes one of these by accident, this test fails.
    /// (STEP 004·011~014에서 정한 프로젝트 설정이 실수로 바뀌면 실패하는 검사)
    /// </summary>
    public class ProjectSetupTests
    {
        private const string ExpectedPackageName = "com.cykim.goldminefrontier";
        private const string MainScenePath = "Assets/_Game/Scenes/SampleScene.unity";

        [Test]
        public void TestFramework_Works()
        {
            // Simplest possible check: proves the test runner itself is working.
            Assert.AreEqual(4, 2 + 2);
        }

        [Test]
        public void Android_PackageName_IsFixed()
        {
            Assert.AreEqual(ExpectedPackageName,
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
        }

        [Test]
        public void Android_UsesIl2cppArm64()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP,
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.IsTrue(PlayerSettings.Android.targetArchitectures.HasFlag(AndroidArchitecture.ARM64),
                "ARM64 must be enabled for Google Play.");
        }

        [Test]
        public void Android_SdkVersions_AreAsPlanned()
        {
            Assert.AreEqual(36, (int)PlayerSettings.Android.targetSdkVersion, "targetSdk");
            Assert.AreEqual(25, (int)PlayerSettings.Android.minSdkVersion, "minSdk");
        }

        [Test]
        public void Screen_IsLandscapeOnly()
        {
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait, "portrait must be off");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown, "upside-down portrait must be off");
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft, "landscape left must be on");
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight, "landscape right must be on");
        }

        [Test]
        public void BuildScenes_ContainMainScene()
        {
            var scene = EditorBuildSettings.scenes.FirstOrDefault(s => s.path == MainScenePath);
            Assert.IsNotNull(scene, "Main scene missing from build list: " + MainScenePath);
            Assert.IsTrue(scene.enabled, "Main scene is disabled in build list.");
        }

        [Test]
        public void Input_UsesInputSystemOnly()
        {
            // No public API for this setting, so read the settings file directly.
            // activeInputHandler: 0 = old Input Manager, 1 = Input System only, 2 = Both
            string path = Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset");
            string line = File.ReadAllLines(path).FirstOrDefault(l => l.Trim().StartsWith("activeInputHandler:"));
            Assert.IsNotNull(line, "activeInputHandler not found in ProjectSettings.asset");
            Assert.AreEqual("activeInputHandler: 1", line.Trim());
        }
    }
}
