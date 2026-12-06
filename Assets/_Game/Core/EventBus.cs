using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Delivers events from lower systems to whoever listens (PROJECT_STRUCTURE 4.4 rule 1: up only by events).
    /// Safe by design:
    /// - The same handler cannot be subscribed twice (refused with a warning), so nothing is received twice.
    /// - One failing handler is logged and the others still receive the event.
    /// - Handlers may subscribe/unsubscribe while an event is being delivered.
    /// - Endless event loops (A publishes B publishes A ...) are stopped at <see cref="MaxPublishDepth"/>.
    /// - Leftover subscriptions can be listed and reported at shutdown (forgotten unsubscribe).
    /// Main thread only. Unsubscribe with the same method (store lambdas in a field, or use a method).
    /// (시스템 사이 알림 전달. 중복 등록·무한 반복·해제 누락을 막고 알린다)
    /// </summary>
    public sealed class EventBus
    {
        public const int MaxPublishDepth = 16;
        private const string LogCategory = "Events";

        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();
        private int _publishDepth;

        /// <summary>Total number of handlers across all event types.</summary>
        public int TotalSubscriberCount
        {
            get
            {
                int count = 0;
                foreach (var list in _handlers.Values)
                {
                    count += list.Count;
                }
                return count;
            }
        }

        /// <summary>Adds a handler. Returns false (with a warning) for null or an already subscribed handler.</summary>
        public bool Subscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null)
            {
                GameLog.Warning(LogCategory, "Subscribe refused: handler is null (" + typeof(T).Name + ").");
                return false;
            }

            if (!_handlers.TryGetValue(typeof(T), out List<Delegate> list))
            {
                list = new List<Delegate>();
                _handlers.Add(typeof(T), list);
            }
            if (list.Contains(handler))
            {
                GameLog.Warning(LogCategory, "Subscribe refused: " + Describe(handler) + " already listens to " + typeof(T).Name + ".");
                return false;
            }

            list.Add(handler);
            return true;
        }

        /// <summary>Removes a handler. Returns false if it was not subscribed (safe to call twice).</summary>
        public bool Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            return handler != null
                   && _handlers.TryGetValue(typeof(T), out List<Delegate> list)
                   && list.Remove(handler);
        }

        /// <summary>
        /// Sends the event to every current handler of type T, in subscription order.
        /// Handlers added during delivery receive the next event, not this one.
        /// </summary>
        public void Publish<T>(T gameEvent) where T : struct, IGameEvent
        {
            if (!_handlers.TryGetValue(typeof(T), out List<Delegate> list) || list.Count == 0)
            {
                return;
            }

            if (_publishDepth >= MaxPublishDepth)
            {
                GameLog.Error(LogCategory, "Publish stopped: " + typeof(T).Name + " nested " + _publishDepth +
                                           " deep. An event handler probably publishes the event that triggers it (endless loop).");
                return;
            }

            Delegate[] snapshot = list.ToArray();
            _publishDepth++;
            try
            {
                foreach (Delegate d in snapshot)
                {
                    // Skip handlers removed by an earlier handler during this delivery.
                    if (!list.Contains(d))
                    {
                        continue;
                    }
                    try
                    {
                        ((Action<T>)d)(gameEvent);
                    }
                    catch (Exception ex)
                    {
                        GameLog.Exception(LogCategory, "Handler " + Describe(d) + " failed on " + typeof(T).Name, ex);
                    }
                }
            }
            finally
            {
                _publishDepth--;
            }
        }

        /// <summary>Number of handlers for event type T.</summary>
        public int SubscriberCount<T>() where T : struct, IGameEvent
        {
            return _handlers.TryGetValue(typeof(T), out List<Delegate> list) ? list.Count : 0;
        }

        /// <summary>Lists every handler as "EventType -> Class.Method" (for diagnosing forgotten unsubscribes).</summary>
        public List<string> DescribeSubscribers()
        {
            var result = new List<string>();
            foreach (var pair in _handlers)
            {
                foreach (Delegate d in pair.Value)
                {
                    result.Add(pair.Key.Name + " -> " + Describe(d));
                }
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>
        /// Warns about handlers still subscribed (call at shutdown, after every system stopped).
        /// Returns how many were left.
        /// </summary>
        public int ReportLeaks(string owner)
        {
            List<string> left = DescribeSubscribers();
            if (left.Count > 0)
            {
                GameLog.Warning(LogCategory, left.Count + " handler(s) still subscribed at " + owner +
                                             " shutdown (missing Unsubscribe): " + string.Join(", ", left));
            }
            return left.Count;
        }

        /// <summary>Removes every handler.</summary>
        public void Clear()
        {
            _handlers.Clear();
        }

        private static string Describe(Delegate d)
        {
            string target = d.Target != null ? d.Target.GetType().Name : d.Method.DeclaringType?.Name ?? "?";
            return target + "." + d.Method.Name;
        }
    }
}
