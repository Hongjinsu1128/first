using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Builds a deterministic, art-direction test landscape. This is presentation-only:
    /// it does not own campaign rules, map dimensions, or save data.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class WorldPrototypeBootstrap : MonoBehaviour
    {
        [Header("Prototype fixture only")]
        [Range(32, 128)] public int mapSize = 60; // Scenario-configurable continent size.
        [Min(0.2f)] public float cellSize = 2f;
        [Min(0f)] public float heightScale = 5.5f;
        [Min(0.001f)] public float noiseScale = 0.075f;
        [Range(0, 99999)] public int seed = 271828;
        [Min(0)] public int treeCount = 720;

        [Header("Campaign balance settings")]
        [SerializeField] private PrototypeCampaignBalanceSettings campaignBalanceSettings;

        [Header("Campaign faction setup")]
        [Range(2, 100)] public int startingFactionCount = 30;
        [Range(0, 2)] public int scenarioDifficulty = 1;
        private bool scenarioSetupVisible;
        private bool startupMenuVisible;
        private bool startupHasSaveCandidate;
        private string startupMenuError = string.Empty;
        private string scenarioSetupError = string.Empty;
        private PrototypeFactionHierarchy factionHierarchy = new PrototypeFactionHierarchy();
        private PrototypeAiNationSimulation aiNationSimulation = new PrototypeAiNationSimulation();
        private PrototypeTerritoryWorld territoryWorld = new PrototypeTerritoryWorld();
        private PrototypeWarSystem warSystem = new PrototypeWarSystem();
        private PrototypeDiplomacySystem diplomacySystem = new PrototypeDiplomacySystem();
        private PrototypeCampaignArmySystem campaignArmySystem = new PrototypeCampaignArmySystem();
        private PrototypeVillageMarchSystem villageMarchSystem = new PrototypeVillageMarchSystem();
        private PrototypeCampaignEndgameState campaignEndgame = new PrototypeCampaignEndgameState();
        private Transform campaignArmyVisualRoot;
        private Transform campaignSettlementVisualRoot;
        private readonly Dictionary<string, Transform> campaignFacilityVisuals =
            new Dictionary<string, Transform>();
        private Transform selectedFacilityHighlight;
        private int selectedFacilityForPresentation = -1;
        private readonly List<Transform> campaignSettlementDetailRoots = new List<Transform>();
        [Header("Strategic map visual detail")]
        [Min(1f)] public float settlementDetailMaxOrthographicSize = 28f;
        [Min(5f)] public float settlementDetailMaxCameraDistance = 65f;
        private float settlementDetailRefreshTimer;
        private bool settlementDetailsVisible;
        private readonly Dictionary<string, Transform> campaignArmyMarkers = new Dictionary<string, Transform>();

        [Header("Visual palette")]
        public Color lowland = new Color(0.28f, 0.43f, 0.27f);
        public Color meadow = new Color(0.48f, 0.57f, 0.31f);
        public Color highland = new Color(0.43f, 0.42f, 0.34f);
        public Color rock = new Color(0.48f, 0.48f, 0.46f);
        public Color riverColor = new Color(0.20f, 0.43f, 0.56f);

        private Transform generatedRoot;
        private GameObject territoryBorderObject;
        private GameObject selectedTerritoryOutline;
        private PrototypeGameSession gameSession;
        private int fallbackSelectedTerritoryX = -1;
        private int fallbackSelectedTerritoryZ = -1;
        private string fallbackSelectedTerritorySummary = "Click any land tile to inspect its realm and holdings.";
        private int selectedTerritoryX
        {
            get { return gameSession != null ? gameSession.Selection.TileX : fallbackSelectedTerritoryX; }
            set { if (gameSession != null) gameSession.Selection.SetCoordinates(value, selectedTerritoryZ); else fallbackSelectedTerritoryX = value; }
        }
        private int selectedTerritoryZ
        {
            get { return gameSession != null ? gameSession.Selection.TileZ : fallbackSelectedTerritoryZ; }
            set { if (gameSession != null) gameSession.Selection.SetCoordinates(selectedTerritoryX, value); else fallbackSelectedTerritoryZ = value; }
        }
        private string selectedTerritorySummary
        {
            get { return gameSession != null ? gameSession.Selection.Summary : fallbackSelectedTerritorySummary; }
            set
            {
                if (gameSession != null && selectedTerritoryX >= 0 && selectedTerritoryZ >= 0)
                    gameSession.Selection.SetSummary(value);
                else fallbackSelectedTerritorySummary = value;
            }
        }
        // Legacy settlement/economy overlay remains a fixed 3x3 save schema; campaign territory is stored separately.
        private const int LegacyPrototypeRegionCount = 9;
        private readonly string[] prototypeRegionOwners = new string[LegacyPrototypeRegionCount];
        private readonly PrototypeRegionEconomy[] regionEconomies = new PrototypeRegionEconomy[LegacyPrototypeRegionCount];
        private float[] fractionalProduction => gameSession.PlayerEconomy.FractionalProduction;
        private const string PrototypeSaveKey = "ELDORIA_PROTOTYPE_SAVE_V1";
        private int lastAutosavedTurn = -1;
        private float fractionalFoodUpkeep
        {
            get => gameSession.PlayerEconomy.FractionalFoodUpkeep;
            set => gameSession.PlayerEconomy.FractionalFoodUpkeep = value;
        }
        private int playerFoodUpkeepPerHour
        {
            get => gameSession.PlayerEconomy.FoodUpkeepPerHour;
            set => gameSession.PlayerEconomy.FoodUpkeepPerHour = value;
        }
        [Min(5f)] public float prototypeHourSeconds = 60f;
        [FormerlySerializedAs("woodStock"), SerializeField] private int serializedWoodStock = 100;
        [FormerlySerializedAs("stoneStock"), SerializeField] private int serializedStoneStock = 80;
        [FormerlySerializedAs("ironStock"), SerializeField] private int serializedIronStock = 50;
        [FormerlySerializedAs("foodStock"), SerializeField] private int serializedFoodStock = 1000;
        [FormerlySerializedAs("goldStock"), SerializeField] private int serializedGoldStock = 100;

        // Keep the established code-facing names while the live balances belong to GameSession.
        public int woodStock
        {
            get => gameSession != null && gameSession.PlayerEconomy.StocksInitialized ? gameSession.PlayerEconomy.Wood : serializedWoodStock;
            set { if (gameSession != null && gameSession.PlayerEconomy.StocksInitialized) gameSession.PlayerEconomy.Wood = value; else serializedWoodStock = value; }
        }
        public int stoneStock
        {
            get => gameSession != null && gameSession.PlayerEconomy.StocksInitialized ? gameSession.PlayerEconomy.Stone : serializedStoneStock;
            set { if (gameSession != null && gameSession.PlayerEconomy.StocksInitialized) gameSession.PlayerEconomy.Stone = value; else serializedStoneStock = value; }
        }
        public int ironStock
        {
            get => gameSession != null && gameSession.PlayerEconomy.StocksInitialized ? gameSession.PlayerEconomy.Iron : serializedIronStock;
            set { if (gameSession != null && gameSession.PlayerEconomy.StocksInitialized) gameSession.PlayerEconomy.Iron = value; else serializedIronStock = value; }
        }
        public int foodStock
        {
            get => gameSession != null && gameSession.PlayerEconomy.StocksInitialized ? gameSession.PlayerEconomy.Food : serializedFoodStock;
            set { if (gameSession != null && gameSession.PlayerEconomy.StocksInitialized) gameSession.PlayerEconomy.Food = value; else serializedFoodStock = value; }
        }
        public int goldStock
        {
            get => gameSession != null && gameSession.PlayerEconomy.StocksInitialized ? gameSession.PlayerEconomy.Gold : serializedGoldStock;
            set { if (gameSession != null && gameSession.PlayerEconomy.StocksInitialized) gameSession.PlayerEconomy.Gold = value; else serializedGoldStock = value; }
        }
        private readonly List<string> campaignChronicle = new List<string>();
        private readonly List<Vector2> mainRiverPath = new List<Vector2>();
        private readonly List<MeshRenderer> regionBorderRenderers = new List<MeshRenderer>();
        private readonly List<int> regionBorderOwnerA = new List<int>();
        private readonly List<int> regionBorderOwnerB = new List<int>();
        private static readonly Dictionary<Color32, Material> MaterialCache = new Dictionary<Color32, Material>();
        private static Mesh SharedConeMesh;
        // Cosmetic palette variation for the canonical 3x3 region layout.
        // These colors never feed simulation or combat terrain calculations.
        private static readonly Color[] RegionPalette =
        {
            new Color(0.31f, 0.43f, 0.34f), new Color(0.37f, 0.44f, 0.31f), new Color(0.46f, 0.48f, 0.43f),
            new Color(0.27f, 0.40f, 0.29f), new Color(0.43f, 0.51f, 0.32f), new Color(0.31f, 0.43f, 0.31f),
            new Color(0.51f, 0.46f, 0.29f), new Color(0.47f, 0.51f, 0.31f), new Color(0.32f, 0.44f, 0.34f)
        };

        private void Start()
        {
            EnsureGameSession();
            ApplyCampaignBalanceSettings();
            bool hasSaveCandidate = HasPrototypeSaveCandidate();
            if (GetComponent<PrototypeSettlementHud>() == null)
                gameObject.AddComponent<PrototypeSettlementHud>();

            if (hasSaveCandidate)
            {
                // Let the player choose between continuing and creating a fresh scenario.
                startupHasSaveCandidate = true;
                startupMenuVisible = true;
                SetFirstFiveMinutesGuideVisible(false);
            }
            else
            {
                scenarioSetupVisible = true;
                SetFirstFiveMinutesGuideVisible(false);
            }
        }

        private void ApplyCampaignBalanceSettings()
        {
            // The Resources asset is the single source of truth. Existing scenes do
            // not carry independent copies of campaign tuning values.
            if (campaignBalanceSettings == null)
                campaignBalanceSettings = Resources.Load<PrototypeCampaignBalanceSettings>("PrototypeCampaignBalance");
            if (campaignBalanceSettings == null)
                campaignBalanceSettings = PrototypeCampaignBalanceSettings.CreateDefaults();

            PrototypeCampaignBalanceSettings.Current = campaignBalanceSettings;
        }

        private void EnsureGameSession()
        {
            if (GetComponent<PrototypeScreenRouter>() == null)
                gameObject.AddComponent<PrototypeScreenRouter>();
            gameSession = GetComponent<PrototypeGameSession>();
            if (gameSession == null) gameSession = gameObject.AddComponent<PrototypeGameSession>();
            gameSession.RefreshRuntimeReferences();
            gameSession.PlayerEconomy.InitializeStocks(
                serializedWoodStock, serializedStoneStock, serializedIronStock,
                serializedFoodStock, serializedGoldStock);
        }

        [ContextMenu("Generate Prototype World")]
        public void Generate()
        {
            EnsureGameSession();
            ApplyCampaignBalanceSettings();
            mapSize = Mathf.Clamp(mapSize, 32, 128);
            startingFactionCount = Mathf.Clamp(startingFactionCount, 2, 100);
            scenarioDifficulty = Mathf.Clamp(scenarioDifficulty, 0, 2);
            ClearGenerated();
            ApplyCanonicalStartingResources();
            if (factionHierarchy == null) factionHierarchy = new PrototypeFactionHierarchy();
            factionHierarchy.CreateStartingFactions(startingFactionCount);
            if (aiNationSimulation == null) aiNationSimulation = new PrototypeAiNationSimulation();
            aiNationSimulation.Initialize(factionHierarchy);
            aiNationSimulation.SetDifficultyLevel(scenarioDifficulty);
            warSystem = new PrototypeWarSystem();
            diplomacySystem = new PrototypeDiplomacySystem();
            campaignArmySystem = new PrototypeCampaignArmySystem();
            villageMarchSystem = new PrototypeVillageMarchSystem();
            campaignEndgame = new PrototypeCampaignEndgameState();
            mainRiverPath.Clear();
            for (int i = 0; i < prototypeRegionOwners.Length; i++) prototypeRegionOwners[i] = "Unclaimed";
            prototypeRegionOwners[4] = "Player";
            prototypeRegionOwners[5] = "Hostile";
            gameSession.ResetCampaignClock();
            // A newly generated campaign starts a new autosave timeline.
            lastAutosavedTurn = -1;
            gameSession.PlayerEconomy.Reset();
            generatedRoot = new GameObject("Generated World").transform;
            generatedRoot.SetParent(transform, false);

            // Stage 1: establish the continent (ocean + landmass).
            BuildOcean();
            BuildTerrain();

            // Stage 2: finish physical geography before any settlement is placed.
            BuildRiver();
            BuildLakes();
            BuildTributaries();

            // Stage 3-4: distribute sovereign capitals, then neutral villages,
            // over the completed landform through the authoritative territory model.
            InitializeTerritoryWorld();
            PrototypeResourceBundle canonicalVillageStock = PrototypeStartingKit.CreateResources();
            territoryWorld.InitializeSettlementInventories("PLAYER", canonicalVillageStock);
            if (aiNationSimulation != null)
                for (int i = 0; i < aiNationSimulation.Nations.Count; i++)
                {
                    PrototypeAiNationState nation = aiNationSimulation.Nations[i];
                    if (nation == null) continue;
                    territoryWorld.InitializeSettlementInventories(nation.factionId,
                        new PrototypeResourceBundle { wood=nation.wood, stone=nation.stone,
                            iron=nation.iron, food=nation.food, gold=nation.gold });
                }
            // Roads are intentionally disabled on the strategic map. Settlement links
            // are not gameplay infrastructure and previously rendered as unexplained lines.
            // Campaign settlements, including neutral villages, are rendered from territory data.
            // Do not spawn a free-moving player army on a new campaign. The player must
            // raise a field force through the settlement recruitment system.
            // Do not add a decorative enemy camp that implies a pre-existing battle.
            InitializePrototypeEconomy();
            SelectInitialPlayerSettlement();
            BuildTerritoryBorders();
            BuildCampaignArmyMarkers();
            campaignChronicle.Clear();
            RecordCampaignEvent("A new campaign begins with " + factionHierarchy.Factions.Count +
                " independent sovereign realms.");
        }

        private void SelectInitialPlayerSettlement()
        {
            if (territoryWorld == null) return;
            PrototypeTerritoryTile selected = null;
            // Prefer the sovereign capital; fall back to the first valid player
            // settlement so reconstructed or migrated maps still open usefully.
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || tile.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                if (tile.settlementId == "CAPITAL_PLAYER")
                {
                    selected = tile;
                    break;
                }
                if (selected == null) selected = tile;
            }
            if (selected == null) return;
            SelectCampaignTile(new Vector3((selected.x + 0.5f) * cellSize, 0f,
                (selected.z + 0.5f) * cellSize));
            FocusCameraOnPlayerCapital();
            PrototypeScreenRouter router = GetComponent<PrototypeScreenRouter>();
            if (router != null && router.IsDomestic)
            {
                StrategyCameraController cameraController = FindFirstObjectByType<StrategyCameraController>();
                Vector3 domesticPosition;
                if (cameraController != null && TryGetDomesticFocusPosition(out domesticPosition))
                    cameraController.EnterDomesticView(domesticPosition);
            }
        }

        private void FocusCameraOnPlayerCapital()
        {
            if (territoryWorld == null || territoryWorld.tiles == null) return;
            PrototypeTerritoryTile capital = null;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || !tile.isLand || tile.ownerFactionId != "PLAYER" ||
                    !tile.isCapital) continue;
                capital = tile;
                break;
            }
            if (capital == null) return;
            float x = (capital.x + 0.5f) * cellSize;
            float z = (capital.z + 0.5f) * cellSize;
            Vector3 home = new Vector3(x, HeightAt(x, z), z);
            StrategyCameraController cameraController =
                FindFirstObjectByType<StrategyCameraController>();
            if (cameraController != null) cameraController.SetHomePosition(home);
        }

        public string GetPlayerCampaignStatusSummary()
        {
            if (territoryWorld == null) return "MY STATUS  /  TERRITORY UNAVAILABLE";
            PrototypeTerritoryTile capital = null;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile != null && tile.ownerFactionId == "PLAYER" && tile.isCapital)
                {
                    capital = tile;
                    break;
                }
            }
            int ownedTiles = territoryWorld.CountOwnedTiles("PLAYER");
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            int armyUnits = army == null || army.GetForceSnapshot() == null
                ? 0 : army.GetForceSnapshot().Total;
            string capitalText = capital == null ? "CAPITAL LOST" :
                "CAPITAL (" + (capital.x + 1) + "," + (capital.z + 1) + ")";
            return "MY STATUS  /  " + capitalText + "  |  LAND " + ownedTiles +
                "  |  ARMY " + armyUnits;
        }

        public void GetCampaignFactionTerritoryCounts(string factionId,
            out int land, out int settlements, out int capitals)
        {
            land = settlements = capitals = 0;
            if (territoryWorld == null || string.IsNullOrEmpty(factionId)) return;
            land = territoryWorld.CountOwnedTiles(factionId);
            settlements = territoryWorld.CountOwnedSettlements(factionId);
            if (territoryWorld.tiles == null) return;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile != null && tile.ownerFactionId == factionId && tile.isCapital)
                    capitals++;
            }
        }

        public int GetCampaignOwnedLandCount()
        {
            if (territoryWorld == null || territoryWorld.tiles == null) return 0;
            int owned = 0;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile != null && tile.isLand && !string.IsNullOrEmpty(tile.ownerFactionId))
                    owned++;
            }
            return owned;
        }

        private void ApplyCanonicalStartingResources()
        {
            PrototypeResourceBundle startingResources = PrototypeStartingKit.CreateResources();
            woodStock = startingResources.wood;
            stoneStock = startingResources.stone;
            ironStock = startingResources.iron;
            foodStock = startingResources.food;
            goldStock = startingResources.gold;
        }

        private void HandleWorldMapSettlementSelection()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            PrototypeScreenRouter router = GetComponent<PrototypeScreenRouter>();
            if (router == null || !router.IsWorldMap) return;

            PrototypeSettlementHud hud = GetComponent<PrototypeSettlementHud>();
            if (hud != null && hud.IsPointerOverHud(Input.mousePosition)) return;

            Camera viewCamera = Camera.main;
            if (viewCamera == null) viewCamera = FindFirstObjectByType<Camera>();
            if (viewCamera == null) return;

            Ray ray = viewCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 10000f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return;

            // Resolve terrain, settlement, and other world hits through the same
            // territory grid so repeated clicks always update the selected tile.
            SelectCampaignTile(hit.point);
        }

        private void Update()
        {
            if (scenarioSetupVisible) return;
            RefreshDomesticPresentation();
            HandleWorldMapSettlementSelection();
            settlementDetailRefreshTimer -= Time.deltaTime;
            if (settlementDetailRefreshTimer <= 0f)
            {
                settlementDetailRefreshTimer = 0.25f;
                RefreshSettlementDetailVisibility();
            }

            // Retain elapsed campaign time when a frame stalls. A bounded catch-up
            // prevents one slow frame from monopolizing the Unity main thread.
            const int maxCampaignHoursPerFrame = 8;
            float frameElapsed = Mathf.Max(0f, Time.deltaTime);
            bool elapsedPending = true;
            for (int hour = 0; hour < maxCampaignHoursPerFrame && Time.timeScale > 0f; hour++)
            {
                bool consumed = gameSession.TryConsumeCampaignHour(
                    elapsedPending ? frameElapsed : 0f,
                    prototypeHourSeconds);
                elapsedPending = false;
                if (!consumed) break;
                AdvanceCampaignHour();
            }
        }

        private PrototypeResourceBundle GetPlayerHourlyProduction()
        {
            int wood = 0, stone = 0, iron = 0, food = 0, gold = 0;
            if (territoryWorld != null)
            {
                PrototypeResourceBundle territoryProduction = territoryWorld.GetHourlyProduction("PLAYER");
                wood += territoryProduction.wood;
                stone += territoryProduction.stone;
                iron += territoryProduction.iron;
                food += territoryProduction.food;
                gold += territoryProduction.gold;

                // Settlement facilities in PrototypeTerritoryWorld are the sole
                // campaign production authority for every faction. Legacy 3x3
                // regionEconomies remain serialized for old-save compatibility only.
            }
            if (diplomacySystem != null)
                gold += diplomacySystem.GetTradeIncomeBonus("PLAYER", territoryWorld == null ? 0 : territoryWorld.turn);
            return new PrototypeResourceBundle { wood=wood, stone=stone, iron=iron, food=food, gold=gold };
        }

        public int GetPlayerMarketLevel()
        {
            return territoryWorld == null ? 0 : territoryWorld.GetFactionMarketLevel("PLAYER");
        }

        public int GetPlayerMarketOrderCapacity()
        {
            if (territoryWorld == null) return 0;
            long capacity = (long)territoryWorld.GetFactionMarketLevel("PLAYER") *
                Math.Max(1, PrototypeCampaignBalanceSettings.Current.marketLotsPerLevel);
            return capacity > int.MaxValue ? int.MaxValue : (int)capacity;
        }

        public bool TryExchangePlayerResourcesAtMarket(string resourceType, int lots,
            out int received, out string reason)
        {
            received = 0;
            reason = string.Empty;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (!IsCampaignRunning() || territoryWorld == null || tile == null || tile.marketLevel < 1)
            {
                reason = "선택한 마을에 완공된 시장이 필요합니다.";
                return false;
            }
            var treasury = new PrototypeResourceBundle {
                wood=tile.resourceWood, stone=tile.resourceStone, iron=tile.resourceIron,
                food=tile.resourceFood, gold=Mathf.Max(0,goldStock)
            };
            if (!PrototypeMarketExchangeRules.TryExchange(treasury, tile.marketLevel,
                resourceType, lots, out received, out reason)) return false;
            tile.resourceWood=treasury.wood; tile.resourceStone=treasury.stone;
            tile.resourceIron=treasury.iron; tile.resourceFood=treasury.food;
            goldStock=treasury.gold;
            string resourceLabel = resourceType == "wood" ? "목재" : resourceType == "stone" ? "석재" :
                resourceType == "iron" ? "철" : "식량";
            long goldSpent = (long)lots * Math.Max(1, PrototypeCampaignBalanceSettings.Current.marketGoldPerLot);
            RecordCampaignEvent(tile.settlementId + " 시장 교환: 금화 " + goldSpent +
                "개 지불, " + resourceLabel + " " + received + "개 획득.");
            return true;
        }

        private PrototypeResourceBundle RemovePlayerResources(PrototypeResourceBundle requested)
        {
            if (requested == null) return new PrototypeResourceBundle();
            var removed = new PrototypeResourceBundle();
            if (territoryWorld != null)
            {
                PrototypeResourceBundle local = territoryWorld.GetFactionLocalResourceTotal("PLAYER");
                removed.wood=Math.Min(local.wood,Math.Max(0,requested.wood));
                removed.stone=Math.Min(local.stone,Math.Max(0,requested.stone));
                removed.iron=Math.Min(local.iron,Math.Max(0,requested.iron));
                removed.food=Math.Min(local.food,Math.Max(0,requested.food));
                local.wood-=removed.wood; local.stone-=removed.stone;
                local.iron-=removed.iron; local.food-=removed.food;
                territoryWorld.SetFactionLocalResourceTotal("PLAYER",local);
            }
            else
            {
                removed.wood=Mathf.Min(Mathf.FloorToInt(woodStock),requested.wood);
                removed.stone=Mathf.Min(Mathf.FloorToInt(stoneStock),requested.stone);
                removed.iron=Mathf.Min(Mathf.FloorToInt(ironStock),requested.iron);
                removed.food=Mathf.Min(Mathf.FloorToInt(foodStock),requested.food);
                woodStock-=removed.wood; stoneStock-=removed.stone;
                ironStock-=removed.iron; foodStock-=removed.food;
            }
            removed.gold=Mathf.Min(Mathf.FloorToInt(goldStock),Mathf.Max(0,requested.gold));
            goldStock-=removed.gold;
            return removed;
        }

        private void AddPlayerResources(PrototypeResourceBundle bundle)
        {
            if (bundle == null) return;
            if (territoryWorld != null)
            {
                PrototypeResourceBundle local = territoryWorld.GetFactionLocalResourceTotal("PLAYER");
                local.wood = (int)Math.Min(int.MaxValue, (long)local.wood + Math.Max(0, bundle.wood));
                local.stone = (int)Math.Min(int.MaxValue, (long)local.stone + Math.Max(0, bundle.stone));
                local.iron = (int)Math.Min(int.MaxValue, (long)local.iron + Math.Max(0, bundle.iron));
                local.food = (int)Math.Min(int.MaxValue, (long)local.food + Math.Max(0, bundle.food));
                territoryWorld.SetFactionLocalResourceTotal("PLAYER", local);
            }
            else
            {
                woodStock += Mathf.Max(0, bundle.wood); stoneStock += Mathf.Max(0, bundle.stone);
                ironStock += Mathf.Max(0, bundle.iron); foodStock += Mathf.Max(0, bundle.food);
            }
            goldStock += Mathf.Max(0, bundle.gold);
        }

        private void ReconcileEliminatedAiFactions()
        {
            if (territoryWorld == null || factionHierarchy == null || aiNationSimulation == null) return;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated ||
                    territoryWorld.CountOwnedTiles(faction.factionId) > 0) continue;
                if (!FinalizeCampaignFactionElimination(faction.factionId)) continue;
            }
        }

        private void ReconcileCampaignArmyPolitics()
        {
            if (campaignArmySystem == null || factionHierarchy == null) return;
            int currentTurn = territoryWorld == null ? 0 : territoryWorld.turn;
            campaignArmySystem.ReconcilePoliticalOrders(factionHierarchy, warSystem, currentTurn);
            campaignArmySystem.ReconcilePositions(territoryWorld, factionHierarchy);
            UpdateCampaignArmyMarkers();
        }

        private bool FinalizeCampaignFactionElimination(string factionId)
        {
            List<string> transitionEvents;
            string transitionReason;
            if (!PrototypePoliticalTransitionSystem.TryFinalizeElimination(
                factionHierarchy, territoryWorld, warSystem, diplomacySystem,
                campaignArmySystem, factionId, territoryWorld == null ? 0 : territoryWorld.turn,
                out transitionEvents, out transitionReason))
            {
                Debug.LogError("Could not finalize eliminated faction " +
                    factionId + ": " + transitionReason);
                return false;
            }
            RecordCampaignEvent(factionId +
                " lost its final territorial holding; its sovereign line ended and its direct vassals regained independence.");
            for (int i = 0; i < transitionEvents.Count; i++)
                RecordCampaignEvent(transitionEvents[i]);
            ReconcileCampaignArmyPolitics();
            return true;
        }

        private void ProcessPlayerVassalHour(PrototypeResourceBundle hourlyProduction)
        {
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            if (player == null || string.IsNullOrEmpty(player.overlordId)) return;
            string overlordId = player.overlordId;
            PrototypeFaction overlordFaction = factionHierarchy.Find(overlordId);
            PrototypeArmyController playerArmy = FindFirstObjectByType<PrototypeArmyController>();
            int playerPower = playerArmy == null ? 1 : Mathf.Max(1, playerArmy.GetStrategicMilitaryStrength());
            int overlordPower = overlordFaction != null && overlordFaction.isPlayer ? playerPower :
                aiNationSimulation == null ? 1 : Mathf.Max(1, aiNationSimulation.GetMilitaryStrength(overlordId));
            if (player.vassalTerms != null && overlordFaction != null)
            {
                player.vassalTerms.powerRatio = overlordPower / (float)playerPower;
                player.vassalTerms.overlordPrestigeHigher = overlordFaction.prestige > player.prestige;
                bool adjacentToOverlordRealm = false;
                if (territoryWorld != null)
                {
                    List<PrototypeFaction> overlordRealm = factionHierarchy.GetRealmMembers(overlordId);
                    for (int i = 0; i < overlordRealm.Count; i++)
                    {
                        PrototypeFaction member = overlordRealm[i];
                        if (member == null || member.factionId == "PLAYER") continue;
                        if (territoryWorld.AreFactionsAdjacent("PLAYER", member.factionId))
                        {
                            adjacentToOverlordRealm = true;
                            break;
                        }
                    }
                }
                player.vassalTerms.isAdjacent = adjacentToOverlordRealm;
                player.vassalTerms.sharesEnemy = warSystem != null &&
                    warSystem.SharesActiveEnemy(overlordId, "PLAYER");
                player.vassalTerms.warPressure = warSystem != null &&
                    warSystem.IsFactionAtWar("PLAYER") ? 25f : 0f;
            }
            int previousDiscontent = player.vassalTerms == null ? -1 : player.vassalTerms.discontent;
            PrototypeVassalTickResult tick;
            if (!factionHierarchy.TickVassalHour("PLAYER", hourlyProduction, out tick))
                return;
            if (tick.rebelsNow || (tick.state == PrototypeVassalState.Disloyal &&
                DeterministicVassalRoll("PLAYER", territoryWorld == null ? 0 : territoryWorld.turn, 0x19) <
                tick.independenceCheckChance))
            {
                List<string> releaseEvents;
                string releaseReason;
                if (!PrototypePoliticalTransitionSystem.TryReleaseVassal(
                    factionHierarchy, warSystem, diplomacySystem, overlordId, "PLAYER",
                    territoryWorld == null ? 0 : territoryWorld.turn,
                    out releaseEvents, out releaseReason))
                {
                    Debug.LogError("Player rebellion transition failed: " + releaseReason);
                    return;
                }
                for (int i = 0; i < releaseEvents.Count; i++)
                    RecordCampaignEvent(releaseEvents[i]);
                RecordCampaignEvent("PLAYER rebelled against " + overlordId + " | loyalty " +
                    (previousDiscontent < 0 ? 100 : 100 - previousDiscontent) + "→" +
                    (100 - tick.nextDiscontent) + " | REBELLION.");
                if (warSystem != null && territoryWorld != null)
                {
                    string ignored;
                    warSystem.DeclareWar(factionHierarchy, territoryWorld, "PLAYER", overlordId,
                        territoryWorld.turn, out ignored);
                }
                ReconcileCampaignArmyPolitics();
                return;
            }
            if (tick.state == PrototypeVassalState.Restless &&
                DeterministicVassalRoll("PLAYER", territoryWorld == null ? 0 : territoryWorld.turn, 0x2B) <
                tick.strikeRefusalChance)
            {
                RecordCampaignEvent("PLAYER refused tribute to " + overlordId +
                    " during a vassal strike | loyalty " +
                    (previousDiscontent < 0 ? 100 : 100 - previousDiscontent) + "→" +
                    (100 - tick.nextDiscontent) + " | RESTLESS.");
                return;
            }
            PrototypeResourceBundle paid = RemovePlayerResources(tick.tribute);
            if (aiNationSimulation != null) aiNationSimulation.AddResources(overlordId, paid);
            if (paid.wood + paid.stone + paid.iron + paid.food + paid.gold > 0)
                RecordCampaignEvent(FormatVassalChronicleEntry("PLAYER", overlordId, paid,
                    previousDiscontent, tick.nextDiscontent,
                    player.vassalTerms == null ? PrototypeTributePolicy.Standard : player.vassalTerms.policy));
        }

        private static string FormatVassalChronicleEntry(string vassalId, string overlordId,
            PrototypeResourceBundle tribute, int previousDiscontent, int nextDiscontent,
            PrototypeTributePolicy policy)
        {
            if (tribute == null) tribute = new PrototypeResourceBundle();
            int previousLoyalty = previousDiscontent < 0 ? 100 : 100 - previousDiscontent;
            int nextLoyalty = nextDiscontent < 0 ? previousLoyalty : 100 - nextDiscontent;
            string policyLabel = policy == PrototypeTributePolicy.Generous ? "GENEROUS 10%" :
                policy == PrototypeTributePolicy.Harsh ? "HARSH 35%" : "STANDARD 20%";
            PrototypeVassalState state = PrototypeVassalRules.GetVassalState(
                nextDiscontent < 0 ? 0 : nextDiscontent);
            return vassalId + " → " + overlordId + " tribute [" + policyLabel + "]: W" + tribute.wood +
                " S" + tribute.stone + " I" + tribute.iron + " F" + tribute.food +
                " G" + tribute.gold + " | loyalty " + previousLoyalty + "→" + nextLoyalty +
                " | " + state.ToString().ToUpperInvariant();
        }

        private float DeterministicVassalRoll(string factionId, int turn, int salt)
        {
            unchecked
            {
                uint hash = (uint)seed;
                hash = hash * 16777619u ^ (uint)turn;
                hash = hash * 16777619u ^ (uint)salt;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 16777619u ^ factionId[i];
                return (hash & 0x00FFFFFFu) / 16777216f;
            }
        }

        private void BuildCampaignArmyMarkers()
        {
            if (campaignArmyVisualRoot != null)
            {
                if (Application.isPlaying) Destroy(campaignArmyVisualRoot.gameObject);
                else DestroyImmediate(campaignArmyVisualRoot.gameObject);
            }
            campaignArmyMarkers.Clear();
            if (generatedRoot == null || campaignArmySystem == null) return;
            campaignArmyVisualRoot = new GameObject("AI Campaign Armies").transform;
            campaignArmyVisualRoot.SetParent(generatedRoot, false);
            for (int i = 0; i < campaignArmySystem.Armies.Count; i++)
            {
                PrototypeCampaignArmyState army = campaignArmySystem.Armies[i];
                if (army == null) continue;
                Color factionColor = GetCampaignFactionColor(army.factionId);
                var marker = new GameObject("Campaign Army " + army.factionId).transform;
                marker.SetParent(campaignArmyVisualRoot, false);
                CreatePrimitive(marker, PrimitiveType.Cylinder, "Army Formation",
                    new Vector3(0f, 0.32f, 0f), new Vector3(0.34f, 0.55f, 0.34f),
                    new Color(0.20f, 0.20f, 0.22f));
                CreatePrimitive(marker, PrimitiveType.Cylinder, "Banner Pole",
                    new Vector3(0f, 0.92f, 0f), new Vector3(0.035f, 0.72f, 0.035f),
                    new Color(0.62f, 0.49f, 0.30f));
                CreatePrimitive(marker, PrimitiveType.Cube, "Faction Banner",
                    new Vector3(0.22f, 1.18f, 0f), new Vector3(0.34f, 0.40f, 0.055f),
                    factionColor);
                campaignArmyMarkers[army.factionId] = marker;
            }
            UpdateCampaignArmyMarkers();
        }

        private void UpdateCampaignArmyMarkers()
        {
            if (campaignArmySystem == null || territoryWorld == null || campaignArmyVisualRoot == null) return;
            var activeIds = new HashSet<string>();
            for (int i = 0; i < campaignArmySystem.Armies.Count; i++)
                if (campaignArmySystem.Armies[i] != null) activeIds.Add(campaignArmySystem.Armies[i].factionId);
            var staleIds = new List<string>();
            foreach (KeyValuePair<string, Transform> pair in campaignArmyMarkers)
            {
                if (activeIds.Contains(pair.Key)) continue;
                if (pair.Value != null)
                {
                    if (Application.isPlaying) Destroy(pair.Value.gameObject);
                    else DestroyImmediate(pair.Value.gameObject);
                }
                staleIds.Add(pair.Key);
            }
            for (int i = 0; i < staleIds.Count; i++) campaignArmyMarkers.Remove(staleIds[i]);
            for (int i = 0; i < campaignArmySystem.Armies.Count; i++)
            {
                PrototypeCampaignArmyState army = campaignArmySystem.Armies[i];
                if (army == null) continue;
                Transform marker;
                if (!campaignArmyMarkers.TryGetValue(army.factionId, out marker) || marker == null) continue;
                PrototypeTerritoryTile tile = territoryWorld.GetTile(army.tileX, army.tileZ);
                if (tile == null) continue;
                float x = (tile.x + 0.68f) * cellSize;
                float z = (tile.z + 0.68f) * cellSize;
                marker.localPosition = new Vector3(x, HeightAt(x, z), z);
                marker.gameObject.name = "Campaign Army " + army.factionId + " [" + army.order + "]";
            }
        }

        private static Color GetCampaignFactionColor(string factionId)
        {
            // Political colors are heraldic accents, not full-strength neon paint.
            if (string.Equals(factionId, "PLAYER", StringComparison.Ordinal))
                return new Color(0.66f, 0.48f, 0.20f);

            unchecked
            {
                uint hash = 2166136261u;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 16777619u ^ factionId[i];

                int ordinal;
                int separator = factionId == null ? -1 : factionId.LastIndexOf('_');
                if (separator >= 0 && int.TryParse(factionId.Substring(separator + 1), out ordinal))
                    hash = (uint)Mathf.Max(0, ordinal);

                // Golden-angle spacing keeps factions distinguishable while the muted
                // saturation/value range stays compatible with parchment, timber and stone.
                float hue = (hash * 0.61803398875f + 0.08f) % 1f;
                float saturation = 0.34f + ((hash >> 3) % 4u) * 0.045f;
                float value = 0.58f + ((hash >> 7) % 4u) * 0.045f;
                return Color.HSVToRGB(hue, saturation, value);
            }
        }

        private void InitializeTerritoryWorld()
        {
            if (factionHierarchy == null) return;
            int width = Mathf.Max(8, mapSize);
            int height = Mathf.Max(8, mapSize);
            var ids = new List<string>();
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
                if (factionHierarchy.Factions[i] != null) ids.Add(factionHierarchy.Factions[i].factionId);
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                float worldX = (x + 0.5f) * cellSize;
                float worldZ = (z + 0.5f) * cellSize;
                int index = z * width + x;
                land[index] = IsLandAt(worldX, worldZ);
                float elevation = HeightAt(worldX, worldZ);
                float moisture = MoistureAt(worldX, worldZ);
                terrain[index] = elevation >= 8.5f ? 3 :
                    elevation >= 3.6f ? 2 : moisture >= 0.57f ? 1 : 0;
            }
            if (territoryWorld == null) territoryWorld = new PrototypeTerritoryWorld();
            if (!territoryWorld.Generate(width, height, seed, ids, land, terrain))
            {
                string failureReason = territoryWorld == null
                    ? "Territory world was not initialized." : territoryWorld.generationFailureReason;
                Debug.LogError("ELDORIA: unable to generate faction territory. " + failureReason);
                scenarioSetupError = "세계 생성 실패: " + failureReason;
                territoryWorld = null;
                return;
            }
            SyncAiFactionProgress();
            SyncPlayerFactionProgress();
            if (campaignArmySystem != null) campaignArmySystem.Initialize(factionHierarchy, territoryWorld);
        }

        private void SyncAiFactionProgress()
        {
            if (aiNationSimulation == null || factionHierarchy == null) return;
            for (int i = 0; i < aiNationSimulation.Nations.Count; i++)
            {
                PrototypeAiNationState state = aiNationSimulation.Nations[i];
                if (state == null) continue;
                PrototypeFaction faction = factionHierarchy.Find(state.factionId);
                if (faction == null) continue;
                if (faction.isEliminated)
                {
                    state.ownedTiles = 0; state.settlements = 0; state.regions = 0;
                    state.familyHeirlooms = 0; state.imperialHeirlooms = 0;
                    continue;
                }
                PrototypeRulerProfile profile = faction.profile ?? new PrototypeRulerProfile();
                if (territoryWorld != null)
                {
                    state.ownedTiles = territoryWorld.CountOwnedTiles(state.factionId);
                    state.settlements = Mathf.Max(1, territoryWorld.CountOwnedSettlements(state.factionId));
                    state.regions = Mathf.Max(1, territoryWorld.CountOwnedRegions(state.factionId));
                    state.familyHeirlooms = territoryWorld.CountOwnedFamilyHeirlooms(state.factionId);
                    state.imperialHeirlooms = territoryWorld.CountOwnedImperialHeirlooms(state.factionId);
                }
                factionHierarchy.SetFactionProgress(state.factionId, state.settlements, state.regions,
                    state.prestige, state.familyHeirlooms, state.imperialHeirlooms);
            }
        }

        private void SyncPlayerFactionProgress()
        {
            if (factionHierarchy == null || territoryWorld == null) return;
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            if (player == null || player.isEliminated) return;
            PrototypeRulerProfile profile = player.profile ?? new PrototypeRulerProfile();
            factionHierarchy.SetFactionProgress("PLAYER",
                Mathf.Max(1, territoryWorld.CountOwnedSettlements("PLAYER")),
                Mathf.Max(1, territoryWorld.CountOwnedRegions("PLAYER")),
                player.prestige, territoryWorld.CountOwnedFamilyHeirlooms("PLAYER"),
                territoryWorld.CountOwnedImperialHeirlooms("PLAYER"));
        }

        public bool TryGetPlayerSettlementFoundingSite(out PrototypeTerritoryTile site,
            out string reason)
        {
            site = null;
            if (!IsCampaignRunning() || territoryWorld == null || factionHierarchy == null ||
                factionHierarchy.Find("PLAYER") == null || factionHierarchy.Find("PLAYER").isEliminated)
            {
                reason = "캠페인 또는 플레이어 왕국을 불러오는 중입니다.";
                return false;
            }
            site = territoryWorld.GetSettlementEstablishmentCandidate("PLAYER",
                -1, territoryWorld.turn);
            if (site == null)
            {
                reason = "정착지를 세울 수 있는 미개발 영토가 없습니다. 먼저 인접 영토를 점령하세요.";
                return false;
            }
            reason = "건설 후보 위치: 타일 (" + site.x + ", " + site.z + ") · 지형 특화 없음";
            return true;
        }

        public bool TryEstablishPlayerSettlement(out string reason)
        {
            if (!IsCampaignRunning() || territoryWorld == null || factionHierarchy == null ||
                factionHierarchy.Find("PLAYER") == null || factionHierarchy.Find("PLAYER").isEliminated)
            {
                reason = "The player realm is not available for settlement works.";
                return false;
            }
            if (territoryWorld.CountOwnedTiles("PLAYER") <= 0)
            {
                reason = "The player realm must own territory before funding a settlement.";
                return false;
            }
            var settlementTreasury = new PrototypeResourceBundle {
                wood = woodStock, stone = stoneStock, iron = ironStock,
                food = foodStock, gold = goldStock
            };
            PrototypeTerritoryTile founded = null, ignoredUpgrade;
            string commandReason;
            for (int stage = 0; stage < 2; stage++)
            {
                var fundingCommand = new PrototypeCampaignCommand {
                    actorFactionId = "PLAYER",
                    type = PrototypeCampaignCommandType.FundSettlementProject,
                    settlementProjectCount = stage,
                    woodCost = PrototypeCampaignCommandExecutor.SettlementProjectWoodCost,
                    stoneCost = PrototypeCampaignCommandExecutor.SettlementProjectStoneCost,
                    goldCost = PrototypeCampaignCommandExecutor.SettlementProjectGoldCost
                };
                if (!PrototypeCampaignCommandExecutor.TryExecute(fundingCommand,
                    settlementTreasury, null, territoryWorld, territoryWorld.turn,
                    out founded, out ignoredUpgrade, out commandReason))
                {
                    reason = commandReason;
                    return false;
                }
            }
            var establishCommand = new PrototypeCampaignCommand {
                actorFactionId = "PLAYER",
                type = PrototypeCampaignCommandType.EstablishSettlement,
                settlementProjectCount = 2
            };
            if (!PrototypeCampaignCommandExecutor.TryExecute(establishCommand,
                null, null, territoryWorld, territoryWorld.turn,
                out founded, out ignoredUpgrade, out commandReason))
            {
                reason = "Settlement founding failed; resources were not charged. " + commandReason;
                return false;
            }
            woodStock = settlementTreasury.wood;
            stoneStock = settlementTreasury.stone;
            ironStock = settlementTreasury.iron;
            foodStock = settlementTreasury.food;
            goldStock = settlementTreasury.gold;
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            player.prestige += 12;
            SyncPlayerFactionProgress();
            BuildTerritoryBorders();
            reason = "Founded " + founded.settlementId + ". Realm prestige +12.";
            RecordCampaignEvent("PLAYER founded " + founded.settlementId + ".");
            return true;
        }

        public PrototypeTerritoryTile GetCampaignTile(int x, int z)
        {
            return territoryWorld == null ? null : territoryWorld.GetTile(x, z);
        }

        public bool TryGetDomesticFocusPosition(out Vector3 position)
        {
            position = Vector3.zero;
            if (territoryWorld == null || territoryWorld.tiles == null) return false;

            PrototypeTerritoryTile selected = selectedTerritoryX >= 0 && selectedTerritoryZ >= 0
                ? territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ) : null;
            if (selected == null || selected.ownerFactionId != "PLAYER" ||
                string.IsNullOrEmpty(selected.settlementId))
            {
                selected = null;
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = territoryWorld.tiles[i];
                    if (candidate != null && candidate.ownerFactionId == "PLAYER" &&
                        candidate.isCapital && !string.IsNullOrEmpty(candidate.settlementId))
                    {
                        selected = candidate;
                        break;
                    }
                }
            }
            if (selected == null) return false;

            float x = (selected.x + 0.5f) * cellSize;
            float z = (selected.z + 0.5f) * cellSize;
            position = new Vector3(x, HeightAt(x, z), z);
            return true;
        }

        public List<string> GetReconstructableFactionIds()
        {
            var result = new List<string>();
            if (!IsCampaignRunning() || factionHierarchy == null || territoryWorld == null) return result;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction == null || !faction.isEliminated || faction.reignNumber >= int.MaxValue)
                    continue;
                string successorId = faction.factionId + "_RULER_" +
                    (faction.reignNumber + 1).ToString("D3");
                if (factionHierarchy.CanReestablishEliminatedFaction(faction.factionId, successorId) &&
                    territoryWorld.CanReconstructEliminatedFaction(faction.factionId))
                    result.Add(faction.factionId);
            }
            return result;
        }

        public bool TryReconstructFaction(string factionId, out string reason)
        {
            reason = string.Empty;
            if (!IsCampaignRunning() || factionHierarchy == null || territoryWorld == null ||
                aiNationSimulation == null || campaignArmySystem == null)
            {
                reason = "The campaign reconstruction systems are unavailable.";
                return false;
            }
            PrototypeFaction faction = factionHierarchy.Find(factionId);
            if (faction == null || !faction.isEliminated || faction.reignNumber >= int.MaxValue)
            {
                reason = "Only an eliminated historic faction can be reconstructed.";
                return false;
            }

            string successorId = faction.factionId + "_RULER_" +
                (faction.reignNumber + 1).ToString("D3");
            List<string> transitionEvents;
            if (!PrototypePoliticalTransitionSystem.TryReconstructFaction(
                factionHierarchy, territoryWorld, factionId, successorId, territoryWorld.turn,
                out transitionEvents, out reason, campaignArmySystem))
                return false;

            SyncAiFactionProgress();
            campaignArmySystem.ReconcilePositions(territoryWorld, factionHierarchy);
            BuildTerritoryBorders();
            BuildCampaignSettlementMarkers();
            BuildCampaignArmyMarkers();
            if (selectedTerritoryX >= 0 && selectedTerritoryZ >= 0)
                SelectCampaignTile(new Vector3((selectedTerritoryX + 0.5f) * cellSize, 0f,
                    (selectedTerritoryZ + 0.5f) * cellSize));
            for (int i = 0; i < transitionEvents.Count; i++)
                RecordCampaignEvent(transitionEvents[i]);
            RecordCampaignEvent(factionId + " rejoined the living sovereign roster under " +
                successorId + "; its historic army and holdings are active again.");
            reason = factionId + " reconstructed under " + successorId +
                ". Its territory, political identity and campaign army have returned.";
            return true;
        }

        public bool IsPlayerRealmFaction(string factionId)
        {
            return IsFactionInPlayerRealm(factionHierarchy, factionId);
        }

        public static bool IsFactionInPlayerRealm(
            PrototypeFactionHierarchy hierarchy, string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || hierarchy == null) return false;
            var visited = new HashSet<string>();
            string currentId = factionId;
            int maximumDepth = hierarchy.Factions == null ? 0 : hierarchy.Factions.Count;
            for (int depth = 0; depth <= maximumDepth; depth++)
            {
                if (currentId == "PLAYER") return true;
                if (!visited.Add(currentId)) return false;
                PrototypeFaction faction = hierarchy.Find(currentId);
                if (faction == null || faction.isEliminated || string.IsNullOrEmpty(faction.overlordId))
                    return false;
                currentId = faction.overlordId;
            }
            return false;
        }

        public bool TrySelectPlayerArmyPosition(out string reason)
        {
            if (!IsCampaignRunning() || territoryWorld == null)
            {
                reason = "캠페인 지도를 불러오는 중입니다.";
                return false;
            }
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            if (army == null)
            {
                reason = "플레이어 야전군을 찾을 수 없습니다.";
                return false;
            }
            int x = Mathf.FloorToInt(army.transform.position.x / Mathf.Max(0.2f, cellSize));
            int z = Mathf.FloorToInt(army.transform.position.z / Mathf.Max(0.2f, cellSize));
            PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
            if (tile == null || !tile.isLand)
            {
                reason = "야전군이 지도상의 유효한 육지 타일에 배치되어 있지 않습니다.";
                return false;
            }
            SelectCampaignTile(new Vector3((x + 0.5f) * cellSize, 0f,
                (z + 0.5f) * cellSize));
            string owner = string.IsNullOrEmpty(tile.ownerFactionId) ? "미점령" : tile.ownerFactionId;
            reason = "야전군 현재 위치를 선택했습니다 · 타일 (" + (x + 1) + ", " +
                (z + 1) + ") · 소유: " + owner;
            return true;
        }

        public static bool IsLegalPlayerArmyDestination(
            PrototypeTerritoryTile tile, PrototypeFactionHierarchy hierarchy)
        {
            return tile != null && tile.isLand &&
                IsFactionInPlayerRealm(hierarchy, tile.ownerFactionId);
        }

        public bool TryMovePlayerArmyToSelectedTile(out string reason)
        {
            if (!IsCampaignRunning() || territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0)
            {
                reason = "Select a land tile while the campaign is running.";
                return false;
            }
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (!IsLegalPlayerArmyDestination(tile, factionHierarchy))
            {
                reason = "Field armies can use this command only for your realm's land. Select an enemy frontier to attack.";
                return false;
            }
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            if (army == null)
            {
                reason = "The player field army is unavailable.";
                return false;
            }
            float x = (tile.x + 0.5f) * cellSize;
            float z = (tile.z + 0.5f) * cellSize;
            Vector3 destination = new Vector3(x, HeightAt(x, z) + 0.16f, z);
            return army.TryIssueMoveOrder(destination, out reason);
        }

        public bool IsPlayerArmyRouteTileAllowedAtWorldPosition(
            float worldX, float worldZ, bool allowEnemyFrontier)
        {
            if (territoryWorld == null || float.IsNaN(worldX) || float.IsNaN(worldZ) ||
                float.IsInfinity(worldX) || float.IsInfinity(worldZ)) return false;

            float safeCellSize = Mathf.Max(0.2f, cellSize);
            int tileX = Mathf.FloorToInt(worldX / safeCellSize);
            int tileZ = Mathf.FloorToInt(worldZ / safeCellSize);
            PrototypeTerritoryTile tile = territoryWorld.GetTile(tileX, tileZ);
            if (tile == null || !tile.isLand) return false;
            if (IsPlayerRealmFaction(tile.ownerFactionId)) return true;

            return allowEnemyFrontier &&
                IsPlayerAtWarWith(tile.ownerFactionId) &&
                IsPlayerBorderTile(tile.ownerFactionId, tileX, tileZ);
        }

        public int GetCampaignTileWidth() { return territoryWorld == null ? 0 : territoryWorld.width; }
        public int GetCampaignTileHeight() { return territoryWorld == null ? 0 : territoryWorld.height; }

        public bool IsPlayerAtWarWith(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || factionHierarchy == null || warSystem == null)
                return false;
            string targetRoot = factionHierarchy.GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(targetRoot) || targetRoot == "PLAYER") return false;
            // Player wars may be queued, but only the deterministic primary front
            // is open to field movement and combat until that war is concluded.
            PrototypeWarRecord primaryWar = warSystem.GetActiveWarForFaction(
                factionHierarchy, "PLAYER");
            return primaryWar != null &&
                warSystem.GetActiveWarForFaction(factionHierarchy, targetRoot) == primaryWar &&
                (primaryWar.attackerId == targetRoot || primaryWar.defenderId == targetRoot);
        }

        public bool IsPlayerBorderTile(string factionId, int x, int z)
        {
            PrototypeTerritoryTile tile = territoryWorld == null ? null : territoryWorld.GetTile(x, z);
            return tile != null && tile.ownerFactionId == factionId &&
                PrototypeCampaignArmySystem.IsTileBorderingPoliticalRealm(
                    territoryWorld, factionHierarchy, "PLAYER", x, z);
        }

        public PrototypeForce GetCampaignArmyForceSnapshot(string factionId, int tileX, int tileZ)
        {
            if (campaignArmySystem == null || aiNationSimulation == null ||
                factionHierarchy == null || territoryWorld == null ||
                string.IsNullOrEmpty(factionId)) return null;
            // Field armies belong to sovereign roots, while frontline tiles may be
            // held by a vassal. Resolve the political owner before looking up the army.
            if (!campaignArmySystem.IsArmyAvailableForBattle(factionHierarchy,
                factionId, tileX, tileZ, territoryWorld == null ? 0 : territoryWorld.turn))
                return null;
            PrototypeCampaignArmyState army = campaignArmySystem.FindArmyForPoliticalFaction(
                factionHierarchy, factionId);
            if (army == null) return null;
            string sovereignId = army.factionId;
            return aiNationSimulation.GetForceSnapshot(sovereignId);
        }

        public void ApplyCampaignArmyCasualties(string factionId, float lossRatio)
        {
            if (aiNationSimulation == null || campaignArmySystem == null ||
                factionHierarchy == null || string.IsNullOrEmpty(factionId)) return;
            PrototypeCampaignArmyState sovereignArmy =
                campaignArmySystem.FindArmyForPoliticalFaction(factionHierarchy, factionId);
            if (sovereignArmy == null) return;
            string sovereignId = sovereignArmy.factionId;
            aiNationSimulation.ApplyMilitaryLoss(sovereignId, lossRatio);
            campaignArmySystem.RecordPlayerBattleResult(sovereignId, lossRatio,
                territoryWorld == null ? 0 : territoryWorld.turn);
        }

        private List<string> GetPlayerRealmCaptureRecipients(string enemyFactionId, int x, int z)
        {
            var recipients = new List<string>();
            var seen = new HashSet<string>();
            if (territoryWorld == null || factionHierarchy == null) return recipients;
            PrototypeTerritoryTile[] neighbors = {
                territoryWorld.GetTile(x - 1, z), territoryWorld.GetTile(x + 1, z),
                territoryWorld.GetTile(x, z - 1), territoryWorld.GetTile(x, z + 1)
            };
            for (int i = 0; i < neighbors.Length; i++)
            {
                PrototypeTerritoryTile neighbor = neighbors[i];
                if (neighbor == null || string.IsNullOrEmpty(neighbor.ownerFactionId) ||
                    neighbor.ownerFactionId == enemyFactionId ||
                    factionHierarchy.GetPoliticalRoot(neighbor.ownerFactionId) != "PLAYER" ||
                    !seen.Add(neighbor.ownerFactionId)) continue;
                recipients.Add(neighbor.ownerFactionId);
            }
            recipients.Sort((left, right) =>
            {
                if (left == "PLAYER") return right == "PLAYER" ? 0 : -1;
                if (right == "PLAYER") return 1;
                return string.CompareOrdinal(left, right);
            });
            return recipients;
        }

        public bool TryCaptureCampaignTile(string factionId, int x, int z, out string message)
        {
            message = "Capture failed: campaign ownership rules rejected the transfer.";
            if (!IsCampaignRunning())
            {
                message = "Capture unavailable: the campaign is not running.";
                return false;
            }
            if (!IsPlayerAtWarWith(factionId))
            {
                message = "Capture unavailable: no active war exists with " + factionId + ".";
                return false;
            }
            if (territoryWorld == null || factionHierarchy == null)
            {
                message = "Capture unavailable: territory or faction data is missing.";
                return false;
            }
            if (!IsPlayerBorderTile(factionId, x, z))
            {
                message = "Capture blocked: the holding is not a connected hostile frontier.";
                return false;
            }
            PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
            if (tile == null || !tile.isLand || tile.ownerFactionId != factionId)
            {
                message = "Capture blocked: the target tile is no longer owned by " + factionId + ".";
                return false;
            }

            List<string> recipients = GetPlayerRealmCaptureRecipients(factionId, x, z);
            if (recipients == null || recipients.Count == 0)
            {
                message = "Capture blocked: no eligible player-realm recipient can receive this frontier.";
                return false;
            }
            string captureRecipientId = string.Empty;
            bool eliminated = false;
            bool captured = false;
            for (int i = 0; i < recipients.Count; i++)
            {
                bool recipientEliminated = false;
                bool recipientCaptured = tile.isCapital
                    ? territoryWorld.TryCaptureCapital(factionId, recipients[i], x, z,
                        out recipientEliminated)
                    : territoryWorld.TryTransferBorderTile(factionId, recipients[i], x, z);
                if (!recipientCaptured) continue;
                captured = true;
                eliminated = recipientEliminated;
                captureRecipientId = recipients[i];
                break;
            }
            if (!captured)
            {
                message = tile.isCapital
                    ? "Capture blocked: capital succession rules did not permit the transfer."
                    : "Capture blocked: connected-border ownership rules rejected the transfer.";
                return false;
            }

            if (eliminated)
                FinalizeCampaignFactionElimination(factionId);
            else if (campaignArmySystem != null)
                campaignArmySystem.RetreatArmyFromCapturedTile(territoryWorld, factionHierarchy, factionId, x, z);
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            if (player != null && !string.IsNullOrEmpty(tile.settlementId))
                player.prestige += 12;
            SyncAiFactionProgress();
            SyncPlayerFactionProgress();
            BuildTerritoryBorders();
            UpdateCampaignArmyMarkers();
            RecordCampaignEvent("PLAYER realm captured tile " + (x + 1) + "," + (z + 1) +
                " from " + factionId + " for " + captureRecipientId +
                (eliminated ? "; the realm was eliminated." : "."));
            message = eliminated ? factionId + " has fallen. Its sovereign line is extinguished."
                : "Frontier captured for " + captureRecipientId + " from " + factionId + ".";
            return true;
        }

        public Vector3 GetNearestPlayerOwnedWorldPosition(Vector3 from)
        {
            if (territoryWorld == null) return from;
            PrototypeTerritoryTile best = null;
            bool foundSettlement = false;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || !tile.isLand || tile.ownerFactionId != "PLAYER") continue;
                bool settlement = !string.IsNullOrEmpty(tile.settlementId);
                if (foundSettlement && !settlement) continue;
                float x = (tile.x + 0.5f) * cellSize, z = (tile.z + 0.5f) * cellSize;
                float distance = (x - from.x) * (x - from.x) + (z - from.z) * (z - from.z);
                if (settlement && !foundSettlement) { best = null; bestDistance = float.PositiveInfinity; foundSettlement = true; }
                if (distance < bestDistance) { bestDistance = distance; best = tile; }
            }
            if (best == null) return from;
            float bx = (best.x + 0.5f) * cellSize, bz = (best.z + 0.5f) * cellSize;
            return new Vector3(bx, HeightAt(bx, bz), bz);
        }

 
        public string GetTerritoryWorldSummary()
        {
            return territoryWorld == null ? "TERRITORY: unavailable" : territoryWorld.GetSummary();
        }

        public string ResolveGarrisonFactionId(string currentFactionId)
        {
            // A placed garrison belongs to the faction that owns its tile. Never
            // replace that identity with an arbitrary active war target: players
            // may have several queued wars and may be fighting a sovereign through
            // one of its vassals' holdings.
            if (!string.IsNullOrEmpty(currentFactionId))
                return currentFactionId;
            List<string> activeWars = GetPlayerActiveWarTargets();
            if (activeWars.Count > 0) return activeWars[0];
            List<string> adjacent = GetPlayerAdjacentFactionIds();
            return adjacent.Count > 0 ? adjacent[0] : string.Empty;
        }

        public string GetNearestEnemyFactionId(Vector3 worldPosition)
        {
            if (territoryWorld == null) return string.Empty;
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.height - 1);
            return territoryWorld.GetNearestOwnedFactionId(x, z, "PLAYER");
        }

        public bool TryCaptureEnemyTerritory(string enemyFactionId, Vector3 worldPosition)
        {
            if (!IsCampaignRunning() || territoryWorld == null ||
                string.IsNullOrEmpty(enemyFactionId)) return false;
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.height - 1);
            PrototypeTerritoryTile targetTile = territoryWorld.GetTile(x, z);
            if (targetTile == null || string.IsNullOrEmpty(targetTile.ownerFactionId) ||
                !IsPlayerAtWarWith(targetTile.ownerFactionId) ||
                !IsPlayerBorderTile(targetTile.ownerFactionId, x, z)) return false;

            // Outpost markers can belong to a vassal even though the active war is
            // recorded against its sovereign. Use the tile's actual owner and the
            // same realm-aware transfer path as ordinary campaign-front captures.
            string captureMessage;
            return TryCaptureCampaignTile(targetTile.ownerFactionId, x, z, out captureMessage);
        }

        private int CountPlayerRealmSettlements()
        {
            if (territoryWorld == null || factionHierarchy == null) return 0;
            int total = 0;
            List<PrototypeFaction> members = factionHierarchy.GetRealmMembers("PLAYER");
            for (int i = 0; i < members.Count; i++)
                if (members[i] != null)
                    total += territoryWorld.CountOwnedSettlements(members[i].factionId);
            return total;
        }

        public List<string> GetPlayerAdjacentFactionIds()
        {
            var ids = new List<string>();
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            if (territoryWorld == null || factionHierarchy == null ||
                player == null || player.isEliminated || !player.IsIndependent) return ids;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated ||
                    !faction.IsIndependent) continue;
                if (PrototypeWarSystem.HasSharedRealmFrontier(
                    factionHierarchy, territoryWorld, "PLAYER", faction.factionId))
                    ids.Add(faction.factionId);
            }
            ids.Sort(System.StringComparer.Ordinal);
            return ids;
        }

        public List<string> GetPlayerActiveWarTargets()
        {
            var result = new List<string>();
            if (warSystem == null || warSystem.Wars == null) return result;
            for (int i = 0; i < warSystem.Wars.Count; i++)
            {
                PrototypeWarRecord war = warSystem.Wars[i];
                if (war == null || !war.isActive) continue;
                if (war.attackerId == "PLAYER") result.Add(war.defenderId);
                else if (war.defenderId == "PLAYER") result.Add(war.attackerId);
            }
            result.Sort(System.StringComparer.Ordinal);
            return result;
        }

        public string GetPlayerOverlordId()
        {
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            return player == null ? string.Empty : player.overlordId;
        }

        public List<string> GetPlayerVassalIds()
        {
            var ids = new List<string>();
            if (factionHierarchy == null) return ids;
            List<PrototypeFaction> vassals = factionHierarchy.GetDirectVassals("PLAYER");
            for (int i = 0; i < vassals.Count; i++)
                if (vassals[i] != null) ids.Add(vassals[i].factionId);
            return ids;
        }

        public bool CyclePlayerVassalPolicy(string vassalId, out string message)
        {
            if (!IsCampaignRunning())
            {
                message = "The campaign has ended.";
                return false;
            }
            PrototypeFaction vassal = factionHierarchy == null ? null : factionHierarchy.Find(vassalId);
            if (vassal == null || vassal.overlordId != "PLAYER" || vassal.vassalTerms == null)
            {
                message = "Selected faction is not your direct vassal.";
                return false;
            }
            PrototypeTributePolicy next = (PrototypeTributePolicy)(((int)vassal.vassalTerms.policy + 1) % 3);
            bool changed = factionHierarchy.SetVassalPolicy("PLAYER", vassalId, next);
            message = changed ? vassalId + " tribute policy: " + next + "." : "Unable to change tribute policy.";
            return changed;
        }

        public bool TryPlayerDeclareIndependence(out string message)
        {
            if (!IsCampaignRunning())
            {
                message = "The campaign has ended.";
                return false;
            }
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            if (player == null || string.IsNullOrEmpty(player.overlordId))
            {
                message = "Your realm is already independent.";
                return false;
            }
            string formerOverlord = player.overlordId;
            List<string> independenceEvents;
            string independenceReason;
            if (!PrototypePoliticalTransitionSystem.TryReleaseVassal(
                factionHierarchy, warSystem, diplomacySystem, formerOverlord, "PLAYER",
                territoryWorld == null ? 0 : territoryWorld.turn,
                out independenceEvents, out independenceReason))
            {
                message = "Unable to dissolve the current vassal relationship: " + independenceReason;
                return false;
            }
            for (int i = 0; i < independenceEvents.Count; i++)
                RecordCampaignEvent(independenceEvents[i]);
            ReconcileCampaignArmyPolitics();
            bool declaredWar = false;
            bool existingWar = warSystem != null &&
                warSystem.GetActiveWar("PLAYER", formerOverlord) != null;
            string warReason = string.Empty;
            if (existingWar) declaredWar = true;
            else if (warSystem != null && territoryWorld != null &&
                PrototypeWarSystem.HasSharedRealmFrontier(
                    factionHierarchy, territoryWorld, "PLAYER", formerOverlord))
                declaredWar = warSystem.DeclareWar(factionHierarchy, territoryWorld,
                    "PLAYER", formerOverlord, territoryWorld.turn, out warReason);
            if (declaredWar)
            {
                message = existingWar
                    ? "Independence declared. The existing war against " + formerOverlord + " continues."
                    : "Independence declared. War has begun against " + formerOverlord + ".";
                RecordCampaignEvent("PLAYER declared independence and entered war with " + formerOverlord + ".");
            }
            else
            {
                message = "Independence restored from " + formerOverlord +
                    (string.IsNullOrEmpty(warReason) ? "." : ". No border war: " + warReason);
                RecordCampaignEvent("PLAYER peacefully regained independence from " + formerOverlord + ".");
            }
            return true;
        }

        public bool TryPlayerReleaseVassal(string vassalId, out string message)
        {
            if (!IsCampaignRunning())
            {
                message = "The campaign has ended.";
                return false;
            }
            List<string> releaseEvents;
            string releaseReason;
            if (!PrototypePoliticalTransitionSystem.TryReleaseVassal(
                factionHierarchy, warSystem, diplomacySystem, "PLAYER", vassalId,
                territoryWorld == null ? 0 : territoryWorld.turn,
                out releaseEvents, out releaseReason))
            {
                message = "Selected faction is not your direct vassal: " + releaseReason;
                return false;
            }
            for (int i = 0; i < releaseEvents.Count; i++)
                RecordCampaignEvent(releaseEvents[i]);
            ReconcileCampaignArmyPolitics();
            message = vassalId + " is now an independent sovereign.";
            return true;
        }

        public string GetPlayerVassalSummary()
        {
            if (factionHierarchy == null) return "REALM: unavailable";
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            if (player == null) return "REALM: unavailable";
            if (!string.IsNullOrEmpty(player.overlordId) && player.vassalTerms != null)
                return "VASSAL OF " + player.overlordId + "  |  DISCONTENT " +
                    player.vassalTerms.discontent + "  |  POLICY " + player.vassalTerms.policy +
                    "\nREALM WAR: " + (warSystem == null ? "unavailable" :
                        warSystem.GetFactionWarSummary(factionHierarchy, "PLAYER"));
            List<PrototypeFaction> members = factionHierarchy.GetRealmMembers("PLAYER");
            var summaries = new List<string>();
            for (int i = 0; i < members.Count; i++)
            {
                PrototypeFaction vassal = members[i];
                if (vassal == null || vassal.isPlayer || vassal.vassalTerms == null) continue;
                int depth = 1;
                string parentId = vassal.overlordId;
                var visited = new HashSet<string>();
                while (!string.IsNullOrEmpty(parentId) && parentId != "PLAYER" &&
                    visited.Add(parentId) && depth < 32)
                {
                    PrototypeFaction parent = factionHierarchy.Find(parentId);
                    if (parent == null) break;
                    parentId = parent.overlordId;
                    depth++;
                }
                PrototypeVassalState state = PrototypeVassalRules.GetVassalState(vassal.vassalTerms.discontent);
                int army = 0;
                if (aiNationSimulation != null)
                    for (int n = 0; n < aiNationSimulation.Nations.Count; n++)
                        if (aiNationSimulation.Nations[n] != null &&
                            aiNationSimulation.Nations[n].factionId == vassal.factionId)
                        { army = aiNationSimulation.Nations[n].MilitaryStrength; break; }
                summaries.Add(new string(' ', Mathf.Clamp(depth - 1, 0, 8) * 2) +
                    vassal.factionId + "  " + state.ToString().ToUpperInvariant() +
                    "  DIS " + vassal.vassalTerms.discontent + "/100  " + vassal.vassalTerms.policy +
                    "  ARMY " + army + "  LAND " +
                    (territoryWorld == null ? 0 : territoryWorld.CountOwnedTiles(vassal.factionId)));
            }
            string realmWar = warSystem == null ? "unavailable" :
                warSystem.GetFactionWarSummary(factionHierarchy, "PLAYER");
            if (summaries.Count == 0)
                return "REALM VASSALS: none\nREALM WAR: " + realmWar;
            return "REALM VASSALS " + summaries.Count + "  |  DIRECT CAPACITY " +
                factionHierarchy.GetDirectVassals("PLAYER").Count + "/" +
                PrototypeVassalRules.GetMaxVassals(player.rank) + "\n" +
                string.Join("\n", summaries.ToArray()) + "\nREALM WAR: " + realmWar;
        }

        public static bool IsValidExternalSovereignTarget(
            PrototypeFactionHierarchy hierarchy, string actorId, string targetId)
        {
            if (hierarchy == null || string.IsNullOrEmpty(actorId) ||
                string.IsNullOrEmpty(targetId) || actorId == targetId) return false;
            PrototypeFaction actor = hierarchy.Find(actorId);
            PrototypeFaction target = hierarchy.Find(targetId);
            if (actor == null || target == null || actor.isEliminated ||
                target.isEliminated || !actor.IsIndependent || !target.IsIndependent)
                return false;
            string actorRoot = hierarchy.GetPoliticalRoot(actorId);
            string targetRoot = hierarchy.GetPoliticalRoot(targetId);
            return !string.IsNullOrEmpty(actorRoot) && !string.IsNullOrEmpty(targetRoot) &&
                actorRoot != targetRoot;
        }

        public bool TryPlayerOfferVassalage(string targetFactionId, out string reason)
        {
            if (!IsCampaignRunning())
            {
                reason = "The campaign has ended.";
                return false;
            }
            if (!IsValidExternalSovereignTarget(factionHierarchy, "PLAYER", targetFactionId))
            {
                reason = "Vassalage requires a living, independent foreign sovereign.";
                return false;
            }
            if (territoryWorld == null ||
                !PrototypeWarSystem.HasSharedRealmFrontier(
                    factionHierarchy, territoryWorld, "PLAYER", targetFactionId))
            {
                reason = "Vassalage requires a neighboring sovereign.";
                return false;
            }
            PrototypeFaction candidate = factionHierarchy.Find(targetFactionId);
            PrototypeFaction playerFaction = factionHierarchy.Find("PLAYER");
            if (candidate == null || candidate.isPlayer || playerFaction == null)
            {
                reason = "Invalid AI sovereign target.";
                return false;
            }
            factionHierarchy.RefreshRank("PLAYER");
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            int playerPower = army == null ? 0 : army.GetStrategicMilitaryStrength();
            int candidatePower = 1;
            if (aiNationSimulation != null)
                for (int i = 0; i < aiNationSimulation.Nations.Count; i++)
                    if (aiNationSimulation.Nations[i] != null &&
                        aiNationSimulation.Nations[i].factionId == targetFactionId)
                    { candidatePower = Mathf.Max(1, aiNationSimulation.Nations[i].MilitaryStrength); break; }
            var relationship = new PrototypeVassalRecord {
                vassalId = targetFactionId,
                policy = PrototypeTributePolicy.Standard,
                discontent = 0,
                powerRatio = playerPower / (float)candidatePower,
                hasExistingOverlord = !candidate.IsIndependent,
                overlordPrestigeHigher = playerFaction.prestige > candidate.prestige,
                isAdjacent = true,
                sharesEnemy = warSystem != null && warSystem.SharesActiveEnemy("PLAYER", targetFactionId),
                warPressure = warSystem != null && warSystem.IsFactionAtWar(targetFactionId) ? 25f : 0f
            };
            int score;
            List<string> transitionEvents;
            bool accepted = PrototypePoliticalTransitionSystem.TryAcceptIndependentVassal(
                factionHierarchy, warSystem, diplomacySystem, "PLAYER", targetFactionId,
                relationship, territoryWorld == null ? 0 : territoryWorld.turn,
                out score, out transitionEvents, out reason);
            if (accepted)
            {
                for (int i = 0; i < transitionEvents.Count; i++)
                    RecordCampaignEvent(transitionEvents[i]);
                ReconcileCampaignArmyPolitics();
                reason = "Vassal accepted. Acceptance score " + score + ".";
            }
            else reason += " (acceptance score " + score + ")";
            return accepted;
        }

        public bool TryPlayerOfferTreaty(string targetFactionId, PrototypeTreatyType treaty, out string reason)
        {
            if (!IsCampaignRunning())
            {
                reason = "The campaign has ended.";
                return false;
            }
            if (!IsValidExternalSovereignTarget(factionHierarchy, "PLAYER", targetFactionId))
            {
                reason = "Treaties require a living, independent foreign sovereign.";
                return false;
            }
            if (diplomacySystem == null) diplomacySystem = new PrototypeDiplomacySystem();
            int score;
            bool offered = diplomacySystem.TryOfferTreaty(factionHierarchy, territoryWorld, warSystem,
                "PLAYER", targetFactionId, treaty, territoryWorld == null ? 0 : territoryWorld.turn,
                out score, out reason);
            if (offered) RecordCampaignEvent("PLAYER formed " + treaty + " with " + targetFactionId + ".");
            return offered;
        }

        public bool TryPlayerBreakTreaty(string targetFactionId, out string reason)
        {
            if (!IsCampaignRunning())
            {
                reason = "The campaign has ended.";
                return false;
            }
            if (!IsValidExternalSovereignTarget(factionHierarchy, "PLAYER", targetFactionId))
            {
                reason = "Only a living foreign sovereign can be the other party to a treaty.";
                return false;
            }
            if (diplomacySystem == null)
            {
                reason = "Diplomacy system is unavailable.";
                return false;
            }
            bool broken = diplomacySystem.BreakTreaty("PLAYER", targetFactionId,
                territoryWorld == null ? 0 : territoryWorld.turn, out reason);
            if (broken) RecordCampaignEvent("PLAYER broke its treaty with " + targetFactionId + ".");
            return broken;
        }

        public PrototypeTreatyType GetPlayerTreaty(string targetFactionId)
        {
            return diplomacySystem == null ? PrototypeTreatyType.None :
                diplomacySystem.GetTreaty("PLAYER", targetFactionId, territoryWorld == null ? 0 : territoryWorld.turn);
        }

        public int GetPlayerRelationScore(string targetFactionId)
        {
            return diplomacySystem == null ? 0 : diplomacySystem.GetRelationScore("PLAYER", targetFactionId);
        }

        public string GetPlayerDiplomacySummary()
        {
            if (diplomacySystem == null) return "TREATIES: unavailable";
            int currentTurn = territoryWorld == null ? 0 : territoryWorld.turn;
            return diplomacySystem.GetSummaryForFaction("PLAYER", currentTurn) + "\n" +
                diplomacySystem.GetDetailedSummaryForFaction("PLAYER", currentTurn);
        }

        public bool TryPlayerDeclareWar(string targetFactionId, out string reason)
        {
            if (!IsCampaignRunning())
            {
                reason = "The campaign has ended.";
                return false;
            }
            if (!IsValidExternalSovereignTarget(factionHierarchy, "PLAYER", targetFactionId))
            {
                reason = "War can only be declared against a living, independent foreign sovereign.";
                return false;
            }
            if (diplomacySystem != null && diplomacySystem.BlocksWar("PLAYER", targetFactionId,
                territoryWorld == null ? 0 : territoryWorld.turn))
            {
                reason = "An active diplomatic treaty prevents war. Break the treaty first.";
                return false;
            }
            if (warSystem == null) warSystem = new PrototypeWarSystem();
            bool declared = warSystem.DeclareWar(factionHierarchy, territoryWorld,
                "PLAYER", targetFactionId, territoryWorld == null ? 0 : territoryWorld.turn, out reason);
            if (declared) RecordCampaignEvent("PLAYER declared war on " + targetFactionId + ".");
            return declared;
        }

        private void TryApplyPlayerVictorySubmission(string targetFactionId,
            PrototypeWarRecord endedWar, bool sharesFrontierBeforePeace)
        {
            if (factionHierarchy == null || territoryWorld == null || endedWar == null ||
                string.IsNullOrEmpty(targetFactionId) || endedWar.isActive ||
                endedWar.endedTurn != territoryWorld.turn) return;
            bool playerWasAttacker = endedWar.attackerId == "PLAYER" &&
                endedWar.defenderId == targetFactionId;
            bool playerWasDefender = endedWar.defenderId == "PLAYER" &&
                endedWar.attackerId == targetFactionId;
            if (!playerWasAttacker && !playerWasDefender) return;
            bool playerWon = playerWasAttacker
                ? endedWar.outcome == PrototypeWarOutcome.AttackerVictory
                : endedWar.outcome == PrototypeWarOutcome.DefenderVictory;
            if (!playerWon) return;
            int playerScore = playerWasAttacker ? endedWar.warScore : -endedWar.warScore;
            if (playerScore < 35)
            {
                RecordCampaignEvent(targetFactionId +
                    " remained independent; the player's victory was not decisive enough for submission.");
                return;
            }
            int acceptanceScore;
            string submissionReason;
            if (factionHierarchy.TryAcceptDefeatedVassal("PLAYER", targetFactionId,
                playerScore, sharesFrontierBeforePeace, out acceptanceScore, out submissionReason))
            {
                RecordCampaignEvent(targetFactionId + " submitted to PLAYER after defeat " +
                    "(acceptance " + acceptanceScore + ").");
                SyncAiFactionProgress();
            }
            else
            {
                RecordCampaignEvent(targetFactionId + " remained independent after the peace settlement: " +
                    submissionReason);
            }
        }

        private PrototypeWarRecord FindPlayerEndedWar(string targetFactionId)
        {
            if (warSystem == null || territoryWorld == null || string.IsNullOrEmpty(targetFactionId))
                return null;
            for (int i = warSystem.Wars.Count - 1; i >= 0; i--)
            {
                PrototypeWarRecord war = warSystem.Wars[i];
                if (war == null || war.isActive || war.endedTurn != territoryWorld.turn) continue;
                if ((war.attackerId == "PLAYER" && war.defenderId == targetFactionId) ||
                    (war.attackerId == targetFactionId && war.defenderId == "PLAYER"))
                    return war;
            }
            return null;
        }

        public bool TryPlayerMakePeace(string targetFactionId, out string reason)
        {
            if (!IsCampaignRunning())
            {
                reason = "The campaign has ended.";
                return false;
            }
            if (!IsValidExternalSovereignTarget(factionHierarchy, "PLAYER", targetFactionId))
            {
                reason = "Peace negotiations require a living, independent foreign sovereign.";
                return false;
            }
            if (warSystem == null || territoryWorld == null)
            {
                reason = "War system is unavailable.";
                return false;
            }
            bool sharesFrontierBeforePeace = PrototypeWarSystem.HasSharedRealmFrontier(
                factionHierarchy, territoryWorld, "PLAYER", targetFactionId);
            bool concluded = warSystem.TryConcludePeace("PLAYER", targetFactionId, territoryWorld,
                -1, -1, territoryWorld.turn, out reason);
            if (concluded)
            {
                PrototypeWarRecord endedWar = FindPlayerEndedWar(targetFactionId);
                TryApplyPlayerVictorySubmission(targetFactionId, endedWar, sharesFrontierBeforePeace);
                List<string> peaceDiplomacyEvents =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                for (int i = 0; i < peaceDiplomacyEvents.Count; i++)
                    RecordCampaignEvent(peaceDiplomacyEvents[i]);
                ReconcileCampaignArmyPolitics();
                RecordCampaignEvent("PLAYER concluded peace with " + targetFactionId + ".");
            }
            return concluded;
        }

        public bool TryPlayerMakePeaceWithBorderTransfer(string targetFactionId, out string reason)
        {
            if (!IsCampaignRunning())
            {
                reason = "The campaign has ended.";
                return false;
            }
            if (!IsValidExternalSovereignTarget(factionHierarchy, "PLAYER", targetFactionId))
            {
                reason = "Border peace requires a living, independent foreign sovereign.";
                return false;
            }
            if (warSystem == null || territoryWorld == null)
            {
                reason = "War system is unavailable.";
                return false;
            }
            bool sharesFrontierBeforePeace = PrototypeWarSystem.HasSharedRealmFrontier(
                factionHierarchy, territoryWorld, "PLAYER", targetFactionId);
            int settlementsBefore = CountPlayerRealmSettlements();
            bool concluded = warSystem.TryConcludeRealmPeaceWithBorderTransfer(
                factionHierarchy, "PLAYER", targetFactionId,
                territoryWorld, territoryWorld.turn, out reason);
            if (concluded)
            {
                PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
                if (player != null && CountPlayerRealmSettlements() > settlementsBefore)
                    player.prestige += 12;
                SyncPlayerFactionProgress();
                SyncAiFactionProgress();
                BuildTerritoryBorders();
                PrototypeWarRecord endedWar = FindPlayerEndedWar(targetFactionId);
                TryApplyPlayerVictorySubmission(targetFactionId, endedWar, sharesFrontierBeforePeace);
                List<string> peaceDiplomacyEvents =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                for (int i = 0; i < peaceDiplomacyEvents.Count; i++)
                    RecordCampaignEvent(peaceDiplomacyEvents[i]);
                ReconcileCampaignArmyPolitics();
                RecordCampaignEvent("PLAYER concluded peace with " + targetFactionId +
                    " through a border settlement.");
            }
            return concluded;
        }

        public string GetFactionWarQueueSummary(string factionId)
        {
            if (warSystem == null || factionHierarchy == null ||
                string.IsNullOrEmpty(factionId))
                return "WAR QUEUE: unavailable";
            PrototypeFaction faction = factionHierarchy.Find(factionId);
            if (faction == null || faction.isEliminated)
                return "WAR QUEUE: faction unavailable";
            string rootId = factionHierarchy.GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId))
                return "WAR QUEUE: no sovereign realm";
            PrototypeWarRecord primary = warSystem.GetActiveWarForFaction(factionHierarchy, rootId);
            List<PrototypeWarRecord> queued = warSystem.GetQueuedWarsForFaction(factionHierarchy, rootId);
            if (primary == null && queued.Count == 0) return rootId + "  |  NO ACTIVE FRONTS";
            string summary = rootId + "  |  PRIMARY ";
            summary += primary == null ? "NONE" :
                (primary.attackerId == rootId ? primary.defenderId : primary.attackerId) +
                " (TURN " + primary.declaredTurn + ")";
            summary += "  |  QUEUED " + queued.Count;
            PrototypeWarRecord nextQueued = warSystem.GetNextQueuedWarForFaction(
                factionHierarchy, rootId);
            if (nextQueued != null)
                summary += "  |  NEXT " + (nextQueued.attackerId == rootId
                    ? nextQueued.defenderId : nextQueued.attackerId);
            for (int i = 0; i < queued.Count; i++)
            {
                PrototypeWarRecord war = queued[i];
                string opponent = war.attackerId == rootId ? war.defenderId : war.attackerId;
                summary += "  |  " + (i + 1) + ". " + opponent +
                    " (TURN " + war.declaredTurn + ")";
            }
            return summary;
        }

        public string GetPlayerWarSummary()
        {
            return warSystem == null ? "No active wars" : warSystem.GetFactionWarSummary(factionHierarchy, "PLAYER");
        }

        public bool AddFactionWarScore(string sideId, string opponentId, int scoreDelta)
        {
            return warSystem != null && factionHierarchy != null &&
                warSystem.AddRealmWarScore(factionHierarchy, sideId, opponentId, scoreDelta);
        }

        public int GetCurrentCampaignTurn()
        {
            return territoryWorld == null ? 0 : territoryWorld.turn;
        }

        public bool IsCampaignRunning()
        {
            return campaignEndgame == null ||
                campaignEndgame.outcome == PrototypeCampaignOutcome.InProgress;
        }

        public bool CanPlayerCallVassalStrike()
        {
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            return IsCampaignRunning() && player != null && !player.isEliminated &&
                player.rank != PrototypeRulerRank.Lord &&
                factionHierarchy.GetDirectVassals("PLAYER").Count > 0;
        }

        public PrototypeForce PreparePlayerVassalStrike(string targetFactionId,
            out List<PrototypeVassalDispatchRecord> dispatches)
        {
            if (!CanPlayerCallVassalStrike())
            {
                dispatches = new List<PrototypeVassalDispatchRecord>();
                return new PrototypeForce();
            }
            if (factionHierarchy == null || string.IsNullOrEmpty(targetFactionId))
            {
                dispatches = new List<PrototypeVassalDispatchRecord>();
                return new PrototypeForce();
            }
            string opponentRoot = factionHierarchy.GetPoliticalRoot(targetFactionId);
            if (string.IsNullOrEmpty(opponentRoot))
            {
                dispatches = new List<PrototypeVassalDispatchRecord>();
                return new PrototypeForce();
            }
            if (campaignArmySystem == null) campaignArmySystem = new PrototypeCampaignArmySystem();
            return campaignArmySystem.PrepareVassalStrike(factionHierarchy,
                aiNationSimulation == null ? null : aiNationSimulation.Nations, warSystem,
                "PLAYER", opponentRoot, territoryWorld == null ? 0 : territoryWorld.turn,
                territoryWorld == null ? seed : territoryWorld.seed, out dispatches,
                !factionHierarchy.Find("PLAYER").IsIndependent);
        }

        public void ApplyPlayerVassalStrikeLosses(List<PrototypeVassalDispatchRecord> dispatches, float lossRatio)
        {
            if (campaignArmySystem != null && aiNationSimulation != null)
            {
                int casualties = campaignArmySystem.ApplyVassalStrikeLosses(dispatches,
                    aiNationSimulation.Nations, factionHierarchy, lossRatio);
                if (casualties > 0)
                    RecordCampaignEvent("PLAYER vassal levies suffered " + casualties +
                        " casualties; affected vassals' discontent increased.");
                SyncAiFactionProgress();
                UpdateCampaignArmyMarkers();
            }
        }

        public PrototypeForce PrepareEnemyVassalDefense(string targetFactionId,
            out List<PrototypeVassalDispatchRecord> dispatches)
        {
            dispatches = new List<PrototypeVassalDispatchRecord>();
            if (!IsCampaignRunning() || campaignArmySystem == null ||
                aiNationSimulation == null || factionHierarchy == null ||
                warSystem == null || !IsPlayerAtWarWith(targetFactionId))
                return new PrototypeForce();
            string defenderRoot = factionHierarchy.GetPoliticalRoot(targetFactionId);
            if (string.IsNullOrEmpty(defenderRoot) || defenderRoot == "PLAYER")
                return new PrototypeForce();
            return campaignArmySystem.PrepareVassalStrike(factionHierarchy,
                aiNationSimulation.Nations, warSystem, defenderRoot, "PLAYER",
                territoryWorld == null ? 0 : territoryWorld.turn,
                territoryWorld == null ? seed : territoryWorld.seed, out dispatches);
        }

        public int ApplyEnemyVassalDefenseLosses(
            List<PrototypeVassalDispatchRecord> dispatches, float lossRatio)
        {
            if (campaignArmySystem == null || aiNationSimulation == null) return 0;
            int casualties = campaignArmySystem.ApplyVassalStrikeLosses(dispatches,
                aiNationSimulation.Nations, factionHierarchy, lossRatio);
            if (casualties > 0)
                RecordCampaignEvent("Enemy vassal defenders suffered " + casualties +
                    " casualties; their discontent increased.");
            SyncAiFactionProgress();
            UpdateCampaignArmyMarkers();
            return casualties;
        }

        public string GetSelectedFrontlineSummary()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return "FRONTLINE  Select a territory to inspect its defenses.";
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null) return "FRONTLINE  No territory selected.";
            int spearmen = Mathf.Max(0, tile.garrisonSpearmen);
            int archers = Mathf.Max(0, tile.garrisonArchers);
            string summary = "LOCAL DEFENSE  " + spearmen + " SPEAR / " + archers +
                " ARCHER  |  WALL " + Mathf.Max(0, tile.wallLevel) +
                "  WORKS " + Mathf.Max(0, tile.buildingLevel) +
                "  LOYALTY " + Mathf.Clamp(tile.loyalty, 0, 100);
            if (campaignArmySystem == null || warSystem == null || factionHierarchy == null)
                return summary;
            int nearby = 0;
            for (int i = 0; i < campaignArmySystem.Armies.Count; i++)
            {
                PrototypeCampaignArmyState army = campaignArmySystem.Armies[i];
                if (army == null || string.IsNullOrEmpty(army.factionId) ||
                    factionHierarchy.GetPoliticalRoot(army.factionId) == "PLAYER" ||
                    warSystem.GetActiveWarForFaction(factionHierarchy, "PLAYER") == null ||
                    warSystem.GetActiveWarForFaction(factionHierarchy, army.factionId) !=
                        warSystem.GetActiveWarForFaction(factionHierarchy, "PLAYER"))
                    continue;
                int distance = Mathf.Abs(army.tileX - selectedTerritoryX) +
                    Mathf.Abs(army.tileZ - selectedTerritoryZ);
                if (distance > 1) continue;
                nearby++;
                if (nearby <= 2)
                    summary += "\nHOSTILE FIELD ARMY  " + army.factionId +
                        "  " + army.order.ToString().ToUpperInvariant() +
                        "  [" + army.tileX + "," + army.tileZ + "]";
            }
            if (nearby == 0) summary += "\nHOSTILE FIELD ARMY  None adjacent";
            else if (nearby > 2) summary += "\n+" + (nearby - 2) + " additional hostile armies nearby";
            return summary;
        }

        public string GetCampaignArmySummary()
        {
            return campaignArmySystem == null ? "CAMPAIGN ARMIES: unavailable" : campaignArmySystem.GetSummary();
        }

        public string GetCampaignEndgameSummary()
        {
            if (campaignEndgame == null) return "CAMPAIGN: unavailable";
            return campaignEndgame.outcome.ToString().ToUpperInvariant() +
                "  |  TURN " + campaignEndgame.elapsedTurns + "  |  " + campaignEndgame.message;
        }

        public string GetPlayerCampaignObjectiveSummary()
        {
            if (campaignEndgame != null && campaignEndgame.outcome != PrototypeCampaignOutcome.InProgress)
                return "CAMPAIGN RESULT  " + campaignEndgame.message;
            if (factionHierarchy == null || territoryWorld == null)
                return "VICTORY PATH  Campaign state is unavailable.";

            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            if (player == null || player.isEliminated)
                return "VICTORY PATH  Your realm has fallen.";
            var coalition = new List<string>();
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction != null && !faction.isEliminated &&
                    factionHierarchy.GetPoliticalRoot(faction.factionId) == "PLAYER")
                    coalition.Add(faction.factionId);
            }

            int climateZones = territoryWorld.CountCoalitionSettledClimateZones(coalition);
            int rivalRealms = 0;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction == null || faction.isEliminated || coalition.Contains(faction.factionId))
                    continue;
                if (territoryWorld.CountOwnedTiles(faction.factionId) > 0 ||
                    (campaignArmySystem != null && campaignArmySystem.FindArmy(faction.factionId) != null))
                    rivalRealms++;
            }

            PrototypeRulerProfile profile = player.profile ?? new PrototypeRulerProfile();
            string rankRequirements = "KING REQUIREMENTS  Settlements " +
                player.controlledSettlements + "/" + PrototypeVassalRules.KingSettlementsRequired +
                "  |  Regions " + player.controlledRegions + "/" +
                PrototypeVassalRules.KingRegionsRequired + "  |  Prestige " + player.prestige +
                "/" + PrototypeVassalRules.KingPrestigeRequired + "  |  Family heirlooms " +
                profile.familyHeirlooms + "/" + PrototypeVassalRules.KingFamilyHeirloomsRequired +
                "  |  Imperial heirlooms " + profile.imperialHeirlooms + "/" +
                PrototypeVassalRules.KingImperialHeirloomsRequired;
            string nextStep = player.rank != PrototypeRulerRank.King
                ? "NEXT  Complete the KING rank requirements shown above."
                : climateZones < 4
                    ? "NEXT  Establish settlements across all four climate zones."
                    : rivalRealms > 0
                        ? "NEXT  Defeat every rival realm and its remaining field armies."
                        : "NEXT  All victory conditions are met; the campaign will conclude on its next evaluation.";
            return "VICTORY PATH  RANK " + player.rank.ToString().ToUpperInvariant() +
                " / KING  |  CLIMATE " + climateZones + "/4  |  RIVAL REALMS " + rivalRealms +
                "\n" + rankRequirements + "\n" + nextStep;
        }

        public string GetPlayerClimateCoverage()
        {
            if (territoryWorld == null || factionHierarchy == null) return "CLIMATE: unavailable";
            var coalition = new List<string>();
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction != null && !faction.isEliminated &&
                    factionHierarchy.GetPoliticalRoot(faction.factionId) == "PLAYER")
                    coalition.Add(faction.factionId);
            }
            return territoryWorld.GetCoalitionClimateCoverage(coalition);
        }

        public string GetWarSystemSummary()
        {
            return warSystem == null ? "WAR SYSTEM: unavailable" : warSystem.GetSummary();
        }

        private void InitializePrototypeEconomy()
        {
            for (int regionZ = 0; regionZ < 3; regionZ++)
            for (int regionX = 0; regionX < 3; regionX++)
            {
                float food = 0f, wood = 0f, stone = 0f, iron = 0f;
                int samples = 0;
                float regionWidth = mapSize * cellSize / 3f;
                for (int sz = 0; sz < 5; sz++)
                for (int sx = 0; sx < 5; sx++)
                {
                    float x = (regionX + (sx + 0.5f) / 5f) * regionWidth;
                    float z = (regionZ + (sz + 0.5f) / 5f) * regionWidth;
                    if (!IsLandAt(x, z)) continue;
                    float elevation = HeightAt(x, z);
                    float moisture = MoistureAt(x, z);
                    float fertile = 1f - Mathf.Clamp01((elevation - 0.8f) / 7f);
                    food += 0.5f + fertile * 1.6f + moisture * 0.8f;
                    wood += 0.25f + moisture * 2.1f;
                    stone += 0.2f + Mathf.Clamp01(elevation / 9f) * 1.4f;
                    iron += 0.05f + Mathf.Clamp01((elevation - 1.5f) / 8f) * 0.8f;
                    samples++;
                }
                regionEconomies[regionZ * 3 + regionX] = new PrototypeRegionEconomy
                {
                    foodPerHour = food,
                    woodPerHour = wood,
                    stonePerHour = stone,
                    ironPerHour = iron,
                    goldPerHour = samples > 0 ? 0.45f : 0f
                };
            }

            // Legacy 3x3 province data is retained for save compatibility only.
            // New campaign production comes exclusively from settlement facilities.
        }

        private void TickPrototypeEconomy()
        {
            if (territoryWorld != null) territoryWorld.AdvanceSettlementEconomyHour("PLAYER");
            PrototypeResourceBundle production = GetPlayerHourlyProduction();
            // Wood, stone, iron and food are now settled into each village store by
            // PrototypeTerritoryWorld.AdvanceSettlementEconomyHour. Only gold remains
            // a realm-wide treasury balance.
            fractionalProduction[4] += production.gold;
            goldStock += Mathf.FloorToInt(fractionalProduction[4]);
            fractionalProduction[4] %= 1f;

            fractionalFoodUpkeep += playerFoodUpkeepPerHour;
            int fieldFoodConsumed = Mathf.FloorToInt(fractionalFoodUpkeep);
            fractionalFoodUpkeep %= 1f;
            if (fieldFoodConsumed > 0 && territoryWorld != null)
            {
                PrototypeTerritoryTile capital = territoryWorld.GetFactionCapitalSettlement("PLAYER");
                if (capital != null)
                    capital.resourceFood = Mathf.Max(0, capital.resourceFood - fieldFoodConsumed);
            }
        }

        public bool SavePrototypeWorld()
        {
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            if (territoryWorld == null || factionHierarchy == null ||
                aiNationSimulation == null || warSystem == null || diplomacySystem == null ||
                campaignArmySystem == null || campaignEndgame == null ||
                army == null || regionEconomies == null || regionEconomies.Length != LegacyPrototypeRegionCount ||
                prototypeRegionOwners == null || prototypeRegionOwners.Length != LegacyPrototypeRegionCount ||
                fractionalProduction == null || fractionalProduction.Length != 5 ||
                campaignChronicle == null || !TerritoryRosterMatchesHierarchy() ||
                !IsValidCampaignEndgameState(campaignEndgame, territoryWorld == null ? 0 : territoryWorld.turn))
            {
                Debug.LogWarning("ELDORIA: campaign save skipped because the world state is incomplete or inconsistent.");
                return false;
            }
            List<string> integrityIssues = PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                factionHierarchy, territoryWorld, warSystem, diplomacySystem,
                campaignArmySystem, territoryWorld.turn,
                campaignEndgame.outcome == PrototypeCampaignOutcome.Defeat);
            if (integrityIssues.Count > 0)
            {
                int reportCount = Mathf.Min(4, integrityIssues.Count);
                Debug.LogWarning("ELDORIA: campaign save skipped because cross-system integrity failed: " +
                    string.Join(" | ", integrityIssues.GetRange(0, reportCount).ToArray()));
                return false;
            }
            var save = new PrototypeWorldSaveData
            {
                saveVersion = 8,
                fractionalProduction = (float[])fractionalProduction.Clone(),
                fractionalFoodUpkeep = fractionalFoodUpkeep,
                campaignChronicle = campaignChronicle.ToArray(),
                owners = (string[])prototypeRegionOwners.Clone(),
                wood = woodStock,
                stone = stoneStock,
                iron = ironStock,
                food = foodStock,
                gold = goldStock,
                farmLevels = new int[LegacyPrototypeRegionCount],
                lumberLevels = new int[LegacyPrototypeRegionCount],
                quarryLevels = new int[LegacyPrototypeRegionCount],
                mineLevels = new int[LegacyPrototypeRegionCount],
                marketLevels = new int[LegacyPrototypeRegionCount],
                factions = factionHierarchy == null ? null : factionHierarchy.CreateSaveCopy(),
                aiNations = aiNationSimulation == null ? null : aiNationSimulation.CreateSaveCopy(),
                worldMapSize = mapSize, worldCellSize = cellSize, worldHeightScale = heightScale,
                worldNoiseScale = noiseScale, worldSeed = seed, worldTreeCount = treeCount,
                startingFactionCount = startingFactionCount,
                scenarioDifficulty = scenarioDifficulty,
                territoryWidth = territoryWorld == null ? 0 : territoryWorld.width,
                territoryHeight = territoryWorld == null ? 0 : territoryWorld.height,
                territorySeed = territoryWorld == null ? seed : territoryWorld.seed,
                territoryTurn = territoryWorld == null ? 0 : territoryWorld.turn,
                territoryFactionIds = territoryWorld == null ? null : new List<string>(territoryWorld.factionIds),
                territoryEliminatedFactionIds = territoryWorld == null ? null : territoryWorld.CreateEliminatedFactionSaveCopy(),
                territoryTiles = territoryWorld == null ? null : territoryWorld.CreateSaveCopy(),
                wars = warSystem == null ? null : warSystem.CreateSaveCopy(),
                diplomacy = diplomacySystem == null ? null : diplomacySystem.CreateSaveCopy(),
                campaignArmies = campaignArmySystem == null ? null : campaignArmySystem.CreateSaveCopy(),
                villageMarchOrders = villageMarchSystem == null ? null : villageMarchSystem.CreateSaveCopy(),
                campaignEndgame = campaignEndgame
            };
            for (int i = 0; i < regionEconomies.Length; i++)
            {
                PrototypeRegionEconomy economy = regionEconomies[i];
                if (economy == null) continue;
                save.farmLevels[i] = economy.farmLevel;
                save.lumberLevels[i] = economy.lumberLevel;
                save.quarryLevels[i] = economy.quarryLevel;
                save.mineLevels[i] = economy.mineLevel;
                save.marketLevels[i] = economy.marketLevel;
            }
            army.WriteSaveData(save);
            PrototypeEnemyGarrison garrison = FindFirstObjectByType<PrototypeEnemyGarrison>();
            if (garrison != null) garrison.WriteSaveData(save);
            string json = JsonUtility.ToJson(save);
            string savePath = GetPrototypeSavePath();
            string backupPath = savePath + ".bak";
            string tempPath = savePath + ".tmp";
            try
            {
                System.IO.Directory.CreateDirectory(Application.persistentDataPath);
                using (var stream = new System.IO.FileStream(tempPath, System.IO.FileMode.Create,
                    System.IO.FileAccess.Write, System.IO.FileShare.None))
                using (var writer = new System.IO.StreamWriter(stream))
                {
                    writer.Write(json);
                    writer.Flush();
                    stream.Flush(true);
                }
                if (System.IO.File.Exists(savePath))
                {
                    // Keep the last known-good save before atomically replacing it.
                    System.IO.File.Copy(savePath, backupPath, true);
                    System.IO.File.Replace(tempPath, savePath, null);
                }
                else
                    System.IO.File.Move(tempPath, savePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("ELDORIA: campaign save failed; the previous save was preserved. " + exception.Message);
                try
                {
                    if (System.IO.File.Exists(tempPath)) System.IO.File.Delete(tempPath);
                }
                catch (System.Exception cleanupException)
                {
                    Debug.LogWarning("ELDORIA: temporary save cleanup failed. " + cleanupException.Message);
                }
                return false;
            }
            lastAutosavedTurn = territoryWorld.turn;
            return true;
        }

        private bool TryDeserializePrototypeSave(string json, out PrototypeWorldSaveData save)
        {
            save = null;
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                save = JsonUtility.FromJson<PrototypeWorldSaveData>(json);
            }
            catch (System.Exception)
            {
                save = null;
                return false;
            }

            if (save == null || save.saveVersion > 8 ||
                !HasValidLegacyPrototypeRegionData(save) ||
                !ValidatePrototypeSaveBeforeRestore(save))
            {
                save = null;
                return false;
            }
            return true;
        }

        private static bool HasPrototypeSaveCandidate()
        {
            string savePath = GetPrototypeSavePath();
            return System.IO.File.Exists(savePath) ||
                System.IO.File.Exists(savePath + ".bak") ||
                PlayerPrefs.HasKey(PrototypeSaveKey);
        }

        private static string GetPrototypeSavePath()
        {
            return System.IO.Path.Combine(Application.persistentDataPath, "eldoria-campaign.json");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && territoryWorld != null && factionHierarchy != null)
                SavePrototypeWorld();
        }

        private void OnApplicationQuit()
        {
            if (territoryWorld != null && factionHierarchy != null)
                SavePrototypeWorld();
        }

        public bool LoadPrototypeWorld()
        {
            string savePath = GetPrototypeSavePath();
            string backupPath = savePath + ".bak";
            string json = null;
            PrototypeWorldSaveData save = null;
            bool importedLegacyPlayerPrefs = false;

            try
            {
                if (System.IO.File.Exists(savePath))
                    json = System.IO.File.ReadAllText(savePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("ELDORIA: primary campaign save could not be read; checking backup. " +
                    exception.Message);
            }

            bool loadedBackup = false;
            if (!TryDeserializePrototypeSave(json, out save))
            {
                string backupJson = null;
                try
                {
                    if (System.IO.File.Exists(backupPath))
                        backupJson = System.IO.File.ReadAllText(backupPath);
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning("ELDORIA: campaign backup could not be read. " + exception.Message);
                }

                if (TryDeserializePrototypeSave(backupJson, out save))
                {
                    json = backupJson;
                    loadedBackup = true;
                    Debug.LogWarning("ELDORIA: primary save was invalid; restored the previous known-good backup.");
                }
            }

            if (save == null && PlayerPrefs.HasKey(PrototypeSaveKey))
            {
                string legacyJson = PlayerPrefs.GetString(PrototypeSaveKey);
                if (TryDeserializePrototypeSave(legacyJson, out save))
                {
                    json = legacyJson;
                    importedLegacyPlayerPrefs = true;
                }
            }
            if (save == null) return false;

            if (loadedBackup)
            {
                try
                {
                    System.IO.File.Copy(backupPath, savePath, true);
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning("ELDORIA: recovered backup could not replace the damaged primary save. " +
                        exception.Message);
                }
            }

            if (save.saveVersion >= 4 && save.hasArmyDestination &&
                (float.IsNaN(save.armyDestination.x) || float.IsNaN(save.armyDestination.y) ||
                 float.IsNaN(save.armyDestination.z) || float.IsInfinity(save.armyDestination.x) ||
                 float.IsInfinity(save.armyDestination.y) || float.IsInfinity(save.armyDestination.z)))
                return false;
            if (save.saveVersion >= 4 && save.hasPendingCampaignAttack &&
                (save.pendingCampaignAttackX < 0 || save.pendingCampaignAttackZ < 0 ||
                 save.pendingCampaignAttackX >= save.territoryWidth ||
                 save.pendingCampaignAttackZ >= save.territoryHeight || !save.hasArmyDestination))
                return false;
            if (save.hasGarrisonState &&
                (float.IsNaN(save.garrisonPosition.x) || float.IsNaN(save.garrisonPosition.y) ||
                 float.IsNaN(save.garrisonPosition.z) || float.IsInfinity(save.garrisonPosition.x) ||
                 float.IsInfinity(save.garrisonPosition.y) || float.IsInfinity(save.garrisonPosition.z) ||
                 (save.enemyHasRetreatDestination &&
                  (float.IsNaN(save.retreatDestination.x) || float.IsNaN(save.retreatDestination.y) ||
                   float.IsNaN(save.retreatDestination.z) || float.IsInfinity(save.retreatDestination.x) ||
                   float.IsInfinity(save.retreatDestination.y) || float.IsInfinity(save.retreatDestination.z)))))
                return false;

            if (save.saveVersion >= 3)
            {
                if (save.fractionalProduction == null ||
                    save.fractionalProduction.Length != fractionalProduction.Length ||
                    float.IsNaN(save.fractionalFoodUpkeep) || float.IsInfinity(save.fractionalFoodUpkeep) ||
                    save.fractionalFoodUpkeep < 0f || save.fractionalFoodUpkeep >= 1f) return false;
                for (int i = 0; i < save.fractionalProduction.Length; i++)
                    if (float.IsNaN(save.fractionalProduction[i]) ||
                        float.IsInfinity(save.fractionalProduction[i]) ||
                        save.fractionalProduction[i] < 0f || save.fractionalProduction[i] >= 1f)
                        return false;
            }

            if (!ValidatePrototypeSaveBeforeRestore(save)) return false;

            if (save.worldMapSize > 0 && (save.worldMapSize < 32 || save.worldMapSize > 128)) return false;
            if (save.worldMapSize > 0)
            {
                bool regenerate = mapSize != save.worldMapSize ||
                    !Mathf.Approximately(cellSize, save.worldCellSize) ||
                    !Mathf.Approximately(heightScale, save.worldHeightScale) ||
                    !Mathf.Approximately(noiseScale, save.worldNoiseScale) ||
                    seed != save.worldSeed || treeCount != save.worldTreeCount;
                mapSize = Mathf.Clamp(save.worldMapSize, 32, 128);
                cellSize = Mathf.Max(0.2f, save.worldCellSize);
                heightScale = Mathf.Max(0f, save.worldHeightScale);
                noiseScale = Mathf.Max(0.001f, save.worldNoiseScale);
                seed = Mathf.Clamp(save.worldSeed, 0, 99999);
                treeCount = Mathf.Max(0, save.worldTreeCount);
                startingFactionCount = save.saveVersion >= 6
                    ? Mathf.Clamp(save.startingFactionCount, 2, 100)
                    : save.startingFactionCount >= 2 && save.startingFactionCount <= 100
                        ? save.startingFactionCount : 30;
                scenarioDifficulty = save.saveVersion >= 6
                    ? Mathf.Clamp(save.scenarioDifficulty, 0, 2) : 1;
                if (regenerate) Generate();
            }

            if (save.factions != null)
            {
                if (factionHierarchy == null) factionHierarchy = new PrototypeFactionHierarchy();
                if (!factionHierarchy.Restore(save.factions)) return false;
            }
            campaignEndgame = save.campaignEndgame ?? new PrototypeCampaignEndgameState();
            if (!IsValidCampaignEndgameState(campaignEndgame, save.territoryTurn))
                return false;

            if (territoryWorld == null) territoryWorld = new PrototypeTerritoryWorld();
            if (save.territoryTiles == null)
                InitializeTerritoryWorld();
            else if (!territoryWorld.Restore(save.territoryWidth, save.territoryHeight,
                save.territorySeed, save.territoryTurn, save.territoryFactionIds, save.territoryTiles,
                save.territoryEliminatedFactionIds))
                return false;
            if (save.saveVersion < 2) MigrateLegacyCampaignTerritory();
            campaignChronicle.Clear();
            if (save.campaignChronicle != null)
                for (int i = 0; i < Mathf.Min(24, save.campaignChronicle.Length); i++)
                    if (!string.IsNullOrEmpty(save.campaignChronicle[i])) campaignChronicle.Add(save.campaignChronicle[i]);
            if (campaignChronicle.Count == 0) RecordCampaignEvent("Campaign restored from an earlier save.");
            if (territoryWorld == null || territoryWorld.width != mapSize || territoryWorld.height != mapSize ||
                !TerritoryRosterMatchesHierarchy()) return false;
            if (villageMarchSystem == null) villageMarchSystem = new PrototypeVillageMarchSystem();
            if (save.villageMarchOrders == null) villageMarchSystem = new PrototypeVillageMarchSystem();
            else if (!villageMarchSystem.Restore(save.villageMarchOrders, territoryWorld)) return false;

            if (aiNationSimulation == null) aiNationSimulation = new PrototypeAiNationSimulation();
            if (save.aiNations == null)
                aiNationSimulation.Initialize(factionHierarchy);
            else if (!aiNationSimulation.Restore(save.aiNations, factionHierarchy))
                return false;
            aiNationSimulation.SetDifficultyLevel(scenarioDifficulty);
            SyncAiFactionProgress();
            SyncPlayerFactionProgress();

            if (warSystem == null) warSystem = new PrototypeWarSystem();
            if (save.wars == null) warSystem = new PrototypeWarSystem();
            else if (!warSystem.Restore(save.wars, factionHierarchy)) return false;
            if (diplomacySystem == null) diplomacySystem = new PrototypeDiplomacySystem();
            if (save.diplomacy == null) diplomacySystem = new PrototypeDiplomacySystem();
            else if (!diplomacySystem.Restore(save.diplomacy, factionHierarchy)) return false;
            if (campaignArmySystem == null) campaignArmySystem = new PrototypeCampaignArmySystem();
            if (save.campaignArmies == null) campaignArmySystem.Initialize(factionHierarchy, territoryWorld);
            else if (!campaignArmySystem.Restore(save.campaignArmies, factionHierarchy, territoryWorld)) return false;
            // Restore all political signatories before reconciling saved army orders.
            // A save may legitimately contain an army target from before a peace treaty
            // or a vassal transition; never resume that stale sovereign command.
            campaignArmySystem.ReconcilePoliticalOrders(factionHierarchy, warSystem, territoryWorld.turn);
            campaignArmySystem.ReconcilePositions(territoryWorld, factionHierarchy);

            // Rebuild terrain-derived base yields before applying saved upgrades.
            // This makes repeated Load operations idempotent instead of stacking bonuses.
            InitializePrototypeEconomy();
            gameSession.ResetCampaignClock();
            // Loading an older slot must reset the autosave guard to that slot's
            // timeline; otherwise a newer in-memory turn can suppress daily saves.
            lastAutosavedTurn = territoryWorld.turn;
            Time.timeScale = campaignEndgame.outcome == PrototypeCampaignOutcome.InProgress ? 1f : 0f;
            gameSession.PlayerEconomy.Reset();
            if (save.saveVersion >= 3)
            {
                Array.Copy(save.fractionalProduction, fractionalProduction, fractionalProduction.Length);
                fractionalFoodUpkeep = save.fractionalFoodUpkeep;
            }

            for (int i = 0; i < LegacyPrototypeRegionCount; i++)
            {
                string owner = save.owners[i];
                prototypeRegionOwners[i] = owner == "Player" || owner == "Hostile" ? owner : "Unclaimed";
                PrototypeRegionEconomy economy = regionEconomies[i];
                if (economy == null) continue;
                economy.farmLevel = Mathf.Max(0, save.farmLevels[i]);
                economy.lumberLevel = Mathf.Max(0, save.lumberLevels[i]);
                economy.quarryLevel = Mathf.Max(0, save.quarryLevels[i]);
                economy.mineLevel = Mathf.Max(0, save.mineLevels[i]);
                economy.marketLevel = Mathf.Max(0, save.marketLevels[i]);
                economy.foodPerHour += economy.farmLevel * 12f;
                economy.woodPerHour += economy.lumberLevel * 10f;
                economy.stonePerHour += economy.quarryLevel * 8f;
                economy.ironPerHour += economy.mineLevel * 5f;
                // Legacy market levels remain serialized, but no longer generate gold.
            }
            if (save.saveVersion < 2) EnsurePlayerStartingFarmLevels();
            woodStock = Mathf.Max(0, save.wood);
            stoneStock = Mathf.Max(0, save.stone);
            ironStock = Mathf.Max(0, save.iron);
            foodStock = Mathf.Max(0, save.food);
            goldStock = Mathf.Max(0, save.gold);
            if (save.saveVersion < 8)
            {
                territoryWorld.InitializeSettlementInventories("PLAYER",
                    new PrototypeResourceBundle { wood=woodStock, stone=stoneStock,
                        iron=ironStock, food=foodStock, gold=goldStock });
                if (aiNationSimulation != null)
                    for (int i = 0; i < aiNationSimulation.Nations.Count; i++)
                    {
                        PrototypeAiNationState nation = aiNationSimulation.Nations[i];
                        if (nation == null) continue;
                        territoryWorld.InitializeSettlementInventories(nation.factionId,
                            new PrototypeResourceBundle { wood=nation.wood, stone=nation.stone,
                                iron=nation.iron, food=nation.food, gold=nation.gold });
                    }
            }
            RefreshRegionBorders();
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            if (army != null) army.ReadSaveData(save);
            PrototypeEnemyGarrison garrison = FindFirstObjectByType<PrototypeEnemyGarrison>();
            if (garrison != null) garrison.ReadSaveData(save);
            BuildTerritoryBorders();
            UpdateCampaignArmyMarkers();
            FocusCameraOnPlayerCapital();
            if (importedLegacyPlayerPrefs) SavePrototypeWorld();
            return true;
        }

        private static bool IsValidCampaignEndgameState(
            PrototypeCampaignEndgameState state, int campaignTurn)
        {
            if (state == null || campaignTurn < 0 ||
                !Enum.IsDefined(typeof(PrototypeCampaignOutcome), state.outcome) ||
                state.endTurn < -1 || state.lastEvaluatedTurn < 0 ||
                state.elapsedTurns < 0 || state.lastEvaluatedTurn > campaignTurn ||
                state.elapsedTurns > campaignTurn)
                return false;

            if (state.outcome == PrototypeCampaignOutcome.InProgress)
                return state.endTurn == -1;

            return state.endTurn >= 0 && state.endTurn <= campaignTurn &&
                state.endTurn <= state.lastEvaluatedTurn;
        }

        private static bool HasValidLegacyPrototypeRegionData(PrototypeWorldSaveData save)
        {
            return save != null &&
                save.owners != null && save.owners.Length == LegacyPrototypeRegionCount &&
                save.farmLevels != null && save.farmLevels.Length == LegacyPrototypeRegionCount &&
                save.lumberLevels != null && save.lumberLevels.Length == LegacyPrototypeRegionCount &&
                save.quarryLevels != null && save.quarryLevels.Length == LegacyPrototypeRegionCount &&
                save.mineLevels != null && save.mineLevels.Length == LegacyPrototypeRegionCount &&
                save.marketLevels != null && save.marketLevels.Length == LegacyPrototypeRegionCount;
        }

        private bool ValidatePrototypeSaveBeforeRestore(PrototypeWorldSaveData save)
        {
            if (save == null || save.saveVersion < 0 || save.saveVersion > 7) return false;
            if (save.wood < 0 || save.stone < 0 || save.iron < 0 || save.food < 0 || save.gold < 0)
                return false;
            if (save.worldMapSize != 0 && (save.worldMapSize < 32 || save.worldMapSize > 128)) return false;
            if (save.worldMapSize > 0 &&
                (save.worldMapSize > 4096 || float.IsNaN(save.worldCellSize) ||
                 float.IsInfinity(save.worldCellSize) || save.worldCellSize <= 0f ||
                 float.IsNaN(save.worldHeightScale) || float.IsInfinity(save.worldHeightScale) ||
                 save.worldHeightScale < 0f || float.IsNaN(save.worldNoiseScale) ||
                 float.IsInfinity(save.worldNoiseScale) || save.worldNoiseScale <= 0f ||
                 save.worldSeed < 0 || save.worldSeed > 99999 || save.worldTreeCount < 0 ||
                 (save.saveVersion >= 6 &&
                  (save.startingFactionCount < 2 || save.startingFactionCount > 100))))
                return false;
            if (!HasValidLegacyPrototypeRegionData(save)) return false;
            for (int i = 0; i < LegacyPrototypeRegionCount; i++)
                if ((save.owners[i] != "Player" && save.owners[i] != "Hostile" &&
                     save.owners[i] != "Unclaimed") || save.farmLevels[i] < 0 ||
                    save.lumberLevels[i] < 0 || save.quarryLevels[i] < 0 ||
                    save.mineLevels[i] < 0 || save.marketLevels[i] < 0)
                    return false;
            if (save.saveVersion >= 3)
            {
                if (fractionalProduction == null || save.fractionalProduction == null) return false;
                if (save.fractionalProduction.Length != fractionalProduction.Length) return false;
                if (float.IsNaN(save.fractionalFoodUpkeep)) return false;
                if (float.IsInfinity(save.fractionalFoodUpkeep)) return false;
                if (save.fractionalFoodUpkeep < 0f || save.fractionalFoodUpkeep >= 1f) return false;

                for (int i = 0; i < save.fractionalProduction.Length; i++)
                {
                    float fraction = save.fractionalProduction[i];
                    if (float.IsNaN(fraction) || float.IsInfinity(fraction)) return false;
                    if (fraction < 0f || fraction >= 1f) return false;
                }
            }
            if (save.saveVersion >= 4)
            {
                bool invalidArmyDestination = save.hasArmyDestination &&
                    (float.IsNaN(save.armyDestination.x) ||
                     float.IsNaN(save.armyDestination.y) ||
                     float.IsNaN(save.armyDestination.z) ||
                     float.IsInfinity(save.armyDestination.x) ||
                     float.IsInfinity(save.armyDestination.y) ||
                     float.IsInfinity(save.armyDestination.z));
                bool invalidPendingAttack = save.hasPendingCampaignAttack &&
                    (!save.hasArmyDestination ||
                     save.pendingCampaignAttackX < 0 ||
                     save.pendingCampaignAttackZ < 0 ||
                     save.pendingCampaignAttackX >= save.territoryWidth ||
                     save.pendingCampaignAttackZ >= save.territoryHeight);
                if (invalidArmyDestination || invalidPendingAttack) return false;
            }

            if (save.hasGarrisonState)
            {
                bool invalidGarrisonPosition =
                    float.IsNaN(save.garrisonPosition.x) ||
                    float.IsNaN(save.garrisonPosition.y) ||
                    float.IsNaN(save.garrisonPosition.z) ||
                    float.IsInfinity(save.garrisonPosition.x) ||
                    float.IsInfinity(save.garrisonPosition.y) ||
                    float.IsInfinity(save.garrisonPosition.z);
                bool invalidRetreatDestination = save.enemyHasRetreatDestination &&
                    (float.IsNaN(save.retreatDestination.x) ||
                     float.IsNaN(save.retreatDestination.y) ||
                     float.IsNaN(save.retreatDestination.z) ||
                     float.IsInfinity(save.retreatDestination.x) ||
                     float.IsInfinity(save.retreatDestination.y) ||
                     float.IsInfinity(save.retreatDestination.z));
                bool invalidEnemyForce = save.enemySpearman < 0 ||
                    save.enemyArcher < 0 || save.enemyCavalry < 0 ||
                    save.enemyRam < 0 || save.enemyCatapult < 0 ||
                    save.enemyWallLevel < 0 || save.enemyBuildingLevel < 0 ||
                    save.enemyLoyalty < 0 || save.enemyLoyalty > 100 ||
                    save.enemyInitialForceTotal < 0;
                if (invalidGarrisonPosition || invalidRetreatDestination || invalidEnemyForce)
                    return false;
            }
            if ((save.hasArmyDestination || save.hasPendingCampaignAttack) && !save.hasArmyState)
                return false;
            if (save.hasArmyState && (float.IsNaN(save.armyPosition.x) ||
                float.IsNaN(save.armyPosition.y) || float.IsNaN(save.armyPosition.z) ||
                float.IsInfinity(save.armyPosition.x) || float.IsInfinity(save.armyPosition.y) ||
                float.IsInfinity(save.armyPosition.z) || save.playerSpearman < 0 ||
                save.playerArcher < 0 || save.playerCavalry < 0 || save.playerRam < 0 ||
                save.playerCatapult < 0))
                return false;
            if (save.campaignEndgame != null &&
                !IsValidCampaignEndgameState(save.campaignEndgame, save.territoryTurn))
                return false;

            PrototypeFactionHierarchy candidateHierarchy = new PrototypeFactionHierarchy();
            List<PrototypeFaction> factionCopy = save.factions;
            if (factionCopy == null && factionHierarchy != null)
                factionCopy = factionHierarchy.CreateSaveCopy();
            if (factionCopy == null || !candidateHierarchy.Restore(factionCopy)) return false;

            if (save.hasGarrisonState && !string.IsNullOrEmpty(save.enemyFactionId) &&
                candidateHierarchy.Find(save.enemyFactionId) == null)
                return false;

            PrototypeTerritoryWorld candidateTerritory = new PrototypeTerritoryWorld();
            if (save.territoryTiles != null)
            {
                if (!candidateTerritory.Restore(save.territoryWidth, save.territoryHeight,
                    save.territorySeed, save.territoryTurn, save.territoryFactionIds,
                    save.territoryTiles, save.territoryEliminatedFactionIds))
                    return false;
            }
            else if (territoryWorld != null)
            {
                if (!candidateTerritory.Restore(territoryWorld.width, territoryWorld.height,
                    territoryWorld.seed, territoryWorld.turn, territoryWorld.factionIds,
                    territoryWorld.CreateSaveCopy(), territoryWorld.CreateEliminatedFactionSaveCopy()))
                    return false;
            }
            else return false;

            if (candidateTerritory.width != candidateTerritory.height ||
                (save.worldMapSize > 0 && candidateTerritory.width != save.worldMapSize) ||
                candidateTerritory.factionIds == null ||
                candidateTerritory.factionIds.Count != candidateHierarchy.Factions.Count)
                return false;
            for (int i = 0; i < candidateHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = candidateHierarchy.Factions[i];
                if (faction == null || !candidateTerritory.factionIds.Contains(faction.factionId) ||
                    faction.isEliminated != candidateTerritory.IsFactionEliminated(faction.factionId) ||
                    !candidateTerritory.HasValidFactionTerritory(faction.factionId))
                    return false;
            }
            if (!candidateTerritory.HasValidTerritoryOwnership()) return false;
            if (save.aiNations != null)
            {
                PrototypeAiNationSimulation candidateAi = new PrototypeAiNationSimulation();
                if (!candidateAi.Restore(save.aiNations, candidateHierarchy)) return false;
            }
            var candidateWars = new PrototypeWarSystem();
            if (save.wars != null && !candidateWars.Restore(save.wars, candidateHierarchy))
                return false;
            var candidateDiplomacy = new PrototypeDiplomacySystem();
            if (save.diplomacy != null &&
                !candidateDiplomacy.Restore(save.diplomacy, candidateHierarchy))
                return false;
            PrototypeCampaignArmySystem candidateArmies = null;
            if (save.campaignArmies != null)
            {
                candidateArmies = new PrototypeCampaignArmySystem();
                if (!candidateArmies.Restore(save.campaignArmies, candidateHierarchy, candidateTerritory))
                    return false;
            }
            if (save.villageMarchOrders != null)
            {
                var candidateMarches = new PrototypeVillageMarchSystem();
                if (!candidateMarches.Restore(save.villageMarchOrders, candidateTerritory))
                    return false;
            }
            bool terminalDefeat = save.campaignEndgame != null &&
                save.campaignEndgame.outcome == PrototypeCampaignOutcome.Defeat;
            if (PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                candidateHierarchy, candidateTerritory, candidateWars, candidateDiplomacy,
                candidateArmies, candidateTerritory.turn, terminalDefeat).Count > 0)
                return false;
            return true;
        }

        private void MigrateLegacyCampaignTerritory()
        {
            if (territoryWorld == null || territoryWorld.factionIds == null) return;
            for (int factionIndex = 0; factionIndex < territoryWorld.factionIds.Count; factionIndex++)
            {
                string factionId = territoryWorld.factionIds[factionIndex];
                if (territoryWorld.IsFactionEliminated(factionId)) continue;

                if (territoryWorld.CountOwnedTiles(factionId) == 1)
                {
                    for (int expansion = 0; expansion < 3; expansion++)
                    {
                        PrototypeTerritoryTile claimed;
                        if (!territoryWorld.TryClaimAdjacent(factionId, territoryWorld.turn, out claimed)) break;
                        if (territoryWorld.CountOwnedSettlements(factionId) < 2 &&
                            string.IsNullOrEmpty(claimed.settlementId))
                        {
                            claimed.settlementId = "TOWN_" + factionId;
                            claimed.garrisonSpearmen = 6;
                            claimed.garrisonArchers = 3;
                        }
                    }
                }

                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                    if (tile == null || tile.ownerFactionId != factionId) continue;
                    if (tile.garrisonSpearmen <= 0 && tile.garrisonArchers <= 0)
                    {
                        tile.garrisonSpearmen = tile.isCapital ? 12 :
                            string.IsNullOrEmpty(tile.settlementId) ? 2 : 6;
                        tile.garrisonArchers = tile.isCapital ? 6 :
                            string.IsNullOrEmpty(tile.settlementId) ? 1 : 3;
                    }
                    if (tile.isCapital)
                    {
                        tile.wallLevel = Mathf.Max(tile.wallLevel, 2);
                        tile.buildingLevel = Mathf.Max(tile.buildingLevel, 2);
                    }
                    else if (!string.IsNullOrEmpty(tile.settlementId))
                    {
                        tile.wallLevel = Mathf.Max(tile.wallLevel, 1);
                        tile.buildingLevel = Mathf.Max(tile.buildingLevel, 1);
                    }
                    if (tile.loyalty <= 0) tile.loyalty = 100;
                }

                if (territoryWorld.CountOwnedSettlements(factionId) < 2)
                {
                    PrototypeTerritoryTile founded;
                    territoryWorld.TryEstablishSettlement(factionId, territoryWorld.turn, out founded);
                }
            }
        }

        private void EnsurePlayerStartingFarmLevels()
        {
            if (territoryWorld == null) return;
            int bestProvince = -1, bestOwned = 0;
            for (int i = 0; i < regionEconomies.Length; i++)
            {
                int owned = territoryWorld.CountOwnedTilesInRegion("PLAYER", i);
                if (owned > bestOwned) { bestOwned = owned; bestProvince = i; }
            }
            if (bestProvince >= 0 && regionEconomies[bestProvince] != null)
                regionEconomies[bestProvince].farmLevel = Mathf.Max(4, regionEconomies[bestProvince].farmLevel);
        }

        private void RecordCampaignEvent(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            int turn = territoryWorld == null ? 0 : territoryWorld.turn;
            campaignChronicle.Insert(0, "TURN " + turn + "  /  " + message);
            if (campaignChronicle.Count > 24) campaignChronicle.RemoveAt(campaignChronicle.Count - 1);
        }

        public IReadOnlyList<string> GetCampaignChronicle()
        {
            return campaignChronicle;
        }

        public void RecordPlayerCampaignEvent(string message)
        {
            RecordCampaignEvent("PLAYER " + (message ?? string.Empty));
        }

        public PrototypeFactionHierarchy GetFactionHierarchy() { return factionHierarchy; }
        public bool SetFactionCampaignProgress(string factionId, int settlements, int regions,
            int prestige, int familyHeirlooms, int imperialHeirlooms)
        {
            if (factionHierarchy == null) return false;
            return factionHierarchy.SetFactionProgress(factionId, settlements, regions, prestige,
                familyHeirlooms, imperialHeirlooms);
        }

        public string GetAiNationSummary()
        {
            return aiNationSimulation == null ? "AI NATIONS: unavailable" :
                aiNationSimulation.GetSummary(factionHierarchy);
        }

        private bool TerritoryRosterMatchesHierarchy()
        {
            if (territoryWorld == null || factionHierarchy == null ||
                territoryWorld.factionIds.Count != factionHierarchy.Factions.Count) return false;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction == null || !territoryWorld.factionIds.Contains(faction.factionId) ||
                    faction.isEliminated != territoryWorld.IsFactionEliminated(faction.factionId) ||
                    !territoryWorld.HasValidFactionTerritory(faction.factionId)) return false;
            }
            return territoryWorld.HasValidTerritoryOwnership();
        }

        public string GetFactionHierarchySummary()
        {
            if (factionHierarchy == null) return "FACTIONS: unavailable";
            factionHierarchy.RefreshAllRanks();
            int independent = factionHierarchy.CountIndependentFactions();
            int activeFactions = 0;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
                if (factionHierarchy.Factions[i] != null && !factionHierarchy.Factions[i].isEliminated) activeFactions++;
            int vassals = activeFactions - independent;
            int grandLords = factionHierarchy.CountFactionsAtRank(PrototypeRulerRank.GrandLord);
            int kings = factionHierarchy.CountFactionsAtRank(PrototypeRulerRank.King);
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            string playerRank = player == null ? "UNKNOWN" :
                player.isEliminated ? "ELIMINATED" : player.rank.ToString().ToUpperInvariant();
            int playerVassals = player == null ? 0 : factionHierarchy.CountVassals(player.factionId);
            return "POLITICS  " + factionHierarchy.Factions.Count + " FACTIONS  |  FREE " + independent +
                "  VASSALS " + vassals + "  |  AI GL " + grandLords + " / K " + kings +
                "\nYOU  " + playerRank + "  |  DIRECT VASSALS " + playerVassals;
        }

        public string GetCampaignDiagnosticsSummary()
        {
            if (factionHierarchy == null) return "CAMPAIGN DIAGNOSTICS: hierarchy unavailable";
            List<string> issues = PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                factionHierarchy, territoryWorld, warSystem, diplomacySystem,
                campaignArmySystem, territoryWorld == null ? 0 : territoryWorld.turn,
                campaignEndgame != null &&
                    campaignEndgame.outcome == PrototypeCampaignOutcome.Defeat);
            bool territoryMatches = TerritoryRosterMatchesHierarchy();
            if (territoryWorld == null || !territoryWorld.HasValidTerritoryOwnership())
                issues.Add("Territory ownership, capital, or connected-realm integrity failed.");
            if (aiNationSimulation == null)
                issues.Add("AI nation simulation is unavailable.");
            else
            {
                var aiIds = new HashSet<string>();
                IReadOnlyList<PrototypeAiNationState> aiStates = aiNationSimulation.Nations;
                for (int i = 0; i < aiStates.Count; i++)
                {
                    PrototypeAiNationState state = aiStates[i];
                    if (state == null)
                    {
                        issues.Add("AI nation entry " + i + " is null.");
                        continue;
                    }
                    PrototypeFaction faction = factionHierarchy.Find(state.factionId);
                    if (string.IsNullOrEmpty(state.factionId) || !aiIds.Add(state.factionId) ||
                        faction == null || faction.isPlayer ||
                        state.wood < 0 || state.stone < 0 || state.iron < 0 ||
                        state.food < 0 || state.gold < 0 || state.farms < 0 ||
                        state.lumberyards < 0 || state.quarries < 0 || state.mines < 0 ||
                        state.markets < 0 || state.spearmen < 0 || state.archers < 0 ||
                        state.cavalry < 0 || state.rams < 0 || state.catapults < 0 ||
                        state.prestige < 0 || state.settlements < 0 || state.regions < 0 ||
                        state.ownedTiles < 0 || !Enum.IsDefined(typeof(PrototypeAiStrategicGoal), state.currentGoal))
                        issues.Add("AI nation state is invalid: " + (state.factionId ?? "<null>") + ".");
                }
            }
            int activeWars = 0, invalidWars = 0, overloadedAiFronts = 0, queuedWars = 0;
            var aiWarCounts = new Dictionary<string, int>();
            if (warSystem != null)
            {
                for (int i = 0; i < warSystem.Wars.Count; i++)
                {
                    PrototypeWarRecord war = warSystem.Wars[i];
                    if (war == null || !war.isActive) continue;
                    activeWars++;
                    bool invalidWar = !factionHierarchy.IsSovereign(war.attackerId) ||
                        !factionHierarchy.IsSovereign(war.defenderId) ||
                        factionHierarchy.AreInSameRealm(war.attackerId, war.defenderId);
                    if (invalidWar)
                    {
                        invalidWars++;
                        continue;
                    }
                    if (war.attackerId != "PLAYER")
                        aiWarCounts[war.attackerId] = aiWarCounts.ContainsKey(war.attackerId)
                            ? aiWarCounts[war.attackerId] + 1 : 1;
                    if (war.defenderId != "PLAYER")
                        aiWarCounts[war.defenderId] = aiWarCounts.ContainsKey(war.defenderId)
                            ? aiWarCounts[war.defenderId] + 1 : 1;
                    bool queuedAttacker = war.attackerId != "PLAYER" &&
                        warSystem.GetActiveWarForFaction(factionHierarchy, war.attackerId) != war;
                    bool queuedDefender = war.defenderId != "PLAYER" &&
                        warSystem.GetActiveWarForFaction(factionHierarchy, war.defenderId) != war;
                    if (queuedAttacker || queuedDefender) queuedWars++;
                }
                foreach (KeyValuePair<string, int> entry in aiWarCounts)
                    if (entry.Value > 1) overloadedAiFronts += entry.Value - 1;
            }
            string hierarchyStatus = issues.Count == 0 ? "OK" :
                "ISSUES " + issues.Count + ": " + string.Join(" | ", issues.ToArray());
            return "CAMPAIGN CHECK  |  HIERARCHY " + hierarchyStatus +
                "  |  TERRITORY " + (territoryMatches ? "OK" : "MISMATCH") +
                "  |  ACTIVE WARS " + activeWars + " / INVALID " + invalidWars +
                " / AI OVERLOAD " + overloadedAiFronts + " / QUEUED WARS " + queuedWars +
                " (QUEUE SLOTS " + (warSystem == null ? 0 :
                    warSystem.GetQueuedWarCount(factionHierarchy)) + ", OLDEST " +
                    (warSystem == null || territoryWorld == null ? 0 :
                    warSystem.GetOldestQueuedWarAge(factionHierarchy, territoryWorld.turn)) + "H)" +
                "  |  CAMPAIGN ARMIES " +
                (campaignArmySystem == null ? 0 : campaignArmySystem.Armies.Count);
        }

        public string GetRegionalIndustrySummaryAt(Vector3 worldPosition)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.01f, mapSize * cellSize) * 3f), 0, 2);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.01f, mapSize * cellSize) * 3f), 0, 2);
            PrototypeRegionEconomy economy = regionEconomies[z * 3 + x];
            if (economy == null) return "REGION INDUSTRIES: unavailable";
            int regionIndex = z * 3 + x;
            int ownedTiles = territoryWorld == null ? 0 :
                territoryWorld.CountOwnedTilesInRegion("PLAYER", regionIndex);
            return "PROVINCE " + (regionIndex + 1) + "  OWNED TILES " + ownedTiles +
                   "  FARM " + economy.farmLevel + "  LUMBER " + economy.lumberLevel +
                   "  QUARRY " + economy.quarryLevel + "  MINE " + economy.mineLevel +
                   "  MARKET " + economy.marketLevel;
        }

        public bool TryBuildRegionalIndustry(Vector3 worldPosition, string industry, out string message)
        {
            if (!IsCampaignRunning())
            {
                message = "The campaign has ended.";
                return false;
            }
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.01f, mapSize * cellSize) * 3f), 0, 2);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.01f, mapSize * cellSize) * 3f), 0, 2);
            int index = z * 3 + x;
            if (territoryWorld == null || territoryWorld.CountOwnedTilesInRegion("PLAYER", index) <= 0)
            {
                message = "You can only develop a province containing land you actually control.";
                return false;
            }
            PrototypeRegionEconomy economy = regionEconomies[index];
            if (economy == null) { message = "Regional economy is not initialized."; return false; }

            int facilityType;
            switch (industry)
            {
                case "farm": facilityType = 0; break;
                case "lumber": facilityType = 1; break;
                case "quarry": facilityType = 2; break;
                case "mine": facilityType = 3; break;
                case "market": facilityType = 4; break;
                default: message = "Unknown regional industry."; return false;
            }
            PrototypeResourceBundle facilityCost;
            if (!PrototypeCampaignFacilityRules.TryGetTerms(facilityType,
                out facilityCost, out _))
            {
                message = "Regional industry terms are unavailable.";
                return false;
            }
            int woodCost = facilityCost.wood;
            int stoneCost = facilityCost.stone;
            int goldCost = facilityCost.gold;
            if (woodStock < woodCost || stoneStock < stoneCost || goldStock < goldCost)
            {
                message = "Not enough resources. Need W" + woodCost + " S" + stoneCost + " G" + goldCost + ".";
                return false;
            }
            woodStock -= woodCost;
            stoneStock -= stoneCost;
            goldStock -= goldCost;
            switch (industry)
            {
                case "farm": economy.foodPerHour += 12f; economy.farmLevel++; break;
                case "lumber": economy.woodPerHour += 10f; economy.lumberLevel++; break;
                case "quarry": economy.stonePerHour += 8f; economy.quarryLevel++; break;
                case "mine": economy.ironPerHour += 5f; economy.mineLevel++; break;
                case "market": economy.marketLevel++; break;
            }
            if (industry == "market")
            {
                PrototypeFaction playerFaction = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
                if (playerFaction != null)
                {
                    playerFaction.prestige += 20;
                    SyncPlayerFactionProgress();
                }
            }
            message = industry.ToUpperInvariant() + " upgraded to level " + economy.GetLevel(industry) + ".";
            RecordCampaignEvent("PLAYER upgraded " + industry + " in province " + (index + 1) + ".");
            return true;
        }

        public void SetPlayerFoodUpkeep(int foodPerHour)
        {
            // Settlement garrisons now consume food from their own village granaries.
            // This legacy hourly field tracks only the mobile field army.
            playerFoodUpkeepPerHour = Mathf.Max(0, foodPerHour);
        }

        public int GetSelectedSettlementGarrisonSpearmen()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            return tile == null ? -1 : tile.garrisonSpearmen;
        }

        public int GetSelectedSettlementGarrisonArchers()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            return tile == null ? -1 : tile.garrisonArchers;
        }

        public int GetSelectedSettlementGarrisonCapacity()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            return territoryWorld == null ? 0 : territoryWorld.GetSettlementGarrisonCapacity(tile);
        }

        public int GetPlayerGarrisonMilitaryStrength()
        {
            return territoryWorld == null ? 0 : territoryWorld.GetFactionGarrisonMilitaryStrength("PLAYER");
        }

        public int GetPlayerFortificationRating()
        {
            return territoryWorld == null ? 0 : territoryWorld.GetFactionFortificationRating("PLAYER");
        }

        public int GetPlayerTotalMilitaryStrength()
        {
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            int fieldStrength = army == null ? 0 : army.GetStrategicMilitaryStrength();
            return fieldStrength + GetPlayerGarrisonMilitaryStrength();
        }

        public string GetFactionMilitaryComparisonSummary(int maxRows = 12)
        {
            if (factionHierarchy == null || territoryWorld == null)
                return "MILITARY COMPARISON: unavailable";
            var powers = new List<int>();
            var rows = new List<string>();
            int activeCount = 0;
            for (int i = 0; i < factionHierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = factionHierarchy.Factions[i];
                if (faction == null || faction.isEliminated) continue;
                int fieldPower = 0;
                if (faction.isPlayer)
                {
                    PrototypeArmyController playerArmy = FindFirstObjectByType<PrototypeArmyController>();
                    fieldPower = playerArmy == null ? 0 : playerArmy.GetStrategicMilitaryStrength();
                }
                else if (aiNationSimulation != null)
                    fieldPower = aiNationSimulation.GetMilitaryStrength(faction.factionId);
                int garrisonPower = territoryWorld.GetFactionGarrisonMilitaryStrength(faction.factionId);
                int totalPower = fieldPower + garrisonPower;
                int fortification = territoryWorld.GetFactionFortificationRating(faction.factionId);
                string row = faction.factionId + " [" + faction.rank.ToString().ToUpperInvariant() +
                    "]  POWER " + totalPower + "  FIELD " + fieldPower +
                    "  GARRISON " + garrisonPower + "  FORT " + fortification;
                int insertAt = powers.Count;
                while (insertAt > 0 && (powers[insertAt - 1] < totalPower ||
                    (powers[insertAt - 1] == totalPower &&
                     string.CompareOrdinal(rows[insertAt - 1], row) > 0))) insertAt--;
                powers.Insert(insertAt, totalPower);
                rows.Insert(insertAt, row);
                activeCount++;
            }
            int shown = Mathf.Min(Mathf.Max(1, maxRows), rows.Count);
            var visible = new string[shown];
            for (int i = 0; i < shown; i++) visible[i] = (i + 1) + ". " + rows[i];
            return "REALM MILITARY RANKING  /  " + activeCount + " ACTIVE FACTIONS\n" +
                string.Join("\n", visible) +
                (activeCount > shown ? "\n... AND " + (activeCount - shown) + " MORE" : "") +
                "\nPOWER = FIELD ARMY + LOCAL GARRISONS; FORT = SEPARATE DEFENSIVE RATING";
        }

        public int GetSelectedGarrisonRecruitmentAmount(bool archers)
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            return Mathf.Max(1, archers ? balance.garrisonArchersAmount : balance.garrisonSpearmenAmount);
        }

        public bool CanRecruitSelectedGarrison(bool archers)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null || tile.barracksLevel < 1) return false;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int company = GetSelectedGarrisonRecruitmentAmount(archers);
            int total = tile.garrisonSpearmen + tile.garrisonArchers;
            int food = Mathf.Max(0, archers ? balance.garrisonArchersFood : balance.garrisonSpearmenFood);
            int iron = Mathf.Max(0, archers ? balance.garrisonArchersIron : balance.garrisonSpearmenIron);
            int gold = Mathf.Max(0, archers ? balance.garrisonArchersGold : balance.garrisonSpearmenGold);
            return total + company <= GetSelectedSettlementGarrisonCapacity() &&
                tile.resourceFood >= food && tile.resourceIron >= iron && goldStock >= gold;
        }

        public bool TryRecruitSelectedGarrison(bool archers)
        {
            int ignoredRecruitmentCount;
            return TryRecruitSelectedGarrison(archers, out ignoredRecruitmentCount);
        }

        public bool TryRecruitSelectedGarrison(bool archers, out int recruited)
        {
            recruited = 0;
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null || !CanRecruitSelectedGarrison(archers)) return false;
            int food, iron, gold;
            if (!territoryWorld.TryRecruitSettlementGarrison("PLAYER", tile.x, tile.z, archers,
                tile.resourceFood, tile.resourceIron, goldStock, out recruited, out food, out iron, out gold)) return false;
            if (tile.resourceFood < food || tile.resourceIron < iron || goldStock < gold)
                return false;
            tile.resourceFood -= food;
            tile.resourceIron -= iron;
            goldStock -= gold;
            BuildCampaignSettlementMarkers();
            PrototypeArmyController playerArmy = FindFirstObjectByType<PrototypeArmyController>();
            PrototypeForce fieldForce = playerArmy == null ? new PrototypeForce() : playerArmy.GetForceSnapshot();
            int fieldUpkeep = fieldForce.spearman + fieldForce.archer + fieldForce.cavalry * 2 +
                fieldForce.ram * 2 + fieldForce.catapult * 3;
            SetPlayerFoodUpkeep(fieldUpkeep);
            SelectCampaignTile(new Vector3((tile.x + 0.5f) * cellSize, 0f, (tile.z + 0.5f) * cellSize));
            RecordCampaignEvent(tile.settlementId + " recruited " + recruited + (archers ? " archers." : " spearmen."));
            return true;
        }

        public string[] GetPrototypeResourceCardDetails()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return new[] { "목재|0|마을 선택", "석재|0|마을 선택",
                "철|0|마을 선택", "식량|0|마을 선택", "금화|" + goldStock.ToString("N0") + "|왕국 공용" };
            PrototypeResourceBundle production = territoryWorld.GetSettlementHourlyProduction(
                "PLAYER", tile.x, tile.z);
            int resourceCapacity = PrototypeTerritoryWorld.GetSettlementStorageCapacity(tile, false);
            int foodCapacity = PrototypeTerritoryWorld.GetSettlementStorageCapacity(tile, true);
            return new[]
            {
                "목재|" + tile.resourceWood.ToString("N0") + "/" + resourceCapacity.ToString("N0") + "|+" + production.wood.ToString("N0") + "/시간",
                "석재|" + tile.resourceStone.ToString("N0") + "/" + resourceCapacity.ToString("N0") + "|+" + production.stone.ToString("N0") + "/시간",
                "철|" + tile.resourceIron.ToString("N0") + "/" + resourceCapacity.ToString("N0") + "|+" + production.iron.ToString("N0") + "/시간",
                "식량|" + tile.resourceFood.ToString("N0") + "/" + foodCapacity.ToString("N0") + "|" + FormatHourlyDelta(production.food - territoryWorld.GetSettlementGarrisonUpkeep(tile)) + "/시간",
                "금화|" + goldStock.ToString("N0") + "|왕국 공용"
            };
        }

        public PrototypeForce GetPlayerGarrisonForceSnapshot()
        {
            return territoryWorld == null
                ? new PrototypeForce()
                : territoryWorld.GetFactionGarrisonForceSnapshot("PLAYER");
        }

        public string[] GetPrototypeResourceCardSummaries()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return new[] { "마을을 선택하세요", "마을을 선택하세요",
                "마을을 선택하세요", "마을을 선택하세요", "왕국 공용 금화  " + goldStock };
            PrototypeResourceBundle production = territoryWorld.GetSettlementHourlyProduction(
                "PLAYER", tile.x, tile.z);
            int capacity = PrototypeTerritoryWorld.GetSettlementStorageCapacity(tile, false);
            int granary = PrototypeTerritoryWorld.GetSettlementStorageCapacity(tile, true);
            return new[]
            {
                "목재  " + tile.resourceWood + "/" + capacity + "\n+" + production.wood + " /시간",
                "석재  " + tile.resourceStone + "/" + capacity + "\n+" + production.stone + " /시간",
                "철  " + tile.resourceIron + "/" + capacity + "\n+" + production.iron + " /시간",
                "식량  " + tile.resourceFood + "/" + granary + "\n순증감 " + FormatHourlyDelta(production.food - territoryWorld.GetSettlementGarrisonUpkeep(tile)) + " /시간",
                "금화  " + goldStock + "\n왕국 공용"
            };
        }

        public string GetPrototypeFoodFlowTooltip()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return "마을을 선택하면 식량 흐름이 표시됩니다.";
            PrototypeResourceBundle production = territoryWorld.GetSettlementFacilityHourlyProduction(
                "PLAYER", tile.x, tile.z);
            int consumption = territoryWorld.GetSettlementGarrisonUpkeep(tile);
            int net = production.food - consumption;
            return "마을 식량 시간당 흐름\n생산  +" + production.food + "\n주둔군 소모  -" + consumption +
                "\n순증감  " + FormatHourlyDelta(net);
        }

        private static string FormatHourlyDelta(int value)
        {
            return value > 0 ? "+" + value : value.ToString();
        }

        public string GetPrototypeEconomySummary()
        {
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return "정착지를 선택하세요. 왕국 금화 " + goldStock;
            PrototypeResourceBundle production = territoryWorld.GetSettlementFacilityHourlyProduction(
                "PLAYER", tile.x, tile.z);
            return tile.settlementId + "  |  목재 " + tile.resourceWood + " · 석재 " + tile.resourceStone +
                " · 철 " + tile.resourceIron + " · 식량 " + tile.resourceFood +
                " · 왕국 금화 " + goldStock + "  |  시간당 생산 +" + production.wood +
                " +" + production.stone + " +" + production.iron + " +" + production.food;
        }

        public string GetRegionOwnerAt(Vector3 worldPosition)
        {
            if (territoryWorld == null) return "Unclaimed";
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.height - 1);
            PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
            return tile == null || string.IsNullOrEmpty(tile.ownerFactionId) ? "Unclaimed" : tile.ownerFactionId;
        }

        public bool CaptureRegionAt(Vector3 worldPosition)
        {
            // Whole-province capture is intentionally disabled. Campaign ownership
            // changes only through validated adjacent tile transfers.
            return false;
        }

        public int GetPlayerControlledRegionCount()
        {
            return territoryWorld == null ? 0 : territoryWorld.CountOwnedRegions("PLAYER");
        }

    }

    [System.Serializable]
    public sealed class PrototypeRegionEconomy
    {
        public float woodPerHour;
        public float stonePerHour;
        public float ironPerHour;
        public float foodPerHour;
        public float goldPerHour;
        public int farmLevel, lumberLevel, quarryLevel, mineLevel, marketLevel;
        public int GetLevel(string industry)
        {
            switch (industry)
            {
                case "farm": return farmLevel;
                case "lumber": return lumberLevel;
                case "quarry": return quarryLevel;
                case "mine": return mineLevel;
                case "market": return marketLevel;
                default: return 0;
            }
        }
    }

    [System.Serializable]
    public sealed class PrototypeWorldSaveData
    {
        public int saveVersion;
        public float[] fractionalProduction;
        public float fractionalFoodUpkeep;
        public string[] campaignChronicle;
        public string[] owners;
        public int wood, stone, iron, food, gold;
        public int[] farmLevels, lumberLevels, quarryLevels, mineLevels, marketLevels;
        public bool hasArmyState, hasGarrisonState, hasArmyDestination, hasPendingCampaignAttack;
        public Vector3 armyPosition, armyDestination, garrisonPosition, retreatDestination;
        public int playerSpearman, playerArcher, playerCavalry, playerRam, playerCatapult;
        public int pendingCampaignAttackX, pendingCampaignAttackZ;
        public int enemySpearman, enemyArcher, enemyCavalry, enemyRam, enemyCatapult;
        public int enemyWallLevel, enemyBuildingLevel, enemyLoyalty, enemyInitialForceTotal;
        public string enemyFactionId;
        public bool enemyDefeated, enemyCaptured, enemyRetreating, enemyHasRetreatDestination;
        public string selectedCommand, lastBattleSummary;
        public string[] battleLog;
        public List<PrototypeFaction> factions;
        public List<PrototypeAiNationState> aiNations;
        public int worldMapSize, worldSeed, worldTreeCount, startingFactionCount, scenarioDifficulty;
        public float worldCellSize, worldHeightScale, worldNoiseScale;
        public int territoryWidth, territoryHeight, territorySeed, territoryTurn;
        public List<string> territoryFactionIds;
        public List<PrototypeTerritoryTile> territoryTiles;
        public List<PrototypeWarRecord> wars;
        public List<PrototypeDiplomacyRelation> diplomacy;
        public List<PrototypeCampaignArmyState> campaignArmies;
        public List<PrototypeVillageMarchOrder> villageMarchOrders;
        public List<string> territoryEliminatedFactionIds;
        public PrototypeCampaignEndgameState campaignEndgame;
    }

}
