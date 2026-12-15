using GoldMineFrontier.Core;

namespace GoldMineFrontier.Save
{
    /// <summary>Saving failed and the last good save file was kept (STEP 108). (저장 실패 알림 — 이전 저장은 그대로)</summary>
    public readonly struct SaveFailedEvent : IGameEvent
    {
        public SaveFailedEvent(string reason, SaveWriteResult result, string error)
        {
            Reason = reason;
            Result = result;
            Error = error;
        }

        public string Reason { get; }

        public SaveWriteResult Result { get; }

        public string Error { get; }
    }
}
