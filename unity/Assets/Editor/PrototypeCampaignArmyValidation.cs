using System.Collections.Generic;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeCampaignArmyValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Army Checks")]
        public static void Run()
        {
            var movementProbe = new GameObject("Eldoria Army Movement Validation");
            PrototypeArmyController movementController = movementProbe.AddComponent<PrototypeArmyController>();
            bool invalidMoveAccepted = movementController.TryIssueMoveOrder(
                new Vector3(float.NaN, 0f, 0f), out string invalidMoveReason);
            Check(!invalidMoveAccepted && !string.IsNullOrEmpty(invalidMoveReason),
                "Army movement rejects invalid destinations before changing its active order");
            Object.DestroyImmediate(movementProbe);

            var realmHierarchy = new PrototypeFactionHierarchy();
            realmHierarchy.CreateStartingFactions(45);
            realmHierarchy.Find("AI_001").overlordId = "PLAYER";
            realmHierarchy.Find("AI_002").overlordId = "AI_001";
            realmHierarchy.Find("AI_003").overlordId = "AI_099";
            realmHierarchy.Find("AI_004").overlordId = "PLAYER";
            realmHierarchy.Find("AI_004").isEliminated = true;
            Check(WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "PLAYER") &&
                WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_001") &&
                WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_002"),
                "Player army territory access includes the player, direct vassals, and nested vassals");
            Check(!WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_003") &&
                !WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_004") &&
                !WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_099") &&
                !WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, string.Empty),
                "Player realm territory access rejects foreign, eliminated, missing, and invalid factions");

            Check(WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "AI_003"),
                "Diplomacy accepts a living independent foreign sovereign");
            Check(!WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "PLAYER") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "PLAYER", "AI_001") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "PLAYER", "AI_002"),
                "Diplomacy rejects self, direct vassals, and nested vassals");
            Check(!WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "AI_004") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "PLAYER", "AI_099") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "AI_099", "PLAYER"),
                "Diplomacy rejects eliminated, missing, and missing-actor factions");

            Check(PrototypeAiNationSimulation.AddCampaignTurns(int.MaxValue - 2, 8) == int.MaxValue,
                "AI expansion deadlines saturate instead of overflowing at the campaign-turn limit");
            Check(PrototypeAiNationSimulation.AddCampaignTurns(12, -5) == 12 &&
                PrototypeAiNationSimulation.AddCampaignTurns(-4, 3) == -1,
                "AI turn arithmetic ignores negative durations and preserves signed starting turns");
            Check(PrototypeAiNationSimulation.AddCampaignTurns(int.MaxValue, 1) == int.MaxValue &&
                PrototypeAiNationSimulation.AddCampaignTurns(0, 1) == 1,
                "AI operated-turn counters remain stable at both ordinary and maximum values");
            var extremeForceState = new PrototypeAiNationState {
                spearmen=int.MaxValue, archers=int.MaxValue, cavalry=int.MaxValue,
                rams=int.MaxValue, catapults=int.MaxValue
            };
            Check(extremeForceState.MilitaryStrength == int.MaxValue,
                "AI military strength saturates instead of wrapping for extreme saved rosters");
            var siegeAttacker = new PrototypeForce { spearman=200, archer=20, ram=8, catapult=4 };
            var siegeDefender = new PrototypeForce { spearman=12, archer=6 };
            int siegeLoyalty = 100, siegeWalls = 2, siegeBuildings = 2, siegeRounds = 0;
            bool siegeCaptured = false;
            for (int round = 0; round < 6 && !siegeCaptured; round++)
            {
                PrototypeCombatResult assault = PrototypeCombatRules.Resolve("assault",
                    siegeAttacker, siegeDefender, siegeWalls, siegeBuildings,
                    siegeLoyalty, "plains", true);
                siegeAttacker.ApplyLoss(assault.attackerLoss);
                siegeDefender.ApplyLoss(assault.defenderLoss);
                siegeWalls = Mathf.Max(0, siegeWalls - assault.wallReduction);
                siegeBuildings = Mathf.Max(0, siegeBuildings - assault.buildingDamage);
                siegeLoyalty = Mathf.Clamp(siegeLoyalty + assault.loyaltyDelta, 0, 100);
                siegeCaptured = assault.captured;
                siegeRounds++;
            }
            Check(siegeCaptured && siegeRounds >= 2 && siegeLoyalty == 0,
                "Repeated assaults can reduce a defended capital's loyalty to zero and capture it");
            PrototypeCombatResult raid = PrototypeCombatRules.Resolve("raid",
                siegeAttacker, new PrototypeForce { spearman=8, archer=4 },
                1, 1, 100, "forest", true);
            Check(!raid.captured && raid.attackerLoss <= 0.65f && raid.defenderLoss <= 0.65f,
                "Raids inflict limited losses without capturing or reducing settlement loyalty");
            PrototypeCombatResult skirmish = PrototypeCombatRules.Resolve("skirmish",
                siegeAttacker, new PrototypeForce { spearman=8, archer=4 },
                1, 1, 100, "plains", true);
            Check(!skirmish.captured, "Skirmishes cannot capture territory outright");

            var maxRosterHierarchy = new PrototypeFactionHierarchy();
            maxRosterHierarchy.CreateStartingFactions(54);
            var maxRosterAi = new PrototypeAiNationSimulation();
            maxRosterAi.Initialize(maxRosterHierarchy);
            var maxRosterAiRestore = new PrototypeAiNationSimulation();
            Check(maxRosterAi.Nations.Count == 53 &&
                maxRosterAiRestore.Restore(maxRosterAi.CreateSaveCopy(), maxRosterHierarchy),
                "AI initialization and save restore support the maximum 54-faction campaign roster");

            var overflowAi = new PrototypeAiNationSimulation();
            overflowAi.Initialize(maxRosterHierarchy);
            PrototypeAiNationState overflowNation = null;
            for (int i = 0; i < overflowAi.Nations.Count; i++)
                if (overflowAi.Nations[i] != null && overflowAi.Nations[i].factionId == "AI_001")
                    overflowNation = overflowAi.Nations[i];
            if (overflowNation != null)
            {
                overflowNation.wood = overflowNation.stone = overflowNation.iron =
                    overflowNation.food = overflowNation.gold = int.MaxValue;
                overflowNation.farms = overflowNation.lumberyards = overflowNation.quarries =
                    overflowNation.mines = overflowNation.markets = int.MaxValue;
                overflowNation.settlements = overflowNation.ownedTiles = int.MaxValue;
                overflowNation.turnsOperated = int.MaxValue;
                overflowNation.nextExpansionTurn = int.MaxValue;
            }
            overflowAi.AdvanceHour(null, maxRosterHierarchy, int.MaxValue, 271828);
            Check(overflowNation != null && overflowNation.wood == int.MaxValue &&
                overflowNation.stone == int.MaxValue && overflowNation.iron == int.MaxValue &&
                overflowNation.food == int.MaxValue && overflowNation.gold == int.MaxValue &&
                overflowNation.turnsOperated == int.MaxValue,
                "AI fallback production, upkeep, and operated-turn counters remain safe at maximum values");

            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 77391, ids, land, terrain),
                "Campaign army test world generates");
            Check(PrepareBorder(territory, "AI_001", "AI_002"),
                "Two AI sovereigns receive a connected non-capital frontier");

            var simulation = new PrototypeAiNationSimulation();
            simulation.Initialize(hierarchy);
            PrototypeAiNationState resourceProbe = null;
            for (int i = 0; i < simulation.Nations.Count; i++)
                if (simulation.Nations[i] != null && simulation.Nations[i].factionId == "AI_001")
                    resourceProbe = simulation.Nations[i];
            if (resourceProbe != null) resourceProbe.wood = int.MaxValue - 2;
            Check(resourceProbe != null && simulation.AddResources("AI_001",
                new PrototypeResourceBundle { wood = 10 }) && resourceProbe.wood == int.MaxValue,
                "AI treasury transfers saturate at the resource limit without wrapping negative");
            for (int i = 0; i < simulation.Nations.Count; i++)
            {
                PrototypeAiNationState nation = simulation.Nations[i];
                nation.spearmen = nation.factionId == "AI_001" ? 100 : 10;
                nation.archers = 0;
                nation.cavalry = 0;
            }
            var wars = new PrototypeWarSystem();
            string reason;
            Check(wars.DeclareWar(hierarchy, territory, "AI_001", "AI_002", 0, out reason),
                "Adjacent sovereigns can enter a campaign war");

            var armies = new PrototypeCampaignArmySystem();
            armies.Initialize(hierarchy, territory);
            var battles = armies.AdvanceHour(hierarchy, territory, simulation.Nations, wars, 1);
            Check(battles.Count == 1 && battles[0].winner == "attacker",
                "AI armies march to the frontier and resolve a deterministic battle");
            Check(battles.Count == 1 && battles[0].territoryCaptured &&
                territory.GetTile(battles[0].capturedX, battles[0].capturedZ).ownerFactionId == "AI_001",
                "A victorious army captures a connected non-capital border tile");
            Check(wars.GetActiveWar("AI_001", "AI_002").warScore == 10,
                "Campaign battle result updates war score");

            var saved = armies.CreateSaveCopy();
            var restored = new PrototypeCampaignArmySystem();
            Check(restored.Restore(saved, hierarchy, territory) &&
                restored.Armies.Count == hierarchy.Factions.Count - 1,
                "AI army positions and orders survive save and restore");

            var supportHierarchy = new PrototypeFactionHierarchy();
            supportHierarchy.CreateStartingFactions(45);
            var supportIds = new List<string>();
            for (int i = 0; i < supportHierarchy.Factions.Count; i++)
                supportIds.Add(supportHierarchy.Factions[i].factionId);
            var supportTerritory = new PrototypeTerritoryWorld();
            Check(supportTerritory.Generate(width, height, 77392, supportIds, land, terrain) &&
                PrepareBorder(supportTerritory, "AI_001", "AI_002"),
                "Joint-attack test frontier generates");
            supportHierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            int score;
            var vassalTerms = new PrototypeVassalRecord {
                vassalId="AI_003", policy=PrototypeTributePolicy.Generous, discontent=0,
                powerRatio=10f, hasExistingOverlord=false, overlordPrestigeHigher=true,
                isAdjacent=true, sharesEnemy=false, warPressure=0f
            };
            Check(supportHierarchy.TryAcceptVassal("AI_001", "AI_003", vassalTerms,
                out score, out reason), "Grand Lord accepts a direct vassal for joint operations");
            var supportSimulation = new PrototypeAiNationSimulation();
            supportSimulation.Initialize(supportHierarchy);
            for (int i = 0; i < supportSimulation.Nations.Count; i++)
            {
                PrototypeAiNationState nation = supportSimulation.Nations[i];
                nation.spearmen = nation.factionId == "AI_001" ? 10 :
                    nation.factionId == "AI_002" ? 20 : nation.factionId == "AI_003" ? 100 : 10;
                nation.archers = 0; nation.cavalry = 0;
                nation.rams = nation.factionId == "AI_003" ? 30 : 0;
                nation.catapults = nation.factionId == "AI_003" ? 20 : 0;
            }
            var supportWars = new PrototypeWarSystem();
            Check(supportWars.DeclareWar(supportHierarchy, supportTerritory,
                "AI_001", "AI_002", 0, out reason), "Overlord can open a border war");
            var supportArmies = new PrototypeCampaignArmySystem();
            supportArmies.Initialize(supportHierarchy, supportTerritory);
            var supportBattles = supportArmies.AdvanceHour(supportHierarchy, supportTerritory,
                supportSimulation.Nations, supportWars, 1);
            PrototypeCampaignArmyState vassalArmy = supportArmies.FindArmy("AI_003");
            Check(supportBattles.Count == 1 && supportBattles[0].winner == "attacker" &&
                supportBattles[0].supportingVassals == 1 && vassalArmy.order == PrototypeCampaignArmyOrder.Support,
                "Vassal dispatch joins the overlord's campaign battle");
            Check(supportSimulation.Nations[2].spearmen < 100 &&
                supportSimulation.Nations[2].rams < 30 &&
                supportSimulation.Nations[2].catapults < 20,
                "Dispatched infantry and siege troops take proportional battle casualties");

            var playerHierarchy = new PrototypeFactionHierarchy();
            playerHierarchy.CreateStartingFactions(45);
            playerHierarchy.SetFactionProgress("PLAYER", 3, 1, 300, 2, 0);
            var playerTerms = new PrototypeVassalRecord {
                vassalId="AI_001", policy=PrototypeTributePolicy.Standard, discontent=0,
                powerRatio=10f, isAdjacent=true, overlordPrestigeHigher=true
            };
            int playerAcceptance;
            Check(playerHierarchy.TryAcceptVassal("PLAYER", "AI_001", playerTerms,
                out playerAcceptance, out reason), "Player Grand Lord can bind an AI sovereign as vassal");
            var playerAi = new PrototypeAiNationSimulation();
            playerAi.Initialize(playerHierarchy);
            playerAi.Nations[0].spearmen = 100;
            playerAi.Nations[0].archers = 20;
            playerAi.Nations[0].cavalry = 10;
            playerAi.Nations[0].rams = 20;
            playerAi.Nations[0].catapults = 10;
            var playerArmySystem = new PrototypeCampaignArmySystem();
            playerArmySystem.Initialize(playerHierarchy, supportTerritory);
            var playerWars = new PrototypeWarSystem();
            List<PrototypeVassalDispatchRecord> playerDispatches;
            PrototypeForce playerSupport = playerArmySystem.PrepareVassalStrike(
                playerHierarchy, playerAi.Nations, playerWars, "PLAYER", "AI_002",
                1, supportTerritory.seed, out playerDispatches);
            Check(playerDispatches.Count == 1 && playerSupport.spearman == 25 &&
                playerSupport.ram == 5 && playerSupport.catapult == 2,
                "Player vassal strike assembles policy-scaled infantry and siege support");
            playerArmySystem.ApplyVassalStrikeLosses(playerDispatches, playerAi.Nations, playerHierarchy, 0.5f);
            Check(playerAi.Nations[0].spearmen == 88 && playerAi.Nations[0].rams == 18 &&
                playerAi.Nations[0].catapults == 9,
                "Player vassal strike casualties return to the vassal's own army");
            playerHierarchy.Find("AI_001").vassalTerms.discontent = 75;
            PrototypeForce disloyalSupport = playerArmySystem.PrepareVassalStrike(
                playerHierarchy, playerAi.Nations, playerWars, "PLAYER", "AI_002",
                2, supportTerritory.seed, out playerDispatches);
            Check(playerDispatches.Count == 0 && disloyalSupport.Total == 0,
                "Disloyal vassals refuse a player joint-strike order");

            var collapseHierarchy = new PrototypeFactionHierarchy();
            collapseHierarchy.CreateStartingFactions(45);
            var collapseTerritory = new PrototypeTerritoryWorld();
            Check(collapseTerritory.Generate(width, height, 99173, ids, land, terrain),
                "Faction-collapse test world generates");
            PrototypeTerritoryTile targetCapital = FindCapital(collapseTerritory, "AI_001");
            PrototypeTerritoryTile winnerCapital = FindCapital(collapseTerritory, "AI_002");
            PrototypeTerritoryTile adjacentLand = null;
            if (targetCapital != null)
            {
                adjacentLand = collapseTerritory.GetTile(targetCapital.x - 1, targetCapital.z);
                if (adjacentLand == null || !adjacentLand.isLand || !string.IsNullOrEmpty(adjacentLand.ownerFactionId) ||
                    !string.IsNullOrEmpty(adjacentLand.familyHeirloomId) ||
                    !string.IsNullOrEmpty(adjacentLand.imperialHeirloomId))
                    adjacentLand = collapseTerritory.GetTile(targetCapital.x + 1, targetCapital.z);
                if (adjacentLand == null || !adjacentLand.isLand || !string.IsNullOrEmpty(adjacentLand.ownerFactionId))
                    adjacentLand = collapseTerritory.GetTile(targetCapital.x, targetCapital.z - 1);
                if (adjacentLand == null || !adjacentLand.isLand || !string.IsNullOrEmpty(adjacentLand.ownerFactionId))
                    adjacentLand = collapseTerritory.GetTile(targetCapital.x, targetCapital.z + 1);
            }
            bool setup = targetCapital != null && winnerCapital != null && adjacentLand != null &&
                adjacentLand.isLand && string.IsNullOrEmpty(adjacentLand.ownerFactionId);
            if (setup)
            {
                for (int i = 0; i < collapseTerritory.tiles.Count; i++)
                {
                    PrototypeTerritoryTile tile = collapseTerritory.tiles[i];
                    if (tile == null) continue;
                    if (tile.ownerFactionId == "AI_001" && tile != targetCapital ||
                        tile.ownerFactionId == "AI_002")
                    {
                        tile.ownerFactionId = string.Empty;
                        tile.isCapital = false;
                        tile.settlementId = string.Empty;
                        tile.garrisonSpearmen = 0; tile.garrisonArchers = 0;
                        tile.wallLevel = 0; tile.buildingLevel = 0; tile.loyalty = 100;
                        tile.heirloomOwnerFactionId = string.Empty;
                        tile.imperialHeirloomOwnerFactionId = string.Empty;
                    }
                }
                adjacentLand.ownerFactionId = "AI_002";
                adjacentLand.isCapital = true;
                adjacentLand.settlementId = "CAPITAL_AI_002";
                adjacentLand.garrisonSpearmen = 12; adjacentLand.garrisonArchers = 6;
                adjacentLand.wallLevel = 2; adjacentLand.buildingLevel = 2; adjacentLand.loyalty = 100;
            }
            var collapseWar = new PrototypeWarSystem();
            string collapseWarReason;
            bool collapseWarDeclared = setup && collapseWar.DeclareWar(
                collapseHierarchy, collapseTerritory, "AI_002", "AI_001", 5, out collapseWarReason);
            bool eliminatedByCapture = false;
            bool capitalCaptured = false;
            if (setup)
                capitalCaptured = collapseTerritory.TryCaptureCapital(
                    "AI_001", "AI_002", targetCapital.x, targetCapital.z, out eliminatedByCapture);
            Check(capitalCaptured && eliminatedByCapture &&
                collapseTerritory.IsFactionEliminated("AI_001") &&
                collapseTerritory.CountOwnedTiles("AI_001") == 0,
                "Capturing the last capital eliminates the sovereign without deleting its identity");
            Check(collapseHierarchy.MarkEliminated("AI_001") &&
                collapseHierarchy.Find("AI_001").isEliminated,
                "Political roster records the defeated faction");
            collapseWar.ConcludeWarsForEliminatedFaction("AI_001", 6);
            Check(collapseWarDeclared && collapseWar.GetActiveWar("AI_002", "AI_001") == null &&
                collapseWar.Wars[0].outcome == PrototypeWarOutcome.AttackerVictory,
                "Faction collapse automatically ends its active wars");

            var siegeHierarchy = new PrototypeFactionHierarchy();
            siegeHierarchy.CreateStartingFactions(45);
            var siegeTerritory = new PrototypeTerritoryWorld();
            Check(siegeTerritory.Generate(width, height, 99174, ids, land, terrain) &&
                PrepareCapitalFrontier(siegeTerritory, "AI_001", "AI_002"),
                "Capital siege frontier is prepared with adjacent sovereign capitals");
            var siegeSimulation = new PrototypeAiNationSimulation();
            siegeSimulation.Initialize(siegeHierarchy);
            for (int i = 0; i < siegeSimulation.Nations.Count; i++)
            {
                siegeSimulation.Nations[i].spearmen =
                    siegeSimulation.Nations[i].factionId == "AI_001" ? 200 : 1;
                siegeSimulation.Nations[i].archers = 0;
                siegeSimulation.Nations[i].cavalry = 0;
            }
            var siegeWars = new PrototypeWarSystem();
            Check(siegeWars.DeclareWar(siegeHierarchy, siegeTerritory,
                "AI_001", "AI_002", 0, out reason), "AI can declare a capital-frontier war");
            var siegeArmies = new PrototypeCampaignArmySystem();
            siegeArmies.Initialize(siegeHierarchy, siegeTerritory);
            int siegeCaptures = 0;
            for (int turn = 1; turn <= 100 && !siegeTerritory.IsFactionEliminated("AI_002"); turn++)
            {
                List<PrototypeCampaignBattleResult> siegeBattles = siegeArmies.AdvanceHour(
                    siegeHierarchy, siegeTerritory, siegeSimulation.Nations, siegeWars, turn);
                for (int battle = 0; battle < siegeBattles.Count; battle++)
                    if (siegeBattles[battle].territoryCaptured) siegeCaptures++;
            }
            Check(siegeCaptures >= 4 && siegeTerritory.IsFactionEliminated("AI_002") &&
                siegeHierarchy.Find("AI_002").isEliminated &&
                siegeArmies.FindArmy("AI_002") == null &&
                siegeWars.GetActiveWar("AI_001", "AI_002") == null,
                "AI siege warfare must break garrisons, reduce capital loyalty, and conquer the entire realm");

            var playerDefenseHierarchy = new PrototypeFactionHierarchy();
            playerDefenseHierarchy.CreateStartingFactions(45);
            var playerDefenseTerritory = new PrototypeTerritoryWorld();
            Check(playerDefenseTerritory.Generate(width, height, 99175, ids, land, terrain) &&
                PrepareCapitalFrontier(playerDefenseTerritory, "AI_001", "PLAYER"),
                "AI invasion frontier is prepared against the player's capital");
            var playerDefenseAi = new PrototypeAiNationSimulation();
            playerDefenseAi.Initialize(playerDefenseHierarchy);
            playerDefenseAi.Nations[0].spearmen = 200;
            playerDefenseAi.Nations[0].archers = 0;
            playerDefenseAi.Nations[0].cavalry = 0;
            var playerDefenseWars = new PrototypeWarSystem();
            Check(playerDefenseWars.DeclareWar(playerDefenseHierarchy, playerDefenseTerritory,
                "AI_001", "PLAYER", 0, out reason), "AI can declare a border war against the player");
            var playerDefenseArmies = new PrototypeCampaignArmySystem();
            playerDefenseArmies.Initialize(playerDefenseHierarchy, playerDefenseTerritory);
            PrototypeTerritoryTile playerDefenseCapital = FindCapital(playerDefenseTerritory, "PLAYER");
            var weakPlayerForce = new PrototypeForce { spearman=1 };
            var playerDefenseBattles = playerDefenseArmies.AdvancePlayerDefenseHour(
                playerDefenseHierarchy, playerDefenseTerritory, playerDefenseAi.Nations,
                playerDefenseWars, 1, weakPlayerForce,
                playerDefenseCapital.x, playerDefenseCapital.z);
            Check(playerDefenseBattles.Count == 1 &&
                playerDefenseBattles[0].playerArmyEngaged &&
                !playerDefenseBattles[0].territoryCaptured &&
                playerDefenseCapital.loyalty < 100 &&
                playerDefenseCapital.garrisonSpearmen == 0 &&
                !playerDefenseTerritory.IsFactionEliminated("PLAYER"),
                "A nearby field army and local garrison fight together while the capital's loyalty falls");

            if (playerDefenseBattles.Count > 0)
                weakPlayerForce.ApplyLoss(playerDefenseBattles[0].defenderLoss);
            int localGarrisonBattles = 0;
            for (int turn = 2; turn <= 100 && !playerDefenseTerritory.IsFactionEliminated("PLAYER"); turn++)
            {
                List<PrototypeCampaignBattleResult> siege = playerDefenseArmies.AdvancePlayerDefenseHour(
                    playerDefenseHierarchy, playerDefenseTerritory, playerDefenseAi.Nations,
                    playerDefenseWars, turn, weakPlayerForce,
                    playerDefenseCapital.x, playerDefenseCapital.z);
                for (int battle = 0; battle < siege.Count; battle++)
                {
                    if (!siege[battle].playerArmyEngaged) localGarrisonBattles++;
                    else weakPlayerForce.ApplyLoss(siege[battle].defenderLoss);
                }
            }
            Check(localGarrisonBattles > 0 &&
                playerDefenseTerritory.IsFactionEliminated("PLAYER") &&
                playerDefenseHierarchy.Find("PLAYER").isEliminated &&
                playerDefenseWars.GetActiveWar("AI_001", "PLAYER") == null,
                "AI armies can reduce local settlement garrisons and eventually eliminate a realm without teleporting the field army");
            var collapseRestore = new PrototypeTerritoryWorld();
            Check(collapseRestore.Restore(collapseTerritory.width, collapseTerritory.height,
                collapseTerritory.seed, collapseTerritory.turn, collapseTerritory.factionIds,
                collapseTerritory.CreateSaveCopy(), collapseTerritory.CreateEliminatedFactionSaveCopy()) &&
                collapseRestore.IsFactionEliminated("AI_001"),
                "Elimination state survives territory save and restore");
            var hierarchyRestore = new PrototypeFactionHierarchy();
            Check(hierarchyRestore.Restore(collapseHierarchy.CreateSaveCopy()) &&
                hierarchyRestore.Find("AI_001").isEliminated,
                "Elimination state survives political save and restore");
        }

        private static bool PrepareCapitalFrontier(PrototypeTerritoryWorld world,
            string attacker, string defender)
        {
            PrototypeTerritoryTile defenderCapital = FindCapital(world, defender);
            PrototypeTerritoryTile attackerCapital = FindCapital(world, attacker);
            if (defenderCapital == null || attackerCapital == null) return false;
            PrototypeTerritoryTile[] candidates = {
                world.GetTile(defenderCapital.x - 1, defenderCapital.z),
                world.GetTile(defenderCapital.x + 1, defenderCapital.z),
                world.GetTile(defenderCapital.x, defenderCapital.z - 1),
                world.GetTile(defenderCapital.x, defenderCapital.z + 1)
            };
            PrototypeTerritoryTile adjacent = null;
            for (int i = 0; i < candidates.Length; i++)
                if (candidates[i] != null && candidates[i].isLand &&
                    string.IsNullOrEmpty(candidates[i].ownerFactionId) &&
                    string.IsNullOrEmpty(candidates[i].familyHeirloomId) &&
                    string.IsNullOrEmpty(candidates[i].imperialHeirloomId))
                { adjacent = candidates[i]; break; }
            if (adjacent == null) return false;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile.ownerFactionId != attacker) continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
                tile.settlementId = string.Empty;
                tile.garrisonSpearmen = 0; tile.garrisonArchers = 0;
                tile.wallLevel = 0; tile.buildingLevel = 0; tile.loyalty = 100;
                tile.heirloomOwnerFactionId = string.Empty;
                tile.imperialHeirloomOwnerFactionId = string.Empty;
            }
            adjacent.ownerFactionId = attacker;
            adjacent.isCapital = true;
            adjacent.settlementId = "CAPITAL_" + attacker;
            adjacent.garrisonSpearmen = 12; adjacent.garrisonArchers = 6;
            adjacent.wallLevel = 2; adjacent.buildingLevel = 2; adjacent.loyalty = 100;
            return true;
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld world, string factionId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) return world.tiles[i];
            return null;
        }

        private static bool PrepareBorder(PrototypeTerritoryWorld world, string attacker, string defender)
        {
            int ax = -1, az = -1;
            for (int z = 1; z < world.height - 2 && ax < 0; z++)
            for (int x = 1; x < world.width - 3 && ax < 0; x++)
            {
                PrototypeTerritoryTile anchor = world.GetTile(x, z);
                if (anchor == null || !anchor.isCapital || anchor.ownerFactionId != attacker) continue;
                bool clear = true;
                for (int dz = 0; dz <= 1; dz++)
                for (int dx = 0; dx <= 2; dx++)
                {
                    PrototypeTerritoryTile t = world.GetTile(x + dx, z + dz);
                    if (t == null || !t.isLand ||
                        (!string.IsNullOrEmpty(t.ownerFactionId) && t.ownerFactionId != attacker) ||
                        !string.IsNullOrEmpty(t.familyHeirloomId) ||
                        !string.IsNullOrEmpty(t.imperialHeirloomId)) clear = false;
                }
                if (clear) { ax = x; az = z; }
            }
            if (ax < 0) return false;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile t = world.tiles[i];
                if (t.ownerFactionId == defender && t.isCapital)
                {
                    t.ownerFactionId = string.Empty; t.isCapital = false;
                    t.settlementId = string.Empty; break;
                }
            }
            PrototypeTerritoryTile newCapital = world.GetTile(ax + 1, az);
            newCapital.ownerFactionId = defender;
            newCapital.isCapital = true;
            newCapital.settlementId = "CAPITAL_" + defender;
            PrototypeTerritoryTile attackerBorder = world.GetTile(ax, az + 1);
            attackerBorder.ownerFactionId = attacker;
            PrototypeTerritoryTile defenderBorder = world.GetTile(ax + 1, az + 1);
            defenderBorder.ownerFactionId = defender;
            return true;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA CAMPAIGN ARMY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA CAMPAIGN ARMY CHECK PASSED: " + label);
        }
    }
}
