using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeAutonomousVassalValidation
    {
        [MenuItem("Eldoria/Validation/Run Autonomous Vassal Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 88231, ids, land, terrain),
                "Vassal diplomacy test world generates");
            Check(PrepareTransferFront(territory, "AI_001", "AI_002"),
                "Candidate and overlord share a connected frontier");

            var simulation = new PrototypeAiNationSimulation();
            simulation.Initialize(hierarchy);
            for (int i = 0; i < simulation.Nations.Count; i++)
            {
                simulation.Nations[i].spearmen = 100;
                simulation.Nations[i].archers = 0;
                if (simulation.Nations[i].factionId == "AI_002")
                    simulation.Nations[i].spearmen = 10;
            }
            hierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            int factionCount = hierarchy.Factions.Count;
            var decisions = PrototypeFactionDiplomacy.EvaluateAutonomousVassalOffers(
                hierarchy, territory, simulation.Nations, new PrototypeWarSystem());
            Check(decisions.Count > 0 && decisions[0].accepted,
                "Qualified Grand Lord autonomously receives a neighboring AI vassal");
            PrototypeFaction candidate = hierarchy.Find("AI_002");
            Check(candidate != null && candidate.overlordId == "AI_001",
                "Vassal relationship changes political allegiance without deleting identity");
            Check(hierarchy.Factions.Count == factionCount && hierarchy.CountVassals("AI_001") == 1,
                "Vassalization preserves faction count and records the hierarchy");
            Check(hierarchy.SetVassalPolicy("AI_001", "AI_002", PrototypeTributePolicy.Harsh),
                "Overlord can select a tribute policy for a direct vassal");

            var vassalTurn = simulation.AdvanceHour(territory, hierarchy, 1, 88231);
            PrototypeAiTurnResult vassalResult = default(PrototypeAiTurnResult);
            for (int i = 0; i < vassalTurn.Count; i++)
                if (vassalTurn[i].factionId == "AI_002") vassalResult = vassalTurn[i];
            Check(vassalResult.tributePaid && vassalResult.tribute != null &&
                vassalResult.tribute.food > 0 && hierarchy.Find("AI_002").vassalTerms.discontent == 3,
                "Harsh policy transfers hourly tribute and raises discontent");
            int overlordFoodBefore = simulation.Nations[0].food;
            simulation.AddResources("AI_001", vassalResult.tribute);
            Check(simulation.Nations[0].food > overlordFoodBefore,
                "Overlord treasury receives the vassal tribute bundle");

            hierarchy.Find("AI_002").vassalTerms.discontent = 90;
            var rebellionTurn = simulation.AdvanceHour(territory, hierarchy, 2, 88231);
            bool rebelled = false;
            for (int i = 0; i < rebellionTurn.Count; i++)
                if (rebellionTurn[i].factionId == "AI_002") rebelled = rebellionTurn[i].rebelled;
            Check(rebelled && hierarchy.Find("AI_002").IsIndependent &&
                hierarchy.CountVassals("AI_001") == 0,
                "A rebellion releases the vassal without deleting its faction");
            hierarchy.SetFactionProgress("AI_001", 8, 2, 1200, 5, 2);
            Check(hierarchy.Find("AI_001").rank == PrototypeRulerRank.King &&
                PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.King) == 8,
                "King progression unlocks the eight-vassal capacity");

            var playerTarget = hierarchy.Find("PLAYER");
            Check(playerTarget != null && playerTarget.IsIndependent,
                "Autonomous AI diplomacy cannot silently vassalize the player");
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
            PrototypeTerritoryTile newCapital = world.GetTile(ax + 1, az);
            newCapital.ownerFactionId = defender;
            newCapital.isCapital = true;
            newCapital.settlementId = "CAPITAL_" + defender;
            return true;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA VASSAL CHECK FAILED: " + label);
            else Debug.Log("ELDORIA VASSAL CHECK PASSED: " + label);
        }
    }
}
