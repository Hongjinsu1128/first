using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeAiDiplomacyValidation
    {
        [MenuItem("Eldoria/Validation/Run AI Diplomacy Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(50);
            hierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            hierarchy.SetFactionProgress("AI_002", 3, 1, 300, 2, 0);

            var proposals = new List<PrototypeAiVassalProposal> {
                new PrototypeAiVassalProposal {
                    overlordId = "AI_001", candidateId = "AI_003",
                    relationship = new PrototypeVassalRecord {
                        powerRatio = 3f, warPressure = 10f, isAdjacent = true, sharesEnemy = true
                    }
                },
                new PrototypeAiVassalProposal {
                    overlordId = "AI_002", candidateId = "AI_004",
                    relationship = new PrototypeVassalRecord {
                        powerRatio = 1.2f, warPressure = 0f
                    }
                },
                new PrototypeAiVassalProposal {
                    overlordId = "PLAYER", candidateId = "AI_005",
                    relationship = new PrototypeVassalRecord { powerRatio = 3f, warPressure = 50f }
                }
            };
            List<PrototypeAiDiplomacyDecision> results =
                PrototypeFactionDiplomacy.EvaluateVassalProposals(hierarchy, proposals);
            Check(results.Count == 3, "Every submitted proposal receives a decision");
            PrototypeAiDiplomacyDecision qualifying = FindDecision(results, "AI_003");
            PrototypeAiDiplomacyDecision insufficient = FindDecision(results, "AI_004");
            PrototypeAiDiplomacyDecision playerProtected = FindDecision(results, "AI_005");
            Check(qualifying != null && qualifying.overlordId == "AI_001" && qualifying.accepted,
                "Eligible AI grand lord accepts qualifying independent AI faction (score " +
                (qualifying == null ? -1 : qualifying.acceptanceScore) + ", reason: " +
                (qualifying == null ? "missing decision" : qualifying.reason) + ")");
            Check(hierarchy.Find("AI_003").overlordId == "AI_001",
                "Accepted AI vassal retains its faction identity");
            Check(insufficient != null && !insufficient.accepted &&
                insufficient.reason == "Acceptance score below 100.",
                "Insufficient score is rejected by canonical threshold");
            Check(playerProtected != null && !playerProtected.accepted &&
                hierarchy.Find("AI_005").IsIndependent,
                "AI diplomacy cannot change player-led relationships");
            Check(hierarchy.Factions.Count == 50, "AI vassalage preserves roster size");

            var tieHierarchy = new PrototypeFactionHierarchy();
            tieHierarchy.CreateStartingFactions(50);
            tieHierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            var tied = new List<PrototypeAiVassalProposal> {
                new PrototypeAiVassalProposal { overlordId = "AI_001", candidateId = "AI_009",
                    relationship = new PrototypeVassalRecord { powerRatio = 3f, warPressure = 10f, isAdjacent = true, sharesEnemy = true } },
                new PrototypeAiVassalProposal { overlordId = "AI_001", candidateId = "AI_008",
                    relationship = new PrototypeVassalRecord { powerRatio = 3f, warPressure = 10f, isAdjacent = true, sharesEnemy = true } }
            };
            var tieResults = PrototypeFactionDiplomacy.EvaluateVassalProposals(tieHierarchy, tied);
            Check(tieResults[0].candidateId == "AI_008",
                "Equal-score proposals resolve by stable faction ID ordering");
            Debug.Log("ELDORIA AI diplomacy checks completed.");
        }

        private static PrototypeAiDiplomacyDecision FindDecision(
            List<PrototypeAiDiplomacyDecision> decisions, string candidateId)
        {
            if (decisions == null) return null;
            for (int i = 0; i < decisions.Count; i++)
                if (decisions[i] != null && decisions[i].candidateId == candidateId)
                    return decisions[i];
            return null;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA AI DIPLOMACY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA AI DIPLOMACY CHECK PASSED: " + label);
        }
    }
}
