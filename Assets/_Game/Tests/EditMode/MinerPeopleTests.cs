using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using GoldMineFrontier.Editor;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 114: who a miner looks like — no two alike while there are people left, technicians are women, the others men first; the
    /// hard hat paint sits only on the head; the person prefabs stand with their arms down.
    /// (광부 인물 고르기: 겹치지 않음·장비 전문가는 여성·다른 유형은 남성부터, 안전모만 칠해짐, 팔 내린 자세)
    /// </summary>
    public class MinerPeopleTests
    {
        private const string Configs = "Assets/_Game/Data/Configs/Workers/";
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // Numbers 1.. are men, then women.
        private MinerPeople People(int men, int women)
        {
            var people = ScriptableObject.CreateInstance<MinerPeople>();
            var model = new GameObject("person");
            _created.Add(people);
            _created.Add(model);
            var so = new SerializedObject(people);
            SerializedProperty list = so.FindProperty("_people");
            list.arraySize = men + women;
            for (int i = 0; i < men + women; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("_number").intValue = i + 1;
                e.FindPropertyRelative("_model").objectReferenceValue = model;
                e.FindPropertyRelative("_isWoman").boolValue = i >= men;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return people;
        }

        [Test]
        public void EightMiners_AreEightDifferentPeople_MenFirst()
        {
            MinerPeople people = People(5, 3);
            var used = new List<int>();
            for (int i = 0; i < 8; i++)
            {
                int person = people.Choose(MinerPeople.None, null, used, 100 + i);
                Assert.IsFalse(used.Contains(person), "nobody twice");
                Assert.AreEqual(i >= 5, people.Find(person).IsWoman, "men first");
                used.Add(person);
            }
            Assert.IsNotNull(people.Find(people.Choose(MinerPeople.None, null, used, 1)), "a ninth miner still looks like somebody");
        }

        [Test]
        public void Technicians_AreWomen_EvenWhenAFaceRepeats()
        {
            MinerPeople people = People(5, 3);
            var used = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                int person = people.Choose(MinerPeople.None, true, used, i);
                Assert.IsTrue(people.Find(person).IsWoman);
                Assert.AreEqual(i < 3, !used.Contains(person), "repeats only when every woman is taken");
                used.Add(person);
            }
            Assert.IsTrue(people.Find(people.Choose(1, true, used, 0)).IsWoman, "a man's face from before there were women is replaced");
            Assert.AreEqual(7, people.Choose(7, true, new[] { 7 }, 0), "a fitting face is kept");
            Assert.AreEqual(2, people.Choose(2, false, new[] { 2 }, 0), "a fitting face is kept");
        }

        [Test]
        public void TheFace_FitsTheName()
        {
            MinerPeople people = People(5, 3);
            var used = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                int person = people.Choose(MinerPeople.None, false, used, i);
                Assert.IsFalse(people.Find(person).IsWoman, "a man's name");
                Assert.AreEqual(i < 5, !used.Contains(person), "repeats only when every man is taken");
                used.Add(person);
            }
            Assert.IsFalse(people.Find(people.Choose(7, false, used, 0)).IsWoman, "a woman's face does not stay with a man's name");
            Assert.AreEqual(1, People(0, 1).Choose(MinerPeople.None, false, new int[0], 0), "a woman stands in while there is no man");

            var names = AssetDatabase.LoadAssetAtPath<WorkerNamesDefinition>(Configs + "WorkerNames_English.asset");
            Assert.AreEqual(true, names.IsWomansName("Ella Miller"));
            Assert.AreEqual(false, names.IsWomansName("Jack Miller"));
            Assert.IsNull(names.IsWomansName("Somebody Else"));
            Assert.IsNull(names.IsWomansName(null));
            Assert.AreEqual(15, names.FirstNamesOf(true).Count);
            Assert.AreEqual(15, names.FirstNamesOf(false).Count);
        }

        [Test]
        public void WithoutWomenYet_TechniciansBorrowAMan_AndNoPeopleMeansNobody()
        {
            Assert.AreEqual(1, People(1, 0).Choose(MinerPeople.None, true, new int[0], 5));
            Assert.AreEqual(MinerPeople.None, People(0, 0).Choose(MinerPeople.None, false, new int[0], 5));
            Assert.AreEqual(1, People(1, 0).Choose(99, false, new int[0], 5), "somebody who no longer exists is replaced");
        }

        [Test]
        public void TheGamesPeople_AreComplete_AndOnlyTechniciansAreWomenOnly()
        {
            var people = AssetDatabase.LoadAssetAtPath<MinerPeople>(Configs + "MinerPeople_Default.asset");
            Assert.IsNotNull(people);
            Assert.Greater(people.People.Count, 0);
            Assert.AreEqual(people.People.Count, people.People.Select(p => p.Number).Distinct().Count(), "every number once");
            Assert.AreEqual(people.People.Count, people.People.Select(p => p.Model).Distinct().Count(), "every model once");
            foreach (MinerPerson person in people.People)
            {
                Assert.That(person.Number, Is.InRange(1, MinerPeople.MaxNumber));
                Assert.IsNotNull(person.Model);
                foreach (Renderer r in person.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) // the body; a hand tool (STEP 117) is on the shared trim
                {
                    Assert.AreEqual(ModelAudit.CharacterShader, r.sharedMaterial.shader.name, person.Model.name);
                }
                Assert.AreEqual(0, person.Model.GetComponentsInChildren<Collider>(true).Length, "taps use the miner's own capsule");
                Assert.AreEqual(2, person.Model.GetComponent<LODGroup>().lodCount);
                foreach (string side in new[] { "Left", "Right" })
                {
                    Vector3 arm = CharacterPrefabMaker.Bone(person.Model, side + "Hand").position - CharacterPrefabMaker.Bone(person.Model, side + "Arm").position;
                    Assert.Less(Vector3.Angle(Vector3.down, arm), 25f, person.Model.name + " " + side + " arm hangs down");
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:WorkerTypeDefinition", new[] { Configs.TrimEnd('/') }))
            {
                var type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(type.DefinitionId == "worker.technician", type.WomenOnly, type.DefinitionId);
            }
        }

        [Test]
        public void OnlyTheHardHat_TakesTheTypeColour()
        {
            var people = AssetDatabase.LoadAssetAtPath<MinerPeople>(Configs + "MinerPeople_Default.asset");
            foreach (MinerPerson person in people.People)
            {
                var skin = person.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("_LOD0"));
                var copy = new Texture2D(2, 2);
                _created.Add(copy);
                copy.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(skin.sharedMaterial.mainTexture)));
                int head = System.Array.FindIndex(skin.bones, b => b.name.EndsWith("Head"));
                Mesh mesh = skin.sharedMesh;
                int painted = 0, paintedElsewhere = 0;
                using (Mesh.MeshDataArray array = MeshUtility.AcquireReadOnlyMeshData(mesh))
                {
                    var uv = new Unity.Collections.NativeArray<Vector2>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
                    array[0].GetUVs(0, uv);
                    BoneWeight[] weights = mesh.boneWeights;
                    for (int i = 0; i < uv.Length; i++)
                    {
                        if (copy.GetPixelBilinear(uv[i].x, uv[i].y).a > 0.5f)
                        {
                            painted++;
                            paintedElsewhere += weights[i].boneIndex0 == head ? 0 : 1;
                        }
                    }
                }
                Assert.Greater(painted, 50, person.Model.name + " has a hard hat to paint");
                Assert.Less(paintedElsewhere, painted * 0.05f, person.Model.name + " nothing else is painted");
            }
        }
    }
}
