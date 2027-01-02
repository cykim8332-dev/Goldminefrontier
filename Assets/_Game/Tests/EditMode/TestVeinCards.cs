using System.Collections.Generic;
using GoldMineFrontier.Data;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 133: copies of the test vein cards with the reserves the rule tests were written for (A 800 t, B 500 t), so the vein
    /// rules (taking ore, running dry, saving) are checked the same way however big the real cards get in balancing. The copies are
    /// made once, never saved and keep the card's id, grade, hardness and worker limit.
    /// (광맥 규칙 테스트용 카드 복사본: 실제 카드의 매장량이 밸런스로 바뀌어도 규칙 테스트는 예전 크기 그대로)
    /// </summary>
    public static class TestVeinCards
    {
        public const string Folder = "Assets/_Game/Data/Configs/OreVeins/";
        public const float ATons = 800f;
        public const float BTons = 500f;

        private static readonly Dictionary<string, OreVeinDefinition> Copies = new Dictionary<string, OreVeinDefinition>();

        public static OreVeinDefinition A => Copy("Vein_TestA.asset", ATons);

        public static OreVeinDefinition B => Copy("Vein_TestB.asset", BTons);

        private static OreVeinDefinition Copy(string file, float tons)
        {
            if (Copies.TryGetValue(file, out OreVeinDefinition copy) && copy != null)
            {
                return copy;
            }
            var real = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(Folder + file);
            if (real == null)
            {
                return null;
            }
            copy = Object.Instantiate(real);
            copy.name = real.name;
            copy.hideFlags = HideFlags.HideAndDontSave;
            var so = new SerializedObject(copy);
            so.FindProperty("_totalReserveTons").floatValue = tons;
            so.ApplyModifiedPropertiesWithoutUndo();
            Copies[file] = copy;
            return copy;
        }
    }
}
