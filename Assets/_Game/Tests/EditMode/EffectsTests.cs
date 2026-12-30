using System.Collections.Generic;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 124-A: what each effect quality shows (High everything, Low half a burst and no steady dust, Off nothing), the Stats button order
    /// (High → Low → Off → High), the remembered choice, and the effect pool (reuses free copies, never more than its most, then the oldest).
    /// (효과 품질 규칙, 버튼 순서, 설정 기억, 효과 풀)
    /// </summary>
    public class EffectsTests
    {
        private bool _hadKey;
        private int _oldValue;
        private readonly List<GameObject> _made = new List<GameObject>();

        [SetUp]
        public void Remember()
        {
            _hadKey = PlayerPrefs.HasKey(EffectSettings.Key);
            _oldValue = PlayerPrefs.GetInt(EffectSettings.Key, 0);
        }

        [TearDown]
        public void Restore()
        {
            if (_hadKey)
            {
                PlayerPrefs.SetInt(EffectSettings.Key, _oldValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(EffectSettings.Key);
            }
            PlayerPrefs.Save();
            EffectSettings.Reload();
            foreach (GameObject go in _made)
            {
                Object.DestroyImmediate(go);
            }
            _made.Clear();
        }

        [Test]
        public void Bursts_FullAtHigh_HalfAtLow_NoneAtOff()
        {
            Assert.AreEqual(20, EffectRules.BurstCount(20, EffectQuality.High));
            Assert.AreEqual(10, EffectRules.BurstCount(20, EffectQuality.Low));
            Assert.AreEqual(8, EffectRules.BurstCount(15, EffectQuality.Low), "half, rounded up");
            Assert.AreEqual(1, EffectRules.BurstCount(1, EffectQuality.Low), "a burst of one stays one");
            Assert.AreEqual(0, EffectRules.BurstCount(20, EffectQuality.Off));
            Assert.AreEqual(0, EffectRules.BurstCount(0, EffectQuality.High));
        }

        [Test]
        public void SteadyDust_OnlyAtHigh()
        {
            Assert.IsTrue(EffectRules.ShowsSteadyDust(EffectQuality.High));
            Assert.IsFalse(EffectRules.ShowsSteadyDust(EffectQuality.Low));
            Assert.IsFalse(EffectRules.ShowsSteadyDust(EffectQuality.Off));
        }

        [Test]
        public void Button_GoesHighLowOffHigh_WithItsText()
        {
            Assert.AreEqual(EffectQuality.Low, EffectRules.Next(EffectQuality.High));
            Assert.AreEqual(EffectQuality.Off, EffectRules.Next(EffectQuality.Low));
            Assert.AreEqual(EffectQuality.High, EffectRules.Next(EffectQuality.Off));
            Assert.AreEqual("Effects: High", EffectRules.Label(EffectQuality.High));
            Assert.AreEqual("Effects: Low", EffectRules.Label(EffectQuality.Low));
            Assert.AreEqual("Effects: Off", EffectRules.Label(EffectQuality.Off));
            Assert.AreEqual(EffectQuality.High, EffectRules.FromStored(99), "an unknown stored number is High");
        }

        [Test]
        public void Choice_IsRemembered_StartsAtHigh()
        {
            PlayerPrefs.DeleteKey(EffectSettings.Key);
            EffectSettings.Reload();
            Assert.AreEqual(EffectQuality.High, EffectSettings.Quality, "first time: High");
            int calls = 0;
            System.Action<EffectQuality> count = q => calls++;
            EffectSettings.Changed += count;
            try
            {
                EffectSettings.Set(EffectQuality.Off);
                EffectSettings.Set(EffectQuality.Off);
            }
            finally
            {
                EffectSettings.Changed -= count;
            }
            Assert.AreEqual(1, calls, "told once, only when it changes");
            EffectSettings.Reload();
            Assert.AreEqual(EffectQuality.Off, EffectSettings.Quality, "read back from the phone's settings");
            Assert.AreEqual((int)EffectQuality.Off, PlayerPrefs.GetInt(EffectSettings.Key));
        }

        [Test]
        public void Pool_ReusesFreeCopies_NeverMoreThanItsMost_ThenTheOldest()
        {
            var prefab = new GameObject("FX_Test");
            _made.Add(prefab);
            var parent = new GameObject("Pool");
            _made.Add(parent);
            var busy = new HashSet<Transform>();
            var pool = new EffectPool<Transform>(prefab.transform, parent.transform, 3, t => busy.Contains(t));
            pool.Prewarm(2);
            Assert.AreEqual(2, pool.Count);
            Transform a = pool.Get();
            Assert.AreSame(pool.Items[0], a, "a free copy first");
            busy.Add(a);
            Transform b = pool.Get();
            Assert.AreSame(pool.Items[1], b);
            busy.Add(b);
            Transform c = pool.Get();
            Assert.AreEqual(3, pool.Count, "a new one while under the most");
            busy.Add(c);
            Transform d = pool.Get();
            Transform e = pool.Get();
            Assert.AreEqual(3, pool.Count, "never more than 3");
            Assert.AreEqual(3, pool.Created);
            Assert.AreSame(a, d, "all busy: the oldest");
            Assert.AreSame(b, e, "then the next oldest");
            busy.Remove(c);
            Assert.AreSame(c, pool.Get(), "a copy that is free again is used before taking a busy one");
            Assert.AreSame(parent.transform, a.parent);
        }
    }
}
