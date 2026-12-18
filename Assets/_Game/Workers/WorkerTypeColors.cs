using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Color of each worker type: portraits (STEP 058) and, in the mine, the hard hat (STEP 114, developer decision: blue, yellow,
    /// khaki, red, purple — miners of one type are different people with the same hard hat color).
    /// (광부 유형별 색: 채용 화면 초상화와 광산의 안전모가 같은 색)
    /// </summary>
    public static class WorkerTypeColors
    {
        /// <summary>Color for an unknown type key.</summary>
        public static readonly Color Unknown = new Color(0.55f, 0.55f, 0.55f, 1f);

        public static Color For(string typeKey)
        {
            switch (typeKey)
            {
                case "worker.rookie": return new Color(0.16f, 0.40f, 0.86f, 1f);
                case "worker.strong": return new Color(0.96f, 0.77f, 0.10f, 1f);
                case "worker.enduring": return new Color(0.49f, 0.50f, 0.24f, 1f);
                case "worker.veteran": return new Color(0.80f, 0.17f, 0.14f, 1f);
                case "worker.technician": return new Color(0.54f, 0.31f, 0.76f, 1f);
                default: return Unknown;
            }
        }
    }
}
