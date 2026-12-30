using GoldMineFrontier.Stats;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 122-B: the equipment bar colours (fuel green / yellow below 50% / red below 20%; durability yellow below twice the
    /// breakdown line, red below it), the bar fill, and the alert rules (a new bottleneck is announced once with a red mark on Stats,
    /// the same one is not announced again within one game hour after it ended, opening Stats or the bottleneck ending clears
    /// the mark) and their texts.
    /// (장비 막대 색 경계, 채움 비율, 병목 알림 규칙과 문구)
    /// </summary>
    public class ManagementUiTests
    {
        [Test]
        public void FuelColour_ChangesAt20And50Percent()
        {
            Assert.AreEqual(UiColorRole.Danger, EquipmentInfoFormat.FuelColor(0f), "empty: red");
            Assert.AreEqual(UiColorRole.Danger, EquipmentInfoFormat.FuelColor(0.19f), "19%: red");
            Assert.AreEqual(UiColorRole.Gold, EquipmentInfoFormat.FuelColor(0.20f), "20%: yellow");
            Assert.AreEqual(UiColorRole.Gold, EquipmentInfoFormat.FuelColor(0.49f), "49%: yellow");
            Assert.AreEqual(UiColorRole.Money, EquipmentInfoFormat.FuelColor(0.50f), "50%: green");
            Assert.AreEqual(UiColorRole.Money, EquipmentInfoFormat.FuelColor(1f), "full: green");
        }

        [Test]
        public void DurabilityColour_ChangesAtTheBreakdownLineAndTwiceIt()
        {
            int line = ServiceRules.Default.BreakdownBelowDurability;
            Assert.AreEqual(30, line, "the game's own breakdown line");
            Assert.AreEqual(UiColorRole.Danger, EquipmentInfoFormat.DurabilityColor(29, line), "29: may break down, red");
            Assert.AreEqual(UiColorRole.Gold, EquipmentInfoFormat.DurabilityColor(30, line), "30: yellow");
            Assert.AreEqual(UiColorRole.Gold, EquipmentInfoFormat.DurabilityColor(59, line), "59: yellow");
            Assert.AreEqual(UiColorRole.Money, EquipmentInfoFormat.DurabilityColor(60, line), "60: green");
            Assert.AreEqual(UiColorRole.Money, EquipmentInfoFormat.DurabilityColor(100, line));
        }

        [Test]
        public void Fill_IsPartOfWhole_AndSafe()
        {
            Assert.AreEqual(0.5f, EquipmentInfoFormat.Fill(80, 160), 1e-6f);
            Assert.AreEqual(1f, EquipmentInfoFormat.Fill(200, 160), "never past full");
            Assert.AreEqual(0f, EquipmentInfoFormat.Fill(-5, 160), "never below empty");
            Assert.AreEqual(0f, EquipmentInfoFormat.Fill(10, 0), "no size: empty, no division by zero");
        }

        [Test]
        public void NewBottleneck_IsAnnouncedOnce_WithAMark()
        {
            var alert = new BottleneckAlert();
            Assert.IsFalse(alert.Update(Bottleneck.None, 0), "nothing held up: no alert");
            Assert.IsTrue(alert.Update(Bottleneck.Hauling, 10), "a new bottleneck is announced");
            Assert.IsTrue(alert.HasMark, "and Stats gets the red mark");
            Assert.IsFalse(alert.Update(Bottleneck.Hauling, 11), "still the same one: not again");
            Assert.AreEqual(Bottleneck.Hauling, alert.Active);
        }

        [Test]
        public void SameBottleneck_WithinAnHourAfterItEnded_IsNotAnnouncedAgain()
        {
            var alert = new BottleneckAlert();
            alert.Update(Bottleneck.Hauling, 0);
            Assert.IsFalse(alert.Update(Bottleneck.None, 100), "it ended");
            Assert.IsFalse(alert.HasMark, "an ended bottleneck takes its mark away");
            Assert.IsFalse(alert.Update(Bottleneck.Hauling, 100 + BottleneckAlert.QuietMinutes - 1), "back within the hour: quiet");
            alert.Update(Bottleneck.None, 200);
            Assert.IsTrue(alert.Update(Bottleneck.Hauling, 200 + BottleneckAlert.QuietMinutes), "back after a full hour: told again");
        }

        [Test]
        public void ADifferentBottleneck_IsAnnounced()
        {
            var alert = new BottleneckAlert();
            alert.Update(Bottleneck.Hauling, 0);
            Assert.IsTrue(alert.Update(Bottleneck.CrusherOff, 5), "a different stage holds up: told at once");
            Assert.IsFalse(alert.Update(Bottleneck.Hauling, 20), "hauling ended 15 minutes ago: quiet");
        }

        [Test]
        public void OpeningStats_ClearsTheMark()
        {
            var alert = new BottleneckAlert();
            alert.Update(Bottleneck.VaultFull, 0);
            alert.MarkSeen();
            Assert.IsFalse(alert.HasMark);
            Assert.AreEqual(Bottleneck.VaultFull, alert.Active, "seeing it does not end it");
            Assert.IsFalse(alert.Update(Bottleneck.VaultFull, 1), "and it is not announced again");
            alert.Reset();
            Assert.AreEqual(Bottleneck.None, alert.Active);
            Assert.IsTrue(alert.Update(Bottleneck.VaultFull, 2), "a reset forgets the past");
        }

        [Test]
        public void AlertTexts()
        {
            Assert.AreEqual("Bottleneck: Hauling — Ore waits in storage: add trucks or drivers", StatsFormat.AlertText(Bottleneck.Hauling));
            Assert.AreEqual("Bottleneck: Crushing — Crusher is off", StatsFormat.AlertText(Bottleneck.CrusherOff));
            Assert.AreEqual("", StatsFormat.AlertText(Bottleneck.None));
            Assert.AreEqual("Basic Dump Truck is out of fuel — tap to refuel", AlertFormat.OutOfFuel("Basic Dump Truck"));
            Assert.AreEqual("!", AlertFormat.Mark);
        }
    }
}
