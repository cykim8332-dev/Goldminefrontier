using System;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// How far a vehicle is along a fixed route (STEP 074, developer decision: fixed route points, path finding between them):
    /// the point it heads for, whether the route is done, and how many times it retried the current point after a failure
    /// (a new point starts with no retries). Pure data — the scene side drives the vehicle.
    /// (고정 경로 진행: 지금 가는 지점·끝났는지·지금 지점 다시 시도 횟수)
    /// </summary>
    public sealed class RouteProgress
    {
        /// <summary>Developer decision: two more tries at a point, then the drive gives up.</summary>
        public const int DefaultMaxRetries = 2;

        public RouteProgress(int pointCount, int maxRetries = DefaultMaxRetries)
        {
            if (pointCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pointCount), "A route needs at least one point.");
            }
            if (maxRetries < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries));
            }
            PointCount = pointCount;
            MaxRetries = maxRetries;
        }

        /// <summary>STEP 080: a drive that starts at point <paramref name="startIndex"/> (a loaded truck heads straight for the unloading spot).</summary>
        public RouteProgress(int pointCount, int startIndex, int maxRetries) : this(pointCount, maxRetries)
        {
            if (startIndex < 0 || startIndex >= pointCount)
            {
                throw new ArgumentOutOfRangeException(nameof(startIndex));
            }
            Index = startIndex;
        }

        public int PointCount { get; }
        public int MaxRetries { get; }

        /// <summary>The point the vehicle heads for (0-based); equals <see cref="PointCount"/> once finished.</summary>
        public int Index { get; private set; }

        /// <summary>Retries used at the current point.</summary>
        public int Retries { get; private set; }

        public bool IsFinished => Index >= PointCount;

        /// <summary>The current point was reached: head for the next one (no retries used yet).</summary>
        public void Advance()
        {
            if (!IsFinished)
            {
                Index++;
                Retries = 0;
            }
        }

        /// <summary>Uses one retry at the current point; false when none is left (give up).</summary>
        public bool TryRetry()
        {
            if (IsFinished || Retries >= MaxRetries)
            {
                return false;
            }
            Retries++;
            return true;
        }
    }
}
