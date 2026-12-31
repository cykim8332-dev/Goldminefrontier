using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 128: the phone drawing settings chosen by the developer after measuring on the Galaxy A52s (PERFORMANCE_REPORT.md):
    /// plain (linear) enlarging instead of FSR, and no Bloom. Tone mapping and Vignette stay. (휴대폰 그리기 설정 확인)
    /// </summary>
    public class MobileRenderSettingsTests
    {
        private const string MobileAssetPath = "Assets/Settings/Mobile_RPAsset.asset";
        private const string SceneProfilePath = "Assets/Settings/SampleSceneProfile.asset";
        private const string DefaultProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";

        [Test]
        public void MobileAsset_EnlargesThePicturePlainly_AtTheMeasuredSize()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileAssetPath);
            Assert.IsNotNull(urp, MobileAssetPath);
            Assert.AreEqual(UpscalingFilterSelection.Linear, urp.upscalingFilter, "FSR cost about 2 ms a frame on the phone");
            Assert.AreEqual(0.8f, urp.renderScale, 0.001f);
        }

        [Test]
        public void SceneEffects_HaveNoBloom_ButKeepToneMappingAndVignette()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SceneProfilePath);
            Assert.IsNotNull(profile, SceneProfilePath);
            Assert.IsTrue(profile.TryGet(out Bloom bloom));
            Assert.IsFalse(bloom.active, "Bloom cost about 2.7 ms a frame on the phone");
            Assert.IsTrue(profile.TryGet(out Tonemapping tonemap) && tonemap.active);
            Assert.IsTrue(profile.TryGet(out Vignette vignette) && vignette.active);

            // With the scene's Bloom off, the project default applies: it must be strength 0 so Bloom is really skipped.
            var fallback = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultProfilePath);
            Assert.IsNotNull(fallback, DefaultProfilePath);
            if (fallback.TryGet(out Bloom defaultBloom) && defaultBloom.active)
            {
                Assert.AreEqual(0f, defaultBloom.intensity.value);
            }
        }
    }
}
