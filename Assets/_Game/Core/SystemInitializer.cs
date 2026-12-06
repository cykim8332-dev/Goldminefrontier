using System;
using System.Collections.Generic;
using System.Linq;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Starts systems in InitOrder, stops them in reverse, and refuses invalid setups.
    /// Plain C# (no scene needed) so it can be unit tested.
    /// (시스템을 순서대로 켜고 끄는 순수 로직. 실패하면 이미 켠 시스템을 되돌려 끈다)
    /// </summary>
    public sealed class SystemInitializer
    {
        public enum InitState
        {
            NotStarted,
            Ready,
            Failed,
            ShutDown
        }

        private readonly List<IGameSystem> _initialized = new List<IGameSystem>();

        public InitState State { get; private set; } = InitState.NotStarted;

        /// <summary>Why initialization failed (null when not failed).</summary>
        public string FailureMessage { get; private set; }

        /// <summary>The exception thrown by a failing system, if any.</summary>
        public Exception FailureException { get; private set; }

        /// <summary>Systems that are currently running, in start order.</summary>
        public IReadOnlyList<IGameSystem> InitializedSystems => _initialized;

        /// <summary>
        /// Validates and starts all systems. Returns true when every system started.
        /// Can only be called once per instance (prevents double initialization).
        /// </summary>
        public bool InitializeAll(IEnumerable<IGameSystem> systems)
        {
            if (State != InitState.NotStarted)
            {
                return Fail("InitializeAll was called more than once (state: " + State + ").", null);
            }

            List<IGameSystem> list = systems == null ? new List<IGameSystem>() : systems.ToList();

            string problem = Validate(list);
            if (problem != null)
            {
                return Fail(problem, null);
            }

            foreach (IGameSystem system in list.OrderBy(s => s.InitOrder))
            {
                try
                {
                    system.Initialize();
                }
                catch (Exception ex)
                {
                    // Undo what already started so the game is never left half-initialized.
                    StopInitialized();
                    return Fail("System '" + system.SystemName + "' failed to initialize: " + ex.Message, ex);
                }

                _initialized.Add(system);
            }

            State = InitState.Ready;
            return true;
        }

        /// <summary>Stops running systems in reverse start order. Safe to call more than once.</summary>
        public void ShutdownAll()
        {
            if (State != InitState.Ready)
            {
                return;
            }

            StopInitialized();
            State = InitState.ShutDown;
        }

        private static string Validate(List<IGameSystem> list)
        {
            if (list.Any(s => s == null))
            {
                return "A system entry is null.";
            }

            var duplicateType = list.GroupBy(s => s.GetType()).FirstOrDefault(g => g.Count() > 1);
            if (duplicateType != null)
            {
                return "Duplicate system type: " + duplicateType.Key.Name + " appears " + duplicateType.Count() + " times.";
            }

            var duplicateOrder = list.GroupBy(s => s.InitOrder).FirstOrDefault(g => g.Count() > 1);
            if (duplicateOrder != null)
            {
                return "Systems share InitOrder " + duplicateOrder.Key + ": " +
                       string.Join(", ", duplicateOrder.Select(s => s.SystemName)) + ".";
            }

            return null;
        }

        private void StopInitialized()
        {
            for (int i = _initialized.Count - 1; i >= 0; i--)
            {
                try
                {
                    _initialized[i].Shutdown();
                }
                catch (Exception ex)
                {
                    // Keep stopping the others; report instead of hiding.
                    UnityEngine.Debug.LogException(ex);
                }
            }

            _initialized.Clear();
        }

        private bool Fail(string message, Exception ex)
        {
            State = InitState.Failed;
            FailureMessage = message;
            FailureException = ex;
            return false;
        }
    }
}
