using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeCampaignEndgameValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Endgame Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            hierarchy.SetFactionProgress("PLAYER", 8, 2, 1200, 5, 2);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 66319, ids, land, terrain),
                "Endgame test continent generates");

            for (int i = 1; i < ids.Count; i++)
            {
                PrototypeTerritoryTile capital = FindCapital(territory, ids[i]);
                if (capital != null)
                {
                    capital.ownerFactionId = string.Empty;
                    capital.isCapital = false;
                    capital.settlementId = string.Empty;
                }
                territory.eliminatedFactionIds.Add(ids[i]);
                hierarchy.MarkEliminated(ids[i]);
            }

            Check(PlaceSettlement(territory, "PLAYER", 0) &&
                PlaceSettlement(territory, "PLAYER", 1) &&
                PlaceSettlement(territory, "PLAYER", 2) &&
                PlaceSettlement(territory, "PLAYER", 3),
                "Player coalition can establish settlements in all four climate bands");
            var armies = new PrototypeCampaignArmySystem();
            armies.Initialize(hierarchy, territory);
            var victoryState = new PrototypeCampaignEndgameState();
            bool victory = PrototypeCampaignEndgameRules.Evaluate(
                territory, hierarchy, armies, victoryState, 240);
            Check(victory && victoryState.outcome == PrototypeCampaignOutcome.Victory &&
                victoryState.endTurn == 240,
                "King with all climate zones and no hostile realm achieves continental hegemony");
            string victoryJson = UnityEngine.JsonUtility.ToJson(victoryState);
            PrototypeCampaignEndgameState restoredVictory =
                UnityEngine.JsonUtility.FromJson<PrototypeCampaignEndgameState>(victoryJson);
            Check(restoredVictory != null &&
                restoredVictory.outcome == PrototypeCampaignOutcome.Victory &&
                restoredVictory.endTurn == 240 &&
                restoredVictory.lastEvaluatedTurn == 240 &&
                restoredVictory.elapsedTurns == 240 &&
                !PrototypeCampaignEndgameRules.Evaluate(
                    territory, hierarchy, armies, restoredVictory, 241) &&
                restoredVictory.endTurn == 240,
                "Terminal victory survives serialization and cannot be re-triggered or overwritten by later ticks");

            var survivingArmyHierarchy = new PrototypeFactionHierarchy();
            survivingArmyHierarchy.CreateStartingFactions(45);
            survivingArmyHierarchy.SetFactionProgress("PLAYER", 8, 2, 1200, 5, 2);
            var survivingArmyTerritory = new PrototypeTerritoryWorld();
            Check(survivingArmyTerritory.Generate(width, height, 66322, ids, land, terrain),
                "Surviving-hostile-army endgame test world generates");
            var survivingArmies = new PrototypeCampaignArmySystem();
            survivingArmies.Initialize(survivingArmyHierarchy, survivingArmyTerritory);
            for (int i = 0; i < survivingArmyTerritory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = survivingArmyTerritory.tiles[i];
                if (tile == null || tile.ownerFactionId == "PLAYER") continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
                tile.settlementId = string.Empty;
            }
            Check(PlaceSettlement(survivingArmyTerritory, "PLAYER", 0) &&
                PlaceSettlement(survivingArmyTerritory, "PLAYER", 1) &&
                PlaceSettlement(survivingArmyTerritory, "PLAYER", 2) &&
                PlaceSettlement(survivingArmyTerritory, "PLAYER", 3),
                "Player meets all territorial climate requirements in surviving-army test");
            PrototypeCampaignArmyState survivingArmy = survivingArmies.FindArmy(ids[1]);
            if (survivingArmy != null) survivingArmy.order = PrototypeCampaignArmyOrder.Regroup;
            var survivingArmyOutcome = new PrototypeCampaignEndgameState();
            Check(survivingArmy != null &&
                !PrototypeCampaignEndgameRules.Evaluate(survivingArmyTerritory,
                    survivingArmyHierarchy, survivingArmies, survivingArmyOutcome, 241) &&
                survivingArmyOutcome.outcome == PrototypeCampaignOutcome.InProgress,
                "LEGACY COMPATIBILITY: a landless hostile sovereign with a surviving field-army record still blocks victory until army migration removes this authority");

            var incomplete = new PrototypeCampaignEndgameState();
            var incompleteHierarchy = new PrototypeFactionHierarchy();
            incompleteHierarchy.CreateStartingFactions(45);
            incompleteHierarchy.SetFactionProgress("PLAYER", 8, 2, 1200, 5, 2);
            var incompleteTerritory = new PrototypeTerritoryWorld();
            Check(incompleteTerritory.Generate(width, height, 66320, ids, land, terrain),
                "Incomplete-hegemony test world generates");
            Check(!PrototypeCampaignEndgameRules.Evaluate(incompleteTerritory,
                incompleteHierarchy, new PrototypeCampaignArmySystem(), incomplete, 100) &&
                incomplete.outcome == PrototypeCampaignOutcome.InProgress,
                "Kingdom cannot win while hostile sovereigns retain land");

            var defeatHierarchy = new PrototypeFactionHierarchy();
            defeatHierarchy.CreateStartingFactions(45);
            var defeatTerritory = new PrototypeTerritoryWorld();
            Check(defeatTerritory.Generate(width, height, 66321, ids, land, terrain),
                "Defeat test world generates");
            for (int i = 0; i < defeatTerritory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = defeatTerritory.tiles[i];
                if (tile == null || tile.ownerFactionId != "PLAYER") continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
                tile.settlementId = string.Empty;
                tile.familyHeirloomId = string.Empty;
                tile.imperialHeirloomId = string.Empty;
                tile.heirloomOwnerFactionId = string.Empty;
                tile.imperialHeirloomOwnerFactionId = string.Empty;
                tile.garrisonSpearmen = tile.garrisonArchers = 0;
            }
            Check(defeatTerritory.MarkFactionEliminated("PLAYER") &&
                defeatHierarchy.MarkEliminated("PLAYER"),
                "Player's complete territorial and political elimination is recorded");
            var defeatState = new PrototypeCampaignEndgameState();
            bool defeat = PrototypeCampaignEndgameRules.Evaluate(
                defeatTerritory, defeatHierarchy, new PrototypeCampaignArmySystem(), defeatState, 101);
            Check(defeat && defeatState.outcome == PrototypeCampaignOutcome.Defeat,
                "Loss of the player's final holding ends the campaign in defeat");
            string defeatJson = UnityEngine.JsonUtility.ToJson(defeatState);
            PrototypeCampaignEndgameState restoredDefeat =
                UnityEngine.JsonUtility.FromJson<PrototypeCampaignEndgameState>(defeatJson);
            Check(restoredDefeat != null &&
                restoredDefeat.outcome == PrototypeCampaignOutcome.Defeat &&
                restoredDefeat.endTurn == 101 &&
                !PrototypeCampaignEndgameRules.Evaluate(
                    defeatTerritory, defeatHierarchy, new PrototypeCampaignArmySystem(),
                    restoredDefeat, 102) && restoredDefeat.endTurn == 101,
                "Terminal defeat survives serialization and remains a paused, immutable campaign outcome");
            var restoredDefeatHierarchy = new PrototypeFactionHierarchy();
            bool defeatHierarchyRestored = restoredDefeatHierarchy.Restore(
                defeatHierarchy.CreateSaveCopy());
            Check(defeatHierarchyRestored &&
                restoredDefeatHierarchy.Find("PLAYER") != null &&
                restoredDefeatHierarchy.Find("PLAYER").isEliminated,
                "A terminal defeat can restore its historically eliminated player faction");
            var defeatWars = new PrototypeWarSystem();
            var defeatDiplomacy = new PrototypeDiplomacySystem();
            List<string> terminalIntegrity = PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                restoredDefeatHierarchy, defeatTerritory, defeatWars, defeatDiplomacy,
                null, defeatTerritory.turn, true);
            List<string> invalidRunningIntegrity = PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                restoredDefeatHierarchy, defeatTerritory, defeatWars, defeatDiplomacy,
                null, defeatTerritory.turn, false);
            Check(terminalIntegrity.Count == 0 && invalidRunningIntegrity.Count > 0,
                "Eliminated-player snapshots are valid only when the campaign outcome is terminal defeat");
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld world, string factionId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) return world.tiles[i];
            return null;
        }

        private static bool PlaceSettlement(PrototypeTerritoryWorld world, string owner, int zone)
        {
            for (int z = 0; z < world.height; z++)
            for (int x = 0; x < world.width; x++)
            {
                bool inZone = zone == 0 ? z < world.height / 3 && x >= world.width / 3 && x < world.width * 2 / 3 :
                    zone == 1 ? z >= world.height * 2 / 3 && x >= world.width / 3 && x < world.width * 2 / 3 :
                    zone == 2 ? x < world.width / 3 && z >= world.height / 3 && z < world.height * 2 / 3 :
                    x >= world.width * 2 / 3 && z >= world.height / 3 && z < world.height * 2 / 3;
                if (!inZone) continue;
                PrototypeTerritoryTile tile = world.GetTile(x, z);
                if (tile == null || !tile.isLand || tile.isCapital ||
                    !string.IsNullOrEmpty(tile.ownerFactionId) ||
                    !string.IsNullOrEmpty(tile.familyHeirloomId) ||
                    !string.IsNullOrEmpty(tile.imperialHeirloomId)) continue;
                tile.ownerFactionId = owner;
                tile.settlementId = "TEST_" + owner + "_" + zone;
                return true;
            }
            return false;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA ENDGAME CHECK FAILED: " + label);
            else Debug.Log("ELDORIA ENDGAME CHECK PASSED: " + label);
        }
    }
}
