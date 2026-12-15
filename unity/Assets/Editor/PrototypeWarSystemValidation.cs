using System.Collections.Generic;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeWarSystemValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign War Checks")]
        public static void Run()
        {
            var economySaveProbe = new PrototypeWorldSaveData
            {
                saveVersion = 3,
                fractionalProduction = new[] { 0.125f, 0.25f, 0.375f, 0.5f, 0.625f },
                fractionalFoodUpkeep = 0.75f
            };
            string economySaveJson = JsonUtility.ToJson(economySaveProbe);
            PrototypeWorldSaveData restoredEconomySave =
                JsonUtility.FromJson<PrototypeWorldSaveData>(economySaveJson);
            Check(restoredEconomySave != null && restoredEconomySave.saveVersion == 3 &&
                restoredEconomySave.fractionalProduction != null &&
                restoredEconomySave.fractionalProduction.Length == 5 &&
                Mathf.Approximately(restoredEconomySave.fractionalProduction[0], 0.125f) &&
                Mathf.Approximately(restoredEconomySave.fractionalProduction[4], 0.625f) &&
                Mathf.Approximately(restoredEconomySave.fractionalFoodUpkeep, 0.75f),
                "Version 3 campaign JSON preserves fractional resource production and food upkeep");

            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 7123, ids, land, terrain),
                "War test world generates with sovereign capitals");
            if (!PrepareTransferFront(territory, "PLAYER", "AI_001"))
            {
                Check(false, "A legal connected border-transfer test front can be prepared");
                return;
            }
            Check(territory.AreFactionsAdjacent("PLAYER", "AI_001"),
                "Shared frontier identifies a valid war target");

            var wars = new PrototypeWarSystem();
            string reason;
            Check(wars.DeclareWar(hierarchy, territory, "PLAYER", "AI_001", 1, out reason),
                "Adjacent sovereigns can declare war");
            Check(!wars.DeclareWar(hierarchy, territory, "PLAYER", "AI_001", 1, out reason),
                "Duplicate active war declaration is rejected");
            Check(wars.AddWarScore("PLAYER", "AI_001", 25),
                "Combat results can update attacker war score");
            PrototypeWarRecord active = wars.GetActiveWar("PLAYER", "AI_001");
            Check(active != null && active.warScore == 25 && active.battleCount == 1,
                "War score and battle count are retained");

            int defenderTilesBefore = territory.CountOwnedTiles("AI_001");
            Check(wars.TryConcludePeaceWithBorderTransfer("PLAYER", "AI_001", territory, 4, out reason),
                "A decisive war can conclude through a territorial peace treaty");
            Check(wars.GetActiveWar("PLAYER", "AI_001") == null && wars.CountActiveWars() == 0,
                "Peace closes the active war without deleting its history");
            Check(territory.CountOwnedTiles("AI_001") == defenderTilesBefore - 1 &&
                territory.CountOwnedTiles("PLAYER") > 1,
                "Territorial peace transfers one connected non-capital border tile");

            var saved = wars.CreateSaveCopy();
            var restored = new PrototypeWarSystem();
            Check(restored.Restore(saved, hierarchy) && restored.Wars.Count == 1,
                "War history persists through save and restore");
            saved[0].attackerId = "UNKNOWN_FACTION";
            Check(!new PrototypeWarSystem().Restore(saved, hierarchy),
                "Restore rejects unknown war participants");

            var aiTerritory = new PrototypeTerritoryWorld();
            Check(aiTerritory.Generate(width, height, 99117, ids, land, terrain),
                "AI war test world generates deterministically");
            Check(PrepareTransferFront(aiTerritory, "AI_001", "AI_002"),
                "AI sovereigns can establish a shared border");
            var aiSimulation = new PrototypeAiNationSimulation();
            aiSimulation.Initialize(hierarchy);
            for (int i = 0; i < aiSimulation.Nations.Count; i++)
            {
                aiSimulation.Nations[i].spearmen = 30;
                aiSimulation.Nations[i].archers = 0;
                if (aiSimulation.Nations[i].factionId == "AI_001")
                    aiSimulation.Nations[i].spearmen = 100;
                if (aiSimulation.Nations[i].factionId == "AI_002")
                    aiSimulation.Nations[i].spearmen = 10;
            }
            var aiWars = new PrototypeWarSystem();
            var aiDecisions = aiWars.EvaluateAiBorderWars(hierarchy, aiTerritory,
                aiSimulation.Nations, 100, 6);
            Check(aiWars.GetActiveWar("AI_001", "AI_002") != null,
                "AI autonomously declares war when a strong border advantage exists");
            PrototypeWarRecord eliminationWar = aiWars.GetActiveWar("AI_001", "AI_002");
            aiWars.ConcludeWarsForEliminatedFaction("AI_002", 101);
            Check(eliminationWar != null && !eliminationWar.isActive &&
                eliminationWar.outcome == PrototypeWarOutcome.AttackerVictory &&
                eliminationWar.endedTurn == 101 && aiWars.CountActiveWars() == 0,
                "Eliminating a defending faction concludes its active war as attacker victory");
            aiWars.ConcludeWarsForEliminatedFaction("AI_002", 105);
            Check(eliminationWar != null && eliminationWar.endedTurn == 101 &&
                aiWars.Wars.Count == 1,
                "Repeated elimination cleanup preserves the original war conclusion and history");
            Check(hierarchy.MarkEliminated("AI_002"),
                "Defeated faction can be marked eliminated before campaign persistence");
            var restoredEliminationHierarchy = new PrototypeFactionHierarchy();
            Check(restoredEliminationHierarchy.Restore(hierarchy.CreateSaveCopy()) &&
                restoredEliminationHierarchy.Find("AI_002").isEliminated,
                "Eliminated faction state survives hierarchy save and restore");
            var restoredEliminationWars = new PrototypeWarSystem();
            Check(restoredEliminationWars.Restore(aiWars.CreateSaveCopy(), restoredEliminationHierarchy) &&
                restoredEliminationWars.Wars.Count == 1 &&
                !restoredEliminationWars.Wars[0].isActive &&
                restoredEliminationWars.Wars[0].outcome == PrototypeWarOutcome.AttackerVictory &&
                restoredEliminationWars.Wars[0].endedTurn == 101,
                "Concluded war history remains loadable after a signatory faction is eliminated");
            var invalidEliminationWars = aiWars.CreateSaveCopy();
            invalidEliminationWars[0].isActive = true;
            invalidEliminationWars[0].endedTurn = -1;
            invalidEliminationWars[0].outcome = PrototypeWarOutcome.Ongoing;
            Check(!new PrototypeWarSystem().Restore(invalidEliminationWars, restoredEliminationHierarchy),
                "Restore rejects an active war involving an eliminated faction");
            var independenceHierarchy = new PrototypeFactionHierarchy();
            independenceHierarchy.CreateStartingFactions(45);
            independenceHierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            var independenceTerritory = new PrototypeTerritoryWorld();
            Check(independenceTerritory.Generate(width, height, 99118, ids, land, terrain),
                "Independence test world generates");
            Check(PrepareTransferFront(independenceTerritory, "PLAYER", "AI_001"),
                "Player and prospective overlord share a border");
            var vassalTerms = new PrototypeVassalRecord {
                vassalId="PLAYER", powerRatio=3f, warPressure=50f, isAdjacent=true, sharesEnemy=true
            };
            int independenceScore;
            Check(independenceHierarchy.TryAcceptVassal("AI_001", "PLAYER", vassalTerms,
                out independenceScore, out reason),
                "Player can enter a valid vassal relationship for independence testing");
            var independenceWars = new PrototypeWarSystem();
            Check(!independenceWars.DeclareWar(independenceHierarchy, independenceTerritory,
                "PLAYER", "AI_001", 7, out reason),
                "A vassal cannot attack its own overlord before independence");
            Check(independenceHierarchy.ReleaseVassal("AI_001", "PLAYER") &&
                independenceHierarchy.Find("PLAYER").IsIndependent,
                "Independence dissolves the political relationship without deleting the player");
            Check(independenceWars.DeclareWar(independenceHierarchy, independenceTerritory,
                "PLAYER", "AI_001", 7, out reason),
                "An independent former vassal can declare war along the shared border");
        }

        private static bool PrepareTransferFront(PrototypeTerritoryWorld world, string attacker, string defender)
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
                        (!string.IsNullOrEmpty(t.ownerFactionId) && t.ownerFactionId != attacker)) clear = false;
                }
                if (clear) { ax = x; az = z; }
            }
            if (ax < 0) return false;

            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile t = world.tiles[i];
                if (t.ownerFactionId == defender && t.isCapital)
                { t.ownerFactionId = string.Empty; t.isCapital = false; break; }
            }
            PrototypeTerritoryTile newDefenderCapital = world.GetTile(ax + 1, az);
            newDefenderCapital.ownerFactionId = defender;
            newDefenderCapital.isCapital = true;
            if (!world.TryClaimTile(attacker, ax, az + 1, 0) ||
                !world.TryClaimTile(attacker, ax + 1, az + 1, 0) ||
                !world.TryClaimTile(attacker, ax + 2, az + 1, 0) ||
                !world.TryClaimTile(defender, ax + 2, az, 0)) return false;
            return true;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA WAR CHECK FAILED: " + label);
            else Debug.Log("ELDORIA WAR CHECK PASSED: " + label);
        }
    }
}
