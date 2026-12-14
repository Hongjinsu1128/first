using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    [Serializable]
    public sealed class PrototypeFaction
    {
        public string factionId;
        public bool isPlayer;
        public string overlordId;
        public PrototypeRulerProfile profile = new PrototypeRulerProfile();
        public PrototypeRulerRank rank = PrototypeRulerRank.Lord;
        public int prestige;
        public int controlledSettlements;
        public int controlledRegions;

        public bool IsIndependent => string.IsNullOrEmpty(overlordId);
    }

    /// <summary>
    /// Campaign political roster. Starting factions are independent; vassalage changes
    /// political allegiance only and never merges or deletes the subordinate faction.
    /// Territory ownership remains a separate map-layer concern.
    /// </summary>
    [Serializable]
    public sealed class PrototypeFactionHierarchy
    {
        [SerializeField] private List<PrototypeFaction> factions = new List<PrototypeFaction>();
        public IReadOnlyList<PrototypeFaction> Factions => factions;

        public void CreateStartingFactions(int count)
        {
            factions.Clear();
            int safeCount = Mathf.Clamp(count, 2, 100);
            for (int i = 0; i < safeCount; i++)
            {
                factions.Add(new PrototypeFaction
                {
                    factionId = i == 0 ? "PLAYER" : "AI_" + i.ToString("D3"),
                    isPlayer = i == 0,
                    overlordId = string.Empty,
                    profile = new PrototypeRulerProfile(),
                    rank = PrototypeRulerRank.Lord
                });
            }
        }

        public PrototypeFaction Find(string factionId)
        {
            if (string.IsNullOrEmpty(factionId)) return null;
            return factions.Find(f => f != null && f.factionId == factionId);
        }

        public int CountVassals(string overlordId)
        {
            int count = 0;
            for (int i = 0; i < factions.Count; i++)
                if (factions[i] != null && factions[i].overlordId == overlordId) count++;
            return count;
        }

        public void RefreshRank(string factionId)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null) return;
            faction.profile.settlements = Mathf.Max(0, faction.controlledSettlements);
            faction.profile.regionsControlled = Mathf.Max(0, faction.controlledRegions);
            faction.profile.prestige = Mathf.Max(0, faction.prestige);
            faction.rank = PrototypeVassalRules.GetRulerRank(faction.profile);
        }

        public bool TryAcceptVassal(string overlordId, string candidateId,
            PrototypeVassalRecord relationship, out int acceptanceScore, out string reason)
        {
            acceptanceScore = 0;
            PrototypeFaction overlord = Find(overlordId);
            PrototypeFaction candidate = Find(candidateId);
            if (overlord == null || candidate == null || overlord == candidate)
            {
                reason = "Unknown faction or self-vassalage.";
                return false;
            }
            if (!candidate.IsIndependent)
            {
                reason = "Candidate already belongs to another overlord.";
                return false;
            }
            if (relationship == null)
            {
                reason = "Acceptance conditions are missing.";
                return false;
            }

            RefreshRank(overlordId);
            acceptanceScore = PrototypeVassalRules.CalculateAcceptanceScore(overlord.rank, relationship);
            int currentVassals = CountVassals(overlordId);
            if (currentVassals >= PrototypeVassalRules.GetMaxVassals(overlord.rank))
            {
                reason = "Ruler rank vassal capacity reached.";
                return false;
            }
            if (acceptanceScore < 100)
            {
                reason = "Acceptance score below 100.";
                return false;
            }

            candidate.overlordId = overlordId;
            reason = "Vassal relationship established.";
            return true;
        }

        public bool ReleaseVassal(string overlordId, string vassalId)
        {
            PrototypeFaction candidate = Find(vassalId);
            if (candidate == null || candidate.overlordId != overlordId) return false;
            candidate.overlordId = string.Empty;
            return true;
        }

        public bool Restore(List<PrototypeFaction> savedFactions)
        {
            if (savedFactions == null || savedFactions.Count < 2 || savedFactions.Count > 100)
                return false;
            var ids = new HashSet<string>();
            for (int i = 0; i < savedFactions.Count; i++)
            {
                PrototypeFaction faction = savedFactions[i];
                if (faction == null || string.IsNullOrEmpty(faction.factionId) || !ids.Add(faction.factionId))
                    return false;
            }
            for (int i = 0; i < savedFactions.Count; i++)
            {
                string parent = savedFactions[i].overlordId;
                if (!string.IsNullOrEmpty(parent) && (!ids.Contains(parent) || parent == savedFactions[i].factionId))
                    return false;
            }
            factions = new List<PrototypeFaction>(savedFactions);
            return true;
        }
    }
}
