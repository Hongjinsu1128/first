using System;
using System.Collections.Generic;
using UnityEngine;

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
        [Min(45)] public int mapSize = 60; // Configurable contiguous campaign continent and visual fixture.
        [Min(0.2f)] public float cellSize = 2f;
        [Min(0f)] public float heightScale = 5.5f;
        [Min(0.001f)] public float noiseScale = 0.075f;
        [Range(0, 99999)] public int seed = 271828;
        [Min(0)] public int treeCount = 720;

        [Header("Campaign faction setup")]
        [Range(45, 54)] public int startingFactionCount = 50;
        private PrototypeFactionHierarchy factionHierarchy = new PrototypeFactionHierarchy();
        private PrototypeAiNationSimulation aiNationSimulation = new PrototypeAiNationSimulation();
        private PrototypeTerritoryWorld territoryWorld = new PrototypeTerritoryWorld();
        private PrototypeWarSystem warSystem = new PrototypeWarSystem();
        private PrototypeDiplomacySystem diplomacySystem = new PrototypeDiplomacySystem();
        private PrototypeCampaignArmySystem campaignArmySystem = new PrototypeCampaignArmySystem();
        private PrototypeCampaignEndgameState campaignEndgame = new PrototypeCampaignEndgameState();
        private Transform campaignArmyVisualRoot;
        private Transform campaignSettlementVisualRoot;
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
        private int selectedTerritoryX = -1;
        private int selectedTerritoryZ = -1;
        private string selectedTerritorySummary = "Click any land tile to inspect its realm and holdings.";
        private readonly string[] prototypeRegionOwners = new string[9];
        private readonly PrototypeRegionEconomy[] regionEconomies = new PrototypeRegionEconomy[9];
        private readonly float[] fractionalProduction = new float[5];
        private const string PrototypeSaveKey = "ELDORIA_PROTOTYPE_SAVE_V1";
        private float economyHourTimer;
        private int lastAutosavedTurn = -1;
        private float fractionalFoodUpkeep;
        private int playerFoodUpkeepPerHour;
        [Min(5f)] public float prototypeHourSeconds = 60f;
        public int woodStock = 100;
        public int stoneStock = 80;
        public int ironStock = 50;
        public int foodStock = 1000;
        public int goldStock = 100;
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
            Generate();
            LoadPrototypeWorld();
            if (GetComponent<PrototypeSettlementHud>() == null)
                gameObject.AddComponent<PrototypeSettlementHud>();
        }

        [ContextMenu("Generate Prototype World")]
        public void Generate()
        {
            mapSize = Mathf.Max(45, mapSize);
            ClearGenerated();
            if (factionHierarchy == null) factionHierarchy = new PrototypeFactionHierarchy();
            factionHierarchy.CreateStartingFactions(startingFactionCount);
            if (aiNationSimulation == null) aiNationSimulation = new PrototypeAiNationSimulation();
            aiNationSimulation.Initialize(factionHierarchy);
            warSystem = new PrototypeWarSystem();
            diplomacySystem = new PrototypeDiplomacySystem();
            campaignArmySystem = new PrototypeCampaignArmySystem();
            campaignEndgame = new PrototypeCampaignEndgameState();
            mainRiverPath.Clear();
            for (int i = 0; i < prototypeRegionOwners.Length; i++) prototypeRegionOwners[i] = "Unclaimed";
            prototypeRegionOwners[4] = "Player";
            prototypeRegionOwners[5] = "Hostile";
            economyHourTimer = 0f;
            // A newly generated campaign starts a new autosave timeline.
            lastAutosavedTurn = -1;
            for (int i = 0; i < fractionalProduction.Length; i++) fractionalProduction[i] = 0f;
            fractionalFoodUpkeep = 0f;
            playerFoodUpkeepPerHour = 0;
            generatedRoot = new GameObject("Generated World").transform;
            generatedRoot.SetParent(transform, false);

            BuildOcean();
            BuildTerrain();
            InitializeTerritoryWorld();
            BuildRiver();
            BuildLakes();
            BuildTributaries();
            BuildRoadNetwork();
            BuildRiverCrossing();
            BuildRegionalCities();
            BuildHarborSettlement();
            BuildFarmlands();
            BuildForests();
            BuildSettlement();
            BuildArmy();
            BuildEnemyGarrison();
            InitializePrototypeEconomy();
            BuildTerritoryBorders();
            BuildCampaignArmyMarkers();
            campaignChronicle.Clear();
            RecordCampaignEvent("A new campaign begins with " + factionHierarchy.Factions.Count +
                " independent sovereign realms.");
        }

        private void Update()
        {
            settlementDetailRefreshTimer -= Time.deltaTime;
            if (settlementDetailRefreshTimer <= 0f)
            {
                settlementDetailRefreshTimer = 0.25f;
                RefreshSettlementDetailVisibility();
            }
            economyHourTimer += Time.deltaTime;
            if (economyHourTimer < prototypeHourSeconds) return;
            economyHourTimer -= prototypeHourSeconds;
            PrototypeResourceBundle playerProduction = GetPlayerHourlyProduction();
            TickPrototypeEconomy();
            if (territoryWorld != null) territoryWorld.turn++;
            if (territoryWorld != null && territoryWorld.turn % 24 == 0 &&
                territoryWorld.AdvanceSettlementGrowth())
                BuildCampaignSettlementMarkers();
            ProcessPlayerVassalHour(playerProduction);
            if (aiNationSimulation != null && territoryWorld != null)
            {
                PrototypeArmyController playerArmy = FindObjectOfType<PrototypeArmyController>();
                int playerFieldStrength = playerArmy == null ? 0 : playerArmy.GetStrategicMilitaryStrength();
                int playerStrength = Mathf.Max(1, playerFieldStrength +
                    territoryWorld.GetFactionGarrisonMilitaryStrength("PLAYER"));
                List<PrototypeAiTurnResult> results = aiNationSimulation.AdvanceHour(
                    territoryWorld, factionHierarchy, territoryWorld.turn, seed, warSystem, playerStrength, diplomacySystem);
                bool territoryChanged = false;
                for (int i = 0; i < results.Count; i++)
                {
                    PrototypeAiTurnResult result = results[i];
                    if (result.territoryClaimed || result.settlementFounded) territoryChanged = true;
                    if (result.territoryClaimed)
                        RecordCampaignEvent(result.factionId + " claimed frontier tile " +
                            (result.claimedX + 1) + "," + (result.claimedZ + 1) + ".");
                    if (result.settlementFounded)
                        RecordCampaignEvent(result.factionId + " founded a new settlement.");
                    if (result.rebelled)
                        RecordCampaignEvent(result.factionId + " rebelled against " + result.overlordId + ".");
                    else if (result.strikeRefused)
                        RecordCampaignEvent(result.factionId + " refused tribute during a vassal strike against " +
                            result.overlordId + " (discontent " + result.vassalDiscontent + ").");
                    if (result.tributePaid && result.tribute != null)
                    {
                        if (result.overlordId == "PLAYER") AddPlayerResources(result.tribute);
                        else aiNationSimulation.AddResources(result.overlordId, result.tribute);
                        RecordCampaignEvent(result.factionId + " paid tribute to " + result.overlordId + ".");
                    }
                    if (result.rebelled && warSystem != null)
                    {
                        string ignored;
                        warSystem.DeclareWar(factionHierarchy, territoryWorld, result.factionId,
                            result.overlordId, territoryWorld.turn, out ignored);
                    }
                }
                SyncAiFactionProgress();
                if (factionHierarchy != null)
                {
                    List<string> releasedVassals = factionHierarchy.ReconcileVassalCapacity();
                    for (int i = 0; i < releasedVassals.Count; i++)
                        RecordCampaignEvent(releasedVassals[i] +
                            " regained independence after its overlord's ruler rank and vassal capacity declined.");
                    List<string> realmStability = factionHierarchy.ReconcileAiRealmStability();
                    for (int i = 0; i < realmStability.Count; i++)
                        RecordCampaignEvent(realmStability[i]);
                    if (warSystem != null)
                    {
                        List<string> realmWarChanges = warSystem.ReconcileSovereignWars(
                            factionHierarchy, territoryWorld.turn);
                        for (int i = 0; i < realmWarChanges.Count; i++)
                            RecordCampaignEvent(realmWarChanges[i]);
                    }
                }
                List<string> politicalDiplomacyChanges =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                for (int i = 0; i < politicalDiplomacyChanges.Count; i++)
                    RecordCampaignEvent(politicalDiplomacyChanges[i]);
                if (diplomacySystem != null)
                    diplomacySystem.AdvanceHour(territoryWorld.turn, territoryWorld, warSystem, factionHierarchy);
                if (warSystem != null)
                {
                    List<PrototypeAiWarDecision> warDecisions = warSystem.EvaluateAiBorderWars(
                        factionHierarchy, territoryWorld, aiNationSimulation.Nations,
                        playerStrength, territoryWorld.turn, diplomacySystem);
                    for (int i = 0; i < warDecisions.Count; i++)
                        if (warDecisions[i].declared)
                            RecordCampaignEvent(warDecisions[i].attackerId + " declared war on " +
                                warDecisions[i].defenderId + ". " + warDecisions[i].reason);
                }
                List<PrototypeAiDiplomacyDecision> vassalDecisions =
                    PrototypeFactionDiplomacy.EvaluateAutonomousVassalOffers(
                        factionHierarchy, territoryWorld, aiNationSimulation.Nations, warSystem);
                bool hierarchyChangedByVassalOffers = false;
                for (int i = 0; i < vassalDecisions.Count; i++)
                    if (vassalDecisions[i].accepted)
                    {
                        hierarchyChangedByVassalOffers = true;
                        RecordCampaignEvent(vassalDecisions[i].candidateId + " became a vassal of " +
                            vassalDecisions[i].overlordId + ".");
                    }
                if (hierarchyChangedByVassalOffers && warSystem != null)
                {
                    List<string> postOfferWarChanges = warSystem.ReconcileSovereignWars(
                        factionHierarchy, territoryWorld.turn);
                    for (int i = 0; i < postOfferWarChanges.Count; i++)
                        RecordCampaignEvent(postOfferWarChanges[i]);
                }
                List<string> postVassalDiplomacy =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                for (int i = 0; i < postVassalDiplomacy.Count; i++)
                    RecordCampaignEvent(postVassalDiplomacy[i]);
                List<PrototypeCampaignBattleResult> campaignBattles = campaignArmySystem.AdvanceHour(
                    factionHierarchy, territoryWorld, aiNationSimulation.Nations, warSystem,
                    territoryWorld.turn, diplomacySystem);
                for (int i = 0; i < campaignBattles.Count; i++)
                {
                    PrototypeCampaignBattleResult battle = campaignBattles[i];
                    if (battle.territoryCaptured) territoryChanged = true;
                    if (battle.armyRetreated)
                    {
                        RecordCampaignEvent(battle.attackerId + " withdrew from " + battle.defenderId +
                            " and regrouped at a fortified friendly settlement.");
                    }
                    else
                    {
                        RecordCampaignEvent(battle.attackerId + " fought " + battle.defenderId +
                            "; " + battle.winner +
                            (battle.supportingVassals > 0 ? " / VASSAL LEVIES " + battle.supportingVassalIds +
                                " / LEVY RATIONS -" + battle.vassalFoodSpent +
                                " / VASSAL LOSSES -" + battle.vassalCasualties : string.Empty) +
                            " / LOCAL GARRISON -" + battle.garrisonCasualties +
                            " (" + battle.garrisonSurvivors + " remain)" +
                            (battle.siegeWallDamage > 0 || battle.siegeBuildingDamage > 0
                                ? " / SIEGE WALL -" + battle.siegeWallDamage +
                                    " / WORKS -" + battle.siegeBuildingDamage : string.Empty) +
                            (battle.territoryCaptured ? " and captured a holding." : " at the frontier."));
                    }
                }
                // A player-declared war must draw the AI sovereign's field army
                // toward the threatened frontier; otherwise only static garrisons
                // answer the player's attacks.
                campaignArmySystem.MobilizeAgainstPlayer(factionHierarchy, territoryWorld,
                    aiNationSimulation.Nations, warSystem, territoryWorld.turn);

                int playerTileX = playerArmy == null ? 0 :
                    Mathf.Clamp(Mathf.FloorToInt(playerArmy.transform.position.x / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.width - 1);
                int playerTileZ = playerArmy == null ? 0 :
                    Mathf.Clamp(Mathf.FloorToInt(playerArmy.transform.position.z / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.height - 1);
                List<PrototypeCampaignBattleResult> playerBattles = campaignArmySystem.AdvancePlayerDefenseHour(
                    factionHierarchy, territoryWorld, aiNationSimulation.Nations, warSystem,
                    territoryWorld.turn, playerArmy == null ? null : playerArmy.GetForceSnapshot(),
                    playerTileX, playerTileZ, diplomacySystem);
                for (int i = 0; i < playerBattles.Count; i++)
                {
                    PrototypeCampaignBattleResult battle = playerBattles[i];
                    if (playerArmy != null)
                    {
                        string summary = "BORDER DEFENSE vs " + battle.attackerId + " — " +
                            battle.winner.ToUpperInvariant() +
                            (battle.playerArmyEngaged ? " / FIELD ARMY" : " / LOCAL GARRISON") +
                            " / GARRISON -" + battle.garrisonCasualties +
                            " (" + battle.garrisonSurvivors + " REMAIN)" +
                            (battle.territoryCaptured ? " / TILE LOST" : string.Empty);
                        if (battle.playerArmyEngaged)
                            playerArmy.ApplyCampaignBattleLoss(battle.defenderLoss, summary);
                        else playerArmy.RecordCampaignDefenseResult(summary);
                    }
                    RecordCampaignEvent(battle.attackerId + " attacked the PLAYER realm's frontier; " +
                        battle.winner +
                        (battle.supportingVassals > 0 ? " / VASSAL LEVIES " + battle.supportingVassalIds +
                            " / LEVY RATIONS -" + battle.vassalFoodSpent +
                            " / VASSAL LOSSES -" + battle.vassalCasualties : string.Empty) +
                        " / GARRISON -" + battle.garrisonCasualties +
                        " (" + battle.garrisonSurvivors + " remain)" +
                        (battle.siegeWallDamage > 0 || battle.siegeBuildingDamage > 0
                            ? " / SIEGE WALL -" + battle.siegeWallDamage +
                                " / WORKS -" + battle.siegeBuildingDamage : string.Empty) +
                        (battle.territoryCaptured ? " and seized a tile." : "."));
                    if (battle.territoryCaptured) territoryChanged = true;
                }
                List<string> aiPeace = warSystem.EvaluateAiPeace(factionHierarchy, territoryWorld, territoryWorld.turn, diplomacySystem);
                if (aiPeace.Count > 0)
                {
                    for (int i = 0; i < aiPeace.Count; i++) RecordCampaignEvent(aiPeace[i]);
                    List<string> postPeaceWarChanges = warSystem.ReconcileSovereignWars(
                        factionHierarchy, territoryWorld.turn);
                    for (int i = 0; i < postPeaceWarChanges.Count; i++)
                        RecordCampaignEvent(postPeaceWarChanges[i]);
                    List<string> peaceDiplomacyChanges =
                        PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                            factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                    for (int i = 0; i < peaceDiplomacyChanges.Count; i++)
                        RecordCampaignEvent(peaceDiplomacyChanges[i]);
                    territoryChanged = true;
                    // Peace can promote a queued sovereign front or invalidate the
                    // previous target. Reconcile political orders immediately so
                    // army markers and the next simulation phase share one state.
                    ReconcileCampaignArmyPolitics();
                }
                ReconcileEliminatedAiFactions();
                if (campaignBattles.Count > 0 || playerBattles.Count > 0 || aiPeace.Count > 0)
                {
                    SyncAiFactionProgress();
                    SyncPlayerFactionProgress();
                }
                if (territoryChanged) BuildTerritoryBorders();
                UpdateCampaignArmyMarkers();
            }
            if (PrototypeCampaignEndgameRules.Evaluate(territoryWorld, factionHierarchy,
                campaignArmySystem, campaignEndgame, territoryWorld == null ? 0 : territoryWorld.turn))
            {
                Time.timeScale = 0f;
                RecordCampaignEvent(campaignEndgame.message);
                Debug.Log(campaignEndgame.message);
                // Endgame can occur between daily autosaves. Persist the terminal
                // outcome immediately so loading cannot silently resume a finished war.
                SavePrototypeWorld();
            }

            // Persist the complete campaign once per in-game day. The turn guard prevents
            // repeated writes while paused or when the hour accumulator catches up.
            // Retry a failed daily save on subsequent hours until a checkpoint succeeds.
            // Comparing day numbers also avoids missing the checkpoint after loading a save
            // made partway through a day.
            if (territoryWorld != null && territoryWorld.turn >= 24 &&
                territoryWorld.turn / 24 > lastAutosavedTurn / 24)
                SavePrototypeWorld();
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

                // Industry belongs to land the player actually owns, not to a legacy
                // pre-assigned 3x3 region label. Each developed province contributes
                // only while at least one of its tiles remains under player control.
                for (int i = 0; i < regionEconomies.Length; i++)
                {
                    PrototypeRegionEconomy economy = regionEconomies[i];
                    if (economy == null || territoryWorld.CountOwnedTilesInRegion("PLAYER", i) == 0) continue;
                    food += economy.farmLevel * 12;
                    wood += economy.lumberLevel * 10;
                    stone += economy.quarryLevel * 8;
                    iron += economy.mineLevel * 5;
                    gold += economy.marketLevel * 4;
                }
            }
            if (diplomacySystem != null)
                gold += diplomacySystem.GetTradeIncomeBonus("PLAYER", territoryWorld == null ? 0 : territoryWorld.turn);
            return new PrototypeResourceBundle { wood=wood, stone=stone, iron=iron, food=food, gold=gold };
        }

        private PrototypeResourceBundle RemovePlayerResources(PrototypeResourceBundle requested)
        {
            if (requested == null) return new PrototypeResourceBundle();
            var removed = new PrototypeResourceBundle {
                wood = Mathf.Min(Mathf.FloorToInt(woodStock), requested.wood),
                stone = Mathf.Min(Mathf.FloorToInt(stoneStock), requested.stone),
                iron = Mathf.Min(Mathf.FloorToInt(ironStock), requested.iron),
                food = Mathf.Min(Mathf.FloorToInt(foodStock), requested.food),
                gold = Mathf.Min(Mathf.FloorToInt(goldStock), requested.gold)
            };
            woodStock -= removed.wood; stoneStock -= removed.stone; ironStock -= removed.iron;
            foodStock -= removed.food; goldStock -= removed.gold;
            return removed;
        }

        private void AddPlayerResources(PrototypeResourceBundle bundle)
        {
            if (bundle == null) return;
            woodStock += Mathf.Max(0, bundle.wood); stoneStock += Mathf.Max(0, bundle.stone);
            ironStock += Mathf.Max(0, bundle.iron); foodStock += Mathf.Max(0, bundle.food);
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
            PrototypeArmyController playerArmy = FindObjectOfType<PrototypeArmyController>();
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
                RecordCampaignEvent("PLAYER rebelled and declared independence from " + overlordId + ".");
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
                tick.strikeRefusalChance) return;
            PrototypeResourceBundle paid = RemovePlayerResources(tick.tribute);
            if (aiNationSimulation != null) aiNationSimulation.AddResources(overlordId, paid);
            if (paid.wood + paid.stone + paid.iron + paid.food + paid.gold > 0)
                RecordCampaignEvent("PLAYER paid tribute to " + overlordId + ".");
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
                Debug.LogError("ELDORIA: unable to generate faction territory. " +
                    (territoryWorld == null ? "Territory world was not initialized." :
                        territoryWorld.generationFailureReason));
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

        public bool TryEstablishPlayerSettlement(out string reason)
        {
            if (!IsCampaignRunning() || territoryWorld == null || factionHierarchy == null ||
                factionHierarchy.Find("PLAYER") == null || factionHierarchy.Find("PLAYER").isEliminated)
            {
                reason = "The player realm is not available for settlement works.";
                return false;
            }
            const int woodCost = 60, stoneCost = 30, goldCost = 40;
            if (woodStock < woodCost || stoneStock < stoneCost || goldStock < goldCost)
            {
                reason = "Founding a settlement requires W60, S30, G40.";
                return false;
            }
            PrototypeTerritoryTile founded;
            if (!territoryWorld.TryEstablishSettlement("PLAYER", territoryWorld.turn, out founded))
            {
                reason = "No suitable unbuilt tile remains inside your connected realm.";
                return false;
            }
            woodStock -= woodCost; stoneStock -= stoneCost; goldStock -= goldCost;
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

        public bool TryMovePlayerArmyToSelectedTile(out string reason)
        {
            if (!IsCampaignRunning() || territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0)
            {
                reason = "Select a land tile while the campaign is running.";
                return false;
            }
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || !tile.isLand || !IsPlayerRealmFaction(tile.ownerFactionId))
            {
                reason = "Field armies can use this command only for your realm's land. Select an enemy frontier to attack.";
                return false;
            }
            PrototypeArmyController army = FindObjectOfType<PrototypeArmyController>();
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
            message = "The campaign tile could not be captured.";
            if (!IsCampaignRunning() || !IsPlayerAtWarWith(factionId) ||
                territoryWorld == null || factionHierarchy == null ||
                !IsPlayerBorderTile(factionId, x, z)) return false;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
            if (tile == null) return false;

            List<string> recipients = GetPlayerRealmCaptureRecipients(factionId, x, z);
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
            if (!captured) return false;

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
            PrototypeArmyController army = FindObjectOfType<PrototypeArmyController>();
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

            // The starting field army is sized to its actual four-tile core.
            // Three established farms cover its canonical food upkeep from turn one.
            if (territoryWorld != null)
            {
                int bestProvince = -1, bestOwned = 0;
                for (int i = 0; i < regionEconomies.Length; i++)
                {
                    int owned = territoryWorld.CountOwnedTilesInRegion("PLAYER", i);
                    if (owned > bestOwned) { bestOwned = owned; bestProvince = i; }
                }
                if (bestProvince >= 0 && regionEconomies[bestProvince] != null)
                    regionEconomies[bestProvince].farmLevel = 4;
            }
        }

        private void TickPrototypeEconomy()
        {
            PrototypeResourceBundle production = GetPlayerHourlyProduction();
            fractionalProduction[0] += production.wood;
            fractionalProduction[1] += production.stone;
            fractionalProduction[2] += production.iron;
            fractionalProduction[3] += production.food;
            fractionalProduction[4] += production.gold;
            woodStock += Mathf.FloorToInt(fractionalProduction[0]); fractionalProduction[0] %= 1f;
            stoneStock += Mathf.FloorToInt(fractionalProduction[1]); fractionalProduction[1] %= 1f;
            ironStock += Mathf.FloorToInt(fractionalProduction[2]); fractionalProduction[2] %= 1f;
            foodStock += Mathf.FloorToInt(fractionalProduction[3]); fractionalProduction[3] %= 1f;
            fractionalFoodUpkeep += playerFoodUpkeepPerHour;
            int foodConsumed = Mathf.FloorToInt(fractionalFoodUpkeep);
            fractionalFoodUpkeep %= 1f;
            foodStock = Mathf.Max(0, foodStock - foodConsumed);
            goldStock += Mathf.FloorToInt(fractionalProduction[4]); fractionalProduction[4] %= 1f;
        }

        public bool SavePrototypeWorld()
        {
            PrototypeArmyController army = FindObjectOfType<PrototypeArmyController>();
            if (territoryWorld == null || factionHierarchy == null ||
                aiNationSimulation == null || warSystem == null || diplomacySystem == null ||
                campaignArmySystem == null || campaignEndgame == null ||
                army == null || regionEconomies == null || regionEconomies.Length != 9 ||
                prototypeRegionOwners == null || prototypeRegionOwners.Length != 9 ||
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
                saveVersion = 5,
                fractionalProduction = (float[])fractionalProduction.Clone(),
                fractionalFoodUpkeep = fractionalFoodUpkeep,
                campaignChronicle = campaignChronicle.ToArray(),
                owners = (string[])prototypeRegionOwners.Clone(),
                wood = woodStock,
                stone = stoneStock,
                iron = ironStock,
                food = foodStock,
                gold = goldStock,
                farmLevels = new int[9],
                lumberLevels = new int[9],
                quarryLevels = new int[9],
                mineLevels = new int[9],
                marketLevels = new int[9],
                factions = factionHierarchy == null ? null : factionHierarchy.CreateSaveCopy(),
                aiNations = aiNationSimulation == null ? null : aiNationSimulation.CreateSaveCopy(),
                worldMapSize = mapSize, worldCellSize = cellSize, worldHeightScale = heightScale,
                worldNoiseScale = noiseScale, worldSeed = seed, worldTreeCount = treeCount,
                startingFactionCount = startingFactionCount,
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
            PrototypeEnemyGarrison garrison = FindObjectOfType<PrototypeEnemyGarrison>();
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

            if (save == null || save.saveVersion > 5 || save.owners == null || save.owners.Length != 9 ||
                save.farmLevels == null || save.farmLevels.Length != 9 ||
                save.lumberLevels == null || save.lumberLevels.Length != 9 ||
                save.quarryLevels == null || save.quarryLevels.Length != 9 ||
                save.mineLevels == null || save.mineLevels.Length != 9 ||
                save.marketLevels == null || save.marketLevels.Length != 9 ||
                !ValidatePrototypeSaveBeforeRestore(save))
            {
                save = null;
                return false;
            }
            return true;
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

            if (save.worldMapSize > 0 && save.worldMapSize < 45) return false;
            if (save.worldMapSize >= 45)
            {
                bool regenerate = mapSize != save.worldMapSize ||
                    !Mathf.Approximately(cellSize, save.worldCellSize) ||
                    !Mathf.Approximately(heightScale, save.worldHeightScale) ||
                    !Mathf.Approximately(noiseScale, save.worldNoiseScale) ||
                    seed != save.worldSeed || treeCount != save.worldTreeCount;
                mapSize = Mathf.Max(45, save.worldMapSize);
                cellSize = Mathf.Max(0.2f, save.worldCellSize);
                heightScale = Mathf.Max(0f, save.worldHeightScale);
                noiseScale = Mathf.Max(0.001f, save.worldNoiseScale);
                seed = Mathf.Clamp(save.worldSeed, 0, 99999);
                treeCount = Mathf.Max(0, save.worldTreeCount);
                startingFactionCount = Mathf.Clamp(save.startingFactionCount, 45, 54);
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

            if (aiNationSimulation == null) aiNationSimulation = new PrototypeAiNationSimulation();
            if (save.aiNations == null)
                aiNationSimulation.Initialize(factionHierarchy);
            else if (!aiNationSimulation.Restore(save.aiNations, factionHierarchy))
                return false;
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
            economyHourTimer = 0f;
            // Loading an older slot must reset the autosave guard to that slot's
            // timeline; otherwise a newer in-memory turn can suppress daily saves.
            lastAutosavedTurn = territoryWorld.turn;
            Time.timeScale = campaignEndgame.outcome == PrototypeCampaignOutcome.InProgress ? 1f : 0f;
            fractionalFoodUpkeep = 0f;
            for (int i = 0; i < fractionalProduction.Length; i++) fractionalProduction[i] = 0f;
            if (save.saveVersion >= 3)
            {
                Array.Copy(save.fractionalProduction, fractionalProduction, fractionalProduction.Length);
                fractionalFoodUpkeep = save.fractionalFoodUpkeep;
            }

            for (int i = 0; i < 9; i++)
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
                economy.goldPerHour += economy.marketLevel * 4f;
            }
            if (save.saveVersion < 2) EnsurePlayerStartingFarmLevels();
            woodStock = Mathf.Max(0, save.wood);
            stoneStock = Mathf.Max(0, save.stone);
            ironStock = Mathf.Max(0, save.iron);
            foodStock = Mathf.Max(0, save.food);
            goldStock = Mathf.Max(0, save.gold);
            RefreshRegionBorders();
            PrototypeArmyController army = FindObjectOfType<PrototypeArmyController>();
            if (army != null) army.ReadSaveData(save);
            PrototypeEnemyGarrison garrison = FindObjectOfType<PrototypeEnemyGarrison>();
            if (garrison != null) garrison.ReadSaveData(save);
            BuildTerritoryBorders();
            UpdateCampaignArmyMarkers();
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

        private bool ValidatePrototypeSaveBeforeRestore(PrototypeWorldSaveData save)
        {
            if (save == null || save.saveVersion < 0 || save.saveVersion > 5) return false;
            if (save.wood < 0 || save.stone < 0 || save.iron < 0 || save.food < 0 || save.gold < 0)
                return false;
            if (save.worldMapSize != 0 && save.worldMapSize < 45) return false;
            if (save.worldMapSize > 0 &&
                (save.worldMapSize > 4096 || float.IsNaN(save.worldCellSize) ||
                 float.IsInfinity(save.worldCellSize) || save.worldCellSize <= 0f ||
                 float.IsNaN(save.worldHeightScale) || float.IsInfinity(save.worldHeightScale) ||
                 save.worldHeightScale < 0f || float.IsNaN(save.worldNoiseScale) ||
                 float.IsInfinity(save.worldNoiseScale) || save.worldNoiseScale <= 0f ||
                 save.worldSeed < 0 || save.worldSeed > 99999 || save.worldTreeCount < 0 ||
                 save.startingFactionCount < 45 || save.startingFactionCount > 54))
                return false;
            if (save.owners == null || save.owners.Length != 9 ||
                save.farmLevels == null || save.farmLevels.Length != 9 ||
                save.lumberLevels == null || save.lumberLevels.Length != 9 ||
                save.quarryLevels == null || save.quarryLevels.Length != 9 ||
                save.mineLevels == null || save.mineLevels.Length != 9 ||
                save.marketLevels == null || save.marketLevels.Length != 9)
                return false;
            for (int i = 0; i < 9; i++)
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
                (save.worldMapSize >= 45 && candidateTerritory.width != save.worldMapSize) ||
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

            int woodCost = 0, stoneCost = 0, goldCost = 0;
            switch (industry)
            {
                case "farm": woodCost = 40; stoneCost = 10; goldCost = 25; break;
                case "lumber": woodCost = 30; stoneCost = 10; goldCost = 20; break;
                case "quarry": woodCost = 20; stoneCost = 30; goldCost = 20; break;
                case "mine": woodCost = 40; stoneCost = 30; goldCost = 50; break;
                case "market": woodCost = 50; stoneCost = 30; goldCost = 50; break;
                default: message = "Unknown regional industry."; return false;
            }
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
                case "market": economy.goldPerHour += 4f; economy.marketLevel++; break;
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
            int garrisonUpkeep = territoryWorld == null ? 0 : territoryWorld.GetFactionGarrisonUpkeep("PLAYER");
            playerFoodUpkeepPerHour = Mathf.Max(0, foodPerHour) + garrisonUpkeep;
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
            PrototypeArmyController army = FindObjectOfType<PrototypeArmyController>();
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
                    PrototypeArmyController playerArmy = FindObjectOfType<PrototypeArmyController>();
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

        public bool CanRecruitSelectedGarrison(bool archers)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return false;
            int company = archers ? 3 : 4;
            int total = tile.garrisonSpearmen + tile.garrisonArchers;
            int food = archers ? 24 : 20, iron = archers ? 9 : 6, gold = archers ? 18 : 14;
            return total + company <= GetSelectedSettlementGarrisonCapacity() &&
                foodStock >= food && ironStock >= iron && goldStock >= gold;
        }

        public bool TryRecruitSelectedGarrison(bool archers)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null || !CanRecruitSelectedGarrison(archers)) return false;
            int recruited, food, iron, gold;
            if (!territoryWorld.TryRecruitSettlementGarrison("PLAYER", tile.x, tile.z, archers,
                foodStock, ironStock, goldStock, out recruited, out food, out iron, out gold)) return false;
            foodStock -= food; ironStock -= iron; goldStock -= gold;
            BuildCampaignSettlementMarkers();
            PrototypeArmyController playerArmy = FindObjectOfType<PrototypeArmyController>();
            PrototypeForce fieldForce = playerArmy == null ? new PrototypeForce() : playerArmy.GetForceSnapshot();
            int fieldUpkeep = fieldForce.spearman + fieldForce.archer + fieldForce.cavalry * 2 +
                fieldForce.ram * 2 + fieldForce.catapult * 3;
            SetPlayerFoodUpkeep(fieldUpkeep);
            SelectCampaignTile(new Vector3((tile.x + 0.5f) * cellSize, 0f, (tile.z + 0.5f) * cellSize));
            RecordCampaignEvent(tile.settlementId + " recruited " + recruited + (archers ? " archers." : " spearmen."));
            return true;
        }

        public string GetPrototypeEconomySummary()
        {
            PrototypeResourceBundle production = GetPlayerHourlyProduction();
            return "STOCK W " + woodStock + " S " + stoneStock + " I " + ironStock +
                   " F " + foodStock + " G " + goldStock +
                   "  |  /H +" + production.wood + " +" + production.stone +
                   " +" + production.iron + " +" + production.food +
                   " -" + playerFoodUpkeepPerHour + " +" + production.gold +
                   (foodStock <= 0 ? "  |  FOOD SHORTAGE" : "");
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
        public int worldMapSize, worldSeed, worldTreeCount, startingFactionCount;
        public float worldCellSize, worldHeightScale, worldNoiseScale;
        public int territoryWidth, territoryHeight, territorySeed, territoryTurn;
        public List<string> territoryFactionIds;
        public List<PrototypeTerritoryTile> territoryTiles;
        public List<PrototypeWarRecord> wars;
        public List<PrototypeDiplomacyRelation> diplomacy;
        public List<PrototypeCampaignArmyState> campaignArmies;
        public List<string> territoryEliminatedFactionIds;
        public PrototypeCampaignEndgameState campaignEndgame;
    }

}
