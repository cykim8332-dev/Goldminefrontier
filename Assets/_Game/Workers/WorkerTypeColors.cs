using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Temporary color of each worker type (STEP 058 portraits, STEP 062 miner bodies in the mine — developer decision: the miner
    /// has its type's color). Real characters and portraits come with the art steps.
    /// (광부 유형별 임시 색: 채용 화면 초상화와 광산의 광부 몸통이 같은 색)
    /// </summary>
    public static class WorkerTypeColors
    {
        /// <summary>Color for an unknown type key.</summary>
        public static readonly Color Unknown = new Color(0.55f, 0.55f, 0.55f, 1f);

        public static Color For(string typeKey)
        {
            switch (typeKey)
            {
                case "worker.rookie": return new Color(0.45f, 0.65f, 0.85f, 1f);
                case "worker.strong": return new Color(0.85f, 0.40f, 0.30f, 1f);
                case "worker.enduring": return new Color(0.40f, 0.75f, 0.45f, 1f);
                case "worker.veteran": return new Color(0.90f, 0.70f, 0.20f, 1f);
                case "worker.technician": return new Color(0.65f, 0.50f, 0.85f, 1f);
                default: return Unknown;
            }
        }
    }
}
