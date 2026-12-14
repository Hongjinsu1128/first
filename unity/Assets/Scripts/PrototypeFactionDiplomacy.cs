using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    [Serializable]
    public sealed class PrototypeAiVassalProposal
    {
        public string overlordId;
        public string candidateId;
        public PrototypeVassalRecord relationship;
    }

    public sealed class PrototypeAiDiplomacyDecision
    {
        public string overlordId;
        public string candidateId;
        public int acceptanceScore;
        public bool accepted;
        public string reason;
    }

    /// <summary>
    /// Deterministic AI vassal diplomacy using only CORE SPEC acceptance inputs.
    /// Campaign simulation supplies current power, war, adjacency and shared-enemy data.
    /// </summary>
    public static class PrototypeFactionDiplomacy
    {
        public static List<PrototypeAiDiplomacyDecision> EvaluateAutonomousVassalOffers(
            PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory,
            IReadOnlyList<PrototypeAiNationState> aiNations, PrototypeWarSystem wars)
        {
            var proposals = new List<PrototypeAiVassalProposal>();
            if (hierarchy == null || territory == null || aiNations == null) return new List<PrototypeAiDiplomacyDecision>();
            hierarchy.RefreshAllRanks();

            for (int i = 0; i < aiNations.Count; i++)
            {
                PrototypeAiNationState overlordState = aiNations[i];
                if (overlordState == null) continue;
                PrototypeFaction overlord = hierarchy.Find(overlordState.factionId);
                if (overlord == null || overlord.isPlayer || overlord.isEliminated || !overlord.IsIndependent ||
                    overlord.rank == PrototypeRulerRank.Lord ||
                    hierarchy.CountVassals(overlord.factionId) >= PrototypeVassalRules.GetMaxVassals(overlord.rank))
                    continue;

                List<string> neighbors = territory.GetAdjacentFactionIds(overlord.factionId);
                for (int n = 0; n < neighbors.Count; n++)
                {
                    PrototypeFaction candidate = hierarchy.Find(neighbors[n]);
                    if (candidate == null || candidate.isPlayer || candidate.isEliminated || !candidate.IsIndependent ||
                        (wars != null && wars.GetActiveWar(overlord.factionId, candidate.factionId) != null))
                        continue;
                    PrototypeAiNationState candidateState = FindNation(aiNations, candidate.factionId);
                    if (candidateState == null) continue;
                    var relationship = new PrototypeVassalRecord {
                        vassalId = candidate.factionId,
                        policy = PrototypeTributePolicy.Standard,
                        discontent = 0,
                        powerRatio = overlordState.MilitaryStrength / (float)Mathf.Max(1, candidateState.MilitaryStrength),
                        hasExistingOverlord = false,
                        overlordPrestigeHigher = overlord.prestige > candidate.prestige,
                        isAdjacent = true,
                        sharesEnemy = wars != null && wars.SharesActiveEnemy(overlord.factionId, candidate.factionId),
                        warPressure = wars != null && wars.IsFactionAtWar(candidate.factionId) ? 25f : 0f
                    };
                    proposals.Add(new PrototypeAiVassalProposal {
                        overlordId = overlord.factionId,
                        candidateId = candidate.factionId,
                        relationship = relationship
                    });
                }
            }
            return EvaluateVassalProposals(hierarchy, proposals);
        }

        private static PrototypeAiNationState FindNation(
            IReadOnlyList<PrototypeAiNationState> nations, string factionId)
        {
            for (int i = 0; i < nations.Count; i++)
                if (nations[i] != null && nations[i].factionId == factionId) return nations[i];
            return null;
        }

        public static List<PrototypeAiDiplomacyDecision> EvaluateVassalProposals(
            PrototypeFactionHierarchy hierarchy, IList<PrototypeAiVassalProposal> proposals)
        {
            var decisions = new List<PrototypeAiDiplomacyDecision>();
            if (hierarchy == null || proposals == null) return decisions;

            hierarchy.RefreshAllRanks();
            var ordered = new List<PrototypeAiVassalProposal>();
            for (int i = 0; i < proposals.Count; i++)
                if (proposals[i] != null && proposals[i].relationship != null)
                    ordered.Add(proposals[i]);

            ordered.Sort((a, b) =>
            {
                PrototypeFaction ao = hierarchy.Find(a.overlordId);
                PrototypeFaction bo = hierarchy.Find(b.overlordId);
                int aScore = ao == null ? int.MinValue :
                    PrototypeVassalRules.CalculateAcceptanceScore(ao.rank, a.relationship);
                int bScore = bo == null ? int.MinValue :
                    PrototypeVassalRules.CalculateAcceptanceScore(bo.rank, b.relationship);
                int scoreOrder = bScore.CompareTo(aScore);
                if (scoreOrder != 0) return scoreOrder;
                int overlordOrder = string.CompareOrdinal(a.overlordId, b.overlordId);
                return overlordOrder != 0 ? overlordOrder :
                    string.CompareOrdinal(a.candidateId, b.candidateId);
            });

            for (int i = 0; i < ordered.Count; i++)
            {
                PrototypeAiVassalProposal proposal = ordered[i];
                PrototypeFaction overlord = hierarchy.Find(proposal.overlordId);
                PrototypeFaction candidate = hierarchy.Find(proposal.candidateId);
                var decision = new PrototypeAiDiplomacyDecision {
                    overlordId = proposal.overlordId,
                    candidateId = proposal.candidateId
                };

                if (overlord == null || candidate == null)
                {
                    decision.reason = "Unknown faction.";
                }
                else if (overlord.isPlayer || candidate.isPlayer || overlord.isEliminated || candidate.isEliminated)
                {
                    decision.reason = "AI diplomacy cannot alter the player faction.";
                }
                else if (!overlord.IsIndependent)
                {
                    decision.reason = "Only independent AI rulers may negotiate in this pass.";
                }
                else
                {
                    hierarchy.RefreshRank(overlord.factionId);
                    decision.accepted = hierarchy.TryAcceptVassal(overlord.factionId,
                        candidate.factionId, proposal.relationship,
                        out decision.acceptanceScore, out decision.reason);
                }
                decisions.Add(decision);
            }
            return decisions;
        }
    }
}
