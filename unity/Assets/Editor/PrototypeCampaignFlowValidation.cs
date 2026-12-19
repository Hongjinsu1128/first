#if UNITY_EDITOR
using System.Collections.Generic;
using Eldoria;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    /// <summary>
    /// Exercises the campaign's first playable loop as one connected domain flow:
    /// new realm setup, player orders, an AI hour, and serialized campaign restoration.
    /// Disk I/O and generated-scene rendering remain covered by Unity play-mode checks.
    /// </summary>
    public static class PrototypeCampaignFlowValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Flow Checks")]
        public static void Run()
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var factionIds = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++)
                factionIds.Add(hierarchy.Factions[i].factionId);

            const int width = 64;
            const int height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            bool generated = territory.Generate(width, height, 73191, factionIds, land, terrain);
            Check(generated && hierarchy.Factions.Count == 45 &&
                territory.CountOwnedTiles("PLAYER") == 1,
                "A new campaign creates the configured sovereign roster and the player's single-capital starting realm");
            if (!generated)
            {
                Debug.LogError("ELDORIA CAMPAIGN FLOW: setup failed; remaining integration checks skipped.");
                return;
            }

            var ai = new PrototypeAiNationSimulation();
            ai.Initialize(hierarchy);
            var wars = new PrototypeWarSystem();
            var diplomacy = new PrototypeDiplomacySystem();
            var armies = new PrototypeCampaignArmySystem();
            armies.Initialize(hierarchy, territory);
            var treasury = new PrototypeResourceBundle
            {
                wood = 500, stone = 500, iron = 500, food = 2000, gold = 500
            };
            var playerForce = new PrototypeForce
            {
                spearman = 20, archer = 10, cavalry = 4, ram = 1, catapult = 1
            };

            var claim = new PrototypeCampaignCommand
            {
                actorFactionId = "PLAYER",
                type = PrototypeCampaignCommandType.ClaimAdjacent
            };
            PrototypeTerritoryTile claimedTile;
            PrototypeTerritoryTile upgradedTile;
            string reason;
            bool claimed = PrototypeCampaignCommandExecutor.TryExecute(
                claim, treasury, playerForce, territory, territory.turn,
                out claimedTile, out upgradedTile, out reason);
            Check(claimed && claimedTile != null && claimedTile.ownerFactionId == "PLAYER" &&
                treasury.wood == 500 - balance.frontierClaimWood &&
                treasury.food == 2000 - balance.frontierClaimFood &&
                treasury.gold == 500 - balance.frontierClaimGold,
                "The new campaign can expand through the canonical player frontier command");

            PrototypeTerritoryTile playerCapital = null;
            for (int tileIndex = 0; tileIndex < territory.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile candidate = territory.tiles[tileIndex];
                if (candidate != null && candidate.ownerFactionId == "PLAYER" &&
                    candidate.isCapital && !string.IsNullOrEmpty(candidate.settlementId))
                { playerCapital = candidate; break; }
            }
            var barracks = new PrototypeCampaignCommand {
                actorFactionId = "PLAYER",
                type = PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                facilityType = 6,
                settlementX = playerCapital == null ? -1 : playerCapital.x,
                settlementZ = playerCapital == null ? -1 : playerCapital.z,
                constructionWorkHours = PrototypeCampaignFacilityRules.ConstructionWorkHours
            };
            bool barracksQueued = playerCapital != null &&
                PrototypeCampaignCommandExecutor.TryExecute(barracks, treasury, null,
                    territory, territory.turn, out claimedTile, out reason);
            int barracksCompleted = barracksQueued
                ? territory.AdvanceSettlementConstruction(PrototypeCampaignFacilityRules.GetConstructionWorkHours(1)) : 0;
            Check(barracksQueued && barracksCompleted == 1 && playerCapital.barracksLevel == 1,
                "The new campaign completes its first barracks before recruiting infantry");

            var recruit = new PrototypeCampaignCommand
            {
                actorFactionId = "PLAYER",
                type = PrototypeCampaignCommandType.Recruit,
                unitType = "spearmen"
            };
            bool recruited = PrototypeCampaignCommandExecutor.TryExecute(
                recruit, treasury, playerForce, territory, territory.turn,
                out claimedTile, out upgradedTile, out reason);
            Check(recruited && playerForce.spearman > 20,
                "LEGACY COMPATIBILITY: the old player field-army recruitment path remains exercised until village recruitment is connected");

            territory.turn++;
            List<PrototypeAiTurnResult> aiResults = ai.AdvanceHour(
                territory, hierarchy, territory.turn, territory.seed,
                wars, playerForce.Total, diplomacy);
            Check(aiResults != null && aiResults.Count > 0 && territory.turn == 1,
                "The campaign advances an hourly AI decision after player frontier and recruitment orders");
            // Match the production campaign loop's post-politics army reconciliation
            // before taking a save snapshot.
            armies.ReconcilePoliticalOrders(hierarchy, wars, territory.turn);
            armies.ReconcilePositions(territory, hierarchy);

            var campaignMarches = new PrototypeVillageMarchSystem();
            PrototypeTerritoryTile aiCapital = null;
            for (int tileIndex = 0; tileIndex < territory.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile candidate = territory.tiles[tileIndex];
                if (candidate != null && candidate.ownerFactionId == "AI_001" &&
                    candidate.isCapital && !string.IsNullOrEmpty(candidate.settlementId))
                { aiCapital = candidate; break; }
            }
            string marchOrderId = string.Empty;
            string marchReason = string.Empty;
            bool marchDispatched = playerCapital != null && aiCapital != null &&
                campaignMarches.TryDispatch(territory, "PLAYER",
                    playerCapital.x, playerCapital.z, aiCapital.x, aiCapital.z,
                    PrototypeVillageMarchCommand.Raid, new PrototypeForce { spearman = 2 },
                    1, territory.turn, out marchOrderId, out marchReason);
            Check(marchDispatched && campaignMarches.Orders.Count == 1,
                "The live campaign flow can create an in-flight village march before saving");

            List<string> hierarchyIssues = hierarchy.GetIntegrityIssues();
            if (hierarchyIssues.Count > 0)
            {
                for (int issueIndex = 0; issueIndex < hierarchyIssues.Count; issueIndex++)
                    Debug.LogError("ELDORIA CAMPAIGN FLOW HIERARCHY ISSUE: " + hierarchyIssues[issueIndex]);
            }
            Check(hierarchyIssues.Count == 0,
                "AI hour leaves canonical ruler progress synchronized before campaign save");

            var directHierarchyProbe = new PrototypeFactionHierarchy();
            bool directHierarchyRestored = directHierarchyProbe.Restore(hierarchy.CreateSaveCopy());
            if (!directHierarchyRestored)
                Debug.LogError("ELDORIA CAMPAIGN FLOW DIRECT RESTORE FAILURE: " +
                    (directHierarchyProbe.LastRestoreFailureReason ?? "No hierarchy failure detail was reported."));
            Check(directHierarchyRestored,
                "The live hierarchy snapshot restores before JSON serialization");

            var save = new PrototypeWorldSaveData
            {
                saveVersion = 7,
                fractionalProduction = new float[5],
                fractionalFoodUpkeep = 0.25f,
                wood = treasury.wood,
                stone = treasury.stone,
                iron = treasury.iron,
                food = treasury.food,
                gold = treasury.gold,
                hasArmyState = true,
                armyPosition = new Vector3(12.5f, 0.16f, 18.5f),
                playerSpearman = playerForce.spearman,
                playerArcher = playerForce.archer,
                playerCavalry = playerForce.cavalry,
                playerRam = playerForce.ram,
                playerCatapult = playerForce.catapult,
                factions = hierarchy.CreateSaveCopy(),
                aiNations = ai.CreateSaveCopy(),
                territoryWidth = territory.width,
                territoryHeight = territory.height,
                territorySeed = territory.seed,
                territoryTurn = territory.turn,
                territoryFactionIds = new List<string>(territory.factionIds),
                territoryEliminatedFactionIds = territory.CreateEliminatedFactionSaveCopy(),
                territoryTiles = territory.CreateSaveCopy(),
                wars = wars.CreateSaveCopy(),
                diplomacy = diplomacy.CreateSaveCopy(),
                campaignArmies = armies.CreateSaveCopy(),
                villageMarchOrders = campaignMarches.CreateSaveCopy(),
                campaignEndgame = new PrototypeCampaignEndgameState()
            };
            string json = JsonUtility.ToJson(save);
            PrototypeWorldSaveData loaded = JsonUtility.FromJson<PrototypeWorldSaveData>(json);

            var restoredHierarchy = new PrototypeFactionHierarchy();
            var restoredTerritory = new PrototypeTerritoryWorld();
            var restoredAi = new PrototypeAiNationSimulation();
            var restoredWars = new PrototypeWarSystem();
            var restoredDiplomacy = new PrototypeDiplomacySystem();
            var restoredArmies = new PrototypeCampaignArmySystem();
            var restoredMarches = new PrototypeVillageMarchSystem();
            bool factionsRestored = loaded != null && restoredHierarchy.Restore(loaded.factions);
            if (loaded != null && !factionsRestored)
                Debug.LogError("ELDORIA CAMPAIGN FLOW RESTORE FAILURE: " +
                    (restoredHierarchy.LastRestoreFailureReason ?? "No hierarchy failure detail was reported."));
            int independentFactionVassalTermCount = 0;
            if (factionsRestored)
            {
                for (int factionIndex = 0; factionIndex < restoredHierarchy.Factions.Count; factionIndex++)
                {
                    PrototypeFaction faction = restoredHierarchy.Factions[factionIndex];
                    if (faction != null && string.IsNullOrEmpty(faction.overlordId) &&
                        faction.vassalTerms != null) independentFactionVassalTermCount++;
                }
            }
            Check(factionsRestored && independentFactionVassalTermCount == 0,
                "JSON null-vassal placeholders normalize to null for independent factions");
            bool territoryRestored = factionsRestored && restoredTerritory.Restore(
                loaded.territoryWidth, loaded.territoryHeight, loaded.territorySeed,
                loaded.territoryTurn, loaded.territoryFactionIds, loaded.territoryTiles,
                loaded.territoryEliminatedFactionIds);
            bool aiRestored = territoryRestored && restoredAi.Restore(
                loaded.aiNations, restoredHierarchy);
            bool warsRestored = factionsRestored && restoredWars.Restore(
                loaded.wars, restoredHierarchy);
            bool diplomacyRestored = factionsRestored && restoredDiplomacy.Restore(
                loaded.diplomacy, restoredHierarchy);
            bool marchesRestored = territoryRestored && restoredMarches.Restore(
                loaded.villageMarchOrders, restoredTerritory);
            bool armiesRestored = territoryRestored && restoredArmies.Restore(
                loaded.campaignArmies, restoredHierarchy, restoredTerritory);
            Debug.Log("ELDORIA CAMPAIGN FLOW DIAGNOSTIC: loaded=" + (loaded != null) +
                ", factions=" + factionsRestored + ", territory=" + territoryRestored +
                ", ai=" + aiRestored + ", wars=" + warsRestored +
                ", diplomacy=" + diplomacyRestored + ", armies=" + armiesRestored +
                ", marches=" + marchesRestored +
                ", turn=" + (loaded != null ? loaded.territoryTurn : -1) +
                ", playerTiles=" + (loaded != null && restoredTerritory.width > 0
                    ? restoredTerritory.CountOwnedTiles("PLAYER") : -1) +
                ", aiCount=" + restoredAi.Nations.Count + "/" + ai.Nations.Count +
                ", armyCount=" + restoredArmies.Armies.Count + "/" + armies.Armies.Count +
                ", treasury=" + (loaded != null ? loaded.wood + "/" + loaded.stone + "/" +
                    loaded.iron + "/" + loaded.food + "/" + loaded.gold : "null") +
                ", expectedTreasury=" + treasury.wood + "/" + treasury.stone + "/" +
                    treasury.iron + "/" + treasury.food + "/" + treasury.gold +
                ", upkeep=" + (loaded != null ? loaded.fractionalFoodUpkeep : -1f) +
                ", armyState=" + (loaded != null && loaded.hasArmyState) +
                ", armyPosition=" + (loaded != null ? loaded.armyPosition.ToString() : "null") +
                ", roster=" + (loaded != null ? loaded.playerSpearman + "/" +
                    loaded.playerArcher + "/" + loaded.playerCavalry + "/" +
                    loaded.playerRam + "/" + loaded.playerCatapult : "null"));
            Check(factionsRestored, "Campaign JSON restores the sovereign hierarchy");
            Check(territoryRestored, "Campaign JSON restores the complete connected territory map");
            Check(aiRestored, "Campaign JSON restores every AI economy and strategic state");
            Check(warsRestored && diplomacyRestored, "Campaign JSON restores war and diplomatic ledgers");
            Check(armiesRestored, "Campaign JSON restores legacy army compatibility data");
            Check(marchesRestored && restoredMarches.Orders.Count == campaignMarches.Orders.Count &&
                restoredMarches.Find(marchOrderId) != null &&
                restoredMarches.Find(marchOrderId).status == PrototypeVillageMarchStatus.Outbound,
                "Campaign JSON restores the active village march order and its in-flight status");
            Check(loaded != null && restoredTerritory.turn == territory.turn &&
                restoredTerritory.CountOwnedTiles("PLAYER") == territory.CountOwnedTiles("PLAYER"),
                "Campaign JSON preserves turn and player territorial holdings");
            Check(loaded != null && restoredAi.Nations.Count == ai.Nations.Count &&
                restoredArmies.Armies.Count == armies.Armies.Count,
                "Campaign JSON preserves AI and campaign-army roster sizes");
            Check(loaded != null && loaded.campaignEndgame != null &&
                loaded.campaignEndgame.outcome == PrototypeCampaignOutcome.InProgress,
                "Campaign JSON preserves the active endgame state");
            Check(loaded != null && loaded.wood == treasury.wood && loaded.stone == treasury.stone &&
                loaded.iron == treasury.iron && loaded.food == treasury.food &&
                loaded.gold == treasury.gold &&
                Mathf.Abs(loaded.fractionalFoodUpkeep - 0.25f) < 0.001f,
                "Campaign JSON preserves resource stocks and fractional economy carry");
            Check(loaded != null && loaded.hasArmyState &&
                loaded.armyPosition == new Vector3(12.5f, 0.16f, 18.5f) &&
                loaded.playerSpearman == playerForce.spearman &&
                loaded.playerArcher == playerForce.archer &&
                loaded.playerCavalry == playerForce.cavalry &&
                loaded.playerRam == playerForce.ram &&
                loaded.playerCatapult == playerForce.catapult,
                "LEGACY COMPATIBILITY: campaign JSON still preserves the old player field-army deployment during migration");
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA CAMPAIGN FLOW CHECK: PASS — " + label);
            else Debug.LogError("ELDORIA CAMPAIGN FLOW CHECK FAILED: " + label);
        }
    }
}
#endif
