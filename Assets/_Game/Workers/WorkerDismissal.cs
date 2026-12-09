using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Dismissing a hired worker (STEP 059, developer decisions: free — no severance, the hire cost is not paid back; a worker on a
    /// job can be dismissed at once and its job is released automatically). The only place dismissal happens.
    /// Order: the worker must be hired → every <see cref="IWorkerLinks"/> lets go (vein places now, equipment seats from STEP 072)
    /// → check nothing points at it any more → remove it from the roster (its id is never used again) → one
    /// <see cref="WorkerDismissedEvent"/>. A second tap finds the worker gone; a dismissal from inside another one's events is
    /// refused (<see cref="DismissResult.Busy"/>). Money is never touched.
    /// (광부 해고: 작업·장비 연결 해제 → 남은 연결 확인 → 명부에서 제거 → 알림. 무료, 연속 클릭에도 한 번만)
    /// </summary>
    public sealed class WorkerDismissal
    {
        private const string LogCategory = "Workers";

        private readonly WorkerRoster _roster;
        private readonly List<IWorkerLinks> _links = new List<IWorkerLinks>();
        private readonly EventBus _events;
        private bool _busy;

        /// <param name="links">Places that can point at workers (may be empty).</param>
        /// <param name="events">Bus for <see cref="WorkerDismissedEvent"/> (may be null in tests).</param>
        public WorkerDismissal(WorkerRoster roster, IEnumerable<IWorkerLinks> links, EventBus events)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            if (links != null)
            {
                foreach (IWorkerLinks link in links)
                {
                    AddLinks(link);
                }
            }
            _events = events;
        }

        /// <summary>Link holders asked to let go when a worker is dismissed.</summary>
        public IReadOnlyList<IWorkerLinks> Links => _links;

        /// <summary>Adds a place that can point at workers (equipment seats, STEP 072). The same holder is added once.</summary>
        public void AddLinks(IWorkerLinks links)
        {
            if (links == null)
            {
                throw new ArgumentNullException(nameof(links));
            }
            if (!_links.Contains(links))
            {
                _links.Add(links);
            }
        }

        /// <summary>What <see cref="TryDismiss"/> would answer now, without changing anything.</summary>
        public DismissResult CheckDismiss(GameId workerId)
        {
            if (_busy)
            {
                return DismissResult.Busy;
            }
            return _roster.Contains(workerId) ? DismissResult.Success : DismissResult.UnknownWorker;
        }

        /// <summary>How many job or equipment places point at the worker now.</summary>
        public int CountLinks(GameId workerId)
        {
            int count = 0;
            foreach (IWorkerLinks link in _links)
            {
                count += link.CountLinks(workerId);
            }
            return count;
        }

        /// <summary>What the worker is doing ("Mining Test Vein A"), or null when it has no job.</summary>
        public string DescribeJob(GameId workerId)
        {
            foreach (IWorkerLinks link in _links)
            {
                string job = link.DescribeJob(workerId);
                if (!string.IsNullOrEmpty(job))
                {
                    return job;
                }
            }
            return null;
        }

        /// <summary>
        /// Dismisses the worker: releases its jobs, removes it from the roster and sends one <see cref="WorkerDismissedEvent"/>.
        /// Anything but <see cref="DismissResult.Success"/> leaves the worker hired.
        /// </summary>
        public DismissResult TryDismiss(GameId workerId)
        {
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to dismiss " + workerId + ": another dismissal is still being processed.");
                return DismissResult.Busy;
            }
            _busy = true;
            try
            {
                return Dismiss(workerId);
            }
            finally
            {
                _busy = false;
            }
        }

        private DismissResult Dismiss(GameId workerId)
        {
            if (!_roster.TryGet(workerId, out WorkerState worker))
            {
                return DismissResult.UnknownWorker;
            }
            int released = 0;
            foreach (IWorkerLinks link in _links)
            {
                released += link.ReleaseLinks(workerId);
            }
            int remaining = CountLinks(workerId);
            if (remaining > 0)
            {
                // The worker stays hired (now without its released jobs) so nothing points at a missing worker.
                GameLog.Error(LogCategory, "Could not dismiss " + worker.Name + " (" + workerId + "): " + remaining + " place(s) still point at it.");
                return DismissResult.LinksRemain;
            }
            string name = worker.Name;
            if (_roster.TryRemoveWorker(workerId) != WorkerResult.Success)
            {
                return DismissResult.UnknownWorker;
            }
            GameLog.Info(LogCategory, "Dismissed " + name + " (" + workerId + "), released " + released + " job place(s).");
            _events?.Publish(new WorkerDismissedEvent(workerId, name, released));
            return DismissResult.Success;
        }
    }
}
