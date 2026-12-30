using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 124-B action effects in the real scene: the Effects object is wired and the sale text layer is drawn last and takes no taps; a
    /// gold sale shows a green "+$" over the vault even at Off; building and demolishing make dust (none at Off) and paying for a building
    /// shows no sale text; a hit makes a spark and a fall makes dust (fewer at Low, none at Off).
    /// (행동 효과 장면 테스트: 연결, 판매 글자, 건설·철거 먼지, 타격 불꽃·쓰러짐 먼지, 품질)
    /// </summary>
    public class ActionEffectsSceneTests
    {
        private ActionEffects _effects;
        private bool _hadKey;
        private int _oldValue;
        private long _attackKey = 1_000_000_000L;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            _hadKey = PlayerPrefs.HasKey(EffectSettings.Key);
            _oldValue = PlayerPrefs.GetInt(EffectSettings.Key, 0);
            EffectSettings.Set(EffectQuality.High);
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _effects = Object.FindAnyObjectByType<ActionEffects>();
            Assert.IsNotNull(_effects, "the action effects are in the scene");
            GameTimeSystem.Current.SetSpeed(1f);
            GameTimeSystem.Current.Resume();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            ResetGame();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Resume();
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
        }

        private static void ResetGame()
        {
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
        }

        private static Vector2Int FreeCell(BuildingDefinition card)
        {
            for (int x = -13; x <= 13; x++)
            {
                for (int z = -13; z <= 13; z++)
                {
                    var cell = new Vector2Int(x, z);
                    if (ConstructionSystem.Current.CheckPlacement(card, cell, BuildingRotation.Deg0).IsOk)
                    {
                        return cell;
                    }
                }
            }
            Assert.Fail("no free place for " + card.DisplayName);
            return default;
        }

        private long NextKey() => ++_attackKey;

        [Test]
        public void ActionEffects_AreWired_TheTextLayerIsOnTopAndTakesNoTaps()
        {
            Assert.IsNotNull(_effects.BuildDustPrefab);
            Assert.IsNotNull(_effects.RubblePrefab);
            Assert.IsNotNull(_effects.HitSparkPrefab);
            Assert.IsNotNull(_effects.Vault, "the vault the sale text starts over");
            Assert.IsNotNull(_effects.Vault.GetComponentInParent<RaidTarget>(), "it is the gold vault");
            RectTransform layer = _effects.TextLayer;
            Assert.IsNotNull(layer);
            Assert.AreEqual(layer.parent.childCount - 1, layer.GetSiblingIndex(), "drawn after the HUD and every window");
            Assert.IsNotNull(layer.GetComponentInParent<Canvas>());
            FloatingText template = _effects.SaleTextTemplate;
            Assert.IsFalse(template.gameObject.activeSelf, "the template never shows itself");
            TMP_Text text = template.Text;
            Assert.IsFalse(text.raycastTarget, "the text takes no taps");
            Assert.Greater(text.color.g, text.color.r, "green");
            Assert.Greater(text.color.g, text.color.b, "green");
            Assert.GreaterOrEqual(text.fontSize, 48f, "big enough on the phone");
            foreach (ParticleSystem prefab in new[] { _effects.BuildDustPrefab, _effects.HitSparkPrefab })
            {
                Assert.LessOrEqual(prefab.main.maxParticles, 40, prefab.name + " stays small for the phone");
                Assert.IsFalse(prefab.main.useUnscaledTime, "game time: stops when paused");
                Assert.IsFalse(prefab.main.playOnAwake);
            }
        }

        [UnityTest]
        public IEnumerator GoldSale_ShowsPlusDollarsOverTheVault_EvenAtOff()
        {
            InventorySystem inventory = InventorySystem.Current;
            GameId vault = inventory.FindStorageFor(ResourceType.Gold);
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAdd(inventory.NewTransactionId(), vault, ResourceType.Gold, 300_000, "test"));
            EffectSettings.Set(EffectQuality.Off);
            int before = _effects.SaleTexts;
            Assert.AreEqual(GoldSaleResult.Success, EconomySystem.Current.GoldSale.TrySell(inventory.NewTransactionId(), 100_000, out long dollars));
            Assert.Greater(dollars, 0L);
            Assert.AreEqual(before + 1, _effects.SaleTexts, "one text for one sale");
            Assert.AreEqual(EffectRules.SaleText(dollars), _effects.LastSaleText);
            FloatingText shown = null;
            foreach (FloatingText t in _effects.TextPool.Items)
            {
                if (t.IsRunning)
                {
                    shown = t;
                }
            }
            Assert.IsNotNull(shown, "a text is showing");
            Assert.IsTrue(shown.gameObject.activeInHierarchy);
            Assert.AreEqual(EffectRules.SaleText(dollars), shown.Text.text);
            Vector3 corner = shown.transform.position;
            Assert.That(corner.x, Is.InRange(0f, Screen.width), "inside the screen");
            Assert.That(corner.y, Is.InRange(0f, Screen.height));
            yield return new WaitForSecondsRealtime(FloatingText.Seconds + 0.3f);
            Assert.IsFalse(shown.IsRunning, "gone after a moment");
            Assert.IsFalse(shown.gameObject.activeSelf);
            Assert.LessOrEqual(_effects.TextPool.Count, _effects.TextPool.Max);
        }

        [UnityTest]
        public IEnumerator BuildAndDemolish_MakeDust_NoneAtOff_PayingShowsNoSaleText()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildingDefinition tank = construction.Cards["building.fuel_tank_basic"];
            int sales = _effects.SaleTexts;
            int builds = _effects.BuildBursts;
            Assert.AreEqual(BuildResult.Success, construction.TryBuild(tank, FreeCell(tank), BuildingRotation.Deg0, out GameId built, out PlacementCheck check), check.ToString());
            Assert.AreEqual(builds + 1, _effects.BuildBursts, "dust when it is built");
            Assert.AreEqual(_effects.BuildDustCount, _effects.LastBurstBits);
            Assert.AreEqual(sales, _effects.SaleTexts, "paying is not a sale");
            yield return null;

            int demolished = _effects.DemolishBursts;
            Assert.AreEqual(BuildingChangeResult.Success, construction.TryDemolish(built, out _));
            Assert.AreEqual(demolished + 1, _effects.DemolishBursts, "dust and stone bits when it comes down");
            yield return null;

            EffectSettings.Set(EffectQuality.Off);
            builds = _effects.BuildBursts;
            Assert.AreEqual(BuildResult.Success, construction.TryBuild(tank, FreeCell(tank), BuildingRotation.Deg0, out GameId second, out check), check.ToString());
            Assert.AreEqual(builds, _effects.BuildBursts, "no dust at Off");
            demolished = _effects.DemolishBursts;
            Assert.AreEqual(BuildingChangeResult.Success, construction.TryDemolish(second, out _));
            Assert.AreEqual(demolished, _effects.DemolishBursts, "no dust at Off");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hit_MakesASpark_AFall_MakesDust_FewerAtLow_NoneAtOff()
        {
            // a different attacker for each hit, so no hit waits for the time between attacks
            GuardRecord first = Hire(), second = Hire(), third = Hire();
            yield return null;
            ThiefView thief = Spawn(new Vector3(27f, 0f, 0f));
            yield return null;
            GameId thiefId = thief.UnitId;
            CombatResolver resolver = CombatSystem.Current.Resolver;
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(thiefId, out CombatUnit thiefUnit));

            // a hit
            int sparks = _effects.HitSparks;
            Assert.AreEqual(AttackResult.Success, resolver.TryAttack(first.Id, thiefId, 0.5f, NextKey(), out int damage));
            Assert.Greater(damage, 0);
            yield return null;
            Assert.Greater(_effects.HitSparks, sparks, "a spark where the thief is hit");
            Assert.AreEqual(_effects.SparkCount, _effects.LastBurstBits);

            // at Low the thief hits back: half the spark
            EffectSettings.Set(EffectQuality.Low);
            sparks = _effects.HitSparks;
            Assert.AreEqual(AttackResult.Success, resolver.TryAttack(thiefId, first.Id, 0.5f, NextKey(), out _));
            yield return null;
            Assert.Greater(_effects.HitSparks, sparks, "the guard is hit");
            Assert.AreEqual(EffectRules.BurstCount(_effects.SparkCount, EffectQuality.Low), _effects.LastBurstBits, "half at Low");

            // the thief falls
            EffectSettings.Set(EffectQuality.High);
            int falls = _effects.DownDusts;
            if (!thiefUnit.IsDown)
            {
                thiefUnit.SetHealth(1);
                Assert.AreEqual(AttackResult.Success, resolver.TryAttack(second.Id, thiefId, 0.5f, NextKey(), out _));
                Assert.IsTrue(thiefUnit.IsDown, "the thief is down");
                Assert.Greater(_effects.DownDusts, falls, "dust where the thief falls");
            }
            yield return null;

            // at Off nothing
            ThiefView other = Spawn(new Vector3(27f, 0f, 3f));
            yield return null; // seen once before it is hit
            yield return null;
            EffectSettings.Set(EffectQuality.Off);
            sparks = _effects.HitSparks;
            falls = _effects.DownDusts;
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(other.UnitId, out CombatUnit otherUnit));
            otherUnit.SetHealth(1);
            Assert.AreEqual(AttackResult.Success, resolver.TryAttack(third.Id, other.UnitId, 0.5f, NextKey(), out _));
            yield return null;
            Assert.AreEqual(sparks, _effects.HitSparks, "no spark at Off");
            Assert.AreEqual(falls, _effects.DownDusts, "no dust at Off");
        }

        private static GuardRecord Hire()
        {
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord guard));
            return guard;
        }

        private static ThiefView Spawn(Vector3 at)
        {
            Assert.IsTrue(Object.FindAnyObjectByType<ThiefSpawner>().TrySpawnAt(at, out ThiefView thief));
            return thief;
        }
    }
}
