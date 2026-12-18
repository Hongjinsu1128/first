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
                territory.CountOwnedTiles("PLAYER") >= 4,
                "A new campaign creates the configured sovereign roster and the player's four-tile core");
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
                treasury.wood == 490 && treasury.food == 1995 && treasury.gold == 495,
                "The new campaign can expand through the canonical player frontier command");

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
                "The same new campaign can recruit its first field-army reinforcement");

            territory.turn++;
            List<PrototypeAiTurnResult> aiResults = ai.AdvanceHour(
                territory, hierarchy, territory.turn, territory.seed,
                wars, playerForce.Total, diplomacy);
            Check(aiResults != null && aiResults.Count > 0 && territory.turn == 1,
                "The campaign advances an hourly AI decision after player frontier and recruitment orders");

            var save = new PrototypeWorldSaveData
            {
                saveVersion = 5,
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
            bool factionsRestored = loaded != null && restoredHierarchy.Restore(loaded.factions);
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
            bool armiesRestored = territoryRestored && restoredArmies.Restore(
                loaded.campaignArmies, restoredHierarchy, restoredTerritory);
            Debug.Log("ELDORIA CAMPAIGN FLOW DIAGNOSTIC: loaded=" + (loaded != null) +
                ", factions=" + factionsRestored + ", territory=" + territoryRestored +
                ", ai=" + aiRestored + ", wars=" + warsRestored +
                ", diplomacy=" + diplomacyRestored + ", armies=" + armiesRestored +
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
            Check(factionsRestored && territoryRestored && aiRestored &&
                warsRestored && diplomacyRestored && armiesRestored &&
                restoredTerritory.turn == territory.turn &&
                restoredTerritory.CountOwnedTiles("PLAYER") == territory.CountOwnedTiles("PLAYER") &&
                restoredAi.Nations.Count == ai.Nations.Count &&
                restoredArmies.Armies.Count == armies.Armies.Count &&
                loaded.campaignEndgame != null &&
                loaded.campaignEndgame.outcome == PrototypeCampaignOutcome.InProgress &&
                loaded.wood == treasury.wood && loaded.stone == treasury.stone &&
                loaded.iron == treasury.iron && loaded.food == treasury.food &&
                loaded.gold == treasury.gold &&
                Mathf.Abs(loaded.fractionalFoodUpkeep - 0.25f) < 0.001f &&
                loaded.hasArmyState && loaded.armyPosition == new Vector3(12.5f, 0.16f, 18.5f) &&
                loaded.playerSpearman == playerForce.spearman &&
                loaded.playerArcher == playerForce.archer &&
                loaded.playerCavalry == playerForce.cavalry &&
                loaded.playerRam == playerForce.ram &&
                loaded.playerCatapult == playerForce.catapult,
                "Serialized campaign state restores treasury, field army, holdings, AI, politics, and endgame");
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA CAMPAIGN FLOW CHECK: PASS — " + label);
            else Debug.LogError("ELDORIA CAMPAIGN FLOW CHECK FAILED: " + label);
        }
    }
}
#endif
