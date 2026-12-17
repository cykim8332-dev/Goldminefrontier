using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// The construction system (STEP 090). Put it on a child of GameBootstrap; it starts after the domains (InitOrder Construction).
    /// Keeps the <see cref="Buildings"/> list: at start every <see cref="PlacedBuilding"/> in the scene is added (in name order, so ids
    /// are the same every run) with a new Building id, linked to its inventory storage (the starting storage built from the same card)
    /// and remembered as the new-game list. From then on the daily building costs are the cards of the buildings on this list
    /// (developer decision: gold plant $15 and guard post $5 join the $45 of the storages and the crusher). Grid, preview, building (094),
    /// moving and demolishing (096) and upgrades follow in STEP 091–097.
    /// (건설 시스템: 장면의 건물을 목록에 등록·ID 발급·저장소 연결, 시설 운영비를 목록 기준으로)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConstructionSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Construction";

        [Tooltip("Every building card the game knows (for loading saves and, later, the build menu). Cards of placed buildings are added by themselves.")]
        [SerializeField] private List<BuildingDefinition> _cards = new List<BuildingDefinition>();

        [Header("Build grid (STEP 091)")]
        [Tooltip("Side of the square mine inside the boundary, metres (60 = 30 × 30 cells).")]
        [Min(2f)] [SerializeField] private float _mapSizeMeters = 60f;

        [Tooltip("The test space ground area (its cells are taken). Empty = none.")]
        [SerializeField] private Renderer _testSpace;

        [Tooltip("Room kept around a vein's work spots and ore drop point, metres (square).")]
        [Min(0.5f)] [SerializeField] private float _workSpotSize = 2f;

        [Tooltip("Room kept for an excavator at a vein's excavator spot, metres (square).")]
        [Min(1f)] [SerializeField] private float _excavatorSpotSize = 5f;

        [Tooltip("Room kept for a machine at a parking spot: width x length, metres.")]
        [SerializeField] private Vector2 _parkingSize = new Vector2(3f, 7f);

        private readonly Dictionary<string, BuildingDefinition> _cardsById = new Dictionary<string, BuildingDefinition>();
        private readonly List<PlacedBuilding> _placed = new List<PlacedBuilding>();
        private readonly List<BuildingDefinition> _cardList = new List<BuildingDefinition>();
        private bool _hadTestSpace;
        private string _testSpaceName = "TestSpace";

        /// <summary>The running construction system, or null before start / after shutdown.</summary>
        public static ConstructionSystem Current { get; private set; }

        /// <summary>The buildings in the mine (null before start).</summary>
        public BuildingRegistry Buildings { get; private set; }

        /// <summary>The hidden build grid with what takes up each cell (STEP 091; null before start).</summary>
        public BuildGrid Grid { get; private set; }

        /// <summary>
        /// The one placement check (STEP 093): may this card be placed with its lower-left cell at <paramref name="origin"/> facing
        /// <paramref name="rotation"/> now? Every rule of <see cref="PlacementRules.Check"/> against the grid, the buildings and the money.
        /// The building preview shows it and building (STEP 094) must pass it. Changes nothing.
        /// </summary>
        public PlacementCheck CheckPlacement(BuildingDefinition card, Vector2Int origin, BuildingRotation rotation)
        {
            if (Grid == null || Buildings == null || card == null)
            {
                return new PlacementCheck(PlacementResult.NotReady);
            }
            long balance = EconomySystem.Current != null && EconomySystem.Current.Wallet != null ? EconomySystem.Current.Wallet.Balance : 0;
            return PlacementRules.Check(Grid, Buildings.Buildings, card, origin, rotation, balance, IsOccupied);
        }

        /// <summary>How high above the ground a miner or machine is looked for on building cells, metres.</summary>
        public const float OccupiedCheckHeight = 6f;

        /// <summary>
        /// True when a miner or a machine stands on any of these cells (STEP 095, developer decision: nobody may be built over).
        /// Looks for their colliders over the cells' rectangle (their object carries a <see cref="SelectableObject"/> with a Worker or
        /// Equipment id).
        /// </summary>
        public bool IsOccupied(IReadOnlyList<Vector2Int> cells)
        {
            if (cells == null || cells.Count == 0)
            {
                return false;
            }
            Vector2Int min = cells[0];
            Vector2Int max = cells[0];
            foreach (Vector2Int c in cells)
            {
                min = Vector2Int.Min(min, c);
                max = Vector2Int.Max(max, c);
            }
            Vector2Int size = max - min + Vector2Int.one;
            Vector2 center = BuildingFootprint.CenterOf(min, size);
            var half = new Vector3(WorldScale.CellsToMeters(size.x) / 2f - 0.05f, OccupiedCheckHeight / 2f, WorldScale.CellsToMeters(size.y) / 2f - 0.05f);
            Physics.SyncTransforms();
            foreach (Collider hit in Physics.OverlapBox(new Vector3(center.x, OccupiedCheckHeight / 2f, center.y), half, Quaternion.identity,
                ~0, QueryTriggerInteraction.Ignore))
            {
                SelectableObject who = hit.GetComponentInParent<SelectableObject>();
                if (who != null && (who.Id.Kind == EntityKind.Worker || who.Id.Kind == EntityKind.Equipment))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Where miners and machines go to reach a building (STEP 095): the middle of the cell in front of its entrance, on the ground.
        /// </summary>
        public static Vector3 AccessPointOf(BuildingState building) => BuildGrid.CellCenter(building.EntranceCell);

        /// <summary>
        /// Buildings whose entrance has no way to the truck road (STEP 095; empty when every building can be reached). Checked after
        /// every build; each one found is logged as a warning and sent as a <see cref="BuildingAccessLostEvent"/>.
        /// </summary>
        public List<BuildingState> FindCutOff()
        {
            return Grid == null || Buildings == null ? new List<BuildingState>() : RoadAccess.CutOff(Grid, Buildings.Buildings);
        }

        // After a build, move or demolish: the walkable map must change, and every building is checked for a way to the road.
        private void OnBuilt(BuildingBuiltEvent e) => AfterChange("built " + e.DisplayName + " " + e.BuildingId);

        private void OnMoved(BuildingMovedEvent e) => AfterChange("moved " + e.DisplayName + " " + e.BuildingId);

        private void OnDemolished(BuildingDemolishedEvent e) => AfterChange("demolished " + e.DisplayName + " " + e.BuildingId);

        // STEP 109: a save was loaded (or a new game started) — the building objects follow the restored list.
        private void OnRestored(GameStateRestoredEvent e) => SyncObjects();

        /// <summary>
        /// Makes the building objects match the building list (STEP 109, after loading): objects of buildings no longer on the list go,
        /// buildings without an object get one (a copy of the look of a building of the same card, like building), objects standing
        /// elsewhere move; then the upgrade looks, the storages, the grid and the walkable map follow. Returns how many objects changed.
        /// </summary>
        public int SyncObjects()
        {
            if (Buildings == null)
            {
                return 0;
            }
            _placed.RemoveAll(p => p == null);
            RefreshStorages();
            int changed = 0;
            // new objects first: a copy needs a building of the same card to copy the look from
            foreach (BuildingState building in Buildings.Buildings)
            {
                PlacedBuilding placed = FindPlaced(building.Id);
                if (placed == null)
                {
                    if (SpawnBuilding(building))
                    {
                        changed++;
                    }
                }
                else if (placed.OriginCell != building.Cell || placed.Rotation != building.Rotation)
                {
                    PlaceObject(placed, building, placed.transform.position.y);
                    changed++;
                }
            }
            foreach (PlacedBuilding placed in _placed.ToArray())
            {
                if (placed != null && placed.Id.IsValid && !Buildings.TryGet(placed.Id, out _) && RemoveObject(placed.Id))
                {
                    changed++;
                }
            }
            ApplyAllLevels();
            RebuildGrid();
            AfterChange("loaded " + Buildings.Count + " buildings (" + changed + " objects changed)");
            GameLog.Info(LogCategory, "Building objects follow the loaded list: " + changed + " changed.", this);
            return changed;
        }

        private void AfterChange(string reason)
        {
            EventBus events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            events?.Publish(new WalkableAreaChangedEvent(reason));
            List<BuildingState> cutOff = FindCutOff();
            if (cutOff.Count == 0)
            {
                GameLog.Info(LogCategory, "All " + Buildings.Count + " buildings reach the road.", this);
                return;
            }
            foreach (BuildingState b in cutOff)
            {
                GameLog.Warning(LogCategory, b.Card.DisplayName + " " + b.Id + " has no way from its entrance " + b.EntranceCell + " to the road.", this);
                events?.Publish(new BuildingAccessLostEvent(b.Id, b.Card.DisplayName, b.EntranceCell));
            }
        }


        /// <summary>Building buildings (STEP 094; null before start or without a wallet).</summary>
        public BuildingConstruction Construction { get; private set; }

        /// <summary>
        /// Builds a building (STEP 094): the placement check again, pay, list, make its object, take its cells — or nothing at all.
        /// See <see cref="BuildingConstruction"/>.
        /// </summary>
        public BuildResult TryBuild(BuildingDefinition card, Vector2Int origin, BuildingRotation rotation, out GameId buildingId, out PlacementCheck check)
        {
            if (Construction == null)
            {
                buildingId = GameId.None;
                check = new PlacementCheck(PlacementResult.NotReady);
                return BuildResult.NotReady;
            }
            return Construction.TryBuild(card, origin, rotation, out buildingId, out check);
        }

        /// <summary>Moving and demolishing buildings (STEP 096; null before start or without a wallet).</summary>
        public BuildingChanges Changes { get; private set; }

        /// <summary>May this building be moved (STEP 096)? Only buildings built in the game. See <see cref="BuildingChanges.CanMove"/>.</summary>
        public BuildingChangeResult CanMove(GameId id) => Changes != null ? Changes.CanMove(id) : BuildingChangeResult.NotReady;

        /// <summary>May this building be demolished (STEP 096)? As <see cref="CanMove"/>, and nothing stored in it.</summary>
        public BuildingChangeResult CanDemolish(GameId id) => Changes != null ? Changes.CanDemolish(id) : BuildingChangeResult.NotReady;

        /// <summary>The placement check for moving a building there (its own cells free, no money rule). See <see cref="BuildingChanges.CheckMove"/>.</summary>
        public PlacementCheck CheckMove(GameId id, Vector2Int origin, BuildingRotation rotation) =>
            Changes != null ? Changes.CheckMove(id, origin, rotation) : new PlacementCheck(PlacementResult.NotReady);

        /// <summary>Moves a building for free (STEP 096) — or nothing at all. See <see cref="BuildingChanges"/>.</summary>
        public BuildingChangeResult TryMove(GameId id, Vector2Int origin, BuildingRotation rotation, out PlacementCheck check)
        {
            check = new PlacementCheck(PlacementResult.NotReady);
            return Changes != null ? Changes.TryMove(id, origin, rotation, out check) : BuildingChangeResult.NotReady;
        }

        /// <summary>Demolishes a building and pays back half its build cost (STEP 096) — or nothing at all.</summary>
        public BuildingChangeResult TryDemolish(GameId id, out long refund)
        {
            refund = 0;
            return Changes != null ? Changes.TryDemolish(id, out refund) : BuildingChangeResult.NotReady;
        }

        /// <summary>Upgrading buildings (STEP 097; null before start or without a wallet).</summary>
        public BuildingUpgrades Upgrades { get; private set; }

        /// <summary>May this building be upgraded now (STEP 097)? See <see cref="BuildingUpgrades.CanUpgrade"/>.</summary>
        public BuildingUpgradeResult CanUpgrade(GameId id) => Upgrades != null ? Upgrades.CanUpgrade(id) : BuildingUpgradeResult.NotReady;

        /// <summary>Upgrades a building one level (STEP 097) — or nothing at all. See <see cref="BuildingUpgrades"/>.</summary>
        public BuildingUpgradeResult TryUpgrade(GameId id, out long cost)
        {
            cost = 0;
            return Upgrades != null ? Upgrades.TryUpgrade(id, out cost) : BuildingUpgradeResult.NotReady;
        }

        /// <summary>
        /// Applies every building's upgrade level (STEP 097): storage capacities and the crusher's and gold plant's speed. Called at start,
        /// after a scene load, and by anything that put the list back (a new game, a loaded save). False when one could not be applied.
        /// </summary>
        public bool ApplyAllLevels()
        {
            if (Buildings == null)
            {
                return false;
            }
            bool ok = true;
            foreach (BuildingState b in Buildings.Buildings)
            {
                ok &= ApplyLevel(b);
            }
            return ok;
        }

        // STEP 097: a building's level → its storage capacity (each stored resource: the card's capacity + the level's bonus). Speed
        // needs nothing here: the crusher and the plant ask SpeedBonusOf each minute.
        private bool ApplyLevel(BuildingState building)
        {
            if (!building.StorageId.IsValid || building.Card.StoredResources.Count == 0)
            {
                return true;
            }
            Inventory stock = InventorySystem.Current != null ? InventorySystem.Current.Inventory : null;
            if (stock == null || !stock.HasStorage(building.StorageId))
            {
                return true; // nothing to change (a test without the inventory, a storage not made yet)
            }
            long capacity = building.Card.StorageCapacityAt(building.UpgradeLevel);
            foreach (ResourceType type in building.Card.StoredResources)
            {
                if (stock.Holds(building.StorageId, type) && !stock.TrySetCapacity(building.StorageId, type, capacity))
                {
                    GameLog.Warning(LogCategory, "Could not give " + building.Card.DisplayName + " room for " + capacity + " " + type + ".", this);
                    return false;
                }
            }
            return true;
        }

        // STEP 097: the extra work speed of the working (starting) building of this kind, %.
        private int SpeedBonusOf(BuildingCategory category)
        {
            if (Buildings == null)
            {
                return 0;
            }
            foreach (BuildingState b in Buildings.Buildings)
            {
                if (b.Card.Category == category && Buildings.IsStarting(b.Id))
                {
                    return b.Card.SpeedBonusAt(b.UpgradeLevel);
                }
            }
            return 0;
        }

        // STEP 097: the whole day's building cost, each building at its upgrade level.
        private long DailyBuildingCost()
        {
            long total = 0;
            if (Buildings != null)
            {
                foreach (BuildingState b in Buildings.Buildings)
                {
                    if (Money.TryAdd(total, b.Card.OperatingCostAt(b.UpgradeLevel), out long sum))
                    {
                        total = sum;
                    }
                }
            }
            return total;
        }

        /// <summary>The known building cards by definition id.</summary>
        public IReadOnlyDictionary<string, BuildingDefinition> Cards => _cardsById;

        /// <summary>The known building cards in the set order (the build menu's order, STEP 092).</summary>
        public IReadOnlyList<BuildingDefinition> CardList => _cardList;

        public string SystemName => "Construction";

        public int InitOrder => SystemInitOrder.Construction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("ConstructionSystem needs the running GameBootstrap (ids).");
            }
            _cardsById.Clear();
            _cardList.Clear();
            _placed.Clear();
            _placed.AddRange(FindObjectsByType<PlacedBuilding>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            _placed.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var errors = new List<string>();
            foreach (BuildingDefinition card in _cards)
            {
                AddCard(card, errors);
            }
            foreach (PlacedBuilding placed in _placed)
            {
                if (placed.Card == null)
                {
                    errors.Add("Placed building \"" + placed.name + "\" has no card.");
                    continue;
                }
                AddCard(placed.Card, errors);
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Building cards are invalid: " + string.Join(" ", errors));
            }

            Buildings = new BuildingRegistry(id => _cardsById.TryGetValue(id, out BuildingDefinition card) ? card : null);
            GameBootstrap.Instance?.Saves.Register(Buildings); // STEP 107: part of the save file
            IdGenerator ids = GameBootstrap.Instance.Ids;
            var names = new List<string>();
            foreach (PlacedBuilding placed in _placed)
            {
                GameId id = ids.Next(EntityKind.Building);
                BuildingResult result = Buildings.TryAdd(id, placed.Card, placed.OriginCell, placed.Rotation, FindStorageOf(placed.Card),
                    out BuildingState building);
                if (result != BuildingResult.Success)
                {
                    throw new InvalidOperationException("Cannot add placed building \"" + placed.name + "\": " + result + ".");
                }
                placed.SetId(id);
                names.Add(building.Card.DisplayName + " " + id + " at " + building.Cell);
            }
            Buildings.RememberAsNewGame();
            Buildings.NewGameStorage = FindStorageOf;

            // The daily building costs now come from this list (it includes buildings without a storage).
            BuildingCostSource costs = InventorySystem.Current != null ? InventorySystem.Current.BuildingCosts : null;
            if (costs != null)
            {
                costs.Buildings = () => Buildings.Cards;
                costs.DailyCost = DailyBuildingCost; // STEP 097: each building at its upgrade level
            }
            Current = this;
            GameLog.Info(LogCategory, Buildings.Count + " buildings registered (" + string.Join(", ", names) + "); building costs $"
                + (costs != null ? costs.CostPerDay : 0) + " a day.", this);
            Grid = BuildGrid.Centered(_mapSizeMeters);
            RebuildGrid();
            GameLog.Info(LogCategory, "Build grid " + Grid.Size.x + "x" + Grid.Size.y + " cells (" + Grid.MinCell + " to " + Grid.MaxCell + "): "
                + DescribeGrid() + ".", this);
            Wallet wallet = EconomySystem.Current != null ? EconomySystem.Current.Wallet : null;
            Construction = wallet != null
                ? new BuildingConstruction(CheckPlacement, wallet, Buildings, Grid, EconomySystem.Current.NewTransactionId,
                    () => ids.Next(EntityKind.Building), SpawnBuilding, GameBootstrap.Instance.Events)
                : null;
            Upgrades = wallet != null
                ? new BuildingUpgrades(Buildings, wallet, EconomySystem.Current.NewTransactionId, ApplyLevel, GameBootstrap.Instance.Events)
                : null;
            ProcessingSystem processing = ProcessingSystem.Current;
            if (processing != null && processing.Crusher != null)
            {
                processing.Crusher.SpeedBonus = () => SpeedBonusOf(BuildingCategory.Crusher);
            }
            if (processing != null && processing.GoldPlant != null)
            {
                processing.GoldPlant.SpeedBonus = () => SpeedBonusOf(BuildingCategory.GoldProcessing);
            }
            ApplyAllLevels();
            Changes = wallet != null
                ? new BuildingChanges(Buildings, Grid, wallet, EconomySystem.Current.NewTransactionId, IsOccupied, HasStock,
                    MoveObject, RemoveObject, GameBootstrap.Instance.Events)
                : null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            GameBootstrap.Instance.Events.Unsubscribe<BuildingBuiltEvent>(OnBuilt);
            GameBootstrap.Instance.Events.Subscribe<BuildingBuiltEvent>(OnBuilt);
            GameBootstrap.Instance.Events.Unsubscribe<BuildingMovedEvent>(OnMoved);
            GameBootstrap.Instance.Events.Subscribe<BuildingMovedEvent>(OnMoved);
            GameBootstrap.Instance.Events.Unsubscribe<BuildingDemolishedEvent>(OnDemolished);
            GameBootstrap.Instance.Events.Subscribe<BuildingDemolishedEvent>(OnDemolished);
            GameBootstrap.Instance.Events.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            GameBootstrap.Instance.Events.Subscribe<GameStateRestoredEvent>(OnRestored);
        }

        public void Shutdown()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameBootstrap.Instance?.Events?.Unsubscribe<BuildingBuiltEvent>(OnBuilt);
            GameBootstrap.Instance?.Events?.Unsubscribe<BuildingMovedEvent>(OnMoved);
            GameBootstrap.Instance?.Events?.Unsubscribe<BuildingDemolishedEvent>(OnDemolished);
            GameBootstrap.Instance?.Events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            BuildingCostSource costs = InventorySystem.Current != null ? InventorySystem.Current.BuildingCosts : null;
            if (costs != null)
            {
                costs.Buildings = null; // back to the starting storages' cards
                costs.DailyCost = null;
            }
            ProcessingSystem processing = ProcessingSystem.Current;
            if (processing != null && processing.Crusher != null)
            {
                processing.Crusher.SpeedBonus = null;
            }
            if (processing != null && processing.GoldPlant != null)
            {
                processing.GoldPlant.SpeedBonus = null;
            }
            Upgrades = null;
            if (Current == this)
            {
                Current = null;
            }
            Construction = null;
            Changes = null;
            Buildings = null;
            Grid = null;
            _placed.Clear();
        }

        /// <summary>
        /// Marks again what takes up the grid (STEP 091, developer decision: everything in the mine, with its kind), first come first kept:
        /// buildings (from the list) → vein rocks → vein work room (miner spots, ore drop point, excavator spot) → loading / unloading
        /// spots → parking spots → the truck road (4 m along the route) → the test space.
        /// </summary>
        public void RebuildGrid()
        {
            if (Grid == null)
            {
                return;
            }
            Grid.Clear();
            if (Buildings != null)
            {
                foreach (BuildingState b in Buildings.Buildings)
                {
                    Grid.Mark(BuildGrid.FootprintCells(b.Cell, b.Card.FootprintCells, b.Rotation), CellUse.Building, b.Id);
                }
            }
            var veins = new List<OreVeinView>(FindObjectsByType<OreVeinView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            veins.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (OreVeinView vein in veins)
            {
                Transform rock = vein.transform.Find("Rock");
                Renderer body = rock != null ? rock.GetComponent<Renderer>() : null;
                if (body != null)
                {
                    Bounds bounds = body.bounds;
                    Grid.MarkRectangle(Flat(bounds.center), new Vector2(bounds.size.x, bounds.size.z), 0f, CellUse.Vein, VeinIdOf(vein));
                }
            }
            foreach (OreVeinView vein in veins)
            {
                GameId owner = VeinIdOf(vein);
                var square = new Vector2(_workSpotSize, _workSpotSize);
                foreach (Transform spot in vein.WorkSpots)
                {
                    Grid.MarkRectangle(Flat(spot.position), square, 0f, CellUse.VeinWork, owner);
                }
                if (vein.OreDropPoint != null)
                {
                    Grid.MarkRectangle(Flat(vein.OreDropPoint.position), square, 0f, CellUse.VeinWork, owner);
                }
                if (vein.EquipmentSpot != null)
                {
                    Grid.MarkRectangle(Flat(vein.EquipmentSpot.position), new Vector2(_excavatorSpotSize, _excavatorSpotSize), 0f, CellUse.VeinWork, owner);
                }
            }
            foreach (TransportSpot spot in FindObjectsByType<TransportSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Grid.MarkRectangle(Flat(spot.transform.position), spot.MarkSize, spot.transform.eulerAngles.y, CellUse.TransportSpot, GameId.None);
            }
            EquipmentPurchase purchase = VehicleSystem.Current != null ? VehicleSystem.Current.Purchase : null;
            if (purchase != null)
            {
                foreach (ParkingSpot parking in purchase.Spots)
                {
                    Grid.MarkRectangle(new Vector2(parking.X, parking.Z), _parkingSize, parking.Heading, CellUse.Parking, GameId.None);
                }
            }
            TruckRoute route = FindAnyObjectByType<TruckRoute>();
            if (route != null)
            {
                for (int i = 0; i + 1 < route.Count; i++)
                {
                    Vector2 a = Flat(route.PointAt(i));
                    Vector2 b = Flat(route.PointAt(i + 1));
                    Vector2 along = b - a;
                    if (along.magnitude < 0.01f)
                    {
                        continue;
                    }
                    float yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg; // as the road piece: its length runs along the leg
                    Grid.MarkRectangle((a + b) / 2f, new Vector2(TruckRoute.RoadWidth, along.magnitude + TruckRoute.RoadWidth), yaw, CellUse.Road, GameId.None);
                }
            }
            if (_testSpace == null && _hadTestSpace)
            {
                // The scene was loaded again: the set object is gone with the old scene, so take the new one with the same name.
                GameObject again = GameObject.Find(_testSpaceName);
                _testSpace = again != null ? again.GetComponent<Renderer>() : null;
            }
            if (_testSpace != null)
            {
                _hadTestSpace = true;
                _testSpaceName = _testSpace.name;
                Bounds space = _testSpace.bounds;
                Grid.MarkRectangle(Flat(space.center), new Vector2(space.size.x, space.size.z), 0f, CellUse.TestSpace, GameId.None);
            }
        }

        /// <summary>The vein id of a vein object, looked up by its site (its own id is only set in its Start, after the grid).</summary>
        private static GameId VeinIdOf(OreVeinView vein)
        {
            MiningSystem mining = MiningSystem.Current;
            return mining != null && mining.Veins != null ? mining.Veins.FindBySite(vein.SiteKey) : GameId.None;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Grid != null)
            {
                RebuildGrid(); // the persistent system sees the new scene's veins, spots, road and test space
            }
            ApplyAllLevels();
        }

        /// <summary>Cells per kind, e.g. "building 54, vein 30, …, free 600".</summary>
        public string DescribeGrid()
        {
            if (Grid == null)
            {
                return "no grid";
            }
            var parts = new List<string>();
            foreach (CellUse use in (CellUse[])Enum.GetValues(typeof(CellUse)))
            {
                if (use != CellUse.OutOfBounds)
                {
                    parts.Add(use + " " + Grid.CountOf(use));
                }
            }
            return string.Join(", ", parts);
        }

        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>The placed building object of a building id, or null.</summary>
        public PlacedBuilding FindPlaced(GameId id)
        {
            foreach (PlacedBuilding placed in _placed)
            {
                if (placed != null && placed.Id == id)
                {
                    return placed;
                }
            }
            return null;
        }

        /// <summary>
        /// Links a placed building object that appeared after start (the scene loaded again) to the building on the list with the same
        /// card, cell and facing. False when there is none (it stays without an id and a warning is logged).
        /// </summary>
        internal bool Bind(PlacedBuilding placed)
        {
            if (Buildings == null || placed == null || placed.Card == null)
            {
                return false;
            }
            _placed.RemoveAll(p => p == null);
            RefreshStorages();
            Vector2Int cell = placed.OriginCell;
            foreach (BuildingState building in Buildings.Buildings)
            {
                if (building.Card == placed.Card && building.Cell == cell && building.Rotation == placed.Rotation && FindPlaced(building.Id) == null)
                {
                    placed.SetId(building.Id);
                    _placed.Add(placed);
                    return true;
                }
            }
            GameLog.Warning(LogCategory, "Placed building \"" + placed.name + "\" is not on the building list (" + placed.Card.DisplayName
                + " at " + cell + ").", placed);
            return false;
        }

        internal void Unbind(PlacedBuilding placed) => _placed.Remove(placed);

        /// <summary>
        /// Links again every storing building whose storage is gone from the inventory (the inventory started a new game and made its
        /// storages with new ids) to the storage built from its card.
        /// </summary>
        public void RefreshStorages()
        {
            Inventory stock = InventorySystem.Current != null ? InventorySystem.Current.Inventory : null;
            if (Buildings == null || stock == null)
            {
                return;
            }
            foreach (BuildingState building in Buildings.Buildings)
            {
                if (building.Card.StoredResources.Count > 0 && building.StorageId.IsValid && !stock.HasStorage(building.StorageId))
                {
                    building.StorageId = FindStorageOf(building.Card);
                }
            }
        }

        private void AddCard(BuildingDefinition card, List<string> errors)
        {
            if (card == null)
            {
                errors.Add("A building card entry is empty.");
                return;
            }
            if (_cardsById.TryGetValue(card.DefinitionId, out BuildingDefinition known))
            {
                if (known != card)
                {
                    errors.Add("Two building cards use the id \"" + card.DefinitionId + "\".");
                }
                return;
            }
            foreach (string error in card.Validate())
            {
                errors.Add(card.name + ": " + error);
            }
            _cardsById[card.DefinitionId] = card;
            _cardList.Add(card);
        }

        /// <summary>
        /// Makes the object of a newly built building (STEP 094, developer decision: a copy of the look of a building of the same card in
        /// the mine). The copy keeps its look, colliders and selection; the working parts of the original (its crusher, plant, … views) are
        /// left off — new buildings start working in STEP 095–097. False when no building of this card stands in the mine.
        /// </summary>
        private bool SpawnBuilding(BuildingState building)
        {
            _placed.RemoveAll(p => p == null);
            PlacedBuilding template = null;
            foreach (PlacedBuilding placed in _placed)
            {
                if (placed.Card == building.Card)
                {
                    template = placed;
                    break;
                }
            }
            if (template == null)
            {
                GameLog.Warning(LogCategory, "No " + building.Card.DisplayName + " in the mine to copy the look from.", this);
                return false;
            }
            // Copied under an inactive holder so no part of the copy wakes up before the working parts are taken off.
            var holder = new GameObject("BuildHolder");
            holder.SetActive(false);
            GameObject copy = Instantiate(template.gameObject, holder.transform);
            var removed = new List<string>();
            foreach (MonoBehaviour part in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (part is PlacedBuilding || part is SelectableObject || part is IBuildingLook)
                {
                    continue;
                }
                string space = part.GetType().Namespace ?? string.Empty;
                if (space.StartsWith("GoldMineFrontier", StringComparison.Ordinal))
                {
                    removed.Add(part.GetType().Name);
                    DestroyImmediate(part);
                }
            }
            copy.name = template.name + "_" + building.Id;
            copy.transform.SetParent(template.transform.parent, false);
            copy.transform.localScale = template.transform.localScale;
            Destroy(holder);
            PlacedBuilding placedCopy = copy.GetComponent<PlacedBuilding>();
            placedCopy.SetId(building.Id);
            _placed.Add(placedCopy);
            PlaceObject(placedCopy, building, template.transform.position.y);
            GameLog.Info(LogCategory, "Placed " + copy.name + (removed.Count > 0 ? " (left off: " + string.Join(", ", removed) + ")" : "") + ".", copy);
            return true;
        }

        // Puts a building object where the list says: the middle of its cells, turned, at the given height.
        private bool PlaceObject(PlacedBuilding placed, BuildingState building, float height)
        {
            Vector2Int size = BuildingFootprint.Size(building.Card.FootprintCells, building.Rotation);
            Vector2 center = BuildingFootprint.CenterOf(building.Cell, size);
            placed.transform.SetPositionAndRotation(new Vector3(center.x, height, center.y),
                Quaternion.Euler(0f, BuildingFootprint.ToDegrees(building.Rotation), 0f));
            if (placed.OriginCell != building.Cell || placed.Rotation != building.Rotation)
            {
                GameLog.Warning(LogCategory, placed.name + " stands at " + placed.OriginCell + " " + placed.Rotation + " but is listed at "
                    + building.Cell + " " + building.Rotation + ".", placed);
                return false;
            }
            return true;
        }

        // STEP 096: the object of a moved building follows the list.
        private bool MoveObject(BuildingState building)
        {
            PlacedBuilding placed = FindPlaced(building.Id);
            return placed != null && PlaceObject(placed, building, placed.transform.position.y);
        }

        // STEP 096: the object of a demolished building goes away at once (switched off first, so the walkable map made right after
        // does not see it).
        private bool RemoveObject(GameId id)
        {
            PlacedBuilding placed = FindPlaced(id);
            if (placed == null)
            {
                return false;
            }
            _placed.Remove(placed);
            placed.gameObject.SetActive(false);
            Destroy(placed.gameObject);
            return true;
        }

        // STEP 096: something is still stored in the building's storage.
        private static bool HasStock(BuildingState building)
        {
            Inventory stock = InventorySystem.Current != null ? InventorySystem.Current.Inventory : null;
            if (stock == null || !building.StorageId.IsValid || !stock.HasStorage(building.StorageId))
            {
                return false;
            }
            foreach (ResourceType type in (ResourceType[])Enum.GetValues(typeof(ResourceType)))
            {
                if (stock.Holds(building.StorageId, type) && stock.GetAmount(building.StorageId, type) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        // The storage the inventory built from this card (its starting storage, matched by name), or None.
        private static GameId FindStorageOf(BuildingDefinition card)
        {
            InventorySystem inventory = InventorySystem.Current;
            if (inventory == null || inventory.Inventory == null || card.StoredResources.Count == 0)
            {
                return GameId.None;
            }
            foreach (StartingStorage starting in inventory.StartingStorages)
            {
                if (starting == null || starting.Building != card)
                {
                    continue;
                }
                foreach (GameId storage in inventory.Inventory.StorageIds)
                {
                    if (inventory.Inventory.GetName(storage) == starting.Name)
                    {
                        return storage;
                    }
                }
            }
            return GameId.None;
        }
    }
}
