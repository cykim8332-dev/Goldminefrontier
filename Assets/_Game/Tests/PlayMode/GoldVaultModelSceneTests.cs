using System.Collections;
using System.Linq;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 113: the gold vault shows its real model while taps, the walkable map and the building list still use the plain box under it;
    /// the door opens when a thief broke it and closes after the repair; a newly built vault looks the same with its door shut; and any
    /// other shape can take the model's place without touching the game.
    /// (금 창고 실제 모델: 기능은 그대로, 문 열림·닫힘, 새로 지은 창고, 모델을 바꿔 끼워도 게임 유지)
    /// </summary>
    public class GoldVaultModelSceneTests
    {
        private static readonly Vector2Int SouthWest = new Vector2Int(-13, -13);

        private GameObject _vault;
        private RaidTarget _target;
        private VaultDoorView _door;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _vault = GameObject.Find("TestMine/Buildings/GoldVault");
            _target = _vault.GetComponent<RaidTarget>();
            _door = _vault.GetComponentInChildren<VaultDoorView>();
            Assert.IsNotNull(_door, "the vault shows its model");
            EconomySystem.Current.Wallet.ResetToNewGame();
        }

        [TearDown]
        public void PutTheMineBack()
        {
            ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            ConstructionSystem.Current?.RebuildGrid();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            GameTimeSystem.Current?.Resume();
        }

        private static long Gold =>
            InventorySystem.Current.Inventory.GetAmount(InventorySystem.Current.FindStorageFor(ResourceType.Gold), ResourceType.Gold);

        private static Renderer[] Shown(GameObject building) =>
            building.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();

        private IEnumerator WaitForDoor(float angle)
        {
            float end = Time.realtimeSinceStartup + 5f;
            while (Mathf.Abs(_door.Angle - angle) > 0.01f && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            Assert.AreEqual(angle, _door.Angle, 0.01f);
        }

        [Test]
        public void OnlyTheModelShows_InsideItsCells_AndOnlyTheBoxIsTouched()
        {
            Renderer[] shown = Shown(_vault);
            Assert.IsNotEmpty(shown);
            Assert.IsTrue(shown.All(r => r.transform.IsChildOf(_door.transform)), "the placeholder box is hidden");
            Bounds look = shown[0].bounds;
            foreach (Renderer r in shown)
            {
                look.Encapsulate(r.bounds);
            }
            Collider[] colliders = _vault.GetComponentsInChildren<Collider>();
            Assert.AreEqual(1, colliders.Length, "the model brings no collider");
            Bounds box = colliders[0].bounds;
            Assert.AreEqual(WorldScale.CellsToMeters(2), box.size.x, 0.001f);
            Assert.AreEqual(WorldScale.CellsToMeters(2), box.size.z, 0.001f);
            box.Expand(0.02f);
            Assert.IsTrue(box.Contains(look.min) && box.Contains(look.max), "model " + look + " inside " + box);
        }

        [Test]
        public void Door_IsAtTheBuildingsEntrance_WhereThievesStand_OnTheSideTheCameraSees()
        {
            PlacedBuilding placed = _vault.GetComponent<PlacedBuilding>();
            Assert.AreEqual(BuildingRotation.Deg0, placed.Rotation);
            Assert.AreEqual(-1, placed.Card.EntranceCell.y, "the card's entrance is on the -Z side");
            Vector3 center = _vault.transform.position;
            Assert.Less(_door.Hinge.position.z, center.z - 1.5f, "door on the entrance side");
            Assert.Less(_target.Entrance.z, center.z - 2f, "thieves come to the door");
            Assert.Greater(Camera.main.transform.forward.z, 0.1f, "the start view looks at that side");
        }

        [UnityTest]
        public IEnumerator BrokenDoor_Opens_RepairCloses_EvenWhilePaused()
        {
            Assert.AreEqual(0f, _door.Angle);
            _target.BreakDoor();
            yield return null;
            Assert.Less(_door.Angle, _door.OpenAngle, "it swings, it does not jump");
            yield return WaitForDoor(_door.OpenAngle);
            Assert.AreEqual(_door.OpenAngle, Quaternion.Angle(Quaternion.identity, _door.Hinge.localRotation), 0.1f);

            GameTimeSystem.Current.Pause();
            Assert.AreEqual(VaultRepairResult.Success, _target.TryRepair(RaidRules.Default));
            yield return WaitForDoor(0f);
        }

        [UnityTest]
        public IEnumerator NewVault_LooksTheSame_AndItsDoorIsShut_EvenIfTheFirstIsBroken()
        {
            _target.BreakDoor();
            yield return WaitForDoor(_door.OpenAngle);
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildResult result = construction.TryBuild(construction.Cards["building.gold_vault_basic"], SouthWest, BuildingRotation.Deg90,
                out GameId id, out PlacementCheck check);
            Assert.AreEqual(BuildResult.Success, result, check.ToString());
            yield return null;
            GameObject built = construction.FindPlaced(id).gameObject;
            Assert.AreEqual(Shown(_vault).Length, Shown(built).Length, "same look");
            Assert.IsNotNull(built.GetComponentInChildren<LODGroup>());
            Assert.IsNull(built.GetComponent<RaidTarget>());
            var door = built.GetComponentInChildren<VaultDoorView>();
            Assert.IsNotNull(door, "parts of the look stay on the copy");
            Assert.AreEqual(0f, door.Angle);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, door.Hinge.localRotation), 0.01f, "a new door is shut");
        }

        [UnityTest]
        public IEnumerator AnotherShapeInPlaceOfTheModel_ChangesNothingInTheGame()
        {
            SelectionController selection = Object.FindAnyObjectByType<SelectionController>();
            GoldVaultPanel panel = Object.FindAnyObjectByType<GoldVaultPanel>();
            long gold = Gold;
            GameId id = _vault.GetComponent<PlacedBuilding>().Id;

            Object.Destroy(_door.gameObject);
            GameObject other = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(other.GetComponent<Collider>());
            other.transform.SetParent(_vault.transform, false);
            yield return null;

            selection.SetSelection(_vault.GetComponent<SelectableObject>());
            yield return null;
            Assert.IsTrue(panel.IsOpen, "its window opens");
            Assert.AreEqual(id, _vault.GetComponent<PlacedBuilding>().Id);
            Assert.AreEqual(gold, Gold);
            _target.BreakDoor();
            yield return null;
            Assert.AreEqual(VaultRepairResult.Success, _target.TryRepair(RaidRules.Default));
            Assert.IsFalse(_target.DoorBroken);
        }
    }
}
