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
    public sealed class WorldPrototypeBootstrap : MonoBehaviour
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
            campaignArmySystem.ReconcilePositions(territoryWorld);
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
            campaignArmySystem.ReconcilePositions(territoryWorld);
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
                campaignArmySystem.RetreatArmyFromCapturedTile(territoryWorld, factionId, x, z);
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

        public bool TryPlunderFactionResources(string factionId, float share, out PrototypeResourceBundle loot)
        {
            loot = new PrototypeResourceBundle();
            if (!IsCampaignRunning() || aiNationSimulation == null ||
                !IsPlayerAtWarWith(factionId) || !aiNationSimulation.TryLootResources(factionId, share, out loot))
                return false;
            AddPlayerResources(loot);
            RecordCampaignEvent("PLAYER raided " + factionId + " and seized W" + loot.wood +
                " S" + loot.stone + " I" + loot.iron + " F" + loot.food + " G" + loot.gold + ".");
            return true;
        }

        public bool TryPlayerClaimAdjacent()
        {
            if (!IsCampaignRunning() || territoryWorld == null ||
                factionHierarchy == null || factionHierarchy.Find("PLAYER") == null ||
                factionHierarchy.Find("PLAYER").isEliminated) return false;
            if (woodStock < 10 || foodStock < 5 || goldStock < 5) return false;
            PrototypeTerritoryTile tile;
            if (!territoryWorld.TryClaimAdjacent("PLAYER", territoryWorld.turn, out tile)) return false;
            woodStock -= 10; foodStock -= 5; goldStock -= 5;
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            if (player != null && !string.IsNullOrEmpty(tile.settlementId)) player.prestige += 12;
            SyncPlayerFactionProgress();
            BuildTerritoryBorders();
            RecordCampaignEvent("PLAYER claimed frontier tile " + (tile.x + 1) + "," + (tile.z + 1) + ".");
            return true;
        } 
        public bool TryRecruitPlayerUnit(string unitType, out string reason)
        {
            if (!IsCampaignRunning() || territoryWorld == null || factionHierarchy == null ||
                factionHierarchy.Find("PLAYER") == null || factionHierarchy.Find("PLAYER").isEliminated)
            {
                reason = "The player realm is not available for recruitment.";
                return false;
            }
            PrototypeArmyController army = FindObjectOfType<PrototypeArmyController>();
            if (army == null)
            {
                reason = "The field army is unavailable.";
                return false;
            }
            int currentX = Mathf.Clamp(Mathf.FloorToInt(army.transform.position.x / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.width - 1);
            int currentZ = Mathf.Clamp(Mathf.FloorToInt(army.transform.position.z / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.height - 1);
            PrototypeTerritoryTile rally = null;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || tile.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                int distance = Mathf.Abs(tile.x - currentX) + Mathf.Abs(tile.z - currentZ);
                if (distance < bestDistance) { bestDistance = distance; rally = tile; }
            }
            if (rally == null)
            {
                reason = "No friendly settlement is available as a recruitment center.";
                return false;
            }

            var treasury = new PrototypeResourceBundle {
                wood=woodStock, stone=stoneStock, iron=ironStock, food=foodStock, gold=goldStock
            };
            PrototypeForce force = army.GetForceSnapshot();
            int oldSpearmen=force.spearman, oldArchers=force.archer, oldCavalry=force.cavalry;
            int oldRams=force.ram, oldCatapults=force.catapult;
            if (!PrototypeRecruitmentRules.TryRecruit(treasury, force, unitType, out reason)) return false;

            woodStock=treasury.wood; stoneStock=treasury.stone; ironStock=treasury.iron;
            foodStock=treasury.food; goldStock=treasury.gold;
            army.AddPlayerUnits(force.spearman-oldSpearmen, force.archer-oldArchers,
                force.cavalry-oldCavalry, force.ram-oldRams, force.catapult-oldCatapults);
            reason += " Recruits from " + rally.settlementId + " joined the field army without interrupting its orders.";
            RecordCampaignEvent("PLAYER recruited " + unitType + " at " + rally.settlementId + ".");
            return true;
        }

        public string GetTerritoryWorldSummary()
        {
            return territoryWorld == null ? "TERRITORY: unavailable" : territoryWorld.GetSummary();
        }

        public string ResolveGarrisonFactionId(string currentFactionId)
        {
            List<string> activeWars = GetPlayerActiveWarTargets();
            if (activeWars.Count > 0) return activeWars[0];
            List<string> adjacent = GetPlayerAdjacentFactionIds();
            if (adjacent.Contains(currentFactionId)) return currentFactionId;
            return adjacent.Count > 0 ? adjacent[0] : currentFactionId;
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
            if (!IsCampaignRunning() || territoryWorld == null || warSystem == null ||
                warSystem.GetActiveWar("PLAYER", enemyFactionId) == null) return false;
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.height - 1);
            PrototypeTerritoryTile transferred = null;
            bool captured = territoryWorld.TryTransferNearestBorderTile(
                enemyFactionId, "PLAYER", x, z, out transferred);
            bool eliminated = false;
            if (!captured)
            {
                PrototypeTerritoryTile capital = null;
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = territoryWorld.tiles[i];
                    if (candidate != null && candidate.isCapital && candidate.ownerFactionId == enemyFactionId)
                    { capital = candidate; break; }
                }
                if (capital == null || !territoryWorld.TryCaptureCapital(
                    enemyFactionId, "PLAYER", capital.x, capital.z, out eliminated)) return false;
                transferred = capital;
                captured = true;
            }
            if (!captured) return false;
            PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
            if (player != null && transferred != null && !string.IsNullOrEmpty(transferred.settlementId))
                player.prestige += 12;
            if (eliminated)
                FinalizeCampaignFactionElimination(enemyFactionId);
            else if (campaignArmySystem != null) campaignArmySystem.ReconcilePositions(territoryWorld);
            SyncPlayerFactionProgress();
            SyncAiFactionProgress();
            BuildTerritoryBorders();
            UpdateCampaignArmyMarkers();
            return true;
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
            if (territoryWorld == null || factionHierarchy == null) return ids;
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
                player.IsIndependent && player.rank != PrototypeRulerRank.Lord &&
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
                territoryWorld == null ? seed : territoryWorld.seed, out dispatches);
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
            campaignArmySystem.ReconcilePositions(territoryWorld);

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

        private void ClearGenerated()
        {
            Transform old = transform.Find("Generated World");
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            regionBorderRenderers.Clear();
            regionBorderOwnerA.Clear();
            regionBorderOwnerB.Clear();
            campaignArmyMarkers.Clear();
            campaignArmyVisualRoot = null;
        }

        // Signed normalized distance to one connected continental shoreline.
        // Low-frequency domain warping forms broad bays and peninsulas; no angular sine scalloping.
        private float CoastDistance(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            float center = worldSize * 0.5f;
            float offsetX = seed * 0.0137f;
            float offsetZ = seed * 0.0271f;
            float nx = (x - center) / (worldSize * 0.5f);
            float nz = (z - center) / (worldSize * 0.5f);
            float warpX = (Mathf.PerlinNoise((x + offsetX + 173f) * 0.010f, (z + offsetZ) * 0.010f) - 0.5f) * 0.13f;
            float warpZ = (Mathf.PerlinNoise((x + offsetX) * 0.010f, (z + offsetZ + 419f) * 0.010f) - 0.5f) * 0.13f;
            float broadCoast = Mathf.PerlinNoise((x + offsetX - 307f) * 0.0065f, (z + offsetZ + 211f) * 0.0065f);
            float radial = Mathf.Sqrt(Mathf.Pow((nx + warpX) * 0.96f, 2f) + Mathf.Pow((nz + warpZ) * 1.04f, 2f));
            float coastalVariation = (broadCoast - 0.5f) * 0.075f;
            return 1f - (radial + coastalVariation);
        }

        private float ContinentalSpine(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            Vector2 start = new Vector2(worldSize * 0.22f, worldSize * 0.78f);
            Vector2 end = new Vector2(worldSize * 0.78f, worldSize * 0.24f);
            Vector2 point = new Vector2(x, z);
            Vector2 axis = end - start;
            float along = Mathf.Clamp01(Vector2.Dot(point - start, axis) / axis.sqrMagnitude);
            Vector2 nearest = start + axis * along;
            return Vector2.Distance(point, nearest);
        }

        // Macro terrain follows a simplified geomorphology model:
        // continental uplift -> broad plateaus/hills -> convergent mountain belt -> coastal shelf.
        // Seeded noise only perturbs these landforms; it does not independently place mountains.
        private float HeightAt(float x, float z)
        {
            float offsetX = seed * 0.0137f;
            float offsetZ = seed * 0.0271f;
            float worldSize = mapSize * cellSize;
            float broad = Mathf.PerlinNoise((x + offsetX) * noiseScale * 0.34f, (z + offsetZ) * noiseScale * 0.34f);
            float regional = Mathf.PerlinNoise((x + offsetX + 173f) * noiseScale * 0.82f, (z + offsetZ - 91f) * noiseScale * 0.82f);
            float detail = Mathf.PerlinNoise((x + offsetX - 307f) * noiseScale * 2.1f, (z + offsetZ + 419f) * noiseScale * 2.1f);

            float warpX = (Mathf.PerlinNoise(x * 0.012f + 17f, z * 0.012f) - 0.5f) * cellSize * 2.2f;
            float warpZ = (Mathf.PerlinNoise(x * 0.012f, z * 0.012f + 31f) - 0.5f) * cellSize * 2.2f;
            float spineDistance = ContinentalSpine(x + warpX, z + warpZ);
            float mountainWidth = worldSize * 0.055f;
            float orogeny = Mathf.Exp(-(spineDistance * spineDistance) / (mountainWidth * mountainWidth));
            float ridgeNoise = Mathf.PerlinNoise((x + offsetX - 63f) * noiseScale * 0.72f, (z + offsetZ + 211f) * noiseScale * 0.72f);
            float ridgeSharpness = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ridgeNoise * 2f - 1f)), 1.65f);
            float mountainRelief = orogeny * (0.58f + ridgeSharpness * 0.72f) * heightScale * 2.15f;

            float foothillMask = Mathf.Exp(-Mathf.Pow(spineDistance / (mountainWidth * 2.7f), 2f));
            float foothills = foothillMask * Mathf.SmoothStep(0.28f, 0.72f, regional) * heightScale * 0.72f;
            float plateau = (broad - 0.40f) * heightScale * 1.15f;
            float rollingHills = (regional - 0.5f) * heightScale * 0.48f;
            float erodedRelief = (detail - 0.5f) * heightScale * 0.16f;
            float interiorUplift = Mathf.SmoothStep(0.02f, 0.65f, CoastDistance(x, z)) * heightScale * 0.22f;
            float landform = Mathf.Max(0.12f, 0.82f + plateau + rollingHills + foothills + mountainRelief + erodedRelief + interiorUplift);

            // A broad shelf and low coastal plain rise gradually toward the continental interior.
            float coastDistance = CoastDistance(x, z);
            float coastMask = Mathf.SmoothStep(-0.025f, 0.12f, coastDistance);
            float shelf = Mathf.SmoothStep(0.0f, 0.24f, coastDistance);
            float coastalElevation = Mathf.Lerp(0.10f, landform, shelf);
            return Mathf.Lerp(0.035f, coastalElevation, coastMask);
        }

        public float GetSurfaceHeightAt(float x, float z)
        {
            return HeightAt(x, z);
        }

        public bool IsLandAt(float x, float z)
        {
            return CoastDistance(x, z) > 0.015f && HeightAt(x, z) > 0.12f;
        }

        /// <summary>
        /// Converts the generated height/moisture fields into the CORE SPEC combat terrain classes.
        /// Thresholds are prototype classification values, not new simulation balance rules.
        /// </summary>
        public string GetCombatTerrainAt(Vector3 worldPosition)
        {
            float elevation = HeightAt(worldPosition.x, worldPosition.z);
            if (elevation >= 8.5f) return "snow";
            if (elevation >= 3.6f) return "highland";
            if (MoistureAt(worldPosition.x, worldPosition.z) >= 0.57f) return "forest";
            return "plains";
        }

        // Simplified prevailing-wind rainfall: moist air enters from the west,
        // rises on the windward mountain slope, then dries behind the ridge.
        private float MoistureAt(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            float baseRain = 0.42f + Mathf.PerlinNoise((x + seed * 0.17f) * 0.010f, (z - seed * 0.11f) * 0.010f) * 0.20f;
            float ridgeSigned = (x / Mathf.Max(1f, worldSize) - 0.5f) * 0.72f +
                                (z / Mathf.Max(1f, worldSize) - 0.5f) * 0.28f;
            float windwardBoost = Mathf.SmoothStep(-0.22f, -0.02f, ridgeSigned) * 0.20f;
            float rainShadow = Mathf.SmoothStep(0.02f, 0.28f, ridgeSigned) * 0.27f;
            float coastalHumidity = Mathf.SmoothStep(0.02f, 0.42f, CoastDistance(x, z)) * -0.08f;
            return Mathf.Clamp01(baseRain + windwardBoost - rainShadow + coastalHumidity);
        }

        private void BuildOcean()
        {
            float center = mapSize * cellSize * 0.5f;
            float extent = mapSize * cellSize / 10f * 2.35f + 3.5f;
            CreatePrimitive(generatedRoot, PrimitiveType.Plane, "Coastal Sea",
                new Vector3(center, -0.08f, center),
                new Vector3(extent, 1f, extent),
                new Color(0.16f, 0.34f, 0.43f));
        }

        private Color GetRegionPaletteTint(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            float gx = Mathf.Clamp(x / worldSize * 3f - 0.5f, 0f, 2f);
            float gz = Mathf.Clamp(z / worldSize * 3f - 0.5f, 0f, 2f);
            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            int x1 = Mathf.Min(2, x0 + 1);
            int z1 = Mathf.Min(2, z0 + 1);
            float tx = Mathf.SmoothStep(0f, 1f, gx - x0);
            float tz = Mathf.SmoothStep(0f, 1f, gz - z0);
            Color north = Color.Lerp(RegionPalette[z0 * 3 + x0], RegionPalette[z0 * 3 + x1], tx);
            Color south = Color.Lerp(RegionPalette[z1 * 3 + x0], RegionPalette[z1 * 3 + x1], tx);
            return Color.Lerp(north, south, tz);
        }

        private void BuildTerrain()
        {
            const int subdivisionsPerCell = 5;
            int resolution = mapSize * subdivisionsPerCell;
            int side = resolution + 1;
            var vertices = new Vector3[side * side];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[resolution * resolution * 6];

            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                int i = z * side + x;
                float worldX = x * cellSize / subdivisionsPerCell;
                float worldZ = z * cellSize / subdivisionsPerCell;
                float h = HeightAt(worldX, worldZ);
                vertices[i] = new Vector3(worldX, h, worldZ);
                uv[i] = new Vector2((float)x / resolution, (float)z / resolution);

                float sampleDistance = cellSize / subdivisionsPerCell;
                float slope = 0f;
                if (x > 0 && z > 0)
                {
                    slope = (Mathf.Abs(h - HeightAt(worldX - sampleDistance, worldZ)) +
                             Mathf.Abs(h - HeightAt(worldX, worldZ - sampleDistance))) / Mathf.Max(0.01f, sampleDistance);
                }
                float elevation = h / Mathf.Max(0.01f, heightScale);
                float moisture = MoistureAt(worldX, worldZ);
                Color dryGrass = new Color(0.55f, 0.50f, 0.29f);
                Color lushGrass = new Color(0.24f, 0.39f, 0.25f);
                Color grassTone = Color.Lerp(dryGrass, lushGrass, Mathf.SmoothStep(0.28f, 0.76f, moisture));
                float normalizedX = worldX / Mathf.Max(1f, mapSize * cellSize);
                float normalizedZ = worldZ / Mathf.Max(1f, mapSize * cellSize);
                float southeasternAridity = Mathf.SmoothStep(0.48f, 0.92f, normalizedX) *
                                            Mathf.SmoothStep(0.48f, 0.94f, normalizedZ);
                grassTone = Color.Lerp(grassTone, dryGrass, southeasternAridity * 0.78f);
                Color baseColor = elevation < 0.34f ? Color.Lerp(lowland, grassTone, 0.35f) :
                                  elevation < 0.92f ? Color.Lerp(meadow, grassTone, 0.58f) :
                                  elevation < 1.42f ? highland : rock;
                float coastBlend = Mathf.SmoothStep(0.015f, 0.105f, CoastDistance(worldX, worldZ));
                Color beach = new Color(0.66f, 0.58f, 0.39f);
                baseColor = Color.Lerp(beach, baseColor, coastBlend);

                // Softly blend neighboring region palettes; no hard painted borders.
                Color regionTint = GetRegionPaletteTint(worldX, worldZ);
                baseColor = Color.Lerp(baseColor, regionTint, 0.22f);

                float cliffBlend = Mathf.SmoothStep(0.42f, 0.95f, slope);
                Color slopeTint = Color.Lerp(highland, rock, cliffBlend);
                baseColor = Color.Lerp(baseColor, slopeTint, Mathf.Clamp01(slope * 0.68f));

                // Snow is a visual high-altitude cap, not a new simulation rule.
                Color alpineSnow = new Color(0.78f, 0.82f, 0.84f);
                float snowBlend = Mathf.SmoothStep(2.05f, 2.55f, elevation);
                colors[i] = Color.Lerp(baseColor, alpineSnow, snowBlend);
            }

            int t = 0;
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int a = z * side + x;
                int b = a + 1;
                int c = a + side;
                int d = c + 1;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }

            var mesh = new Mesh { name = "Eldoria Procedural Landscape" };
            mesh.indexFormat = vertices.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var terrain = new GameObject("Continuous Terrain");
            terrain.transform.SetParent(generatedRoot, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = CreateVertexMaterial();
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private Material CreateVertexMaterial()
        {
            Shader shader = Shader.Find("Eldoria/Manhwa Vertex Terrain");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = "Manhwa Terrain - Vertex Color" };
            material.enableInstancing = true;
            material.SetFloat("_Smoothness", 0.18f);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            return material;
        }

        private void BuildMountainLandmarks()
        {
            // Distinct rocky summits reinforce the continental spine at far zoom.
            float worldSize = mapSize * cellSize;
            Vector2 start = new Vector2(worldSize * 0.22f, worldSize * 0.78f);
            Vector2 end = new Vector2(worldSize * 0.78f, worldSize * 0.24f);
            Vector2 axis = end - start;
            Vector2 perpendicular = new Vector2(-axis.y, axis.x).normalized;
            for (int i = 0; i < 9; i++)
            {
                float t = 0.10f + i * 0.10f;
                Vector2 point = Vector2.Lerp(start, end, t) + perpendicular * ((i % 2 == 0 ? 1f : -1f) * cellSize * (0.8f + (i % 3) * 0.45f));
                float x = point.x;
                float z = point.y;
                if (CoastDistance(x, z) < 0.12f) continue;
                float baseHeight = HeightAt(x, z);
                float radius = cellSize * (1.35f + (i % 3) * 0.32f);
                float peakHeight = cellSize * (2.0f + (i % 4) * 0.72f);
                CreateJaggedPeak("Continental Crown " + (i + 1), new Vector3(x, baseHeight - 0.15f, z),
                    radius, peakHeight, new Color(0.34f, 0.35f, 0.35f), new Color(0.77f, 0.81f, 0.83f), seed + i * 97);
            }
        }

        private void CreateJaggedPeak(string peakName, Vector3 position, float radius, float height, Color stone, Color snow, int variationSeed)
        {
            const int sides = 9;
            var vertices = new Vector3[sides * 2 + 1];
            var triangles = new int[sides * 6];
            var random = new System.Random(variationSeed);
            float[] irregular = new float[sides];
            for (int i = 0; i < sides; i++)
                irregular[i] = 0.78f + (float)random.NextDouble() * 0.42f;

            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float r = radius * irregular[i];
                vertices[i] = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                vertices[sides + i] = new Vector3(Mathf.Cos(angle) * r * 0.43f,
                    height * (0.57f + (float)random.NextDouble() * 0.12f),
                    Mathf.Sin(angle) * r * 0.43f);
                int next = (i + 1) % sides;
                int tri = i * 6;
                // Reverse winding so the rock faces point outward under back-face culling.
                triangles[tri] = i;
                triangles[tri + 1] = sides + i;
                triangles[tri + 2] = next;
                triangles[tri + 3] = next;
                triangles[tri + 4] = sides + i;
                triangles[tri + 5] = sides + next;
            }
            vertices[sides * 2] = new Vector3(radius * 0.08f, height, -radius * 0.06f);
            var upperTriangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                upperTriangles.Add(sides + i);
                upperTriangles.Add(sides * 2);
                upperTriangles.Add(sides + next);
            }
            var mesh = new Mesh { name = peakName + " Mesh" };
            mesh.vertices = vertices;
            var allTriangles = new int[triangles.Length + upperTriangles.Count];
            triangles.CopyTo(allTriangles, 0);
            upperTriangles.CopyTo(allTriangles, triangles.Length);
            mesh.triangles = allTriangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var peak = new GameObject(peakName);
            peak.transform.SetParent(generatedRoot, false);
            peak.transform.position = position;
            peak.AddComponent<MeshFilter>().sharedMesh = mesh;
            peak.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(stone);

            // Small snow crown on the tallest ridges; omitted on lower foothill spires.
            if (height > cellSize * 3.2f)
            {
                var capVertices = new Vector3[sides + 1];
                var capTriangles = new int[sides * 3];
                capVertices[0] = new Vector3(radius * 0.035f, height * 0.91f, -radius * 0.025f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    float r = radius * 0.19f * irregular[i];
                    capVertices[i + 1] = new Vector3(Mathf.Cos(angle) * r, height * 0.70f, Mathf.Sin(angle) * r);
                    int next = (i + 1) % sides + 1;
                    capTriangles[i * 3] = 0;
                    capTriangles[i * 3 + 1] = next;
                    capTriangles[i * 3 + 2] = i + 1;
                }
                var capMesh = new Mesh { name = peakName + " Snow Cap Mesh" };
                capMesh.vertices = capVertices;
                capMesh.triangles = capTriangles;
                capMesh.RecalculateNormals();
                capMesh.RecalculateBounds();
                var cap = new GameObject("Snow Crown");
                cap.transform.SetParent(peak.transform, false);
                cap.AddComponent<MeshFilter>().sharedMesh = capMesh;
                cap.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(snow);
            }
        }

        private void BuildRockOutcrops()
        {
            // Boulder groups make highland slopes read as rocky terrain, not smooth green hills.
            var random = new System.Random(seed + 4409);
            var parent = new GameObject("Highland Rock Outcrops").transform;
            parent.SetParent(generatedRoot, false);
            float worldSize = mapSize * cellSize;
            Vector2 start = new Vector2(worldSize * 0.22f, worldSize * 0.78f);
            Vector2 end = new Vector2(worldSize * 0.78f, worldSize * 0.24f);
            Vector2 axis = end - start;
            Vector2 side = new Vector2(-axis.y, axis.x).normalized;
            for (int i = 0; i < 84; i++)
            {
                float t = (float)random.NextDouble() * 0.88f + 0.06f;
                Vector2 spine = Vector2.Lerp(start, end, t);
                Vector2 p = spine + side * (((float)random.NextDouble() - 0.5f) * cellSize * 10f);
                float x = Mathf.Clamp(p.x, cellSize * 2f, worldSize - cellSize * 2f);
                float z = Mathf.Clamp(p.y, cellSize * 2f, worldSize - cellSize * 2f);
                float ground = HeightAt(x, z);
                if (ground < heightScale * 0.85f || CoastDistance(x, z) < 0.08f) continue;
                float sx = cellSize * (0.18f + (float)random.NextDouble() * 0.34f);
                float sy = sx * (0.55f + (float)random.NextDouble() * 0.75f);
                var boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = "Weathered Highland Boulder";
                boulder.transform.SetParent(parent, false);
                boulder.transform.position = new Vector3(x, ground + sy * 0.34f, z);
                boulder.transform.rotation = Quaternion.Euler(
                    (float)random.NextDouble() * 24f,
                    (float)random.NextDouble() * 360f,
                    (float)random.NextDouble() * 24f);
                boulder.transform.localScale = new Vector3(sx * 1.25f, sy, sx);
                var renderer = boulder.GetComponent<Renderer>();
                float shade = 0.34f + (float)random.NextDouble() * 0.18f;
                renderer.sharedMaterial = CreateSimpleMaterial(new Color(shade, shade * 1.02f, shade * 1.04f));
                var collider = boulder.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
            }
        }

        // Keep drainage sampling proportional to campaign-world resolution.
        // The default 60x60 world remains exactly 72x72 for visual continuity;
        // larger maps gain proportionally finer watershed and tributary detail.
        private int DrainageGrid { get { return Mathf.Clamp(Mathf.CeilToInt(mapSize * 1.2f), 72, 240); } }
        private static readonly int[,] DrainageDirections =
        {
            { -1,-1 }, { 0,-1 }, { 1,-1 }, { -1,0 },
            { 1,0 }, { -1,1 }, { 0,1 }, { 1,1 }
        };
        private float[] drainageHeight;
        private float[] filledHeight;
        private int[] drainageParent;
        private float[] flowAccumulation;
        private bool[] drainageLand;
        private float drainageStep;
        private readonly List<int> drainageOrder = new List<int>();

        private struct DrainageNode : System.IComparable<DrainageNode>
        {
            public float height;
            public int index;
            public int CompareTo(DrainageNode other)
            {
                int byHeight = height.CompareTo(other.height);
                return byHeight != 0 ? byHeight : index.CompareTo(other.index);
            }
        }

        private void BuildRiver()
        {
            BuildDrainageField();
            int source = -1;
            float greatestFlow = 0f;
            for (int i = 0; i < flowAccumulation.Length; i++)
            {
                if (!drainageLand[i]) continue;
                int x = i % DrainageGrid, z = i / DrainageGrid;
                if (CoastDistance(x * drainageStep, z * drainageStep) < 0.12f) continue;
                if (flowAccumulation[i] > greatestFlow)
                {
                    greatestFlow = flowAccumulation[i];
                    source = i;
                }
            }
            if (source < 0) return;

            var path = TraceDrainagePath(source, null);
            if (path.Count < 3) return;
            mainRiverPath.AddRange(path);
            CreateRiverRibbon("Terrain-following Main River", path, cellSize * 0.42f);
        }

        private void BuildDrainageField()
        {
            int count = DrainageGrid * DrainageGrid;
            float worldSize = mapSize * cellSize;
            drainageStep = worldSize / (DrainageGrid - 1);
            drainageHeight = new float[count];
            filledHeight = new float[count];
            drainageParent = new int[count];
            flowAccumulation = new float[count];
            drainageLand = new bool[count];
            var visited = new bool[count];
            drainageOrder.Clear();
            var open = new SortedSet<DrainageNode>();

            for (int i = 0; i < count; i++)
            {
                int x = i % DrainageGrid, z = i / DrainageGrid;
                float px = x * drainageStep, pz = z * drainageStep;
                drainageHeight[i] = HeightAt(px, pz);
                filledHeight[i] = drainageHeight[i];
                drainageLand[i] = CoastDistance(px, pz) > 0.015f && drainageHeight[i] > 0.12f;
                drainageParent[i] = -1;
                flowAccumulation[i] = drainageLand[i] ? 1f : 0f;
            }

            // Priority-Flood: every coastal land cell adjacent to sea is an outlet.
            // Depressions are filled to their lowest spill elevation and every cell
            // receives a deterministic D8 receiver pointing toward an outlet.
            for (int z = 0; z < DrainageGrid; z++)
            for (int x = 0; x < DrainageGrid; x++)
            {
                int i = z * DrainageGrid + x;
                if (!drainageLand[i]) continue;
                bool outlet = x == 0 || z == 0 || x == DrainageGrid - 1 || z == DrainageGrid - 1;
                for (int d = 0; d < 8 && !outlet; d++)
                {
                    int nx = x + DrainageDirections[d, 0];
                    int nz = z + DrainageDirections[d, 1];
                    if (!drainageLand[nz * DrainageGrid + nx]) outlet = true;
                }
                if (!outlet) continue;
                visited[i] = true;
                open.Add(new DrainageNode { height = filledHeight[i], index = i });
            }

            while (open.Count > 0)
            {
                DrainageNode node = open.Min;
                open.Remove(node);
                int current = node.index;
                drainageOrder.Add(current);
                int x = current % DrainageGrid, z = current / DrainageGrid;
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + DrainageDirections[d, 0];
                    int nz = z + DrainageDirections[d, 1];
                    if (nx < 0 || nz < 0 || nx >= DrainageGrid || nz >= DrainageGrid) continue;
                    int next = nz * DrainageGrid + nx;
                    if (!drainageLand[next] || visited[next]) continue;
                    visited[next] = true;
                    drainageParent[next] = current;
                    filledHeight[next] = Mathf.Max(drainageHeight[next], filledHeight[current] + 0.001f);
                    open.Add(new DrainageNode { height = filledHeight[next], index = next });
                }
            }

            // Any disconnected land pocket is safely excluded rather than assigned a false outlet.
            for (int i = 0; i < count; i++)
                if (!visited[i]) drainageLand[i] = false;

            // Accumulate upstream contributing cells from high spill elevations toward outlets.
            for (int i = drainageOrder.Count - 1; i >= 0; i--)
            {
                int cell = drainageOrder[i];
                int receiver = drainageParent[cell];
                if (receiver >= 0) flowAccumulation[receiver] += flowAccumulation[cell];
            }
        }

        private List<Vector2> TraceDrainagePath(int source, HashSet<int> stopAt)
        {
            var path = new List<Vector2>();
            var visited = new HashSet<int>();
            int current = source;
            while (current >= 0 && visited.Add(current) && path.Count < DrainageGrid * DrainageGrid)
            {
                int x = current % DrainageGrid, z = current / DrainageGrid;
                path.Add(new Vector2(x * drainageStep, z * drainageStep));
                if (stopAt != null && stopAt.Contains(current)) break;
                current = drainageParent[current];
            }
            return path;
        }

        private void CreateRiverRibbon(string riverName, List<Vector2> path, float halfWidth)
        {
            var vertices = new Vector3[path.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(path.Count - 1) * 6];
            float total = 0f;
            for (int i = 1; i < path.Count; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float travelled = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                if (i > 0) travelled += Vector2.Distance(path[i - 1], path[i]);
                float width = halfWidth * Mathf.Lerp(0.68f, 1.0f, Mathf.Clamp01((float)i / (path.Count - 1)));
                float y = HeightAt(path[i].x, path[i].y) + 0.12f;
                vertices[i * 2] = new Vector3(path[i].x + side.x * width, y, path[i].y + side.y * width);
                vertices[i * 2 + 1] = new Vector3(path[i].x - side.x * width, y, path[i].y - side.y * width);
                uv[i * 2] = new Vector2(0f, total > 0f ? travelled / total * 8f : 0f);
                uv[i * 2 + 1] = new Vector2(1f, uv[i * 2].y);
                if (i < path.Count - 1)
                {
                    int t = i * 6, v = i * 2;
                    triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = riverName + " Mesh" };
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.uv = uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var river = new GameObject(riverName);
            river.transform.SetParent(generatedRoot, false);
            river.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = river.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(riverColor);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildLakes()
        {
            if (drainageHeight == null || filledHeight == null) return;
            int count = drainageHeight.Length;
            var visited = new bool[count];
            var component = new List<int>();
            int created = 0;
            for (int seedCell = 0; seedCell < count && created < 3; seedCell++)
            {
                if (visited[seedCell] || !drainageLand[seedCell] ||
                    filledHeight[seedCell] - drainageHeight[seedCell] < 0.30f) continue;
                component.Clear();
                var queue = new Queue<int>();
                queue.Enqueue(seedCell);
                visited[seedCell] = true;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    component.Add(current);
                    int x = current % DrainageGrid, z = current / DrainageGrid;
                    for (int d = 0; d < 8; d++)
                    {
                        int nx = x + DrainageDirections[d, 0];
                        int nz = z + DrainageDirections[d, 1];
                        if (nx < 0 || nz < 0 || nx >= DrainageGrid || nz >= DrainageGrid) continue;
                        int next = nz * DrainageGrid + nx;
                        if (visited[next] || !drainageLand[next] ||
                            filledHeight[next] - drainageHeight[next] < 0.30f) continue;
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }
                if (component.Count < 5 || component.Count > 180) continue;
                var spillHeights = new List<float>(component.Count);
                for (int i = 0; i < component.Count; i++) spillHeights.Add(filledHeight[component[i]]);
                spillHeights.Sort();
                float waterLevel = spillHeights[spillHeights.Count / 2];
                var lakeCells = new HashSet<int>();
                for (int i = 0; i < component.Count; i++)
                {
                    int cell = component[i];
                    if (drainageHeight[cell] < waterLevel - 0.12f) lakeCells.Add(cell);
                }
                if (lakeCells.Count < 5) continue;
                CreateBasinLake("Natural Basin Lake " + (created + 1), lakeCells, waterLevel);
                created++;
            }
        }

        private void CreateBasinLake(string lakeName, HashSet<int> waterCells, float waterLevel)
        {
            var lookup = new Dictionary<int, int>();
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>(waterCells.Count * 6);
            foreach (int cell in waterCells)
            {
                int x = cell % DrainageGrid, z = cell / DrainageGrid;
                int a = GetLakeVertex(x, z, waterLevel, lookup, vertices, uv);
                int b = GetLakeVertex(x + 1, z, waterLevel, lookup, vertices, uv);
                int d = GetLakeVertex(x, z + 1, waterLevel, lookup, vertices, uv);
                int e = GetLakeVertex(x + 1, z + 1, waterLevel, lookup, vertices, uv);
                triangles.Add(a); triangles.Add(d); triangles.Add(b);
                triangles.Add(b); triangles.Add(d); triangles.Add(e);
            }
            var mesh = new Mesh { name = lakeName + " Surface" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var lake = new GameObject(lakeName);
            lake.transform.SetParent(generatedRoot, false);
            lake.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = lake.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.13f, 0.35f, 0.45f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private int GetLakeVertex(int x, int z, float waterLevel, Dictionary<int, int> lookup,
            List<Vector3> vertices, List<Vector2> uv)
        {
            int key = z * (DrainageGrid + 1) + x;
            if (lookup.TryGetValue(key, out int existing)) return existing;
            float px = x * drainageStep;
            float pz = z * drainageStep;
            float warp = drainageStep * 0.10f;
            px += (Mathf.PerlinNoise(x * 0.31f + seed * 0.001f, z * 0.27f) - 0.5f) * warp;
            pz += (Mathf.PerlinNoise(x * 0.27f, z * 0.31f + seed * 0.001f) - 0.5f) * warp;
            int index = vertices.Count;
            vertices.Add(new Vector3(px, waterLevel + 0.035f, pz));
            uv.Add(new Vector2(px / Mathf.Max(1f, cellSize * 2f), pz / Mathf.Max(1f, cellSize * 2f)));
            lookup.Add(key, index);
            return index;
        }

        private void CreateLake(string lakeName, float centerX, float centerZ, float radiusX, float radiusZ)
        {
            const int segments = 48;
            var vertices = new Vector3[segments + 1];
            var triangles = new int[segments * 3];
            vertices[0] = new Vector3(centerX, HeightAt(centerX, centerZ) + 0.12f, centerZ);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float wobble = 1f + 0.08f * Mathf.Sin(angle * 3f + seed * 0.01f) + 0.04f * Mathf.Sin(angle * 7f);
                float x = centerX + Mathf.Cos(angle) * radiusX * wobble;
                float z = centerZ + Mathf.Sin(angle) * radiusZ * wobble;
                vertices[i + 1] = new Vector3(x, HeightAt(x, z) + 0.13f, z);
                int next = (i + 1) % segments + 1;
                int t = i * 3;
                // Reverse the fan winding so the lake surface normal faces upward.
                triangles[t] = 0;
                triangles[t + 1] = next;
                triangles[t + 2] = i + 1;
            }

            var mesh = new Mesh { name = lakeName + " Surface" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var lake = new GameObject(lakeName);
            lake.transform.SetParent(generatedRoot, false);
            lake.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = lake.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.16f, 0.39f, 0.49f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }


        private float MainRiverXAt(float z)
        {
            float worldSize = mapSize * cellSize;
            float t = Mathf.InverseLerp(cellSize * 1.4f, worldSize - cellSize * 1.4f, z);
            return worldSize * 0.49f +
                   Mathf.Sin(t * Mathf.PI * 2.1f) * cellSize * 2.5f +
                   Mathf.Sin(t * Mathf.PI * 5.3f + 0.7f) * cellSize * 0.85f;
        }

        private void BuildTributaries()
        {
            if (drainageParent == null || mainRiverPath.Count < 3) return;
            var mainCells = new HashSet<int>();
            for (int i = 0; i < mainRiverPath.Count; i++)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(mainRiverPath[i].x / drainageStep), 0, DrainageGrid - 1);
                int z = Mathf.Clamp(Mathf.RoundToInt(mainRiverPath[i].y / drainageStep), 0, DrainageGrid - 1);
                mainCells.Add(z * DrainageGrid + x);
            }

            var candidates = new List<int>();
            for (int i = 0; i < flowAccumulation.Length; i++)
            {
                if (!drainageLand[i] || mainCells.Contains(i) || flowAccumulation[i] < 7f) continue;
                int x = i % DrainageGrid, z = i / DrainageGrid;
                if (CoastDistance(x * drainageStep, z * drainageStep) < 0.10f) continue;
                candidates.Add(i);
            }
            candidates.Sort((a, b) => flowAccumulation[b].CompareTo(flowAccumulation[a]));

            var used = new HashSet<int>();
            int created = 0;
            for (int i = 0; i < candidates.Count && created < 5; i++)
            {
                int source = candidates[i];
                if (used.Contains(source)) continue;
                var branch = new List<Vector2>();
                var branchCells = new List<int>();
                var branchVisited = new HashSet<int>();
                int current = source;
                bool joinsMain = false;
                while (current >= 0 && branch.Count < DrainageGrid * DrainageGrid)
                {
                    if (mainCells.Contains(current)) { joinsMain = true; break; }
                    if (used.Contains(current) || !branchVisited.Add(current)) break;
                    branchCells.Add(current);
                    int x = current % DrainageGrid, z = current / DrainageGrid;
                    branch.Add(new Vector2(x * drainageStep, z * drainageStep));
                    current = drainageParent[current];
                }
                if (!joinsMain || branch.Count < 4) continue;
                for (int p = 0; p < branchCells.Count; p++) used.Add(branchCells[p]);
                branch.Reverse();
                float width = cellSize * Mathf.Lerp(0.14f, 0.27f, Mathf.Clamp01(flowAccumulation[source] / 45f));
                CreateRiverRibbon("Terrain-fed Tributary " + (created + 1), branch, width);
                created++;
            }
        }

        private void CreateTributary(string waterName, Vector2 start, Vector2 end, float halfWidth)
        {
            const int segments = 56;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            Vector2 delta = end - start;
            Vector2 controlA = start + new Vector2(delta.x * 0.35f, delta.y * 0.18f);
            Vector2 controlB = start + new Vector2(delta.x * 0.72f, delta.y * 0.82f);

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float u = 1f - t;
                Vector2 p = u * u * u * start + 3f * u * u * t * controlA +
                            3f * u * t * t * controlB + t * t * t * end;
                float nextT = Mathf.Min(1f, t + 1f / segments);
                float nu = 1f - nextT;
                Vector2 next = nu * nu * nu * start + 3f * nu * nu * nextT * controlA +
                               3f * nu * nextT * nextT * controlB + nextT * nextT * nextT * end;
                Vector2 tangent = (next - p).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = Mathf.Lerp(halfWidth * 0.72f, halfWidth, Mathf.Sin(t * Mathf.PI));
                float y = HeightAt(p.x, p.y) + 0.115f;
                int v = i * 2;
                vertices[v] = new Vector3(p.x + side.x * width, y, p.y + side.y * width);
                vertices[v + 1] = new Vector3(p.x - side.x * width, y, p.y - side.y * width);
                uv[v] = new Vector2(0f, t * 5f);
                uv[v + 1] = new Vector2(1f, t * 5f);
                if (i < segments)
                {
                    int k = i * 6;
                    triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                    triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                }
            }

            var mesh = new Mesh { name = waterName + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var water = new GameObject(waterName);
            water.transform.SetParent(generatedRoot, false);
            water.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(riverColor);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void SelectCampaignTile(Vector3 worldPosition)
        {
            if (territoryWorld == null) return;
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.height - 1);
            PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
            if (tile == null || !tile.isLand) return;
            selectedTerritoryX = x;
            selectedTerritoryZ = z;
            string owner = string.IsNullOrEmpty(tile.ownerFactionId) ? "Unclaimed" : tile.ownerFactionId;
            PrototypeFaction faction = factionHierarchy == null || string.IsNullOrEmpty(tile.ownerFactionId)
                ? null : factionHierarchy.Find(tile.ownerFactionId);
            string rank = faction == null ? string.Empty : "  /  " + faction.rank;
            string settlement = string.IsNullOrEmpty(tile.settlementId) ? "Open land" : tile.settlementId;
            string terrain = tile.terrainClass == 3 ? "Snow / Alpine" :
                tile.terrainClass == 2 ? "Highland" : tile.terrainClass == 1 ? "Forest" : "Lowland";
            string specialization = tile.settlementSpecialization == 0 ? "Agriculture" :
                tile.settlementSpecialization == 1 ? "Forestry" :
                tile.settlementSpecialization == 2 ? "Mining" :
                tile.settlementSpecialization == 3 ? "Trade" :
                tile.settlementSpecialization == 4 ? "Pastoral" : "Unassigned";
            string settlementDetails = string.IsNullOrEmpty(tile.settlementId) ? string.Empty :
                "  /  Tier " + tile.settlementTier + "  /  Pop. " + tile.settlementPopulation +
                "  /  " + specialization + "  /  Development " + tile.settlementDevelopmentLevel +
                "  /  Prosperity " + tile.settlementProsperity +
                "\nFacilities F" + tile.farmLevel + " L" + tile.lumberyardLevel +
                " Q" + tile.quarryLevel + " M" + tile.mineLevel +
                " Market" + tile.marketLevel + " Pasture" + tile.pastureLevel;
            string relic = !string.IsNullOrEmpty(tile.imperialHeirloomId) ? "  /  Imperial relic" :
                !string.IsNullOrEmpty(tile.familyHeirloomId) ? "  /  Family relic" : string.Empty;
            selectedTerritorySummary = "TILE " + (x + 1) + "," + (z + 1) +
                "  /  " + terrain + "  /  " + owner + rank + "\n" +
                settlement + settlementDetails + relic + "  /  Garrison S" + tile.garrisonSpearmen +
                " A" + tile.garrisonArchers + "  /  Walls " + tile.wallLevel +
                "  /  Defensive works " + tile.buildingLevel + "  /  Loyalty " + tile.loyalty + "  /  Claimed turn " + tile.claimedTurn;
            UpdateSelectedTerritoryOutline();
        }

        public string GetSelectedTerritorySummary()
        {
            return selectedTerritorySummary;
        }

        // Called by the campaign settlement panel. Facility: 0 farm, 1 lumberyard,
        // 2 quarry, 3 mine, 4 market, 5 pasture.
        public bool TryUpgradeSelectedSettlementFacility(int facility)
        {
            if (!IsCampaignRunning()) return false;
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0 ||
                facility < 0 || facility > 5) return false;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId))
                return false;
            int currentLevel = facility == 0 ? tile.farmLevel : facility == 1 ? tile.lumberyardLevel :
                facility == 2 ? tile.quarryLevel : facility == 3 ? tile.mineLevel :
                facility == 4 ? tile.marketLevel : tile.pastureLevel;
            if (currentLevel < 0 || currentLevel >= 5) return false;

            int woodCost = 12 + currentLevel * 10;
            int stoneCost = (facility == 2 || facility == 3 || facility == 4) ? 8 + currentLevel * 7 : currentLevel * 3;
            int ironCost = facility == 3 ? 4 + currentLevel * 3 : currentLevel;
            int goldCost = 10 + currentLevel * 12;
            int foodCost = 5 + currentLevel * 4;
            if (woodStock < woodCost || stoneStock < stoneCost || ironStock < ironCost ||
                goldStock < goldCost || foodStock < foodCost) return false;
            if (!territoryWorld.TryUpgradeSettlementFacility("PLAYER", selectedTerritoryX,
                selectedTerritoryZ, facility)) return false;

            woodStock -= woodCost; stoneStock -= stoneCost; ironStock -= ironCost;
            goldStock -= goldCost; foodStock -= foodCost;
            BuildCampaignSettlementMarkers();
            if (tile.isCapital) RefreshPlayerCapitalFacilityVisuals(tile);
            SelectCampaignTile(new Vector3((selectedTerritoryX + 0.5f) * cellSize, 0f,
                (selectedTerritoryZ + 0.5f) * cellSize));
            RecordCampaignEvent(tile.settlementId + " upgraded a specialist facility to level " +
                (currentLevel + 1) + ".");
            return true;
        }

        public int GetSelectedWallLevel()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return -1;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId)
                ? -1 : tile.wallLevel;
        }

        public int GetSelectedDefensiveBuildingLevel()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return -1;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId)
                ? -1 : tile.buildingLevel;
        }

        public bool CanUpgradeSelectedDefense(bool wall)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return false;
            int level = wall ? tile.wallLevel : tile.buildingLevel;
            if (level < 0 || level >= 10) return false;
            int wood = (wall ? 18 : 24) + level * (wall ? 12 : 15);
            int stone = (wall ? 22 : 14) + level * (wall ? 14 : 10);
            int iron = (wall ? 2 : 5) + level * (wall ? 2 : 4);
            int gold = 12 + level * 10;
            return woodStock >= wood && stoneStock >= stone && ironStock >= iron && goldStock >= gold;
        }

        public bool TryUpgradeSelectedDefense(bool wall)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return false;
            int level = wall ? tile.wallLevel : tile.buildingLevel;
            if (level < 0 || level >= 10 || !CanUpgradeSelectedDefense(wall)) return false;
            int wood = (wall ? 18 : 24) + level * (wall ? 12 : 15);
            int stone = (wall ? 22 : 14) + level * (wall ? 14 : 10);
            int iron = (wall ? 2 : 5) + level * (wall ? 2 : 4);
            int gold = 12 + level * 10;
            if (wall) tile.wallLevel++;
            else tile.buildingLevel++;
            woodStock -= wood; stoneStock -= stone; ironStock -= iron; goldStock -= gold;
            BuildCampaignSettlementMarkers();
            if (tile.isCapital) RefreshPlayerCapitalFacilityVisuals(tile);
            SelectCampaignTile(new Vector3((tile.x + 0.5f) * cellSize, 0f,
                (tile.z + 0.5f) * cellSize));
            RecordCampaignEvent(tile.settlementId + (wall ? " strengthened its walls to level " :
                " improved its defensive works to level ") + (level + 1) + ".");
            return true;
        }

        private PrototypeTerritoryTile GetSelectedPlayerSettlement()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return null;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile != null && tile.ownerFactionId == "PLAYER" && !string.IsNullOrEmpty(tile.settlementId)
                ? tile : null;
        }

        public bool CanUpgradeSelectedSettlementFacility(int facility)
        {
            if (!IsCampaignRunning()) return false;
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0 ||
                facility < 0 || facility > 5) return false;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId))
                return false;
            int level = facility == 0 ? tile.farmLevel : facility == 1 ? tile.lumberyardLevel :
                facility == 2 ? tile.quarryLevel : facility == 3 ? tile.mineLevel :
                facility == 4 ? tile.marketLevel : tile.pastureLevel;
            if (level < 0 || level >= 5) return false;
            int wood = 12 + level * 10;
            int stone = (facility == 2 || facility == 3 || facility == 4) ? 8 + level * 7 : level * 3;
            int iron = facility == 3 ? 4 + level * 3 : level;
            int gold = 10 + level * 12;
            int food = 5 + level * 4;
            return woodStock >= wood && stoneStock >= stone && ironStock >= iron &&
                goldStock >= gold && foodStock >= food;
        }

        public int GetSelectedFacilityLevel(int facility)
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0 || facility < 0 || facility > 5) return -1;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || string.IsNullOrEmpty(tile.settlementId)) return -1;
            switch (facility)
            {
                case 0: return tile.farmLevel;
                case 1: return tile.lumberyardLevel;
                case 2: return tile.quarryLevel;
                case 3: return tile.mineLevel;
                case 4: return tile.marketLevel;
                default: return tile.pastureLevel;
            }
        }

        public string GetSelectedTerritoryFactionId()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return string.Empty;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile == null ? string.Empty : tile.ownerFactionId ?? string.Empty;
        }

        private void UpdateSelectedTerritoryOutline()
        {
            if (generatedRoot == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return;
            if (selectedTerritoryOutline != null)
            {
                MeshFilter old = selectedTerritoryOutline.GetComponent<MeshFilter>();
                if (old != null && old.sharedMesh != null) Destroy(old.sharedMesh);
                Destroy(selectedTerritoryOutline);
            }
            float left = selectedTerritoryX * cellSize + 0.08f;
            float right = (selectedTerritoryX + 1) * cellSize - 0.08f;
            float near = selectedTerritoryZ * cellSize + 0.08f;
            float far = (selectedTerritoryZ + 1) * cellSize - 0.08f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const float width = 0.075f;
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(left, near-width), new Vector2(right, near-width),
                new Vector2(left, near+width), new Vector2(right, near+width));
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(left, far-width), new Vector2(right, far-width),
                new Vector2(left, far+width), new Vector2(right, far+width));
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(left-width, near), new Vector2(left+width, near),
                new Vector2(left-width, far), new Vector2(left+width, far));
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(right-width, near), new Vector2(right+width, near),
                new Vector2(right-width, far), new Vector2(right+width, far));
            selectedTerritoryOutline = new GameObject("Selected Campaign Tile");
            selectedTerritoryOutline.transform.SetParent(generatedRoot, false);
            selectedTerritoryOutline.AddComponent<MeshFilter>().sharedMesh = new Mesh {
                name = "Selected Campaign Tile Mesh"
            };
            Mesh mesh = selectedTerritoryOutline.GetComponent<MeshFilter>().sharedMesh;
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            MeshRenderer renderer = selectedTerritoryOutline.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(1f, 0.82f, 0.34f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildTerritoryBorders()
        {
            if (generatedRoot == null || territoryWorld == null || territoryWorld.tiles == null) return;
            if (territoryBorderObject != null)
            {
                MeshFilter[] oldFilters = territoryBorderObject.GetComponentsInChildren<MeshFilter>();
                for (int i = 0; i < oldFilters.Length; i++)
                    if (oldFilters[i].sharedMesh != null) Destroy(oldFilters[i].sharedMesh);
                Destroy(territoryBorderObject);
                territoryBorderObject = null;
            }

            var vertices = new Dictionary<string, List<Vector3>>();
            var triangles = new Dictionary<string, List<int>>();
            var borderColors = new Dictionary<string, Color>();
            // Keep faction frontiers legible at strategic zoom without changing tile ownership.
            float halfWidth = Mathf.Clamp(cellSize * 0.055f, 0.075f, 0.16f);
            for (int z = 0; z < territoryWorld.height; z++)
            for (int x = 0; x < territoryWorld.width; x++)
            {
                PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
                if (tile == null || !tile.isLand) continue;
                PrototypeTerritoryTile east = territoryWorld.GetTile(x + 1, z);
                if (east != null && east.isLand)
                {
                    AddFactionBorderSegment(tile, east, x, z, true,
                        halfWidth, vertices, triangles, borderColors);
                }
                PrototypeTerritoryTile south = territoryWorld.GetTile(x, z + 1);
                if (south != null && south.isLand)
                {
                    AddFactionBorderSegment(tile, south, x, z, false,
                        halfWidth, vertices, triangles, borderColors);
                }
            }

            territoryBorderObject = new GameObject("Faction Territory Frontiers");
            territoryBorderObject.transform.SetParent(generatedRoot, false);
            foreach (KeyValuePair<string, List<Vector3>> pair in vertices)
                CreateTerritoryBorderLayer("Frontier " + pair.Key, pair.Value,
                    triangles[pair.Key], borderColors[pair.Key]);
            UpdateSelectedTerritoryOutline();
            BuildCampaignSettlementMarkers();
        }

        private void BuildCampaignSettlementMarkers()
        {
            if (generatedRoot == null || territoryWorld == null) return;
            if (campaignSettlementVisualRoot != null)
            {
                if (Application.isPlaying) Destroy(campaignSettlementVisualRoot.gameObject);
                else DestroyImmediate(campaignSettlementVisualRoot.gameObject);
            }
            campaignSettlementVisualRoot = new GameObject("Campaign Settlements").transform;
            campaignSettlementVisualRoot.SetParent(generatedRoot, false);
            campaignSettlementDetailRoots.Clear();
            if (territoryWorld.tiles == null) return;

            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || !tile.isLand || string.IsNullOrEmpty(tile.settlementId) ||
                    string.IsNullOrEmpty(tile.ownerFactionId) ||
                    (tile.isCapital && tile.ownerFactionId == "PLAYER")) continue;
                float x = (tile.x + 0.5f) * cellSize;
                float z = (tile.z + 0.5f) * cellSize;
                int tier = Mathf.Clamp(tile.settlementTier, 1, 4);
                bool capital = tier == 4 || tile.isCapital;
                var settlement = new GameObject((capital ? "Capital " : tier == 3 ? "City " :
                    tier == 2 ? "Town " : "Hamlet ") + tile.settlementId).transform;
                settlement.SetParent(campaignSettlementVisualRoot, false);
                settlement.localPosition = new Vector3(x, HeightAt(x, z) + 0.06f, z);
                Color factionColor = GetCampaignFactionColor(tile.ownerFactionId);
                Color timber = tier >= 3 ? new Color(0.36f, 0.34f, 0.30f) :
                    tier == 2 ? new Color(0.31f, 0.25f, 0.18f) : new Color(0.27f, 0.21f, 0.16f);
                // A capital remains visually dominant even when its settlement tier is still low.
                float footprint = capital ? 1.42f : tier == 3 ? 1.0f : tier == 2 ? 0.82f : 0.62f;
                float height = capital ? 1.28f : tier == 3 ? 0.82f : tier == 2 ? 0.62f : 0.46f;
                Vector3 hallSize = new Vector3(footprint, height, footprint * 0.90f);
                CreatePrimitive(settlement, PrimitiveType.Cube, capital ? "Keep" :
                    tier == 3 ? "Stone Hall" : tier == 2 ? "Town Hall" : "Hearth Hall",
                    new Vector3(0f, hallSize.y * 0.5f, 0f), hallSize, timber);
                // Timber roofs carry the settlement silhouette; faction identity is
                // restricted to a narrow ridge strip so dozens of towns do not become neon dots.
                Color roofColor = capital ? new Color(0.29f, 0.22f, 0.17f) :
                    tier >= 3 ? new Color(0.34f, 0.27f, 0.21f) : new Color(0.31f, 0.23f, 0.17f);
                CreatePrimitive(settlement, PrimitiveType.Cube, "Roof",
                    new Vector3(0f, hallSize.y + 0.08f, 0f),
                    new Vector3(footprint * 1.18f, 0.16f, footprint * 1.04f), roofColor);
                CreatePrimitive(settlement, PrimitiveType.Cube, "Heraldic Roof Ridge",
                    new Vector3(0f, hallSize.y + 0.17f, 0f),
                    new Vector3(footprint * 0.78f, 0.035f, 0.10f), factionColor);
                var detailsRoot = new GameObject("Zoom Detail").transform;
                detailsRoot.SetParent(settlement, false);
                campaignSettlementDetailRoots.Add(detailsRoot);
                if (capital)
                {
                    // Paired keep towers make sovereign capitals recognizable at a glance.
                    for (int tower = -1; tower <= 1; tower += 2)
                    {
                        CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Capital Keep Tower",
                            new Vector3(tower * footprint * 0.42f, height + 0.28f, 0f),
                            new Vector3(0.20f, 0.58f, 0.20f), timber);
                        CreateCone(detailsRoot, "Capital Tower Crown",
                            new Vector3(tower * footprint * 0.42f, height + 0.70f, 0f),
                            new Vector3(0.28f, 0.42f, 0.28f), factionColor);
                    }
                }
                if (tier >= 2)
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Storehouse",
                        new Vector3(footprint * 0.68f, 0.18f, -footprint * 0.52f),
                        new Vector3(footprint * 0.42f, 0.36f, footprint * 0.42f),
                        new Color(0.43f, 0.34f, 0.22f));
                int defensiveLevel = Mathf.Clamp(tile.wallLevel, 0, 10);
                if (defensiveLevel > 0)
                {
                    float wallHeight = 0.12f + defensiveLevel * 0.055f;
                    float wallLength = footprint * (1.45f + defensiveLevel * 0.035f);
                    Color wallColor = new Color(0.48f, 0.46f, 0.40f);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "North Palisade",
                        new Vector3(0f, wallHeight, -wallLength * 0.5f),
                        new Vector3(wallLength, wallHeight * 2f, 0.10f), wallColor);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "South Palisade",
                        new Vector3(0f, wallHeight, wallLength * 0.5f),
                        new Vector3(wallLength, wallHeight * 2f, 0.10f), wallColor);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "East Palisade",
                        new Vector3(wallLength * 0.5f, wallHeight, 0f),
                        new Vector3(0.10f, wallHeight * 2f, wallLength), wallColor);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "West Palisade",
                        new Vector3(-wallLength * 0.5f, wallHeight, 0f),
                        new Vector3(0.10f, wallHeight * 2f, wallLength), wallColor);
                    if (defensiveLevel >= 3)
                    {
                        for (int corner = -1; corner <= 1; corner += 2)
                        for (int side = -1; side <= 1; side += 2)
                            CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Palisade Watch Post",
                                new Vector3(corner * wallLength * 0.5f, wallHeight * 2f, side * wallLength * 0.5f),
                                new Vector3(0.12f, wallHeight * 1.4f, 0.12f), wallColor);
                    }
                }
                int defensiveWorks = Mathf.Clamp(tile.buildingLevel, 0, 10);
                if (defensiveWorks > 0)
                {
                    float size = 0.24f + defensiveWorks * 0.035f;
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Defensive Barracks",
                        new Vector3(footprint * 0.78f, size, footprint * 0.70f),
                        new Vector3(size * 1.8f, size * 2f, size * 1.5f),
                        new Color(0.34f, 0.31f, 0.27f));
                    if (defensiveWorks >= 3)
                        CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Training Yard",
                            new Vector3(-footprint * 0.78f, 0.04f, footprint * 0.70f),
                            new Vector3(0.32f + defensiveWorks * 0.04f, 0.04f, 0.32f + defensiveWorks * 0.04f),
                            new Color(0.42f, 0.39f, 0.29f));
                }
                if (tier >= 3)
                {
                    for (int tower = -1; tower <= 1; tower += 2)
                    {
                        Vector3 watchTowerPosition = new Vector3(
                            tower * footprint * 0.62f, 0.58f, footprint * 0.42f);
                        Color watchTowerColor = new Color(0.40f, 0.41f, 0.42f);
                        CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Watch Tower",
                            watchTowerPosition, new Vector3(0.16f, 0.72f, 0.16f), watchTowerColor);
                        CreateCone(detailsRoot, "Watch Tower Roof",
                            watchTowerPosition + new Vector3(0f, 0.78f, 0f),
                            new Vector3(0.22f, 0.24f, 0.22f), factionColor);
                    }
                }
                // Small district props communicate the settlement's economic identity.
                // Their count follows the persistent development level, not a random visual roll.
                int development = Mathf.Clamp(tile.settlementDevelopmentLevel, 1, 5);
                for (int building = 0; building < development; building++)
                {
                    float side = building % 2 == 0 ? -1f : 1f;
                    float row = building / 2;
                    Vector3 districtPosition = new Vector3(
                        side * (footprint * (0.72f + row * 0.18f)),
                        0.12f,
                        -footprint * (0.72f + row * 0.24f));
                    switch (tile.settlementSpecialization)
                    {
                        case 0: // Agriculture: cultivated field plots.
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Farm Plot",
                                districtPosition, new Vector3(0.30f, 0.035f, 0.22f),
                                new Color(0.39f, 0.48f, 0.25f));
                            break;
                        case 1: // Forestry: timber stacks and a saw shed.
                            CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Timber Stack",
                                districtPosition, new Vector3(0.12f, 0.18f, 0.12f),
                                new Color(0.35f, 0.22f, 0.12f));
                            break;
                        case 2: // Mining: stone stockpiles.
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Ore Stockpile",
                                districtPosition, new Vector3(0.22f, 0.16f, 0.20f),
                                new Color(0.42f, 0.43f, 0.44f));
                            break;
                        case 3: // Trade: market stalls.
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Market Stall",
                                districtPosition, new Vector3(0.24f, 0.18f, 0.20f),
                                new Color(0.55f, 0.39f, 0.22f));
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Market Canopy",
                                districtPosition + new Vector3(0f, 0.13f, 0f),
                                new Vector3(0.28f, 0.035f, 0.24f), factionColor);
                            break;
                        default: // Pastoral: pens and barns.
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Livestock Pen",
                                districtPosition, new Vector3(0.28f, 0.10f, 0.24f),
                                new Color(0.48f, 0.40f, 0.27f));
                            break;
                    }
                }
                // Developed towns gain a few surrounding homes, making population scale legible.
                // Dedicated facility silhouettes make economic upgrades readable at map zoom.
                int[] facilityLevels = { tile.farmLevel, tile.lumberyardLevel, tile.quarryLevel,
                    tile.mineLevel, tile.marketLevel, tile.pastureLevel };
                string[] facilityNames = { "Farmstead", "Lumber Yard", "Quarry", "Mine", "Market Hall", "Pasture Barn" };
                Color[] facilityColors = {
                    new Color(0.42f, 0.50f, 0.27f), new Color(0.34f, 0.23f, 0.14f),
                    new Color(0.48f, 0.49f, 0.50f), new Color(0.28f, 0.30f, 0.33f),
                    new Color(0.57f, 0.39f, 0.21f), new Color(0.47f, 0.39f, 0.25f)
                };
                int visibleFacilities = 0;
                for (int facility = 0; facility < facilityLevels.Length; facility++)
                {
                    if (facilityLevels[facility] <= 0) continue;
                    int visualLevel = Mathf.Clamp(facilityLevels[facility], 1, 5);
                    float side = visibleFacilities % 2 == 0 ? 1f : -1f;
                    float row = visibleFacilities / 2;
                    Vector3 facilityPosition = new Vector3(
                        side * footprint * (0.90f + row * 0.24f), 0.12f,
                        footprint * (0.72f + row * 0.22f));
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, facilityNames[facility],
                        facilityPosition, new Vector3(0.18f + visualLevel * 0.035f,
                            0.16f + visualLevel * 0.045f, 0.18f + visualLevel * 0.035f),
                        facilityColors[facility]);
                    visibleFacilities++;
                }
                int homes = Mathf.Clamp(development + tier - 2, 0, 6);
                for (int home = 0; home < homes; home++)
                {
                    float angle = home * 2.39996f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) *
                        footprint * (1.05f + (home % 2) * 0.22f);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Residential House",
                        offset + new Vector3(0f, 0.10f, 0f),
                        new Vector3(0.20f, 0.20f, 0.18f),
                        new Color(0.38f, 0.29f, 0.21f));
                }
                if (capital)
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Keep Gate",
                        new Vector3(0f, 0.24f, footprint * 0.72f),
                        new Vector3(footprint * 0.62f, 0.48f, 0.18f),
                        new Color(0.43f, 0.39f, 0.32f));
                float bannerHeight = capital ? 1.78f : tier == 3 ? 1.12f :
                    tier == 2 ? 0.90f : 0.72f;
                CreatePrimitive(settlement, PrimitiveType.Cylinder, capital ? "Capital Standard Pole" : "Settlement Banner Pole",
                    new Vector3(-footprint * 0.48f, bannerHeight * 0.72f, footprint * 0.34f),
                    new Vector3(capital ? 0.038f : 0.025f, bannerHeight * 0.62f, 0.025f),
                    new Color(0.62f, 0.49f, 0.30f));
                CreatePrimitive(settlement, PrimitiveType.Cube, capital ? "Capital Standard" : "Settlement Banner",
                    new Vector3(-footprint * 0.35f, bannerHeight, footprint * 0.34f),
                    new Vector3(capital ? 0.38f : 0.25f, capital ? 0.30f : 0.22f, 0.035f), factionColor);
                if (capital)
                    CreatePrimitive(settlement, PrimitiveType.Cube, "Capital Standard Emblem",
                        new Vector3(-footprint * 0.35f, bannerHeight, footprint * 0.34f + 0.021f),
                        new Vector3(0.10f, 0.10f, 0.012f), new Color(0.96f, 0.82f, 0.48f));
            }
        }

        private void RefreshSettlementDetailVisibility()
        {
            if (campaignSettlementDetailRoots.Count == 0) return;
            Camera viewCamera = Camera.main;
            if (viewCamera == null) return;
            // Separate enter/exit thresholds prevent rapid toggling at the LOD boundary.
            float threshold = settlementDetailsVisible ? 1.12f : 0.88f;
            bool showDetails;
            if (viewCamera.orthographic)
                showDetails = viewCamera.orthographicSize <= settlementDetailMaxOrthographicSize * threshold;
            else
                showDetails = viewCamera.transform.position.y <= settlementDetailMaxCameraDistance * threshold;
            settlementDetailsVisible = showDetails;
            for (int i = campaignSettlementDetailRoots.Count - 1; i >= 0; i--)
            {
                Transform detailRoot = campaignSettlementDetailRoots[i];
                if (detailRoot == null)
                {
                    campaignSettlementDetailRoots.RemoveAt(i);
                    continue;
                }
                if (detailRoot.gameObject.activeSelf != showDetails)
                    detailRoot.gameObject.SetActive(showDetails);
            }
        }

        private void AddFactionBorderSegment(PrototypeTerritoryTile a, PrototypeTerritoryTile b,
            int x, int z, bool vertical, float halfWidth,
            Dictionary<string, List<Vector3>> vertices,
            Dictionary<string, List<int>> triangles, Dictionary<string, Color> colors)
        {
            if (a == null || b == null || a.ownerFactionId == b.ownerFactionId) return;
            if (string.IsNullOrEmpty(a.ownerFactionId) && string.IsNullOrEmpty(b.ownerFactionId)) return;
            string first = string.CompareOrdinal(a.ownerFactionId, b.ownerFactionId) <= 0
                ? a.ownerFactionId : b.ownerFactionId;
            string second = first == a.ownerFactionId ? b.ownerFactionId : a.ownerFactionId;
            string key = (string.IsNullOrEmpty(first) ? "NEUTRAL" : first) + "__" +
                (string.IsNullOrEmpty(second) ? "NEUTRAL" : second);
            List<Vector3> v;
            if (!vertices.TryGetValue(key, out v))
            {
                v = new List<Vector3>();
                vertices.Add(key, v);
                triangles.Add(key, new List<int>());
                Color ca = string.IsNullOrEmpty(a.ownerFactionId) ? new Color(0.52f,0.59f,0.61f) :
                    GetCampaignFactionColor(a.ownerFactionId);
                Color cb = string.IsNullOrEmpty(b.ownerFactionId) ? new Color(0.52f,0.59f,0.61f) :
                    GetCampaignFactionColor(b.ownerFactionId);
                colors.Add(key, Color.Lerp(ca, cb, 0.5f) * 1.12f);
            }
            if (vertical)
            {
                float bx = (x + 1) * cellSize;
                AddTerritoryBorderQuad(v, triangles[key],
                    new Vector2(bx-halfWidth, z*cellSize),
                    new Vector2(bx+halfWidth, z*cellSize),
                    new Vector2(bx-halfWidth, (z+1)*cellSize),
                    new Vector2(bx+halfWidth, (z+1)*cellSize));
            }
            else
            {
                float bz = (z + 1) * cellSize;
                AddTerritoryBorderQuad(v, triangles[key],
                    new Vector2(x*cellSize, bz-halfWidth),
                    new Vector2(x*cellSize, bz+halfWidth),
                    new Vector2((x+1)*cellSize, bz-halfWidth),
                    new Vector2((x+1)*cellSize, bz+halfWidth));
            }
        }

        private void CreateTerritoryBorderLayer(string objectName, List<Vector3> vertices,
            List<int> triangles, Color color)
        {
            if (vertices == null || vertices.Count == 0 || triangles == null || triangles.Count == 0) return;
            var mesh = new Mesh { name = objectName + " Mesh" };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var layer = new GameObject(objectName);
            layer.transform.SetParent(territoryBorderObject.transform, false);
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void AddTerritoryBorderQuad(List<Vector3> vertices, List<int> triangles,
            Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = vertices.Count;
            vertices.Add(new Vector3(a.x, HeightAt(a.x, a.y) + 0.22f, a.y));
            vertices.Add(new Vector3(b.x, HeightAt(b.x, b.y) + 0.16f, b.y));
            vertices.Add(new Vector3(c.x, HeightAt(c.x, c.y) + 0.16f, c.y));
            vertices.Add(new Vector3(d.x, HeightAt(d.x, d.y) + 0.16f, d.y));
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            triangles.Add(start + 1); triangles.Add(start + 2); triangles.Add(start + 3);
        }

        private void BuildRegionBorders()
        {
            float worldSize = mapSize * cellSize;
            for (int boundary = 1; boundary <= 2; boundary++)
            for (int regionRow = 0; regionRow < 3; regionRow++)
            {
                var segment = new List<Vector2>();
                float zStart = worldSize * regionRow / 3f;
                float zEnd = worldSize * (regionRow + 1) / 3f;
                float baseX = worldSize * boundary / 3f;
                for (int sample = 0; sample <= 48; sample++)
                {
                    float z = Mathf.Lerp(zStart, zEnd, sample / 48f);
                    float x = baseX + (Mathf.PerlinNoise(boundary * 7.1f + seed * 0.001f, z * 0.018f) - 0.5f) * cellSize * 1.6f;
                    if (IsLandAt(x, z)) segment.Add(new Vector2(x, z));
                    else
                    {
                        AddRegionBorderSegment(segment, regionRow * 3 + boundary - 1, regionRow * 3 + boundary);
                        segment.Clear();
                    }
                }
                AddRegionBorderSegment(segment, regionRow * 3 + boundary - 1, regionRow * 3 + boundary);
            }

            for (int boundary = 1; boundary <= 2; boundary++)
            for (int regionColumn = 0; regionColumn < 3; regionColumn++)
            {
                var segment = new List<Vector2>();
                float xStart = worldSize * regionColumn / 3f;
                float xEnd = worldSize * (regionColumn + 1) / 3f;
                float baseZ = worldSize * boundary / 3f;
                for (int sample = 0; sample <= 48; sample++)
                {
                    float x = Mathf.Lerp(xStart, xEnd, sample / 48f);
                    float z = baseZ + (Mathf.PerlinNoise(x * 0.018f, boundary * 9.3f + seed * 0.001f) - 0.5f) * cellSize * 1.6f;
                    if (IsLandAt(x, z)) segment.Add(new Vector2(x, z));
                    else
                    {
                        AddRegionBorderSegment(segment, (boundary - 1) * 3 + regionColumn, boundary * 3 + regionColumn);
                        segment.Clear();
                    }
                }
                AddRegionBorderSegment(segment, (boundary - 1) * 3 + regionColumn, boundary * 3 + regionColumn);
            }
            RefreshRegionBorders();
        }

        private void AddRegionBorderSegment(List<Vector2> path, int ownerA, int ownerB)
        {
            if (path == null || path.Count < 2) return;
            var vertices = new Vector3[path.Count * 2];
            var triangles = new int[(path.Count - 1) * 6];
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = cellSize * 0.035f;
                float y = HeightAt(path[i].x, path[i].y) + 0.13f;
                int v = i * 2;
                vertices[v] = new Vector3(path[i].x + side.x * width, y, path[i].y + side.y * width);
                vertices[v + 1] = new Vector3(path[i].x - side.x * width, y, path[i].y - side.y * width);
                if (i < path.Count - 1)
                {
                    int t = i * 6;
                    triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = "Regional Border Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var border = new GameObject("Regional Border");
            border.transform.SetParent(generatedRoot, false);
            border.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = border.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            regionBorderRenderers.Add(renderer);
            regionBorderOwnerA.Add(ownerA);
            regionBorderOwnerB.Add(ownerB);
        }

        private void RefreshRegionBorders()
        {
            for (int i = 0; i < regionBorderRenderers.Count; i++)
            {
                MeshRenderer renderer = regionBorderRenderers[i];
                if (renderer == null) continue;
                int a = regionBorderOwnerA[i], b = regionBorderOwnerB[i];
                string ownerA = prototypeRegionOwners[a];
                string ownerB = prototypeRegionOwners[b];
                renderer.enabled = ownerA != ownerB;
                Color color = ownerA == "Hostile" || ownerB == "Hostile"
                    ? new Color(0.72f, 0.24f, 0.19f)
                    : ownerA == "Player" || ownerB == "Player"
                        ? new Color(0.24f, 0.55f, 0.82f)
                        : new Color(0.62f, 0.57f, 0.43f);
                renderer.sharedMaterial = CreateSimpleMaterial(color);
            }
        }

        private Vector2 FindSettlementSite(Vector2 preferred, float searchRadius)
        {
            // Keep settlement footprints on contiguous, gently sloping land rather than
            // scattering buildings across arbitrary height samples.
            float sampleStep = Mathf.Max(0.8f, cellSize * 0.45f);
            int rings = Mathf.Max(1, Mathf.CeilToInt(searchRadius / sampleStep));
            Vector2 best = preferred;
            float bestScore = float.MaxValue;
            bool found = false;
            for (int z = -rings; z <= rings; z++)
            for (int x = -rings; x <= rings; x++)
            {
                Vector2 candidate = preferred + new Vector2(x * sampleStep, z * sampleStep);
                if (Vector2.Distance(candidate, preferred) > searchRadius) continue;
                if (CoastDistance(candidate.x, candidate.y) < 0.045f) continue;
                float elevation = HeightAt(candidate.x, candidate.y);
                if (elevation < 0.55f || elevation > 5.8f) continue;
                float probe = cellSize * 0.85f;
                Vector2[] probes =
                {
                    candidate + new Vector2(probe, 0), candidate - new Vector2(probe, 0),
                    candidate + new Vector2(0, probe), candidate - new Vector2(0, probe)
                };
                bool allLand = true;
                float maxSlope = 0f;
                for (int i = 0; i < probes.Length; i++)
                {
                    if (!IsLandAt(probes[i].x, probes[i].y)) { allLand = false; break; }
                    float delta = Mathf.Abs(HeightAt(probes[i].x, probes[i].y) - elevation) / probe;
                    maxSlope = Mathf.Max(maxSlope, delta);
                }
                if (!allLand || maxSlope > 0.72f) continue;
                float moisture = MoistureAt(candidate.x, candidate.y);
                float score = maxSlope * 8f + Mathf.Abs(elevation - 1.8f) * 0.16f +
                              Mathf.Abs(moisture - 0.48f) * 0.45f +
                              Vector2.Distance(candidate, preferred) / Mathf.Max(1f, searchRadius) * 0.12f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                    found = true;
                }
            }
            return found ? best : preferred;
        }

        private struct RoadNode : System.IComparable<RoadNode>
        {
            public float score;
            public int index;
            public int CompareTo(RoadNode other)
            {
                int byScore = score.CompareTo(other.score);
                return byScore != 0 ? byScore : index.CompareTo(other.index);
            }
        }

        private void BuildRoadNetwork()
        {
            // Settlements are authored landmarks; their connecting roads are routed over the
            // generated landform, preferring gentle slopes and avoiding water.
            float size = mapSize * cellSize;
            Vector2 keep = FindSettlementSite(new Vector2(size * 0.70f, size * 0.58f), cellSize * 4.5f);
            Vector2 westHamlet = FindSettlementSite(new Vector2(size * 0.43f, size * 0.42f), cellSize * 3.5f);
            Vector2 northHamlet = FindSettlementSite(new Vector2(size * 0.61f, size * 0.23f), cellSize * 3.5f);
            Vector2 eastHamlet = FindSettlementSite(new Vector2(size * 0.86f, size * 0.73f), cellSize * 3.5f);
            Vector2 westernCity = FindSettlementSite(new Vector2(size * 0.22f, size * 0.55f), cellSize * 3.0f);
            Vector2 southernMarket = FindSettlementSite(new Vector2(size * 0.55f, size * 0.86f), cellSize * 3.5f);
            CreateTerrainRoad("West Trade Road", westHamlet, keep, cellSize * 0.34f);
            CreateTerrainRoad("North Ridge Road", northHamlet, keep, cellSize * 0.30f);
            CreateTerrainRoad("East Village Road", keep, eastHamlet, cellSize * 0.32f);
            CreateTerrainRoad("Western King's Road", westernCity, westHamlet, cellSize * 0.40f);
            CreateTerrainRoad("Southern Market Road", keep, southernMarket, cellSize * 0.38f);
            CreateHamlet("West Hamlet", westHamlet, 7);
            CreateHamlet("North Hamlet", northHamlet, 6);
            CreateHamlet("East Hamlet", eastHamlet, 8);
            CreateHamlet("Southern Market", southernMarket, 11);
            BuildCampaignTradeRoads();
        }

        private struct RoadConnectionCandidate : IComparable<RoadConnectionCandidate>
        {
            public int a;
            public int b;
            public int distanceSquared;

            public int CompareTo(RoadConnectionCandidate other)
            {
                int byDistance = distanceSquared.CompareTo(other.distanceSquared);
                if (byDistance != 0) return byDistance;
                int byA = a.CompareTo(other.a);
                return byA != 0 ? byA : b.CompareTo(other.b);
            }
        }

        // Connect every campaign settlement with a deterministic, land-routed
        // minimum spanning network instead of connecting only five sites to the player.
        private void BuildCampaignTradeRoads()
        {
            if (territoryWorld == null || territoryWorld.tiles == null) return;

            var settlements = new List<PrototypeTerritoryTile>();
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || !tile.isLand || string.IsNullOrEmpty(tile.settlementId))
                    continue;
                settlements.Add(tile);
            }
            settlements.Sort((a, b) =>
            {
                int byOwner = string.CompareOrdinal(a.ownerFactionId, b.ownerFactionId);
                if (byOwner != 0) return byOwner;
                int byZ = a.z.CompareTo(b.z);
                return byZ != 0 ? byZ : a.x.CompareTo(b.x);
            });
            if (settlements.Count < 2) return;

            var candidates = new List<RoadConnectionCandidate>(
                settlements.Count * (settlements.Count - 1) / 2);
            for (int a = 0; a < settlements.Count; a++)
            for (int b = a + 1; b < settlements.Count; b++)
            {
                int dx = settlements[a].x - settlements[b].x;
                int dz = settlements[a].z - settlements[b].z;
                candidates.Add(new RoadConnectionCandidate
                {
                    a = a,
                    b = b,
                    distanceSquared = dx * dx + dz * dz
                });
            }
            candidates.Sort();

            var parent = new int[settlements.Count];
            var rank = new byte[settlements.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            int connectedEdges = 0;
            for (int i = 0; i < candidates.Count && connectedEdges < settlements.Count - 1; i++)
            {
                RoadConnectionCandidate edge = candidates[i];
                int rootA = FindRoadSetRoot(parent, edge.a);
                int rootB = FindRoadSetRoot(parent, edge.b);
                if (rootA == rootB) continue;

                PrototypeTerritoryTile a = settlements[edge.a];
                PrototypeTerritoryTile b = settlements[edge.b];
                Vector2 start = new Vector2((a.x + 0.5f) * cellSize, (a.z + 0.5f) * cellSize);
                Vector2 end = new Vector2((b.x + 0.5f) * cellSize, (b.z + 0.5f) * cellSize);
                string ownerA = string.IsNullOrEmpty(a.ownerFactionId) ? "Frontier" : a.ownerFactionId;
                string ownerB = string.IsNullOrEmpty(b.ownerFactionId) ? "Frontier" : b.ownerFactionId;
                string roadName = "Campaign Road " + ownerA.Replace("/", "_").Replace(" ", "_") +
                    " to " + ownerB.Replace("/", "_").Replace(" ", "_");

                // Only merge the sets when A* found and drew a valid land route.
                if (!CreateTerrainRoad(roadName, start, end, cellSize * 0.22f))
                    continue;

                UnionRoadSets(parent, rank, rootA, rootB);
                connectedEdges++;
            }
        }

        private static int FindRoadSetRoot(int[] parent, int value)
        {
            while (parent[value] != value)
            {
                parent[value] = parent[parent[value]];
                value = parent[value];
            }
            return value;
        }

        private static void UnionRoadSets(int[] parent, byte[] rank, int rootA, int rootB)
        {
            if (rank[rootA] < rank[rootB]) parent[rootA] = rootB;
            else if (rank[rootA] > rank[rootB]) parent[rootB] = rootA;
            else
            {
                parent[rootB] = rootA;
                rank[rootA]++;
            }
        }

        private bool IsRoadCellWalkable(int x, int z, int resolution, float step)
        {
            if (x < 0 || z < 0 || x >= resolution || z >= resolution) return false;
            float px = x * step, pz = z * step;
            return CoastDistance(px, pz) > 0.015f && HeightAt(px, pz) > 0.12f;
        }

        private int SnapRoadCell(Vector2 point, int resolution, float step)
        {
            int sx = Mathf.Clamp(Mathf.RoundToInt(point.x / step), 0, resolution - 1);
            int sz = Mathf.Clamp(Mathf.RoundToInt(point.y / step), 0, resolution - 1);
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int radius = 0; radius <= 8 && best < 0; radius++)
            for (int z = sz - radius; z <= sz + radius; z++)
            for (int x = sx - radius; x <= sx + radius; x++)
            {
                if (Mathf.Max(Mathf.Abs(x - sx), Mathf.Abs(z - sz)) != radius) continue;
                if (!IsRoadCellWalkable(x, z, resolution, step)) continue;
                float distance = (new Vector2(x * step, z * step) - point).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = z * resolution + x; }
            }
            return best;
        }

        private bool CreateTerrainRoad(string roadName, Vector2 start, Vector2 end, float halfWidth)
        {
            const int resolution = 64;
            float worldSize = mapSize * cellSize;
            float step = worldSize / (resolution - 1);
            int startCell = SnapRoadCell(start, resolution, step);
            int goalCell = SnapRoadCell(end, resolution, step);
            if (startCell < 0 || goalCell < 0) return false;

            int count = resolution * resolution;
            var costs = new float[count];
            var parents = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++) { costs[i] = float.PositiveInfinity; parents[i] = -1; }
            var open = new SortedSet<RoadNode>();
            costs[startCell] = 0f;
            open.Add(new RoadNode { score = RoadHeuristic(startCell, goalCell, resolution), index = startCell });
            int[,] dirs = { { -1,-1 }, { 0,-1 }, { 1,-1 }, { -1,0 }, { 1,0 }, { -1,1 }, { 0,1 }, { 1,1 } };

            while (open.Count > 0)
            {
                RoadNode node = open.Min;
                open.Remove(node);
                int current = node.index;
                if (closed[current]) continue;
                if (current == goalCell) break;
                closed[current] = true;
                int x = current % resolution, z = current / resolution;
                float currentHeight = HeightAt(x * step, z * step);
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + dirs[d, 0], nz = z + dirs[d, 1];
                    if (!IsRoadCellWalkable(nx, nz, resolution, step)) continue;
                    int next = nz * resolution + nx;
                    if (closed[next]) continue;
                    float nextHeight = HeightAt(nx * step, nz * step);
                    float horizontal = step * (dirs[d, 0] != 0 && dirs[d, 1] != 0 ? 1.4142f : 1f);
                    float slope = Mathf.Abs(nextHeight - currentHeight) / Mathf.Max(0.01f, horizontal);
                    if (slope > 0.95f) continue;
                    float forestPenalty = MoistureAt(nx * step, nz * step) > 0.62f ? 0.12f : 0f;
                    float tentative = costs[current] + horizontal * (1f + slope * 3.2f + forestPenalty);
                    if (tentative >= costs[next]) continue;
                    costs[next] = tentative;
                    parents[next] = current;
                    open.Add(new RoadNode { score = tentative + RoadHeuristic(next, goalCell, resolution), index = next });
                }
            }
            if (startCell != goalCell && parents[goalCell] < 0) return false;
            var reverse = new List<Vector2>();
            int cursor = goalCell;
            while (cursor >= 0 && reverse.Count <= count)
            {
                reverse.Add(new Vector2((cursor % resolution) * step, (cursor / resolution) * step));
                if (cursor == startCell) break;
                cursor = parents[cursor];
            }
            if (reverse.Count < 2 || cursor != startCell) return false;
            reverse.Reverse();
            List<Vector2> simplified = SimplifyRoadPath(reverse, step);
            DrawTerrainRoad(roadName, simplified, halfWidth);
            return true;
        }

        private List<Vector2> SimplifyRoadPath(List<Vector2> path, float gridStep)
        {
            if (path == null || path.Count < 3) return path;
            var result = new List<Vector2> { path[0] };
            int anchor = 0;
            while (anchor < path.Count - 1)
            {
                int farthest = anchor + 1;
                for (int candidate = path.Count - 1; candidate > anchor + 1; candidate--)
                {
                    if (!CanRoadSegment(path[anchor], path[candidate], gridStep)) continue;
                    farthest = candidate;
                    break;
                }
                result.Add(path[farthest]);
                anchor = farthest;
            }
            return result;
        }

        private bool CanRoadSegment(Vector2 start, Vector2 end, float gridStep)
        {
            float distance = Vector2.Distance(start, end);
            int samples = Mathf.Max(2, Mathf.CeilToInt(distance / Mathf.Max(0.25f, gridStep * 0.4f)));
            float previousHeight = HeightAt(start.x, start.y);
            Vector2 previous = start;
            for (int i = 1; i <= samples; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, (float)i / samples);
                if (!IsLandAt(point.x, point.y)) return false;
                float height = HeightAt(point.x, point.y);
                float segmentLength = Vector2.Distance(previous, point);
                if (Mathf.Abs(height - previousHeight) / Mathf.Max(0.01f, segmentLength) > 0.95f)
                    return false;
                previous = point;
                previousHeight = height;
            }
            return true;
        }

        private static float RoadHeuristic(int a, int b, int resolution)
        {
            int dx = Mathf.Abs(a % resolution - b % resolution);
            int dz = Mathf.Abs(a / resolution - b / resolution);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void DrawTerrainRoad(string roadName, List<Vector2> path, float halfWidth)
        {
            var vertices = new Vector3[path.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(path.Count - 1) * 6];
            float travelled = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0) travelled += Vector2.Distance(path[i - 1], path[i]);
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = halfWidth * Mathf.Lerp(0.82f, 1f, Mathf.Clamp01((float)i / (path.Count - 1)));
                float y = HeightAt(path[i].x, path[i].y) + 0.075f;
                int v = i * 2;
                vertices[v] = new Vector3(path[i].x + side.x * width, y, path[i].y + side.y * width);
                vertices[v + 1] = new Vector3(path[i].x - side.x * width, y, path[i].y - side.y * width);
                uv[v] = new Vector2(0f, travelled / Mathf.Max(1f, cellSize * 2f));
                uv[v + 1] = new Vector2(1f, uv[v].y);
                if (i < path.Count - 1)
                {
                    int k = i * 6;
                    triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                    triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = roadName + " Mesh" };
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.uv = uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var road = new GameObject(roadName);
            road.transform.SetParent(generatedRoot, false);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = road.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.34f, 0.27f, 0.18f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreateRoad(string roadName, Vector2 start, Vector2 end, float halfWidth)
        {
            const int segments = 64;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            Vector2 delta = end - start;
            Vector2 controlA = start + new Vector2(delta.x * 0.34f, delta.y * 0.10f);
            Vector2 controlB = start + new Vector2(delta.x * 0.68f, delta.y * 0.90f);

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float u = 1f - t;
                Vector2 p = u * u * u * start + 3f * u * u * t * controlA +
                            3f * u * t * t * controlB + t * t * t * end;
                float nextT = Mathf.Min(1f, t + 1f / segments);
                float nu = 1f - nextT;
                Vector2 next = nu * nu * nu * start + 3f * nu * nu * nextT * controlA +
                               3f * nu * nextT * nextT * controlB + nextT * nextT * nextT * end;
                Vector2 tangent = (next - p).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = halfWidth * (0.88f + 0.12f * Mathf.Sin(t * Mathf.PI));
                float y = HeightAt(p.x, p.y) + 0.075f;
                int v = i * 2;
                vertices[v] = new Vector3(p.x + side.x * width, y, p.y + side.y * width);
                vertices[v + 1] = new Vector3(p.x - side.x * width, y, p.y - side.y * width);
                uv[v] = new Vector2(0f, t * 12f);
                uv[v + 1] = new Vector2(1f, t * 12f);
                if (i < segments)
                {
                    int k = i * 6;
                    triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                    triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                }
            }

            var mesh = new Mesh { name = roadName + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var road = new GameObject(roadName);
            road.transform.SetParent(generatedRoot, false);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = road.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.34f, 0.27f, 0.18f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreateHamlet(string hamletName, Vector2 center, int houseCount)
        {
            var village = new GameObject(hamletName);
            village.transform.SetParent(generatedRoot, false);
            village.transform.position = new Vector3(center.x, HeightAt(center.x, center.y), center.y);
            Color plaster = new Color(0.62f, 0.54f, 0.40f);
            Color thatch = new Color(0.30f, 0.22f, 0.16f);
            for (int i = 0; i < houseCount; i++)
            {
                float angle = i * 2.39996f;
                float radius = cellSize * (0.65f + (i % 2) * 0.38f);
                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                var house = new GameObject("Cottage " + (i + 1));
                house.transform.SetParent(village.transform, false);
                house.transform.localPosition = offset;
                house.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                float scale = 0.78f + (i % 3) * 0.12f;
                CreatePrimitive(house.transform, PrimitiveType.Cube, "Timber Cottage", new Vector3(0, 0.48f, 0),
                    new Vector3(0.95f, 0.95f, 0.9f) * scale, plaster);
                CreateCone(house.transform, "Thatched Roof", new Vector3(0, 1.18f, 0),
                    new Vector3(1.35f, 0.95f, 1.25f) * scale, thatch);
            }
        }

        private void BuildRegionalCities()
        {
            // Two larger regional settlements make the world read as a lived-in realm.
            float size = mapSize * cellSize;
            Vector2 westernCity = FindSettlementSite(new Vector2(size * 0.22f, size * 0.55f), cellSize * 3.0f);
            Vector2 northernTown = FindSettlementSite(new Vector2(size * 0.49f, size * 0.16f), cellSize * 3.0f);
            CreateHamlet("Western Walled Borough", westernCity, 14);
            CreateHamlet("Northern Highland Borough", northernTown, 10);
            CreateTownLandmark("Western Guildhall", westernCity, new Color(0.55f, 0.48f, 0.34f));
            CreateTownLandmark("Northern Watch Keep", northernTown, new Color(0.48f, 0.50f, 0.48f));
            CreateBoroughDefenses("Western Borough Curtain Wall", westernCity, cellSize * 3.6f, cellSize * 2.9f, false);
            CreateBoroughDefenses("Northern Borough Timber Palisade", northernTown, cellSize * 3.0f, cellSize * 2.5f, true);
        }

        private void CreateBoroughDefenses(string defenseName, Vector2 center, float halfWidth, float halfDepth, bool timber)
        {
            var walls = new GameObject(defenseName);
            walls.transform.SetParent(generatedRoot, false);
            walls.transform.position = new Vector3(center.x, HeightAt(center.x, center.y), center.y);
            Color material = timber ? new Color(0.34f, 0.24f, 0.15f) : new Color(0.49f, 0.47f, 0.41f);
            float wallHeight = timber ? 1.65f : 2.1f;
            float thickness = timber ? 0.22f : 0.42f;
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "North Wall",
                new Vector3(0f, wallHeight * 0.5f, -halfDepth), new Vector3(halfWidth * 2f, wallHeight, thickness), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "South Wall",
                new Vector3(0f, wallHeight * 0.5f, halfDepth), new Vector3(halfWidth * 2f, wallHeight, thickness), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "East Wall",
                new Vector3(halfWidth, wallHeight * 0.5f, 0f), new Vector3(thickness, wallHeight, halfDepth * 2f), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "West Wall",
                new Vector3(-halfWidth, wallHeight * 0.5f, 0f), new Vector3(thickness, wallHeight, halfDepth * 2f), material);

            // A deliberately broad opening makes the main approach legible from strategy zoom.
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "Gatehouse Left",
                new Vector3(-0.95f, wallHeight * 0.72f, halfDepth), new Vector3(0.55f, wallHeight * 1.45f, 0.72f), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "Gatehouse Right",
                new Vector3(0.95f, wallHeight * 0.72f, halfDepth), new Vector3(0.55f, wallHeight * 1.45f, 0.72f), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "Gate Lintel",
                new Vector3(0f, wallHeight * 1.42f, halfDepth), new Vector3(2.45f, 0.35f, 0.82f), material);

            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * halfWidth;
                float z = (i < 2 ? -1f : 1f) * halfDepth;
                CreatePrimitive(walls.transform, PrimitiveType.Cylinder, "Wall Watchtower",
                    new Vector3(x, wallHeight * 0.62f, z), new Vector3(0.58f, wallHeight * 0.62f, 0.58f), material);
                if (!timber)
                    CreateCone(walls.transform, "Tower Roof", new Vector3(x, wallHeight * 1.35f, z),
                        new Vector3(0.88f, 0.82f, 0.88f), new Color(0.27f, 0.19f, 0.17f));
            }
        }

        private void CreateTownLandmark(string landmarkName, Vector2 center, Color stone)
        {
            var landmark = new GameObject(landmarkName);
            landmark.transform.SetParent(generatedRoot, false);
            landmark.transform.position = new Vector3(center.x, HeightAt(center.x, center.y), center.y);
            Color roof = new Color(0.25f, 0.17f, 0.15f);
            CreatePrimitive(landmark.transform, PrimitiveType.Cube, "Great Hall", new Vector3(0f, 1.25f, 0f),
                new Vector3(3.8f, 2.5f, 3.4f), stone);
            CreatePrimitive(landmark.transform, PrimitiveType.Cube, "Hall Roof", new Vector3(0f, 2.65f, 0f),
                new Vector3(4.2f, 0.38f, 3.8f), roof);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 2.8f, 1.2f, Mathf.Sin(angle) * 2.8f);
                CreatePrimitive(landmark.transform, PrimitiveType.Cylinder, "Gate Tower", p,
                    new Vector3(0.48f, 1.2f, 0.48f), stone);
                CreateCone(landmark.transform, "Tower Cap", p + Vector3.up * 1.45f,
                    new Vector3(0.78f, 0.85f, 0.78f), roof);
            }
            CreatePrimitive(landmark.transform, PrimitiveType.Cube, "Guild Banner",
                new Vector3(0f, 3.5f, -1.25f), new Vector3(0.08f, 0.8f, 0.52f),
                new Color(0.60f, 0.18f, 0.12f));
        }

        private void BuildRiverCrossing()
        {
            // Place the visual bridge on the generated drainage path, not on a separate guessed curve.
            if (mainRiverPath.Count < 8) return;
            int crossingIndex = Mathf.Clamp(mainRiverPath.Count / 2, 2, mainRiverPath.Count - 3);
            Vector2 center = mainRiverPath[crossingIndex];
            Vector2 riverTangent = (mainRiverPath[crossingIndex + 2] -
                                    mainRiverPath[crossingIndex - 2]).normalized;
            Vector2 acrossRiver = new Vector2(-riverTangent.y, riverTangent.x);
            float deckLength = cellSize * 1.75f;
            float deckWidth = cellSize * 1.25f;
            float deckY = HeightAt(center.x, center.y) + 0.30f;

            var bridge = new GameObject("Stone River Bridge");
            bridge.transform.SetParent(generatedRoot, false);
            bridge.transform.position = new Vector3(center.x, deckY, center.y);
            bridge.transform.rotation = Quaternion.LookRotation(
                new Vector3(acrossRiver.x, 0f, acrossRiver.y), Vector3.up);

            Color stone = new Color(0.48f, 0.45f, 0.39f);
            Color timber = new Color(0.30f, 0.22f, 0.15f);
            Color deck = new Color(0.49f, 0.39f, 0.27f);
            CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Stone Bridge Deck",
                Vector3.zero, new Vector3(deckWidth, 0.28f, deckLength), stone);
            CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Timber Road Surface",
                new Vector3(0f, 0.17f, 0f), new Vector3(deckWidth * 0.82f, 0.08f, deckLength * 0.94f), deck);

            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Stone Parapet",
                    new Vector3(side * deckWidth * 0.46f, 0.34f, 0f),
                    new Vector3(0.16f, 0.42f, deckLength * 0.92f), stone);
                for (int plank = 0; plank < 5; plank++)
                {
                    float z = Mathf.Lerp(-deckLength * 0.42f, deckLength * 0.42f, plank / 4f);
                    CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Bridge Parapet Post",
                        new Vector3(side * deckWidth * 0.46f, 0.63f, z),
                        new Vector3(0.20f, 0.56f, 0.20f), timber);
                }
            }
            for (int pier = -1; pier <= 1; pier += 2)
                CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Stone Pier",
                    new Vector3(0f, -0.30f, pier * deckLength * 0.27f),
                    new Vector3(deckWidth * 0.70f, 0.75f, 0.62f), stone);
        }

        private void BuildHarborSettlement()
        {
            float size = mapSize * cellSize;
            float coastX = size * 0.17f;
            float coastZ = size * 0.57f;
            float groundY = HeightAt(coastX, coastZ);

            // Coastal port district, connected visually to the western borough by a trade road.
            Vector2 port = new Vector2(coastX, coastZ);
            Vector2 borough = new Vector2(size * 0.22f, size * 0.55f);
            CreateTerrainRoad("Western Harbor Road", port, borough, cellSize * 0.34f);
            CreateHamlet("Saltwind Harbor", port, 9);

            var harbor = new GameObject("Saltwind Harbor Works");
            harbor.transform.SetParent(generatedRoot, false);
            harbor.transform.position = new Vector3(coastX, groundY, coastZ);
            Color stone = new Color(0.47f, 0.45f, 0.39f);
            Color timber = new Color(0.31f, 0.22f, 0.15f);
            Color sail = new Color(0.76f, 0.69f, 0.50f);

            // Quay and three timber piers extend westward toward the sea.
            CreatePrimitive(harbor.transform, PrimitiveType.Cube, "Harbor Quay",
                new Vector3(-cellSize * 0.55f, 0.22f, 0f),
                new Vector3(cellSize * 1.2f, 0.44f, cellSize * 2.6f), stone);
            for (int pier = -1; pier <= 1; pier++)
            {
                float z = pier * cellSize * 0.82f;
                CreatePrimitive(harbor.transform, PrimitiveType.Cube, "Timber Pier",
                    new Vector3(-cellSize * 2.0f, 0.16f, z),
                    new Vector3(cellSize * 2.3f, 0.25f, cellSize * 0.20f), timber);
                for (int post = 0; post < 4; post++)
                {
                    float x = -cellSize * (1.05f + post * 0.62f);
                    CreatePrimitive(harbor.transform, PrimitiveType.Cylinder, "Mooring Post",
                        new Vector3(x, 0.40f, z), new Vector3(0.10f, 0.40f, 0.10f), timber);
                }
            }

            CreatePrimitive(harbor.transform, PrimitiveType.Cube, "Harbor Storehouse",
                new Vector3(cellSize * 0.8f, 0.78f, -cellSize * 1.35f),
                new Vector3(2.0f, 1.55f, 1.65f), new Color(0.52f, 0.43f, 0.31f));
            CreateCone(harbor.transform, "Storehouse Roof",
                new Vector3(cellSize * 0.8f, 1.75f, -cellSize * 1.35f),
                new Vector3(2.5f, 0.95f, 2.0f), timber);

            // A compact trading vessel gives the coast a strong recognizable landmark.
            var ship = new GameObject("Merchant Cog");
            ship.transform.SetParent(generatedRoot, false);
            ship.transform.position = new Vector3(size * 0.095f, 0.30f, coastZ + cellSize * 1.25f);
            ship.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Wooden Hull",
                Vector3.zero, new Vector3(1.0f, 0.65f, 3.8f), new Color(0.30f, 0.19f, 0.12f));
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Deck",
                new Vector3(0f, 0.34f, 0f), new Vector3(0.88f, 0.12f, 3.2f), timber);
            CreatePrimitive(ship.transform, PrimitiveType.Cylinder, "Main Mast",
                new Vector3(0f, 1.65f, 0f), new Vector3(0.09f, 1.65f, 0.09f), timber);
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Main Sail",
                new Vector3(0f, 1.75f, 0.1f), new Vector3(0.10f, 2.15f, 1.45f), sail);
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Fore Sail",
                new Vector3(0f, 1.15f, -1.15f), new Vector3(0.08f, 1.25f, 0.72f), sail);

            // A beacon tower marks the harbor entrance from the sea.
            var beacon = new GameObject("Harbor Beacon Tower");
            beacon.transform.SetParent(generatedRoot, false);
            beacon.transform.position = new Vector3(size * 0.145f, groundY, coastZ - cellSize * 2.3f);
            CreatePrimitive(beacon.transform, PrimitiveType.Cylinder, "Beacon Stone Tower",
                new Vector3(0f, 2.1f, 0f), new Vector3(0.82f, 2.1f, 0.82f), stone);
            CreateCone(beacon.transform, "Beacon Roof", new Vector3(0f, 4.45f, 0f),
                new Vector3(1.5f, 1.25f, 1.5f), new Color(0.32f, 0.20f, 0.16f));
            CreatePrimitive(beacon.transform, PrimitiveType.Sphere, "Beacon Light",
                new Vector3(0f, 4.0f, 0f), new Vector3(0.42f, 0.42f, 0.42f),
                new Color(1f, 0.72f, 0.30f));
        }

        private void BuildFarmlands()
        {
            float size = mapSize * cellSize;
            CreateFarmPlot("Southern Wheat Fields", size * 0.45f, size * 0.78f, cellSize * 2.0f, cellSize * 1.45f);
            CreateFarmPlot("Eastern Barley Fields", size * 0.66f, size * 0.83f, cellSize * 1.8f, cellSize * 1.25f);
            CreateWindmill("Southern Windmill", size * 0.40f, size * 0.80f);
        }

        private void CreateFarmPlot(string plotName, float centerX, float centerZ, float halfWidth, float halfDepth)
        {
            const int divisions = 8;
            var vertices = new Vector3[(divisions + 1) * (divisions + 1)];
            var triangles = new int[divisions * divisions * 6];
            int v = 0;
            for (int z = 0; z <= divisions; z++)
            for (int x = 0; x <= divisions; x++)
            {
                float px = centerX + Mathf.Lerp(-halfWidth, halfWidth, (float)x / divisions);
                float pz = centerZ + Mathf.Lerp(-halfDepth, halfDepth, (float)z / divisions);
                vertices[v++] = new Vector3(px, HeightAt(px, pz) + 0.055f, pz);
            }
            int t = 0;
            int row = divisions + 1;
            for (int z = 0; z < divisions; z++)
            for (int x = 0; x < divisions; x++)
            {
                int a = z * row + x;
                int b = a + 1;
                int d = a + row;
                int e = d + 1;
                triangles[t++] = a; triangles[t++] = d; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = e;
            }
            var mesh = new Mesh { name = plotName + " Ground Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var plot = new GameObject(plotName);
            plot.transform.SetParent(generatedRoot, false);
            plot.AddComponent<MeshFilter>().sharedMesh = mesh;
            plot.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(new Color(0.43f, 0.34f, 0.19f));

            // Parallel crop strips follow the terrain profile and read as cultivated rows at middle zoom.
            for (int i = 0; i < 7; i++)
            {
                float x = centerX + Mathf.Lerp(-halfWidth * 0.82f, halfWidth * 0.82f, i / 6f);
                CreateFarmFurrow(plot.transform, x, centerZ, halfDepth * 0.88f);
            }
        }

        private void CreateFarmFurrow(Transform parent, float x, float centerZ, float halfDepth)
        {
            const int segments = 12;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            float halfWidth = 0.055f;
            for (int i = 0; i <= segments; i++)
            {
                float z = centerZ - halfDepth + 2f * halfDepth * i / segments;
                float y = HeightAt(x, z) + 0.095f;
                int k = i * 2;
                vertices[k] = new Vector3(x - halfWidth, y, z);
                vertices[k + 1] = new Vector3(x + halfWidth, y, z);
                if (i < segments)
                {
                    int q = i * 6;
                    triangles[q] = k; triangles[q + 1] = k + 2; triangles[q + 2] = k + 1;
                    triangles[q + 3] = k + 1; triangles[q + 4] = k + 2; triangles[q + 5] = k + 3;
                }
            }
            var mesh = new Mesh { name = "Cultivated Furrow Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var row = new GameObject("Crop Furrow");
            row.transform.SetParent(parent, false);
            row.AddComponent<MeshFilter>().sharedMesh = mesh;
            row.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(new Color(0.69f, 0.55f, 0.27f));
        }

        private void CreateWindmill(string millName, float x, float z)
        {
            var mill = new GameObject(millName);
            mill.transform.SetParent(generatedRoot, false);
            mill.transform.position = new Vector3(x, HeightAt(x, z), z);
            Color plaster = new Color(0.66f, 0.60f, 0.45f);
            Color wood = new Color(0.29f, 0.20f, 0.14f);
            CreatePrimitive(mill.transform, PrimitiveType.Cylinder, "Windmill Tower",
                new Vector3(0f, 1.45f, 0f), new Vector3(0.72f, 1.45f, 0.72f), plaster);
            CreateCone(mill.transform, "Windmill Roof", new Vector3(0f, 3.05f, 0f),
                new Vector3(1.0f, 1.0f, 1.0f), new Color(0.31f, 0.22f, 0.17f));
            CreatePrimitive(mill.transform, PrimitiveType.Cube, "Windmill Axle",
                new Vector3(0f, 2.55f, -0.62f), new Vector3(0.22f, 0.22f, 0.22f), wood);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                var sail = CreatePrimitiveAndReturn(mill.transform, PrimitiveType.Cube, "Windmill Sail",
                    new Vector3(0f, 2.55f, -0.82f), new Vector3(0.16f, 1.35f, 0.10f), wood);
                sail.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void BuildForests()
        {
            var random = new System.Random(seed);
            var parent = new GameObject("Forest Clusters").transform;
            parent.SetParent(generatedRoot, false);
            for (int i = 0; i < treeCount; i++)
            {
                // Scatter around deterministic woodland centers so forests read as groves,
                // leaving open sightlines around the river, keep, and army.
                int grove = i % 12;
                float centerX = (0.12f + (grove % 4) * 0.25f) * mapSize * cellSize;
                float centerZ = (0.16f + (grove / 4) * 0.34f) * mapSize * cellSize;
                float x = centerX + ((float)random.NextDouble() - 0.5f) * cellSize * 7.5f;
                float z = centerZ + ((float)random.NextDouble() - 0.5f) * cellSize * 7.5f;
                x = Mathf.Clamp(x, cellSize * 1.5f, (mapSize - 1.5f) * cellSize);
                z = Mathf.Clamp(z, cellSize * 1.5f, (mapSize - 1.5f) * cellSize);
                if (Mathf.Abs(x - mapSize * cellSize * 0.5f) < cellSize * 2.4f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.70f, mapSize * cellSize * 0.58f)) < cellSize * 4.5f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.42f, mapSize * cellSize * 0.60f)) < cellSize * 2.8f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.22f, mapSize * cellSize * 0.55f)) < cellSize * 4.2f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.49f, mapSize * cellSize * 0.16f)) < cellSize * 3.8f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.55f, mapSize * cellSize * 0.86f)) < cellSize * 3.5f) continue;
                float y = HeightAt(x, z);
                if (y < 0.55f) continue;
                float scale = 0.72f + (float)random.NextDouble() * 0.9f;
                // Quantized palette keeps a painterly variation while preserving material reuse for GPU instancing.
                float hueShift = (random.Next(5) - 2) * 0.018f;
                float shadeStep = random.Next(3) * 0.035f;
                Color canopyDark = Color.HSVToRGB(0.31f + hueShift, 0.48f, 0.34f + shadeStep);
                Color canopyLight = Color.HSVToRGB(0.27f + hueShift, 0.42f, 0.48f + shadeStep);
                var tree = new GameObject("Tree Cluster");
                tree.transform.SetParent(parent, false);
                tree.transform.position = new Vector3(x, y, z);
                tree.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
                CreatePrimitive(tree.transform, PrimitiveType.Cylinder, "Trunk", new Vector3(0, 0.72f, 0), new Vector3(0.18f, 0.72f, 0.18f), new Color(0.28f, 0.19f, 0.13f));

                // Three low-cost silhouettes break up repeated spherical canopies.
                float regionalX = x / Mathf.Max(1f, mapSize * cellSize);
                float regionalZ = z / Mathf.Max(1f, mapSize * cellSize);
                int species = random.Next(3);
                // Northern slopes favor conifers; the southeast favors shorter, drought-tolerant crowns.
                if (regionalZ < 0.34f) species = random.NextDouble() < 0.72 ? 1 : 0;
                else if (regionalX > 0.62f && regionalZ > 0.60f) species = random.NextDouble() < 0.68 ? 2 : 0;
                if (species == 0)
                {
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Broadleaf Lower", new Vector3(0, 1.75f, 0), new Vector3(1.05f, 1.25f, 0.95f) * scale, canopyDark);
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Broadleaf Upper", new Vector3(0.08f, 2.35f, 0.02f), new Vector3(0.78f, 1.05f, 0.75f) * scale, canopyLight);
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Broadleaf Crown", new Vector3(-0.16f, 2.65f, 0.06f), new Vector3(0.48f, 0.72f, 0.48f) * scale, canopyDark);
                }
                else if (species == 1)
                {
                    CreateCone(tree.transform, "Conifer Lower", new Vector3(0, 1.65f, 0), new Vector3(1.35f, 2.15f, 1.35f) * scale, canopyDark);
                    CreateCone(tree.transform, "Conifer Upper", new Vector3(0, 2.55f, 0), new Vector3(0.92f, 1.65f, 0.92f) * scale, canopyLight);
                }
                else
                {
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Rounded Canopy", new Vector3(0, 2.05f, 0), new Vector3(1.35f, 1.55f, 1.25f) * scale, canopyLight);
                }
            }
        }

        private void BuildSettlement()
        {
            PrototypeTerritoryTile capital = null;
            if (territoryWorld != null && territoryWorld.tiles != null)
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                    if (territoryWorld.tiles[i] != null && territoryWorld.tiles[i].isCapital &&
                        territoryWorld.tiles[i].ownerFactionId == "PLAYER")
                    { capital = territoryWorld.tiles[i]; break; }
            Vector2 keepSite = capital == null
                ? FindSettlementSite(new Vector2(mapSize * cellSize * 0.70f, mapSize * cellSize * 0.58f), cellSize * 4.5f)
                : new Vector2((capital.x + 0.5f) * cellSize, (capital.z + 0.5f) * cellSize);
            float x = keepSite.x;
            float z = keepSite.y;
            float y = HeightAt(x, z);
            var town = new GameObject("Hilltop Keep");
            town.transform.SetParent(generatedRoot, false);
            town.transform.position = new Vector3(x, y, z);
            Color stone = new Color(0.57f, 0.54f, 0.46f);
            Color roof = new Color(0.25f, 0.16f, 0.18f);
            // Compact curtain wall gives the landmark a readable fortified silhouette.
            CreatePrimitive(town.transform, PrimitiveType.Cube, "North Curtain Wall", new Vector3(0, 0.72f, -3.15f), new Vector3(7.8f, 1.45f, 0.42f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "South Curtain Wall", new Vector3(0, 0.72f, 3.15f), new Vector3(7.8f, 1.45f, 0.42f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "East Curtain Wall", new Vector3(3.7f, 0.72f, 0), new Vector3(0.42f, 1.45f, 6.2f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "West Curtain Wall", new Vector3(-3.7f, 0.72f, 0), new Vector3(0.42f, 1.45f, 6.2f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Keep Hall", new Vector3(0, 1.65f, 0), new Vector3(3.8f, 3.3f, 3.2f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Main Roof", new Vector3(0, 3.45f, 0), new Vector3(4.25f, 0.48f, 3.65f), roof);
            CreateCone(town.transform, "Hall Gable", new Vector3(0, 4.1f, 0), new Vector3(2.2f, 1.0f, 1.9f), roof);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * 3.55f;
                float sz = (i < 2 ? -3f : 1.9f) * 1f;
                CreatePrimitive(town.transform, PrimitiveType.Cylinder, "Corner Watch Tower", new Vector3(sx, 1.65f, sz), new Vector3(0.62f, 1.65f, 0.62f), stone);
                CreateCone(town.transform, "Tower Roof", new Vector3(sx, 3.55f, sz), new Vector3(0.9f, 1.0f, 0.9f), roof);
            }
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Gatehouse", new Vector3(0, 1.15f, 3.1f), new Vector3(1.8f, 2.3f, 0.8f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Banner", new Vector3(0, 4.9f, -1.7f), new Vector3(0.08f, 1.25f, 0.72f), new Color(0.55f, 0.12f, 0.18f));
            BuildPlayerCapitalFacilityVisuals(town.transform, capital);
        }

        private void RefreshPlayerCapitalFacilityVisuals(PrototypeTerritoryTile capital)
        {
            if (generatedRoot == null) return;
            Transform keep = generatedRoot.Find("Hilltop Keep");
            if (keep != null) BuildPlayerCapitalFacilityVisuals(keep, capital);
        }

        private void BuildPlayerCapitalFacilityVisuals(Transform keep, PrototypeTerritoryTile capital)
        {
            if (keep == null || capital == null) return;
            Transform old = keep.Find("Capital Economic District");
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }

            Transform district = new GameObject("Capital Economic District").transform;
            district.SetParent(keep, false);
            int[] levels = { capital.farmLevel, capital.lumberyardLevel, capital.quarryLevel,
                capital.mineLevel, capital.marketLevel, capital.pastureLevel };
            Vector3[] sites =
            {
                new Vector3(-5.0f, 0.08f, -2.8f), new Vector3(5.0f, 0.08f, -2.8f),
                new Vector3(-5.0f, 0.08f, 2.8f), new Vector3(5.0f, 0.08f, 2.8f),
                new Vector3(0f, 0.08f, -5.0f), new Vector3(0f, 0.08f, 5.0f)
            };
            Color timber = new Color(0.34f, 0.23f, 0.15f);
            Color stone = new Color(0.49f, 0.48f, 0.43f);
            for (int i = 0; i < levels.Length; i++)
            {
                int level = Mathf.Clamp(levels[i], 0, 5);
                if (level <= 0) continue;
                float scale = 0.72f + level * 0.13f;
                Transform site = new GameObject(FacilityVisualName(i) + " District").transform;
                site.SetParent(district, false);
                site.localPosition = sites[i];
                switch (i)
                {
                    case 0: // Farm: cultivated beds and a small granary.
                        for (int row = -1; row <= 1; row++)
                            CreatePrimitive(site, PrimitiveType.Cube, "Crop Bed",
                                new Vector3(row * 0.22f, 0.04f, 0f),
                                new Vector3(0.16f * scale, 0.07f, 0.72f * scale),
                                new Color(0.39f, 0.48f, 0.25f));
                        CreatePrimitive(site, PrimitiveType.Cube, "Granary",
                            new Vector3(0.48f, 0.22f * scale, 0f),
                            new Vector3(0.34f * scale, 0.44f * scale, 0.36f * scale), timber);
                        break;
                    case 1: // Lumberyard: stacked logs and a timber shed.
                        for (int log = 0; log < level; log++)
                            CreatePrimitive(site, PrimitiveType.Cylinder, "Log Stack",
                                new Vector3(-0.28f, 0.10f + log * 0.07f, log * 0.08f),
                                new Vector3(0.10f, 0.42f * scale, 0.10f), timber);
                        CreatePrimitive(site, PrimitiveType.Cube, "Saw Shed",
                            new Vector3(0.34f, 0.24f * scale, 0f),
                            new Vector3(0.48f * scale, 0.48f * scale, 0.42f * scale), timber);
                        break;
                    case 2: // Quarry: stepped stone blocks.
                        for (int block = 0; block < level; block++)
                            CreatePrimitive(site, PrimitiveType.Cube, "Quarried Stone",
                                new Vector3((block % 2) * 0.22f, 0.10f + (block / 2) * 0.12f, (block / 2) * 0.20f),
                                new Vector3(0.28f, 0.20f + level * 0.025f, 0.25f), stone);
                        break;
                    case 3: // Mine: timber headframe and dark shaft.
                        CreatePrimitive(site, PrimitiveType.Cube, "Mine Shaft",
                            Vector3.zero, new Vector3(0.48f * scale, 0.12f, 0.48f * scale),
                            new Color(0.18f, 0.17f, 0.15f));
                        CreatePrimitive(site, PrimitiveType.Cube, "Mine Headframe",
                            new Vector3(0f, 0.38f * scale, 0f),
                            new Vector3(0.10f, 0.76f * scale, 0.10f), timber);
                        CreatePrimitive(site, PrimitiveType.Cube, "Mine Crossbeam",
                            new Vector3(0f, 0.68f * scale, 0f),
                            new Vector3(0.62f * scale, 0.09f, 0.10f), timber);
                        break;
                    case 4: // Market: stalls and colored awnings.
                        for (int stall = 0; stall < Mathf.Min(3, level); stall++)
                        {
                            Vector3 pos = new Vector3((stall - 1) * 0.34f, 0.16f, 0f);
                            CreatePrimitive(site, PrimitiveType.Cube, "Market Stall",
                                pos, new Vector3(0.27f, 0.30f, 0.30f), timber);
                            CreatePrimitive(site, PrimitiveType.Cube, "Market Awning",
                                pos + new Vector3(0f, 0.19f, 0f),
                                new Vector3(0.31f, 0.06f, 0.34f),
                                stall % 2 == 0 ? new Color(0.62f, 0.28f, 0.20f) : new Color(0.72f, 0.61f, 0.35f));
                        }
                        break;
                    default: // Pasture: barn and fenced paddock.
                        CreatePrimitive(site, PrimitiveType.Cube, "Livestock Barn",
                            new Vector3(0f, 0.25f * scale, 0f),
                            new Vector3(0.62f * scale, 0.50f * scale, 0.54f * scale), timber);
                        for (int fence = -1; fence <= 1; fence++)
                        {
                            CreatePrimitive(site, PrimitiveType.Cube, "Paddock Fence",
                                new Vector3(fence * 0.34f, 0.13f, 0.48f),
                                new Vector3(0.07f, 0.26f, 0.07f), timber);
                        }
                        break;
                }
            }

            Transform oldDefense = keep.Find("Capital Defensive District");
            if (oldDefense != null)
            {
                if (Application.isPlaying) Destroy(oldDefense.gameObject);
                else DestroyImmediate(oldDefense.gameObject);
            }
            Transform defense = new GameObject("Capital Defensive District").transform;
            defense.SetParent(keep, false);
            int wallLevel = Mathf.Clamp(capital.wallLevel, 0, 10);
            int worksLevel = Mathf.Clamp(capital.buildingLevel, 0, 10);
            Color fortStone = new Color(0.52f, 0.50f, 0.44f);
            for (int i = 0; i < Mathf.CeilToInt(wallLevel / 2f); i++)
            {
                float towerHeight = 0.65f + wallLevel * 0.08f;
                float x = (i % 2 == 0 ? -1f : 1f) * (3.5f + i * 0.16f);
                float z = (i < 2 ? -1f : 1f) * (3.0f + i * 0.16f);
                CreatePrimitive(defense, PrimitiveType.Cylinder, "Reinforced Wall Tower",
                    new Vector3(x, towerHeight, z),
                    new Vector3(0.24f + wallLevel * 0.018f, towerHeight, 0.24f + wallLevel * 0.018f), fortStone);
            }
            if (worksLevel > 0)
            {
                CreatePrimitive(defense, PrimitiveType.Cube, "Capital Barracks",
                    new Vector3(5.1f, 0.28f + worksLevel * 0.025f, 0f),
                    new Vector3(0.72f + worksLevel * 0.04f, 0.56f + worksLevel * 0.05f,
                        0.62f + worksLevel * 0.04f), timber);
                if (worksLevel >= 3)
                    CreatePrimitive(defense, PrimitiveType.Cylinder, "Capital Drill Yard",
                        new Vector3(-5.1f, 0.06f, 0f),
                        new Vector3(0.42f + worksLevel * 0.035f, 0.06f, 0.42f + worksLevel * 0.035f),
                        new Color(0.43f, 0.39f, 0.29f));
            }
        }

        private static string FacilityVisualName(int facility)
        {
            switch (facility)
            {
                case 0: return "Farm";
                case 1: return "Lumberyard";
                case 2: return "Quarry";
                case 3: return "Mine";
                case 4: return "Market";
                default: return "Pasture";
            }
        }

        private void BuildArmy()
        {
            PrototypeTerritoryTile capital = null;
            if (territoryWorld != null && territoryWorld.tiles != null)
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                    if (territoryWorld.tiles[i] != null && territoryWorld.tiles[i].isCapital &&
                        territoryWorld.tiles[i].ownerFactionId == "PLAYER")
                    { capital = territoryWorld.tiles[i]; break; }
            PrototypeTerritoryTile musterTile = null;
            if (capital != null && territoryWorld != null)
            {
                int bestDistance = int.MaxValue;
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = territoryWorld.tiles[i];
                    if (candidate == null || candidate.ownerFactionId != "PLAYER" ||
                        candidate.isCapital || !string.IsNullOrEmpty(candidate.settlementId)) continue;
                    int distance = Mathf.Abs(candidate.x - capital.x) + Mathf.Abs(candidate.z - capital.z);
                    if (distance < bestDistance) { bestDistance = distance; musterTile = candidate; }
                }
            }
            Vector2 armySite = musterTile != null
                ? new Vector2((musterTile.x + 0.5f) * cellSize, (musterTile.z + 0.5f) * cellSize)
                : capital != null
                    ? new Vector2((capital.x + 0.5f) * cellSize, (capital.z + 0.5f) * cellSize)
                    : FindSettlementSite(new Vector2(mapSize * cellSize * 0.42f, mapSize * cellSize * 0.60f), cellSize * 2.5f);
            float x = armySite.x;
            float z = armySite.y;
            var army = new GameObject("Player Army Formation");
            army.transform.SetParent(generatedRoot, false);
            army.transform.position = new Vector3(x, HeightAt(x, z) + 0.12f, z);
            army.gameObject.AddComponent<PrototypeArmyController>();
            Color armor = new Color(0.55f, 0.62f, 0.68f);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                var soldier = new GameObject("Manhwa Soldier");
                soldier.transform.SetParent(army.transform, false);
                soldier.transform.localPosition = new Vector3((col - 1.5f) * 0.72f, 0, row * 0.8f);
                CreatePrimitive(soldier.transform, PrimitiveType.Capsule, "Armor", new Vector3(0, 0.58f, 0), new Vector3(0.34f, 0.55f, 0.28f), armor);
                CreatePrimitive(soldier.transform, PrimitiveType.Sphere, "Helmet", new Vector3(0, 1.25f, 0), new Vector3(0.31f, 0.3f, 0.3f), new Color(0.68f, 0.64f, 0.52f));
            }
            CreatePrimitive(army.transform, PrimitiveType.Cylinder, "Army Banner Pole", new Vector3(0, 1.65f, -0.55f), new Vector3(0.035f, 1.65f, 0.035f), new Color(0.23f, 0.16f, 0.12f));
            CreatePrimitive(army.transform, PrimitiveType.Cube, "Army Banner", new Vector3(0, 2.65f, -0.55f), new Vector3(0.08f, 0.75f, 0.55f), new Color(0.62f, 0.13f, 0.19f));
        }

        private void BuildEnemyGarrison()
        {
            Vector2 enemySite = FindSettlementSite(new Vector2(mapSize * cellSize * 0.68f, mapSize * cellSize * 0.43f), cellSize * 2.8f);
            float x = enemySite.x;
            float z = enemySite.y;
            if (CoastDistance(x, z) < 0.10f) return;
            var camp = new GameObject("Enemy Border Garrison");
            camp.transform.SetParent(generatedRoot, false);
            camp.transform.position = new Vector3(x, HeightAt(x, z), z);
            PrototypeEnemyGarrison enemyGarrison = camp.AddComponent<PrototypeEnemyGarrison>();
            enemyGarrison.factionId = GetNearestEnemyFactionId(camp.transform.position);
            var hitArea = camp.AddComponent<SphereCollider>();
            hitArea.radius = 4.2f;
            hitArea.center = new Vector3(0f, 1.2f, 0f);
            Color enemyArmor = new Color(0.42f, 0.24f, 0.25f);
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                var soldier = new GameObject("Enemy Garrison Soldier");
                soldier.transform.SetParent(camp.transform, false);
                soldier.transform.localPosition = new Vector3((col - 1.5f) * 0.85f, 0f, row * 0.9f);
                CreatePrimitive(soldier.transform, PrimitiveType.Capsule, "Crimson Armor",
                    new Vector3(0f, 0.58f, 0f), new Vector3(0.36f, 0.58f, 0.30f), enemyArmor);
                CreatePrimitive(soldier.transform, PrimitiveType.Sphere, "Iron Helmet",
                    new Vector3(0f, 1.27f, 0f), new Vector3(0.32f, 0.30f, 0.30f), new Color(0.34f, 0.32f, 0.32f));
            }
            CreatePrimitive(camp.transform, PrimitiveType.Cube, "Enemy Standard",
                new Vector3(0f, 2.5f, -1.0f), new Vector3(0.10f, 0.85f, 0.62f), new Color(0.55f, 0.10f, 0.13f));
            CreatePrimitive(camp.transform, PrimitiveType.Cube, "Garrison Campfire",
                new Vector3(0f, 0.18f, 2.0f), new Vector3(0.8f, 0.25f, 0.8f), new Color(0.24f, 0.18f, 0.13f));
        }

        private static void CreateCone(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
        {
            if (SharedConeMesh == null)
            {
                const int segments = 16;
                var vertices = new Vector3[segments + 1];
                var triangles = new int[segments * 6];
                vertices[0] = new Vector3(0f, 1f, 0f);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, 0f, Mathf.Sin(angle) * 0.5f);
                }

                int t = 0;
                for (int i = 0; i < segments; i++)
                {
                    int current = i + 1;
                    int next = (i + 1) % segments + 1;
                    triangles[t++] = 0;
                    triangles[t++] = current;
                    triangles[t++] = next;
                    triangles[t++] = 0;
                    triangles[t++] = next;
                    triangles[t++] = current;
                }

                SharedConeMesh = new Mesh { name = "Eldoria Shared Cone Mesh" };
                SharedConeMesh.vertices = vertices;
                SharedConeMesh.triangles = triangles;
                SharedConeMesh.RecalculateNormals();
                SharedConeMesh.RecalculateBounds();
            }

            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = SharedConeMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(color);
        }

        private static GameObject CreatePrimitiveAndReturn(Transform parent, PrimitiveType type, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(color);
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return go;
        }

        private static void CreatePrimitive(Transform parent, PrimitiveType type, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(color);
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private static Material CreateSimpleMaterial(Color color)
        {
            Color32 key = color;
            if (MaterialCache.TryGetValue(key, out Material cached))
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            material.enableInstancing = true;
            MaterialCache.Add(key, material);
            return material;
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
