using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 028: event delivery, subscribe/unsubscribe, duplicate and loop protection, logging format.
    /// (이벤트 전달·등록/해제·중복·무한 반복 방지·로그 양식)
    /// </summary>
    public class EventSystemTests
    {
        private struct PingEvent : IGameEvent
        {
            public int Value;
        }

        private struct PongEvent : IGameEvent
        {
            public int Value;
        }

        /// <summary>Stands in for a HUD/system that listens with a method (the recommended way).</summary>
        private sealed class MoneyListener
        {
            public readonly List<long> Balances = new List<long>();

            public void OnMoneyChanged(MoneyChangedEvent e) => Balances.Add(e.NewBalance);
        }

        private static readonly GameId Tx1 = new GameId(EntityKind.Transaction, 1);

        // ---------- delivery ----------

        [Test]
        public void Publish_DeliversEventDataToSubscriber()
        {
            var bus = new EventBus();
            var listener = new MoneyListener();
            Assert.IsTrue(bus.Subscribe<MoneyChangedEvent>(listener.OnMoneyChanged));

            bus.Publish(new MoneyChangedEvent(10000, 9500, Tx1, "wage"));

            CollectionAssert.AreEqual(new long[] { 9500 }, listener.Balances);
        }

        [Test]
        public void Publish_ReachesEverySubscriberOnce_InSubscriptionOrder()
        {
            var bus = new EventBus();
            var order = new List<string>();
            Action<PingEvent> a = _ => order.Add("a");
            Action<PingEvent> b = _ => order.Add("b");
            Action<PingEvent> c = _ => order.Add("c");
            bus.Subscribe(a);
            bus.Subscribe(b);
            bus.Subscribe(c);

            bus.Publish(new PingEvent());

            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, order);
        }

        [Test]
        public void Publish_WithNoSubscribers_DoesNothing()
        {
            var bus = new EventBus();
            Assert.DoesNotThrow(() => bus.Publish(new PingEvent { Value = 1 }));
        }

        [Test]
        public void EventTypes_AreSeparate()
        {
            var bus = new EventBus();
            int pings = 0, pongs = 0;
            Action<PingEvent> onPing = _ => pings++;
            Action<PongEvent> onPong = _ => pongs++;
            bus.Subscribe(onPing);
            bus.Subscribe(onPong);

            bus.Publish(new PingEvent());
            bus.Publish(new PingEvent());
            bus.Publish(new PongEvent());

            Assert.AreEqual(2, pings);
            Assert.AreEqual(1, pongs);
        }

        // ---------- subscribe / unsubscribe ----------

        [Test]
        public void Unsubscribe_StopsDelivery_AndCountReturnsToZero()
        {
            var bus = new EventBus();
            var listener = new MoneyListener();
            bus.Subscribe<MoneyChangedEvent>(listener.OnMoneyChanged);
            Assert.AreEqual(1, bus.SubscriberCount<MoneyChangedEvent>());

            Assert.IsTrue(bus.Unsubscribe<MoneyChangedEvent>(listener.OnMoneyChanged), "a new delegate of the same method must match");
            bus.Publish(new MoneyChangedEvent(0, 5, Tx1, "test"));

            Assert.AreEqual(0, listener.Balances.Count);
            Assert.AreEqual(0, bus.SubscriberCount<MoneyChangedEvent>());
            Assert.AreEqual(0, bus.TotalSubscriberCount);
            Assert.IsFalse(bus.Unsubscribe<MoneyChangedEvent>(listener.OnMoneyChanged), "second unsubscribe is safe and reports false");
        }

        [Test]
        public void Subscribe_SameHandlerTwice_IsRefused_AndReceivesOnce()
        {
            var bus = new EventBus();
            var listener = new MoneyListener();
            bus.Subscribe<MoneyChangedEvent>(listener.OnMoneyChanged);

            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Events\] Subscribe refused: MoneyListener\.OnMoneyChanged already listens"));
            Assert.IsFalse(bus.Subscribe<MoneyChangedEvent>(listener.OnMoneyChanged));

            bus.Publish(new MoneyChangedEvent(0, 7, Tx1, "test"));
            Assert.AreEqual(1, listener.Balances.Count);
        }

        [Test]
        public void TwoListenersWithSameMethod_AreDifferentHandlers()
        {
            var bus = new EventBus();
            var first = new MoneyListener();
            var second = new MoneyListener();
            Assert.IsTrue(bus.Subscribe<MoneyChangedEvent>(first.OnMoneyChanged));
            Assert.IsTrue(bus.Subscribe<MoneyChangedEvent>(second.OnMoneyChanged));

            bus.Publish(new MoneyChangedEvent(0, 1, Tx1, "test"));

            Assert.AreEqual(1, first.Balances.Count);
            Assert.AreEqual(1, second.Balances.Count);
        }

        [Test]
        public void NullHandler_IsRefused()
        {
            var bus = new EventBus();
            LogAssert.Expect(LogType.Warning, new Regex("handler is null"));
            Assert.IsFalse(bus.Subscribe<PingEvent>(null));
            Assert.IsFalse(bus.Unsubscribe<PingEvent>(null));
        }

        [Test]
        public void UnsubscribeDuringPublish_IsSafe_AndRemovedHandlerIsSkipped()
        {
            var bus = new EventBus();
            var calls = new List<string>();
            Action<PingEvent> second = _ => calls.Add("second");
            Action<PingEvent> first = null;
            first = _ =>
            {
                calls.Add("first");
                bus.Unsubscribe(first);
                bus.Unsubscribe(second);
            };
            bus.Subscribe(first);
            bus.Subscribe(second);

            bus.Publish(new PingEvent());
            bus.Publish(new PingEvent());

            CollectionAssert.AreEqual(new[] { "first" }, calls);
            Assert.AreEqual(0, bus.TotalSubscriberCount);
        }

        [Test]
        public void SubscribeDuringPublish_ReceivesFromNextEvent()
        {
            var bus = new EventBus();
            int late = 0;
            Action<PingEvent> lateHandler = _ => late++;
            Action<PingEvent> adder = _ => bus.Subscribe(lateHandler);
            bus.Subscribe(adder);

            bus.Publish(new PingEvent());
            Assert.AreEqual(0, late);

            LogAssert.Expect(LogType.Warning, new Regex("already listens")); // adder tries again on the 2nd event
            bus.Publish(new PingEvent());
            Assert.AreEqual(1, late);
        }

        // ---------- failures and loops ----------

        [Test]
        public void FailingHandler_IsLogged_AndOthersStillReceive()
        {
            var bus = new EventBus();
            int received = 0;
            Action<PingEvent> broken = _ => throw new InvalidOperationException("boom");
            Action<PingEvent> healthy = _ => received++;
            bus.Subscribe(broken);
            bus.Subscribe(healthy);

            LogAssert.Expect(LogType.Error, new Regex(@"^\[Events\] Handler .* failed on PingEvent: InvalidOperationException boom"));
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            bus.Publish(new PingEvent());

            Assert.AreEqual(1, received);
        }

        [Test]
        public void EndlessEventLoop_IsStopped()
        {
            var bus = new EventBus();
            int calls = 0;
            Action<PingEvent> loop = null;
            loop = e =>
            {
                calls++;
                bus.Publish(new PingEvent { Value = e.Value + 1 }); // publishes the event that triggers itself
            };
            bus.Subscribe(loop);

            LogAssert.Expect(LogType.Error, new Regex(@"^\[Events\] Publish stopped: PingEvent nested 16 deep"));
            bus.Publish(new PingEvent());

            Assert.AreEqual(EventBus.MaxPublishDepth, calls);
        }

        [Test]
        public void NestedPublishOfOtherEvent_Works()
        {
            var bus = new EventBus();
            int pongs = 0;
            Action<PingEvent> onPing = e => bus.Publish(new PongEvent { Value = e.Value });
            Action<PongEvent> onPong = e => pongs += e.Value;
            bus.Subscribe(onPing);
            bus.Subscribe(onPong);

            bus.Publish(new PingEvent { Value = 3 });
            bus.Publish(new PingEvent { Value = 4 });

            Assert.AreEqual(7, pongs);
        }

        // ---------- leak diagnosis ----------

        [Test]
        public void ReportLeaks_ListsForgottenSubscriptions()
        {
            var bus = new EventBus();
            var listener = new MoneyListener();
            bus.Subscribe<MoneyChangedEvent>(listener.OnMoneyChanged);

            CollectionAssert.AreEqual(new[] { "MoneyChangedEvent -> MoneyListener.OnMoneyChanged" }, bus.DescribeSubscribers());

            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Events\] 1 handler\(s\) still subscribed at Test shutdown.*MoneyListener\.OnMoneyChanged"));
            Assert.AreEqual(1, bus.ReportLeaks("Test"));

            bus.Clear();
            Assert.AreEqual(0, bus.TotalSubscriberCount);
            Assert.AreEqual(0, bus.ReportLeaks("Test"), "no warning when everything was unsubscribed");
            LogAssert.NoUnexpectedReceived();
        }

        // ---------- event contents ----------

        [Test]
        public void EventStructs_CarryValuesAndDeltas()
        {
            var money = new MoneyChangedEvent(10000, 8500, Tx1, "purchase.equipment");
            Assert.AreEqual(-1500, money.Delta);
            Assert.AreEqual(Tx1, money.TransactionId);
            Assert.AreEqual("purchase.equipment", money.Reason);

            var storage = new GameId(EntityKind.Storage, 2);
            var stock = new InventoryChangedEvent(storage, "ore", 300, 1250, Tx1);
            Assert.AreEqual(950, stock.Delta);
            Assert.AreEqual(storage, stock.StorageId);
            Assert.AreEqual("ore", stock.ResourceKey);

            var worker = new GameId(EntityKind.Worker, 5);
            var state = new EntityStateChangedEvent(worker, "workers.state", "Idle", "Mining");
            Assert.AreEqual("Worker#5 workers.state: Idle -> Mining", state.ToString());
        }

        [Test]
        public void AllGameEvents_AreReadonlyStructs()
        {
            foreach (Type type in new[] { typeof(MoneyChangedEvent), typeof(InventoryChangedEvent), typeof(EntityStateChangedEvent) })
            {
                Assert.IsTrue(type.IsValueType, type.Name + " must be a struct (no garbage per event)");
                Assert.IsTrue(type.IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute), false),
                    type.Name + " must be readonly so listeners cannot change it");
                Assert.IsTrue(typeof(IGameEvent).IsAssignableFrom(type));
            }
        }

        // ---------- log format ----------

        [Test]
        public void GameLog_UsesCategoryFormat()
        {
            Assert.AreEqual("[Economy] Purchase refused: not enough money (need 500, have 200)",
                GameLog.Format("Economy", "Purchase refused: not enough money (need 500, have 200)"));
            Assert.AreEqual("[Game] x", GameLog.Format(null, "x"));
            Assert.AreEqual("[Save] ", GameLog.Format(" Save ", null));

            LogAssert.Expect(LogType.Warning, "[Test] warning line");
            GameLog.Warning("Test", "warning line");
            LogAssert.Expect(LogType.Error, "[Test] error line");
            GameLog.Error("Test", "error line");
            LogAssert.Expect(LogType.Log, "[Test] info line"); // Info exists in the editor and development builds
            GameLog.Info("Test", "info line");
        }
    }
}
