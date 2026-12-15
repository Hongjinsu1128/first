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
            bool frontierPrepared = PrepareTransferFront(territory, "AI_001", "AI_002");
            Check(frontierPrepared, "Candidate and overlord share a connected frontier");
            if (!frontierPrepared) return;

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
            bool acceptedDecision = decisions.Count > 0 && decisions[0].accepted;
            Check(acceptedDecision,
                "Qualified Grand Lord autonomously receives a neighboring AI vassal");
            PrototypeFaction candidate = hierarchy.Find("AI_002");
            bool candidateBound = candidate != null && candidate.overlordId == "AI_001" &&
                candidate.vassalTerms != null;
            Check(candidateBound,
                "Vassal relationship changes political allegiance without deleting identity");
            if (!candidateBound) return;
            Check(hierarchy.Factions.Count == factionCount && hierarchy.CountVassals("AI_001") == 1,
                "Vassalization preserves faction count and records the hierarchy");
            bool harshPolicySet = hierarchy.SetVassalPolicy(
                "AI_001", "AI_002", PrototypeTributePolicy.Harsh);
            Check(harshPolicySet, "Overlord can select a tribute policy for a direct vassal");
            if (!harshPolicySet) return;

            var vassalTurn = simulation.AdvanceHour(territory, hierarchy, 1, 88231);
            PrototypeAiTurnResult vassalResult = default(PrototypeAiTurnResult);
            for (int i = 0; i < vassalTurn.Count; i++)
                if (vassalTurn[i].factionId == "AI_002") vassalResult = vassalTurn[i];
            bool tributeValid = vassalResult.tributePaid && vassalResult.tribute != null &&
                vassalResult.tribute.food > 0 && candidate.vassalTerms.discontent == 3;
            Check(tributeValid, "Harsh policy transfers hourly tribute and raises discontent");
            if (!tributeValid) return;
            PrototypeAiNationState overlordState = null;
            for (int i = 0; i < simulation.Nations.Count; i++)
                if (simulation.Nations[i] != null && simulation.Nations[i].factionId == "AI_001")
                { overlordState = simulation.Nations[i]; break; }
            int overlordFoodBefore = overlordState == null ? 0 : overlordState.food;
            bool treasuryUpdated = overlordState != null &&
                simulation.AddResources("AI_001", vassalResult.tribute) &&
                overlordState.food > overlordFoodBefore;
            Check(treasuryUpdated, "Overlord treasury receives the vassal tribute bundle");
            if (!treasuryUpdated) return;

            // AI overlords automatically switch to generous terms at 40 discontent.
            // Starting at 100 ensures the post-policy tick still reaches Rebellion.
            hierarchy.Find("AI_002").vassalTerms.discontent = 100;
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
            return PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(world, attacker, defender);
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA VASSAL CHECK FAILED: " + label);
            else Debug.Log("ELDORIA VASSAL CHECK PASSED: " + label);
        }
    }
}
