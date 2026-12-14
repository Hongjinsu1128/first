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
                else if (overlord.isPlayer || candidate.isPlayer)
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
