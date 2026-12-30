using System.Collections.Generic;
using GoldMineFrontier.Stats;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// When to tell the player about a bottleneck (STEP 122-B, developer decision): a one-line alert and a red mark on the Stats button
    /// when a new bottleneck appears; the same bottleneck is not told again within <see cref="QuietMinutes"/> game minutes after it
    /// ended (so a line that flickers does not keep alerting). The mark goes when the Stats window is opened or nothing holds
    /// production up any more. Only decides; the screen shows it.
    /// (병목 알림 판단: 새 병목이면 알림·느낌표, 끝난 뒤 1시간 안에 같은 병목은 다시 알리지 않음, 통계 창을 열거나 풀리면 느낌표 사라짐)
    /// </summary>
    public sealed class BottleneckAlert
    {
        public const int QuietMinutes = 60;

        private readonly Dictionary<Bottleneck, long> _endedAt = new Dictionary<Bottleneck, long>();

        /// <summary>The bottleneck now (None when production flows).</summary>
        public Bottleneck Active { get; private set; } = Bottleneck.None;

        /// <summary>True while the Stats button should carry the red mark.</summary>
        public bool HasMark { get; private set; }

        /// <summary>Takes this minute's bottleneck; true when it should be announced now.</summary>
        public bool Update(Bottleneck current, long minute)
        {
            if (current == Active)
            {
                return false;
            }
            if (Active != Bottleneck.None)
            {
                _endedAt[Active] = minute;
            }
            Active = current;
            if (current == Bottleneck.None)
            {
                HasMark = false;
                return false;
            }
            if (_endedAt.TryGetValue(current, out long ended) && minute - ended < QuietMinutes)
            {
                return false; // came back soon after it ended: no new alert
            }
            HasMark = true;
            return true;
        }

        /// <summary>The player looked at the Stats window.</summary>
        public void MarkSeen() => HasMark = false;

        /// <summary>Forgets everything (new game or load).</summary>
        public void Reset()
        {
            _endedAt.Clear();
            Active = Bottleneck.None;
            HasMark = false;
        }
    }
}
