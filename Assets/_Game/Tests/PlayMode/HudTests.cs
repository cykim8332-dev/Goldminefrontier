using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 044: the top HUD in the real scene — money, date/time, gold, ore amount / capacity, pause and speed buttons,
    /// safe area; and the economy/inventory core rules seen through the HUD: failed purchase, overfilled storage and
    /// duplicate transactions change nothing on screen.
    /// (상단 HUD: 자금·날짜·금·광석·배속 버튼·안전 영역, 거래 실패·재고 초과·중복 거래 시 화면 값 그대로)
    /// </summary>
    public class HudTests
    {
        private HudController _hud;
        private GameTimeSystem _time;
        private EconomySystem _economy;
        private InventorySystem _inventory;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _hud = Object.FindAnyObjectByType<HudController>();
            _time = GameTimeSystem.Current;
            _economy = EconomySystem.Current;
            _inventory = InventorySystem.Current;
            Assert.IsNotNull(_hud, "HUD in the scene");
            _economy.Wallet.ResetToNewGame();
            _inventory.Inventory.ResetToNewGame();
            _time.Resume();
            _time.SetSpeed(1f);
            _hud.Refresh();
        }

        [TearDown]
        public void TearDown()
        {
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.Resume();
                GameTimeSystem.Current.SetSpeed(1f);
            }
            EconomySystem.Current?.Wallet.ResetToNewGame();
            InventorySystem.Current?.Inventory.ResetToNewGame();
        }

        [Test]
        public void Hud_IsAnOverlayCanvas_InsideTheSafeArea_WithEveryPart()
        {
            var canvas = _hud.GetComponent<Canvas>();
            Assert.IsNotNull(canvas);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            var safe = _hud.GetComponentInChildren<SafeAreaFitter>();
            Assert.IsNotNull(safe, "HUD keeps out of notches (KI-003)");
            Assert.AreEqual(Screen.safeArea, safe.AppliedArea);
            Assert.IsNotNull(_hud.MoneyText);
            Assert.IsNotNull(_hud.TimeText);
            Assert.IsNotNull(_hud.GoldText);
            Assert.IsNotNull(_hud.OreText);
            Assert.IsNotNull(_hud.PauseButton);
            Assert.AreEqual(3, _hud.SpeedButtons.Length);
            Assert.AreEqual("1x", _hud.SpeedButtons[0].GetComponentInChildren<TMPro.TMP_Text>().text);
            Assert.AreEqual("3x", _hud.SpeedButtons[2].GetComponentInChildren<TMPro.TMP_Text>().text);
        }

        [Test]
        public void Hud_ShowsTheGameState()
        {
            Assert.AreEqual("$10,000", _hud.MoneyText.text);
            Assert.AreEqual(GameClock.Format(_time.Clock.TotalMinutes), _hud.TimeText.text);
            StringAssert.StartsWith("Day 1 ", _hud.TimeText.text);
            Assert.AreEqual("Gold 0.00 g", _hud.GoldText.text);
            Assert.AreEqual("Ore 0.00 / 200 t", _hud.OreText.text);
        }

        [Test]
        public void Hud_FollowsMoneyAndStockChanges()
        {
            Assert.AreEqual(MoneyResult.Success, _economy.TryEarn(1_500, "test.sale", out _));
            Inventory inventory = _inventory.Inventory;
            GameId vault = _inventory.FindStorageFor(ResourceType.Gold);
            GameId ore = _inventory.FindStorageFor(ResourceType.RawOre);
            Assert.AreEqual(InventoryResult.Success, inventory.TryAdd(_inventory.NewTransactionId(), vault, ResourceType.Gold, 1_234_567, "test.gold"));
            Assert.AreEqual(InventoryResult.Success, inventory.TryAdd(_inventory.NewTransactionId(), ore, ResourceType.RawOre, 12_349, "test.mining"));
            _hud.Refresh();
            Assert.AreEqual("$11,500", _hud.MoneyText.text);
            Assert.AreEqual("Gold 1,234.56 g", _hud.GoldText.text);
            Assert.AreEqual("Ore 12.34 / 200 t", _hud.OreText.text);

            _time.Clock.SetTime(_time.Clock.TotalMinutes + 61);
            _hud.Refresh();
            Assert.AreEqual(GameClock.Format(_time.Clock.TotalMinutes), _hud.TimeText.text, "time follows the clock");
        }

        [Test]
        public void FailedPurchase_Overfill_AndDuplicates_ChangeNothingOnScreen()
        {
            // Failed purchase: not enough money
            Assert.AreEqual(MoneyResult.InsufficientFunds, _economy.TrySpend(10_001, "test.purchase", out _));
            // Overfill: more ore than the storage holds (all or nothing)
            Inventory inventory = _inventory.Inventory;
            GameId ore = _inventory.FindStorageFor(ResourceType.RawOre);
            Assert.AreEqual(InventoryResult.NotEnoughSpace,
                inventory.TryAdd(_inventory.NewTransactionId(), ore, ResourceType.RawOre, inventory.GetFreeSpace(ore, ResourceType.RawOre) + 1, "test.mining"));
            // Duplicates: the same money and stock transactions twice
            Assert.AreEqual(MoneyResult.Success, _economy.TryEarn(100, "test.sale", out GameId sale));
            Assert.AreEqual(MoneyResult.DuplicateTransaction, _economy.Wallet.TryAdd(sale, 100, "test.sale"));
            GameId haul = _inventory.NewTransactionId();
            Assert.AreEqual(InventoryResult.Success, inventory.TryAdd(haul, ore, ResourceType.RawOre, 5_000, "test.mining"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, inventory.TryAdd(haul, ore, ResourceType.RawOre, 5_000, "test.mining"));

            _hud.Refresh();
            Assert.AreEqual("$10,100", _hud.MoneyText.text, "only the one real sale counted");
            Assert.AreEqual("Ore 5.00 / 200 t", _hud.OreText.text, "only the one real delivery counted");
        }

        [Test]
        public void PauseAndSpeedButtons_ControlGameTime_AndLightUp()
        {
            Color normal = _hud.SpeedButtons[1].targetGraphic.color;
            _hud.PauseButton.onClick.Invoke();
            Assert.IsTrue(_time.IsPaused);
            _hud.Refresh();
            Assert.AreNotEqual(normal, _hud.PauseButton.targetGraphic.color, "pause button lit while paused");
            Assert.AreEqual(0f, Time.timeScale);

            _hud.SpeedButtons[1].onClick.Invoke(); // 2x
            Assert.IsFalse(_time.IsPaused, "choosing a speed resumes");
            Assert.AreEqual(2f, _time.SpeedMultiplier);
            _hud.Refresh();
            Assert.AreNotEqual(normal, _hud.SpeedButtons[1].targetGraphic.color, "2x lit");
            Assert.AreEqual(normal, _hud.SpeedButtons[0].targetGraphic.color, "1x not lit");
            Assert.AreEqual(normal, _hud.PauseButton.targetGraphic.color, "pause not lit");

            _hud.PauseButton.onClick.Invoke();
            _hud.PauseButton.onClick.Invoke();
            Assert.IsFalse(_time.IsPaused);
            Assert.AreEqual(2f, _time.SpeedMultiplier, "pause and resume keep the chosen speed");
        }

        [UnityTest]
        public IEnumerator TouchOnTheBar_IsUi_NotTheMap()
        {
            yield return null; // let the layout settle
            var filter = Object.FindAnyObjectByType<UiPointerFilter>();
            Assert.IsNotNull(filter);
            RectTransform button = (RectTransform)_hud.SpeedButtons[0].transform;
            Vector3 center = button.TransformPoint(button.rect.center);
            Assert.IsTrue(filter.IsOverUi(center), "tapping a speed button never drags or selects the map");
            Assert.IsFalse(filter.IsOverUi(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)), "the middle of the map is not UI");
        }
    }
}
