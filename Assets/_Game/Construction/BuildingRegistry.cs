using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// The list of buildings standing in the mine (STEP 090, developer decision: the card's fixed values and each building's current
    /// state are kept apart). The only place that adds or removes buildings or changes their position, facing or level; the cards are never
    /// changed. Saved as "construction.buildings" (id, card id, cell, facing, level, storage). A new game goes back to the list
    /// remembered by <see cref="RememberAsNewGame"/> (the scene's starting buildings). Overlaps and the grid are checked from STEP 091–093.
    /// (설치된 건물 목록: 추가·조회·저장·새 게임 복원. 카드 값은 바꾸지 않음)
    /// </summary>
    public sealed class BuildingRegistry : ISaveable
    {
        /// <summary>Cells farther than this from world 0, 0 are refused (the mine is far smaller).</summary>
        public const int MaxCellDistance = 10_000;

        private readonly Func<string, BuildingDefinition> _findCard;
        private readonly List<BuildingState> _buildings = new List<BuildingState>();
        private readonly Dictionary<GameId, BuildingState> _byId = new Dictionary<GameId, BuildingState>();
        private BuildingSaveData _newGame = new BuildingSaveData();

        /// <param name="findCard">Finds a building card by its definition id (null when unknown) — used when loading.</param>
        public BuildingRegistry(Func<string, BuildingDefinition> findCard)
        {
            _findCard = findCard ?? throw new ArgumentNullException(nameof(findCard));
        }

        public string SaveKey => "construction.buildings";

        public int SaveDataVersion => 1;

        public int Count => _buildings.Count;

        /// <summary>The buildings in the order they were added.</summary>
        public IReadOnlyList<BuildingState> Buildings => _buildings;

        /// <summary>The card of every building (one entry per building — for the daily building costs).</summary>
        public IEnumerable<BuildingDefinition> Cards
        {
            get
            {
                foreach (BuildingState building in _buildings)
                {
                    yield return building.Card;
                }
            }
        }

        public bool TryGet(GameId id, out BuildingState building) => _byId.TryGetValue(id, out building);

        /// <summary>The building covering <paramref name="cell"/>, or null.</summary>
        public BuildingState FindAt(Vector2Int cell)
        {
            foreach (BuildingState building in _buildings)
            {
                if (building.Covers(cell))
                {
                    return building;
                }
            }
            return null;
        }

        /// <summary>What <see cref="TryAdd"/> would answer, without changing anything.</summary>
        public BuildingResult CheckAdd(GameId id, BuildingDefinition card, Vector2Int cell, BuildingRotation rotation, int upgradeLevel = 0)
        {
            if (!id.IsValid || id.Kind != EntityKind.Building)
            {
                return BuildingResult.InvalidId;
            }
            if (_byId.ContainsKey(id))
            {
                return BuildingResult.DuplicateId;
            }
            if (card == null || card.Validate().Count > 0)
            {
                return BuildingResult.UnknownCard;
            }
            if (rotation < BuildingRotation.Deg0 || rotation > BuildingRotation.Deg270)
            {
                return BuildingResult.InvalidRotation;
            }
            if (upgradeLevel < 0 || upgradeLevel > card.MaxUpgradeLevel)
            {
                return BuildingResult.InvalidLevel;
            }
            if (Math.Abs(cell.x) > MaxCellDistance || Math.Abs(cell.y) > MaxCellDistance)
            {
                return BuildingResult.InvalidCell;
            }
            return BuildingResult.Success;
        }

        /// <summary>Adds a building (level 0 unless given). Refused requests change nothing.</summary>
        public BuildingResult TryAdd(GameId id, BuildingDefinition card, Vector2Int cell, BuildingRotation rotation, GameId storageId,
            out BuildingState building, int upgradeLevel = 0)
        {
            building = null;
            BuildingResult check = CheckAdd(id, card, cell, rotation, upgradeLevel);
            if (check != BuildingResult.Success)
            {
                return check;
            }
            building = new BuildingState(id, card, cell, rotation, upgradeLevel, storageId);
            _buildings.Add(building);
            _byId[id] = building;
            return BuildingResult.Success;
        }

        /// <summary>Takes a building off the list (STEP 096 demolish). NotFound when there is no such building.</summary>
        public BuildingResult TryRemove(GameId id)
        {
            if (!_byId.TryGetValue(id, out BuildingState building))
            {
                return BuildingResult.NotFound;
            }
            _byId.Remove(id);
            _buildings.Remove(building);
            return BuildingResult.Success;
        }

        /// <summary>
        /// Puts a building somewhere else (STEP 096 move): its lower-left cell and facing. The grid and the rules are checked by the
        /// caller (<see cref="BuildingChanges"/>). Refused requests change nothing.
        /// </summary>
        public BuildingResult TryMove(GameId id, Vector2Int cell, BuildingRotation rotation)
        {
            if (!_byId.TryGetValue(id, out BuildingState building))
            {
                return BuildingResult.NotFound;
            }
            if (rotation < BuildingRotation.Deg0 || rotation > BuildingRotation.Deg270)
            {
                return BuildingResult.InvalidRotation;
            }
            if (Math.Abs(cell.x) > MaxCellDistance || Math.Abs(cell.y) > MaxCellDistance)
            {
                return BuildingResult.InvalidCell;
            }
            building.Cell = cell;
            building.Rotation = rotation;
            return BuildingResult.Success;
        }

        /// <summary>Sets a building's upgrade level, 0..its card's max (STEP 097 upgrades). Refused requests change nothing.</summary>
        public BuildingResult TrySetLevel(GameId id, int level)
        {
            if (!_byId.TryGetValue(id, out BuildingState building))
            {
                return BuildingResult.NotFound;
            }
            if (level < 0 || level > building.Card.MaxUpgradeLevel)
            {
                return BuildingResult.InvalidLevel;
            }
            building.UpgradeLevel = level;
            return BuildingResult.Success;
        }

        /// <summary>
        /// True for a building the mine starts with (on the new-game list, STEP 096, developer decision: only buildings built in the game
        /// may be moved or demolished).
        /// </summary>
        public bool IsStarting(GameId id)
        {
            if (id.Kind != EntityKind.Building)
            {
                return false;
            }
            foreach (BuildingSaveEntry entry in _newGame.buildings)
            {
                if (entry != null && entry.id == id.Value)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The current list becomes what a new game starts with (called once the scene's buildings are added).</summary>
        public void RememberAsNewGame() => _newGame = CaptureState();

        // ---------- Saving (ISaveable) ----------

        public BuildingSaveData CaptureState()
        {
            var data = new BuildingSaveData();
            foreach (BuildingState b in _buildings)
            {
                data.buildings.Add(new BuildingSaveEntry
                {
                    id = b.Id.Value,
                    card = b.Card.DefinitionId,
                    cellX = b.Cell.x,
                    cellZ = b.Cell.y,
                    rotation = (int)b.Rotation,
                    upgradeLevel = b.UpgradeLevel,
                    storageId = b.StorageId.IsValid ? b.StorageId.Value : 0,
                });
            }
            return data;
        }

        public string CaptureJson() => JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error)
        {
            if (version != SaveDataVersion)
            {
                error = "Unknown building list version " + version + ".";
                return false;
            }
            BuildingSaveData data;
            try
            {
                data = JsonUtility.FromJson<BuildingSaveData>(json);
            }
            catch (Exception e)
            {
                error = "Building list is not readable: " + e.Message;
                return false;
            }
            return TryValidate(data, out error);
        }

        public bool TryValidate(BuildingSaveData data, out string error)
        {
            if (data == null || data.buildings == null)
            {
                error = "Building list is missing.";
                return false;
            }
            var check = new BuildingRegistry(_findCard);
            foreach (BuildingSaveEntry entry in data.buildings)
            {
                if (entry == null)
                {
                    error = "A building entry is empty.";
                    return false;
                }
                BuildingResult result = check.TryAddEntry(entry, out _);
                if (result != BuildingResult.Success)
                {
                    error = "Building " + entry.id + " (" + entry.card + "): " + result + ".";
                    return false;
                }
            }
            error = null;
            return true;
        }

        public void RestoreJson(string json, int version) => Restore(JsonUtility.FromJson<BuildingSaveData>(json));

        /// <summary>Replaces the list with saved data that passed <see cref="TryValidate"/>.</summary>
        public void Restore(BuildingSaveData data)
        {
            if (!TryValidate(data, out string error))
            {
                throw new InvalidOperationException("Cannot restore the building list: " + error);
            }
            Clear();
            foreach (BuildingSaveEntry entry in data.buildings)
            {
                TryAddEntry(entry, out _);
            }
        }

        /// <summary>
        /// Finds the storage a building with this card owns in a new game (set by the construction system: a new-game inventory makes
        /// its storages again with new ids). Empty = keep the remembered storage ids.
        /// </summary>
        public Func<BuildingDefinition, GameId> NewGameStorage { get; set; }

        public void ResetToNewGame()
        {
            Restore(_newGame);
            if (NewGameStorage == null)
            {
                return;
            }
            foreach (BuildingState building in _buildings)
            {
                if (building.Card.StoredResources.Count > 0)
                {
                    building.StorageId = NewGameStorage(building.Card);
                }
            }
        }

        private void Clear()
        {
            _buildings.Clear();
            _byId.Clear();
        }

        private BuildingResult TryAddEntry(BuildingSaveEntry entry, out BuildingState building)
        {
            building = null;
            BuildingDefinition card = string.IsNullOrEmpty(entry.card) ? null : _findCard(entry.card);
            if (card == null)
            {
                return BuildingResult.UnknownCard;
            }
            if (entry.storageId < 0)
            {
                return BuildingResult.InvalidId;
            }
            GameId storage = entry.storageId > 0 ? new GameId(EntityKind.Storage, entry.storageId) : GameId.None;
            return TryAdd(new GameId(EntityKind.Building, entry.id), card, new Vector2Int(entry.cellX, entry.cellZ),
                (BuildingRotation)entry.rotation, storage, out building, entry.upgradeLevel);
        }
    }
}
