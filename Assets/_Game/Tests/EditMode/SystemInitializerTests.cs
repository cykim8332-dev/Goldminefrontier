using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 023: start order, duplicate prevention, failure handling of SystemInitializer.
    /// (시작 순서·중복 방지·실패 처리 검사)
    /// </summary>
    public class SystemInitializerTests
    {
        private List<string> _log;

        private class FakeSystemA : FakeSystem { public FakeSystemA(int order, List<string> log, bool fail = false) : base("A", order, log, fail) { } }
        private class FakeSystemB : FakeSystem { public FakeSystemB(int order, List<string> log, bool fail = false) : base("B", order, log, fail) { } }
        private class FakeSystemC : FakeSystem { public FakeSystemC(int order, List<string> log, bool fail = false) : base("C", order, log, fail) { } }

        private abstract class FakeSystem : IGameSystem
        {
            private readonly List<string> _log;
            private readonly bool _fail;

            protected FakeSystem(string name, int order, List<string> log, bool fail)
            {
                SystemName = name;
                InitOrder = order;
                _log = log;
                _fail = fail;
            }

            public string SystemName { get; }
            public int InitOrder { get; }

            public void Initialize()
            {
                if (_fail) throw new InvalidOperationException("boom");
                _log.Add("init " + SystemName);
            }

            public void Shutdown() => _log.Add("stop " + SystemName);
        }

        [SetUp]
        public void SetUp() => _log = new List<string>();

        [Test]
        public void Systems_StartInOrder_AndStopInReverse()
        {
            var init = new SystemInitializer();
            // Given out of order on purpose.
            bool ok = init.InitializeAll(new IGameSystem[]
            {
                new FakeSystemC(300, _log), new FakeSystemA(100, _log), new FakeSystemB(200, _log)
            });

            Assert.IsTrue(ok);
            Assert.AreEqual(SystemInitializer.InitState.Ready, init.State);
            CollectionAssert.AreEqual(new[] { "init A", "init B", "init C" }, _log);

            _log.Clear();
            init.ShutdownAll();
            CollectionAssert.AreEqual(new[] { "stop C", "stop B", "stop A" }, _log);
            Assert.AreEqual(SystemInitializer.InitState.ShutDown, init.State);
        }

        [Test]
        public void NoSystems_IsReady()
        {
            var init = new SystemInitializer();
            Assert.IsTrue(init.InitializeAll(new IGameSystem[0]));
            Assert.AreEqual(SystemInitializer.InitState.Ready, init.State);
        }

        [Test]
        public void FailingSystem_StopsStartup_AndUndoesStartedSystems()
        {
            var init = new SystemInitializer();
            bool ok = init.InitializeAll(new IGameSystem[]
            {
                new FakeSystemA(100, _log), new FakeSystemB(200, _log, fail: true), new FakeSystemC(300, _log)
            });

            Assert.IsFalse(ok);
            Assert.AreEqual(SystemInitializer.InitState.Failed, init.State);
            StringAssert.Contains("'B'", init.FailureMessage);
            Assert.IsInstanceOf<InvalidOperationException>(init.FailureException);
            // A started then was stopped; C never started.
            CollectionAssert.AreEqual(new[] { "init A", "stop A" }, _log);
            Assert.IsEmpty(init.InitializedSystems);
        }

        [Test]
        public void DuplicateSystemType_IsRejected_BeforeAnythingStarts()
        {
            var init = new SystemInitializer();
            bool ok = init.InitializeAll(new IGameSystem[] { new FakeSystemA(100, _log), new FakeSystemA(200, _log) });

            Assert.IsFalse(ok);
            StringAssert.Contains("Duplicate system type", init.FailureMessage);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void SharedInitOrder_IsRejected()
        {
            var init = new SystemInitializer();
            bool ok = init.InitializeAll(new IGameSystem[] { new FakeSystemA(100, _log), new FakeSystemB(100, _log) });

            Assert.IsFalse(ok);
            StringAssert.Contains("share InitOrder 100", init.FailureMessage);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void NullEntry_IsRejected()
        {
            var init = new SystemInitializer();
            Assert.IsFalse(init.InitializeAll(new IGameSystem[] { new FakeSystemA(100, _log), null }));
            StringAssert.Contains("null", init.FailureMessage);
        }

        [Test]
        public void InitializeTwice_IsRejected_AndDoesNotRestartSystems()
        {
            var init = new SystemInitializer();
            init.InitializeAll(new IGameSystem[] { new FakeSystemA(100, _log) });

            bool second = init.InitializeAll(new IGameSystem[] { new FakeSystemA(100, _log) });

            Assert.IsFalse(second);
            CollectionAssert.AreEqual(new[] { "init A" }, _log);
        }

        [Test]
        public void ShutdownAll_IsSafeToCallTwice()
        {
            var init = new SystemInitializer();
            init.InitializeAll(new IGameSystem[] { new FakeSystemA(100, _log) });
            init.ShutdownAll();
            init.ShutdownAll();
            CollectionAssert.AreEqual(new[] { "init A", "stop A" }, _log);
        }
    }
}
