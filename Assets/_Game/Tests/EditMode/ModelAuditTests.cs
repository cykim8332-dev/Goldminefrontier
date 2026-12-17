using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 113: every model and prefab of the game passes the model check, and the check really notices broken models.
    /// (모든 모델·프리팹이 검사를 통과하고, 일부러 망가뜨린 모델은 잡아내는지)
    /// </summary>
    public class ModelAuditTests
    {
        private const string Vault = "Assets/_Game/Art/Models/Buildings/GoldVault.fbx";
        private const string Rookie = "Assets/_Game/Art/Models/Characters/RookieMiner.fbx";

        private GameObject _copy;

        [TearDown]
        public void TearDown()
        {
            if (_copy != null)
            {
                Object.DestroyImmediate(_copy);
            }
        }

        private GameObject Copy(string path)
        {
            _copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            return _copy;
        }

        private static void AssertFinds(List<string> problems, string text) =>
            Assert.IsTrue(problems.Any(p => p.Contains(text)), "expected \"" + text + "\" in: " + string.Join(" | ", problems));

        [Test]
        public void EveryModelAndPrefab_IsFine()
        {
            Assert.GreaterOrEqual(ModelAudit.FindModels().Count, 2, "vault and rookie");
            Assert.GreaterOrEqual(ModelAudit.FindPrefabs().Count, 9);
            Assert.IsEmpty(ModelAudit.Run(), "run Tools > Gold Mine Frontier > Check All Models");
        }

        [Test]
        public void ImportSetup_ChangesNothing_WhenAllIsRight()
        {
            foreach (string path in ModelAudit.FindModels())
            {
                Assert.IsEmpty(ModelImportSetup.Apply(path), path);
            }
        }

        [Test]
        public void Kind_ComesFromTheFolder()
        {
            Assert.AreEqual(ModelKind.Building, ModelAudit.KindOf(Vault));
            Assert.AreEqual(ModelKind.Character, ModelAudit.KindOf(Rookie));
            Assert.AreEqual(ModelKind.Other, ModelAudit.KindOf("Assets/_Game/Art/Models/Tree.fbx"));
        }

        [Test]
        public void Finds_AModelUnderTheGround_AndOffCentre()
        {
            Copy(Vault).transform.position = new Vector3(1f, -0.5f, 0f);
            List<string> problems = ModelAudit.CheckModel(_copy, ModelKind.Building);
            AssertFinds(problems, "does not stand on the ground");
            AssertFinds(problems, "pivot is not in the middle");
        }

        [Test]
        public void Finds_TurnedAndScaledParts()
        {
            Copy(Vault).transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            AssertFinds(ModelAudit.CheckModel(_copy, ModelKind.Building), "is turned");
            _copy.transform.rotation = Quaternion.identity;
            _copy.transform.localScale = Vector3.one * 2f;
            AssertFinds(ModelAudit.CheckModel(_copy, ModelKind.Building), "is scaled");
        }

        [Test]
        public void Finds_ACharacterLookingBackwards_AndOneWithoutSkeleton()
        {
            Copy(Rookie).transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            AssertFinds(ModelAudit.CheckModel(_copy, ModelKind.Character), "looks the wrong way");
            AssertFinds(ModelAudit.CheckModel(AssetDatabase.LoadAssetAtPath<GameObject>(Vault), ModelKind.Character), "no usable skeleton");
        }

        [Test]
        public void Finds_AColliderInTheModel_AndAMissingFarVersion()
        {
            Copy(Vault).AddComponent<BoxCollider>();
            Object.DestroyImmediate(_copy.GetComponent<LODGroup>());
            List<string> problems = ModelAudit.CheckModel(_copy, ModelKind.Building);
            AssertFinds(problems, "carries a collider");
            AssertFinds(problems, "no far version");
        }

        [Test]
        public void Finds_EmptyMaterialSlots_AndMissingMeshes()
        {
            Copy(Vault);
            MeshRenderer renderer = _copy.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = null;
            AssertFinds(ModelAudit.CheckMaterials(_copy), "empty material slot");
            AssertFinds(ModelAudit.CheckLinks(_copy), "empty material slot");
            renderer.GetComponent<MeshFilter>().sharedMesh = null;
            AssertFinds(ModelAudit.CheckModel(_copy, ModelKind.Building), "has no mesh");
            AssertFinds(ModelAudit.CheckLinks(_copy), "has no mesh");
        }

        [Test]
        public void Finds_AMaterialThatIsNotAProjectFile()
        {
            Copy(Vault);
            var loose = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            _copy.GetComponentInChildren<MeshRenderer>().sharedMaterial = loose;
            AssertFinds(ModelAudit.CheckMaterials(_copy), "built-in material");
            Object.DestroyImmediate(loose);
        }
    }
}
