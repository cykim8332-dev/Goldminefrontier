using System;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// How far the tutorial got (STEP 126-A): the steps done and whether the player closed it. Part of the save file ("tutorial.progress"),
    /// so a new game starts it again; a save from before this step has no such part and starts at step 1 (steps already done are skipped by
    /// <see cref="TutorialGuide"/> from the game itself). (튜토리얼 진행: 끝낸 단계·닫음, 저장 파일에 함께)
    /// </summary>
    public sealed class TutorialProgress : ISaveable
    {
        public string SaveKey => "tutorial.progress";

        public int SaveDataVersion => 1;

        /// <summary>The steps done, one bit each (chain filled in).</summary>
        public int Done { get; private set; }

        public bool Closed { get; private set; }

        public bool Finished => !TutorialRules.TryCurrent(Done, out _);

        /// <summary>Raised after anything changed.</summary>
        public event Action Changed;

        /// <summary>Marks a step done; true when it was not done yet.</summary>
        public bool Mark(TutorialStep step)
        {
            int mask = TutorialRules.WithChain(Done | TutorialRules.Bit(step));
            if (mask == Done)
            {
                return false;
            }
            Done = mask;
            Changed?.Invoke();
            return true;
        }

        public void SetClosed(bool closed)
        {
            if (Closed == closed)
            {
                return;
            }
            Closed = closed;
            Changed?.Invoke();
        }

        public string CaptureJson() => JsonUtility.ToJson(new TutorialSaveData { done = Done, closed = Closed });

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out TutorialSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Done = TutorialRules.WithChain(data.done);
            Closed = data.closed;
            Changed?.Invoke();
        }

        public void ResetToNewGame()
        {
            Done = 0;
            Closed = false;
            Changed?.Invoke();
        }

        private static bool TryParse(string json, int version, out TutorialSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "unknown tutorial version " + version;
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<TutorialSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "tutorial: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "tutorial: empty";
                return false;
            }
            if (data.done < 0 || data.done > TutorialRules.AllDone)
            {
                error = "tutorial: steps out of range (" + data.done + ")";
                return false;
            }
            error = null;
            return true;
        }
    }
}
