using System;
using System.Collections.Generic;

namespace Eldoria
{
    [Serializable]
    public sealed class PrototypeFactionRelation
    {
        public string factionId;
        public int opinion;
        public int trust;
        public int grievance;
    }

    [Serializable]
    public sealed class PrototypeFaction
    {
        public string factionId;
        public bool isPlayer;
        public bool isEliminated;
        public string rulerId;
        public int reignNumber = 1;
        public List<string> previousRulerIds = new List<string>();
        public string overlordId;
        public PrototypeRulerProfile profile = new PrototypeRulerProfile();
        public PrototypeVassalRecord vassalTerms;
        public PrototypeRulerRank rank = PrototypeRulerRank.Lord;
        public int prestige;
        public int controlledSettlements;
        public int controlledRegions;
        // Selected family relic heraldry displayed on this faction's capital banner.
        // Empty means use the first family heirloom currently owned by the faction.
        public string selectedFamilyHeraldryId;
        public List<PrototypeFactionRelation> relations = new List<PrototypeFactionRelation>();

        public bool IsIndependent => string.IsNullOrEmpty(overlordId);
    }

    [Serializable]
    public sealed class PrototypeRealmPoliticalSummary
    {
        public string requestedFactionId;
        public string sovereignFactionId;
        public int realmMemberCount;
        public int independentFactionCount;
        public int directVassalCount;
        public int loyalVassalCount;
        public int restlessVassalCount;
        public int disloyalVassalCount;
        public int rebelliousVassalCount;
        public int averageVassalLoyalty;
        public int averageVassalDiscontent;
        public long controlledSettlementTotal;
        public long controlledRegionTotal;
        public long prestigeTotal;
    }

    /// <summary>
    /// Campaign political roster. Starting factions are independent; vassalage changes
    /// political allegiance only and never merges or deletes the subordinate faction.
    /// Territory ownership remains a separate map-layer concern.
    /// </summary>
    [Serializable]
    public sealed class PrototypeFactionHierarchy
    {
        public List<PrototypeFaction> factions = new List<PrototypeFaction>();
        public IReadOnlyList<PrototypeFaction> Factions => factions;
        public string LastRestoreFailureReason { get; private set; } = string.Empty;

        public void CreateStartingFactions(int count)
        {
            factions.Clear();
            int safeCount = Math.Max(2, Math.Min(100, count));
            for (int i = 0; i < safeCount; i++)
            {
                factions.Add(new PrototypeFaction
                {
                    factionId = i == 0 ? "PLAYER" : "AI_" + i.ToString("D3"),
                    rulerId = (i == 0 ? "PLAYER" : "AI_" + i.ToString("D3")) + "_RULER_001",
                    reignNumber = 1,
                    previousRulerIds = new List<string>(),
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
                if (factions[i] != null && !factions[i].isEliminated && factions[i].overlordId == overlordId) count++;
            return count;
        }

        public List<PrototypeFaction> GetDirectVassals(string overlordId)
        {
            var result = new List<PrototypeFaction>();
            for (int i = 0; i < factions.Count; i++)
                if (factions[i] != null && !factions[i].isEliminated && factions[i].overlordId == overlordId) result.Add(factions[i]);
            return result;
        }

        public bool IsSovereign(string factionId)
        {
            PrototypeFaction faction = Find(factionId);
            return faction != null && !faction.isEliminated && faction.IsIndependent;
        }

        public bool AreInSameRealm(string factionA, string factionB)
        {
            string rootA = GetPoliticalRoot(factionA);
            string rootB = GetPoliticalRoot(factionB);
            return !string.IsNullOrEmpty(rootA) && rootA == rootB;
        }

        public List<PrototypeFaction> GetRealmMembers(string factionId)
        {
            var members = new List<PrototypeFaction>();
            string rootId = GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId)) return members;
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction member = factions[i];
                if (member == null || member.isEliminated) continue;
                if (GetPoliticalRoot(member.factionId) == rootId) members.Add(member);
            }
            return members;
        }

        public string GetPoliticalRoot(string factionId)
        {
            PrototypeFaction current = Find(factionId);
            if (current == null) return string.Empty;
            var visited = new HashSet<string>();
            while (!string.IsNullOrEmpty(current.overlordId))
            {
                if (!visited.Add(current.factionId)) return string.Empty;
                current = Find(current.overlordId);
                if (current == null) return string.Empty;
            }
            return current.factionId;
        }

        private bool WouldCreateCycle(string overlordId, string candidateId)
        {
            string cursor = overlordId;
            var visited = new HashSet<string>();
            while (!string.IsNullOrEmpty(cursor))
            {
                if (cursor == candidateId) return true;
                if (!visited.Add(cursor)) return true;
                PrototypeFaction node = Find(cursor);
                if (node == null) return true;
                cursor = node.overlordId;
            }
            return false;
        }

        private static List<PrototypeFactionRelation> CloneRelations(List<PrototypeFactionRelation> source)
        {
            var copy = new List<PrototypeFactionRelation>();
            if (source == null) return copy;
            for (int i = 0; i < source.Count; i++)
            {
                PrototypeFactionRelation relation = source[i];
                if (relation == null) { copy.Add(null); continue; }
                copy.Add(new PrototypeFactionRelation { factionId = relation.factionId,
                    opinion = relation.opinion, trust = relation.trust, grievance = relation.grievance });
            }
            return copy;
        }

        public PrototypeFactionRelation GetRelation(string factionId, string otherFactionId)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null || string.IsNullOrEmpty(otherFactionId) || faction.relations == null) return null;
            return faction.relations.Find(x => x != null && x.factionId == otherFactionId);
        }

        public List<PrototypeFactionRelation> GetRelations(string factionId)
        {
            var result = new List<PrototypeFactionRelation>();
            PrototypeFaction faction = Find(factionId);
            if (faction == null || faction.relations == null) return result;
            for (int i = 0; i < faction.relations.Count; i++)
            {
                PrototypeFactionRelation relation = faction.relations[i];
                if (relation == null || Find(relation.factionId) == null) continue;
                result.Add(new PrototypeFactionRelation { factionId = relation.factionId,
                    opinion = relation.opinion, trust = relation.trust, grievance = relation.grievance });
            }
            result.Sort((a, b) => string.CompareOrdinal(a.factionId, b.factionId));
            return result;
        }

        public int GetAverageOpinion(string factionId)
        {
            List<PrototypeFactionRelation> relations = GetRelations(factionId);
            if (relations.Count == 0) return 0;
            long total = 0;
            for (int i = 0; i < relations.Count; i++) total += relations[i].opinion;
            return (int)(total / relations.Count);
        }

        public string GetMostFriendlyFactionId(string factionId)
        {
            List<PrototypeFactionRelation> relations = GetRelations(factionId);
            PrototypeFactionRelation best = null;
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeFactionRelation current = relations[i];
                if (best == null || current.opinion > best.opinion ||
                    (current.opinion == best.opinion && current.trust > best.trust) ||
                    (current.opinion == best.opinion && current.trust == best.trust &&
                     string.CompareOrdinal(current.factionId, best.factionId) < 0)) best = current;
            }
            return best == null ? string.Empty : best.factionId;
        }

        public string GetMostHostileFactionId(string factionId)
        {
            List<PrototypeFactionRelation> relations = GetRelations(factionId);
            PrototypeFactionRelation worst = null;
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeFactionRelation current = relations[i];
                if (worst == null || current.opinion < worst.opinion ||
                    (current.opinion == worst.opinion && current.grievance > worst.grievance) ||
                    (current.opinion == worst.opinion && current.grievance == worst.grievance &&
                     string.CompareOrdinal(current.factionId, worst.factionId) < 0)) worst = current;
            }
            return worst == null ? string.Empty : worst.factionId;
        }

        public int CountRelationsAtOrAboveOpinion(string factionId, int threshold)
        {
            List<PrototypeFactionRelation> relations = GetRelations(factionId);
            int count = 0;
            for (int i = 0; i < relations.Count; i++)
                if (relations[i].opinion >= threshold) count++;
            return count;
        }

        public int CountRelationsAtOrBelowOpinion(string factionId, int threshold)
        {
            List<PrototypeFactionRelation> relations = GetRelations(factionId);
            int count = 0;
            for (int i = 0; i < relations.Count; i++)
                if (relations[i].opinion <= threshold) count++;
            return count;
        }

        public int GetOpinion(string factionId, string otherFactionId)
        {
            PrototypeFactionRelation relation = GetRelation(factionId, otherFactionId);
            return relation == null ? 0 : relation.opinion;
        }

        public int GetTrust(string factionId, string otherFactionId)
        {
            PrototypeFactionRelation relation = GetRelation(factionId, otherFactionId);
            return relation == null ? 0 : relation.trust;
        }

        public int GetGrievance(string factionId, string otherFactionId)
        {
            PrototypeFactionRelation relation = GetRelation(factionId, otherFactionId);
            return relation == null ? 0 : relation.grievance;
        }

        public bool ApplyRelationChange(string factionId, string otherFactionId,
            int opinionDelta, int trustDelta, int grievanceDelta)
        {
            PrototypeFactionRelation relation = GetRelation(factionId, otherFactionId);
            if (relation == null)
            {
                if (!SetRelation(factionId, otherFactionId, 0, 0, 0)) return false;
                relation = GetRelation(factionId, otherFactionId);
            }
            relation.opinion = ClampAdd(relation.opinion, opinionDelta, -100, 100);
            relation.trust = ClampAdd(relation.trust, trustDelta, 0, 100);
            relation.grievance = ClampAdd(relation.grievance, grievanceDelta, 0, 100);
            return true;
        }

        private static int ClampAdd(int value, int delta, int minimum, int maximum)
        {
            long result = (long)value + delta;
            if (result < minimum) return minimum;
            if (result > maximum) return maximum;
            return (int)result;
        }

        public int GetVassalDiscontent(string vassalId)
        {
            PrototypeFaction vassal = Find(vassalId);
            return vassal == null || vassal.isEliminated || vassal.vassalTerms == null
                ? 0 : Math.Max(0, Math.Min(100, vassal.vassalTerms.discontent));
        }

        public int GetVassalLoyalty(string vassalId)
        {
            PrototypeFaction vassal = Find(vassalId);
            return vassal == null || vassal.isEliminated || string.IsNullOrEmpty(vassal.overlordId) ||
                vassal.vassalTerms == null ? 0 : 100 - GetVassalDiscontent(vassalId);
        }

        public bool SetRelation(string factionId, string otherFactionId, int opinion, int trust, int grievance)
        {
            PrototypeFaction faction = Find(factionId);
            PrototypeFaction other = Find(otherFactionId);
            if (faction == null || other == null || faction == other || faction.isEliminated ||
                other.isEliminated) return false;
            if (faction.relations == null) faction.relations = new List<PrototypeFactionRelation>();
            PrototypeFactionRelation relation = GetRelation(factionId, otherFactionId);
            if (relation == null)
            {
                relation = new PrototypeFactionRelation { factionId = otherFactionId };
                faction.relations.Add(relation);
            }
            relation.opinion = Math.Max(-100, Math.Min(100, opinion));
            relation.trust = Math.Max(0, Math.Min(100, trust));
            relation.grievance = Math.Max(0, Math.Min(100, grievance));
            return true;
        }

        private static PrototypeVassalRecord CloneVassalTerms(PrototypeVassalRecord source, string vassalId)
        {
            if (source == null) return null;
            return new PrototypeVassalRecord {
                vassalId = vassalId ?? source.vassalId,
                policy = source.policy,
                discontent = Math.Max(0, Math.Min(100, source.discontent)),
                powerRatio = source.powerRatio,
                hasExistingOverlord = source.hasExistingOverlord,
                overlordPrestigeHigher = source.overlordPrestigeHigher,
                isAdjacent = source.isAdjacent,
                sharesEnemy = source.sharesEnemy,
                warPressure = source.warPressure
            };
        }

        // Read-only realm snapshot. All values are derived from the canonical faction roster;
        // this does not advance ticks, change tribute, or alter rebellion rules.
        public PrototypeRealmPoliticalSummary GetRealmPoliticalSummary(string factionId)
        {
            var summary = new PrototypeRealmPoliticalSummary { requestedFactionId = factionId };
            string rootId = GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId)) return summary;
            summary.sovereignFactionId = rootId;
            long loyaltyTotal = 0;
            long discontentTotal = 0;
            int vassalCount = 0;
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction member = factions[i];
                if (member == null || member.isEliminated || GetPoliticalRoot(member.factionId) != rootId)
                    continue;
                summary.realmMemberCount++;
                if (member.IsIndependent) summary.independentFactionCount++;
                summary.controlledSettlementTotal += Math.Max(0, member.controlledSettlements);
                summary.controlledRegionTotal += Math.Max(0, member.controlledRegions);
                summary.prestigeTotal += Math.Max(0, member.prestige);
                if (member.factionId == rootId) continue;
                int discontent = GetVassalDiscontent(member.factionId);
                int loyalty = 100 - discontent;
                vassalCount++;
                loyaltyTotal += loyalty;
                discontentTotal += discontent;
                switch (PrototypeVassalRules.GetVassalState(discontent))
                {
                    case PrototypeVassalState.Loyal: summary.loyalVassalCount++; break;
                    case PrototypeVassalState.Restless: summary.restlessVassalCount++; break;
                    case PrototypeVassalState.Disloyal: summary.disloyalVassalCount++; break;
                    case PrototypeVassalState.Rebellion: summary.rebelliousVassalCount++; break;
                }
                if (member.overlordId == rootId) summary.directVassalCount++;
            }
            if (vassalCount > 0)
            {
                summary.averageVassalLoyalty = (int)(loyaltyTotal / vassalCount);
                summary.averageVassalDiscontent = (int)(discontentTotal / vassalCount);
            }
            return summary;
        }

        public List<PrototypeFaction> CreateSaveCopy()
        {
            var copy = new List<PrototypeFaction>(factions.Count);
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction f = factions[i];
                if (f == null) { copy.Add(null); continue; }
                copy.Add(new PrototypeFaction {
                    factionId = f.factionId, isPlayer = f.isPlayer, isEliminated = f.isEliminated,
                    rulerId = f.rulerId, reignNumber = f.reignNumber,
                    previousRulerIds = f.previousRulerIds == null ? new List<string>() : new List<string>(f.previousRulerIds),
                    overlordId = f.overlordId,
                    rank = f.rank, prestige = f.prestige,
                    controlledSettlements = f.controlledSettlements, controlledRegions = f.controlledRegions,
                    selectedFamilyHeraldryId = f.selectedFamilyHeraldryId,
                    relations = CloneRelations(f.relations),
                    vassalTerms = CloneVassalTerms(f.vassalTerms, f.factionId),
                    profile = f.profile == null ? new PrototypeRulerProfile() : new PrototypeRulerProfile {
                        settlements = f.profile.settlements, regionsControlled = f.profile.regionsControlled,
                        prestige = f.profile.prestige, familyHeirlooms = f.profile.familyHeirlooms,
                        imperialHeirlooms = f.profile.imperialHeirlooms
                    }
                });
            }
            return copy;
        }

        public bool SetFactionProgress(string factionId, int settlements, int regions, int prestige,
            int familyHeirlooms, int imperialHeirlooms)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null || faction.isEliminated) return false;
            faction.controlledSettlements = Math.Max(0, settlements);
            faction.controlledRegions = Math.Max(0, regions);
            faction.prestige = Math.Max(0, prestige);
            if (faction.profile == null) faction.profile = new PrototypeRulerProfile();
            faction.profile.settlements = faction.controlledSettlements;
            faction.profile.regionsControlled = faction.controlledRegions;
            faction.profile.prestige = faction.prestige;
            faction.profile.familyHeirlooms = Math.Max(0, familyHeirlooms);
            faction.profile.imperialHeirlooms = Math.Max(0, imperialHeirlooms);
            faction.rank = PrototypeVassalRules.GetRulerRank(faction.profile);
            return true;
        }

        public void RefreshRank(string factionId)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null || faction.isEliminated) return;
            if (faction.profile == null) faction.profile = new PrototypeRulerProfile();
            faction.profile.settlements = Math.Max(0, faction.controlledSettlements);
            faction.profile.regionsControlled = Math.Max(0, faction.controlledRegions);
            faction.profile.prestige = Math.Max(0, faction.prestige);
            faction.rank = PrototypeVassalRules.GetRulerRank(faction.profile);
        }

        public void RefreshAllRanks()
        {
            for (int i = 0; i < factions.Count; i++)
                if (factions[i] != null) RefreshRank(factions[i].factionId);
        }

        public int CountIndependentFactions()
        {
            int count = 0;
            for (int i = 0; i < factions.Count; i++)
                if (factions[i] != null && !factions[i].isEliminated && factions[i].IsIndependent) count++;
            return count;
        }

        public int CountFactionsAtRank(PrototypeRulerRank rank)
        {
            int count = 0;
            for (int i = 0; i < factions.Count; i++)
                if (factions[i] != null && !factions[i].isEliminated && factions[i].rank == rank) count++;
            return count;
        }

        public bool TryAcceptVassal(string overlordId, string candidateId,
            PrototypeVassalRecord relationship, out int acceptanceScore, out string reason)
        {
            acceptanceScore = 0;
            PrototypeFaction overlord = Find(overlordId);
            PrototypeFaction candidate = Find(candidateId);
            if (overlord == null || candidate == null || overlord == candidate ||
                overlord.isEliminated || candidate.isEliminated)
            {
                reason = "Unknown faction or self-vassalage.";
                return false;
            }
            if (!candidate.IsIndependent)
            {
                reason = "Candidate already belongs to another overlord.";
                return false;
            }
            if (WouldCreateCycle(overlordId, candidateId))
            {
                reason = "This relationship would create a political hierarchy cycle.";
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
            candidate.vassalTerms = CloneVassalTerms(relationship, candidateId);
            candidate.vassalTerms.hasExistingOverlord = false;
            candidate.vassalTerms.overlordPrestigeHigher = false;
            reason = "Vassal relationship established.";
            return true;
        }

        public bool TryReplaceRuler(string factionId, string successorRulerId, out string reason)
        {
            reason = string.Empty;
            PrototypeFaction faction = Find(factionId);
            if (faction == null || faction.isEliminated)
            {
                reason = "Ruler succession requires a living faction.";
                return false;
            }
            if (string.IsNullOrEmpty(successorRulerId) || successorRulerId == faction.rulerId ||
                faction.previousRulerIds == null || faction.previousRulerIds.Contains(successorRulerId))
            {
                reason = "The successor ruler identity is empty or has already reigned in this faction.";
                return false;
            }
            if (faction.reignNumber < 1 || faction.reignNumber == int.MaxValue)
            {
                reason = "The faction reign counter is invalid or exhausted.";
                return false;
            }
            if (!string.IsNullOrEmpty(faction.rulerId))
                faction.previousRulerIds.Add(faction.rulerId);
            faction.rulerId = successorRulerId;
            faction.reignNumber++;
            reason = "Ruler succeeded; faction identity, holdings, hierarchy and campaign progress were preserved.";
            return true;
        }

        public int GetPoliticalInfluence(string factionId)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null || faction.isEliminated) return 0;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int rankWeight = faction.rank == PrototypeRulerRank.King ? balance.kingPoliticalInfluenceBonus :
                faction.rank == PrototypeRulerRank.GrandLord ? balance.grandLordPoliticalInfluenceBonus : 0;
            int vassalWeight = CountVassals(factionId) * balance.politicalInfluencePerVassal;
            return Math.Max(0, faction.controlledSettlements) * balance.politicalInfluencePerSettlement +
                Math.Max(0, faction.controlledRegions) * balance.politicalInfluencePerRegion +
                Math.Max(0, faction.prestige) / Math.Max(1, balance.politicalInfluencePrestigeDivisor) +
                rankWeight + vassalWeight;
        }

        public int GetRealmPoliticalInfluence(string factionId)
        {
            string rootId = GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId)) return 0;
            int total = 0;
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction member = factions[i];
                if (member == null || member.isEliminated ||
                    GetPoliticalRoot(member.factionId) != rootId) continue;
                total += GetPoliticalInfluence(member.factionId);
            }
            return total;
        }

        public float GetVassalInfluenceRatio(string vassalId)
        {
            PrototypeFaction vassal = Find(vassalId);
            if (vassal == null || string.IsNullOrEmpty(vassal.overlordId)) return 0f;
            return GetPoliticalInfluence(vassalId) /
                (float)Math.Max(1, GetPoliticalInfluence(vassal.overlordId));
        }

        public List<string> ReconcileAiRealmStability()
        {
            var events = new List<string>();
            RefreshAllRanks();
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction vassal = factions[i];
                if (vassal == null || vassal.isPlayer || vassal.isEliminated ||
                    string.IsNullOrEmpty(vassal.overlordId) || vassal.vassalTerms == null) continue;
                PrototypeFaction overlord = Find(vassal.overlordId);
                if (overlord == null || overlord.isPlayer || overlord.isEliminated) continue;

                int overlordHoldings = Math.Max(1, overlord.controlledSettlements);
                int vassalHoldings = Math.Max(1, vassal.controlledSettlements);
                vassal.vassalTerms.powerRatio = overlordHoldings / (float)vassalHoldings;
                vassal.vassalTerms.overlordPrestigeHigher = overlord.prestige > vassal.prestige;
                float influenceRatio = GetVassalInfluenceRatio(vassal.factionId);
                int realmInfluence = GetRealmPoliticalInfluence(overlord.factionId);

                int discontent = vassal.vassalTerms.discontent;
                if (discontent >= PrototypeCampaignBalanceSettings.Current.vassalGenerousPolicyDiscontentThreshold && vassal.vassalTerms.policy != PrototypeTributePolicy.Generous)
                {
                    vassal.vassalTerms.policy = PrototypeTributePolicy.Generous;
                    events.Add(overlord.factionId + " granted generous tribute terms to calm " +
                        vassal.factionId + " (discontent " + discontent + ").");
                }
                else if (discontent <= PrototypeCampaignBalanceSettings.Current.vassalStandardPolicyDiscontentThreshold && vassal.vassalTerms.policy == PrototypeTributePolicy.Generous)
                {
                    vassal.vassalTerms.policy = PrototypeTributePolicy.Standard;
                    events.Add(overlord.factionId + " restored standard tribute from " + vassal.factionId + ".");
                }

                if (discontent >= PrototypeCampaignBalanceSettings.Current.vassalPeacefulReleaseDiscontentThreshold &&
                    (vassal.vassalTerms.powerRatio < PrototypeCampaignBalanceSettings.Current.vassalPeacefulReleasePowerRatioThreshold ||
                     influenceRatio >= PrototypeCampaignBalanceSettings.Current.vassalPeacefulReleaseInfluenceRatioThreshold))
                {
                    string overlordId = overlord.factionId;
                    if (ReleaseVassal(overlordId, vassal.factionId))
                        events.Add(vassal.factionId + " secured peaceful independence from " +
                            overlordId + " (vassal influence " +
                            (int)Math.Round(influenceRatio * 100f, MidpointRounding.ToEven) + "%; realm influence " +
                            realmInfluence + ").");
                }
            }
            return events;
        }

        public List<string> ReconcileVassalCapacity()
        {
            var released = new List<string>();
            RefreshAllRanks();
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction overlord = factions[i];
                if (overlord == null || overlord.isEliminated) continue;
                int capacity = PrototypeVassalRules.GetMaxVassals(overlord.rank);
                while (CountVassals(overlord.factionId) > capacity)
                {
                    List<PrototypeFaction> vassals = GetDirectVassals(overlord.factionId);
                    if (vassals.Count == 0) break;
                    vassals.Sort((x, y) => {
                        int discontentX = x.vassalTerms == null ? 0 : x.vassalTerms.discontent;
                        int discontentY = y.vassalTerms == null ? 0 : y.vassalTerms.discontent;
                        int compare = discontentY.CompareTo(discontentX);
                        if (compare != 0) return compare;
                        int influenceX = GetPoliticalInfluence(x.factionId);
                        int influenceY = GetPoliticalInfluence(y.factionId);
                        compare = influenceX.CompareTo(influenceY);
                        return compare != 0 ? compare : string.CompareOrdinal(y.factionId, x.factionId);
                    });
                    string releasedId = vassals[0].factionId;
                    if (!ReleaseVassal(overlord.factionId, releasedId)) break;
                    released.Add(releasedId);
                }
            }
            return released;
        }

        public bool TryAcceptDefeatedVassal(string overlordId, string defeatedId,
            int warScore, bool sharesFrontier, out int acceptanceScore, out string reason)
        {
            acceptanceScore = 0;
            PrototypeFaction overlord = Find(overlordId);
            PrototypeFaction defeated = Find(defeatedId);
            if (warScore < 35 || overlord == null || defeated == null ||
                overlord.isEliminated || defeated.isEliminated ||
                !overlord.IsIndependent || !defeated.IsIndependent)
            {
                reason = "Defeat terms do not meet sovereign submission conditions.";
                return false;
            }
            float powerRatio = Math.Max(1, overlord.controlledSettlements) /
                (float)Math.Max(1, defeated.controlledSettlements);
            var terms = new PrototypeVassalRecord {
                vassalId = defeatedId, policy = PrototypeTributePolicy.Generous,
                discontent = warScore >= 75 ? 10 : warScore >= 55 ? 18 : 28,
                powerRatio = powerRatio, hasExistingOverlord = false,
                overlordPrestigeHigher = overlord.prestige > defeated.prestige,
                isAdjacent = sharesFrontier, sharesEnemy = false, warPressure = 50f
            };
            return TryAcceptVassal(overlordId, defeatedId, terms, out acceptanceScore, out reason);
        }

        public bool TickVassalHour(string vassalId, PrototypeResourceBundle hourlyProduction,
            out PrototypeVassalTickResult tickResult)
        {
            tickResult = default(PrototypeVassalTickResult);
            PrototypeFaction vassal = Find(vassalId);
            if (vassal == null || string.IsNullOrEmpty(vassal.overlordId) || vassal.vassalTerms == null)
                return false;
            tickResult = PrototypeVassalRules.TickHour(vassal.vassalTerms, hourlyProduction);
            vassal.vassalTerms.discontent = tickResult.nextDiscontent;
            return true;
        }

        public bool SetVassalPolicy(string overlordId, string vassalId, PrototypeTributePolicy policy)
        {
            PrototypeFaction vassal = Find(vassalId);
            if (vassal == null || vassal.overlordId != overlordId || vassal.vassalTerms == null ||
                !Enum.IsDefined(typeof(PrototypeTributePolicy), policy)) return false;
            vassal.vassalTerms.policy = policy;
            return true;
        }

        public bool ReleaseVassal(string overlordId, string vassalId)
        {
            PrototypeFaction candidate = Find(vassalId);
            if (candidate == null || candidate.overlordId != overlordId) return false;
            candidate.overlordId = string.Empty;
            candidate.vassalTerms = null;
            return true;
        }

        public bool CanReestablishEliminatedFaction(string factionId, string successorRulerId)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null || !faction.isEliminated || string.IsNullOrEmpty(successorRulerId) ||
                faction.reignNumber == int.MaxValue || faction.previousRulerIds == null ||
                successorRulerId == faction.rulerId || faction.previousRulerIds.Contains(successorRulerId))
                return false;
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction other = factions[i];
                if (other != null && other != faction && !other.isEliminated &&
                    other.rulerId == successorRulerId) return false;
            }
            return true;
        }

        public bool TryReestablishEliminatedFaction(string factionId, string successorRulerId,
            int settlements, int regions, int prestige, int familyHeirlooms, int imperialHeirlooms)
        {
            if (!CanReestablishEliminatedFaction(factionId, successorRulerId)) return false;
            PrototypeFaction faction = Find(factionId);
            faction.isEliminated = false;
            faction.overlordId = string.Empty;
            faction.vassalTerms = null;
            faction.rulerId = successorRulerId;
            faction.reignNumber++;
            faction.controlledSettlements = Math.Max(1, settlements);
            faction.controlledRegions = Math.Max(1, regions);
            faction.prestige = Math.Max(0, prestige);
            faction.profile = new PrototypeRulerProfile {
                settlements = faction.controlledSettlements,
                regionsControlled = faction.controlledRegions,
                prestige = faction.prestige,
                familyHeirlooms = Math.Max(0, familyHeirlooms),
                imperialHeirlooms = Math.Max(0, imperialHeirlooms)
            };
            faction.rank = PrototypeVassalRules.GetRulerRank(faction.profile);
            return true;
        }

        public bool MarkEliminated(string factionId)
        {
            PrototypeFaction faction = Find(factionId);
            if (faction == null || faction.isEliminated) return false;
            List<PrototypeFaction> vassals = GetDirectVassals(factionId);
            for (int i = 0; i < vassals.Count; i++)
            {
                vassals[i].overlordId = string.Empty;
                vassals[i].vassalTerms = null;
            }
            if (!string.IsNullOrEmpty(faction.overlordId))
                ReleaseVassal(faction.overlordId, factionId);
            faction.overlordId = string.Empty;
            faction.vassalTerms = null;
            faction.isEliminated = true;
            faction.controlledSettlements = 0;
            faction.controlledRegions = 0;
            faction.rank = PrototypeRulerRank.Lord;
            if (faction.profile == null) faction.profile = new PrototypeRulerProfile();
            faction.profile.settlements = 0;
            faction.profile.regionsControlled = 0;
            return true;
        }

        public List<string> GetIntegrityIssues(bool allowEliminatedPlayer = false)
        {
            var issues = new List<string>();
            var ids = new HashSet<string>();
            int playerCount = 0;
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction faction = factions[i];
                if (faction == null)
                {
                    issues.Add("Faction entry " + i + " is null.");
                    continue;
                }
                if (string.IsNullOrEmpty(faction.factionId) || !ids.Add(faction.factionId))
                    issues.Add("Faction ID is empty or duplicated: " + (faction.factionId ?? "<null>") + ".");
                if (!Enum.IsDefined(typeof(PrototypeRulerRank), faction.rank) ||
                    faction.reignNumber < 1 || string.IsNullOrEmpty(faction.rulerId) ||
                    faction.previousRulerIds == null || faction.previousRulerIds.Contains(faction.rulerId) ||
                    faction.previousRulerIds.Exists(string.IsNullOrEmpty) ||
                    new HashSet<string>(faction.previousRulerIds).Count != faction.previousRulerIds.Count ||
                    faction.prestige < 0 || faction.controlledSettlements < 0 ||
                    faction.controlledRegions < 0)
                    issues.Add((faction.factionId ?? "<null>") + " has invalid rank or negative campaign progress.");
                if (faction.isPlayer)
                {
                    playerCount++;
                    if (faction.factionId != "PLAYER" || (faction.isEliminated && !allowEliminatedPlayer))
                        issues.Add((faction.factionId ?? "<null>") + " has an invalid player identity or status.");
                }
                if (faction.profile == null || faction.profile.settlements < 0 ||
                    faction.profile.regionsControlled < 0 || faction.profile.prestige < 0 ||
                    faction.profile.familyHeirlooms < 0 || faction.profile.imperialHeirlooms < 0)
                    issues.Add((faction.factionId ?? "<null>") + " has invalid ruler profile values.");
                if (faction.relations != null)
                {
                    var relationTargets = new HashSet<string>();
                    for (int relationIndex = 0; relationIndex < faction.relations.Count; relationIndex++)
                    {
                        PrototypeFactionRelation relation = faction.relations[relationIndex];
                        if (relation == null || string.IsNullOrEmpty(relation.factionId) ||
                            relation.factionId == faction.factionId || !relationTargets.Add(relation.factionId) ||
                            relation.opinion < -100 || relation.opinion > 100 || relation.trust < 0 ||
                            relation.trust > 100 || relation.grievance < 0 || relation.grievance > 100)
                            issues.Add((faction.factionId ?? "<null>") + " has invalid diplomatic relationship data.");
                    }
                }
                if (faction.vassalTerms != null &&
                    (!Enum.IsDefined(typeof(PrototypeTributePolicy), faction.vassalTerms.policy) ||
                     faction.vassalTerms.discontent < 0 || faction.vassalTerms.discontent > 100 ||
                     float.IsNaN(faction.vassalTerms.powerRatio) ||
                     float.IsInfinity(faction.vassalTerms.powerRatio) || faction.vassalTerms.powerRatio < 0f ||
                     float.IsNaN(faction.vassalTerms.warPressure) ||
                     float.IsInfinity(faction.vassalTerms.warPressure) ||
                     faction.vassalTerms.warPressure < 0f || faction.vassalTerms.warPressure > 50f))
                    issues.Add((faction.factionId ?? "<null>") + " has invalid vassal terms.");
            }
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction faction = factions[i];
                if (faction == null || string.IsNullOrEmpty(faction.factionId)) continue;
                if (faction.isEliminated &&
                    (!string.IsNullOrEmpty(faction.overlordId) || faction.vassalTerms != null))
                    issues.Add(faction.factionId + " is eliminated but retains vassal links.");
                if (string.IsNullOrEmpty(faction.overlordId))
                {
                    if (faction.vassalTerms != null)
                        issues.Add(faction.factionId + " has vassal terms without an overlord.");
                    continue;
                }
                PrototypeFaction parent = Find(faction.overlordId);
                if (parent == null || parent.isEliminated || parent == faction)
                    issues.Add(faction.factionId + " has an invalid overlord link.");
                if (faction.vassalTerms == null ||
                    (!string.IsNullOrEmpty(faction.vassalTerms.vassalId) &&
                     faction.vassalTerms.vassalId != faction.factionId))
                    issues.Add(faction.factionId + " has missing or mismatched vassal terms.");
                if (string.IsNullOrEmpty(GetPoliticalRoot(faction.factionId)))
                    issues.Add(faction.factionId + " belongs to a cyclic or broken hierarchy chain.");
            }
            if (playerCount != 1)
                issues.Add("Faction hierarchy must contain exactly one player faction.");
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction overlord = factions[i];
                if (overlord == null || overlord.isEliminated) continue;
                if (overlord.profile != null &&
                    (overlord.profile.settlements != overlord.controlledSettlements ||
                     overlord.profile.regionsControlled != overlord.controlledRegions ||
                     overlord.profile.prestige != overlord.prestige ||
                     PrototypeVassalRules.GetRulerRank(overlord.profile) != overlord.rank))
                    issues.Add(overlord.factionId + " has inconsistent ruler progress and rank fields.");
            }
            return issues;
        }

        public bool Restore(List<PrototypeFaction> savedFactions)
        {
            LastRestoreFailureReason = string.Empty;
            if (savedFactions == null || savedFactions.Count < 2 || savedFactions.Count > 100)
                return RejectRestore("Saved faction roster count must be between 2 and 100.");
            var ids = new HashSet<string>();
            for (int i = 0; i < savedFactions.Count; i++)
            {
                PrototypeFaction faction = savedFactions[i];
                if (faction == null || string.IsNullOrEmpty(faction.factionId) || !ids.Add(faction.factionId))
                    return RejectRestore("Faction entry is null or has an empty/duplicate faction ID.");
                if (!Enum.IsDefined(typeof(PrototypeRulerRank), faction.rank) ||
                    faction.reignNumber < 0 ||
                    (!string.IsNullOrEmpty(faction.rulerId) &&
                     ((faction.previousRulerIds != null && faction.previousRulerIds.Contains(faction.rulerId)) ||
                      (faction.previousRulerIds != null && faction.previousRulerIds.Exists(string.IsNullOrEmpty)))) ||
                    (faction.previousRulerIds != null &&
                     new HashSet<string>(faction.previousRulerIds).Count != faction.previousRulerIds.Count) ||
                    faction.prestige < 0 || faction.controlledSettlements < 0 ||
                    faction.controlledRegions < 0 ||
                    (faction.isPlayer && faction.factionId != "PLAYER"))
                    return RejectRestore("Faction rank, ruler history, progress, or player identity is invalid.");
                if (faction.profile != null &&
                    (faction.profile.settlements < 0 || faction.profile.regionsControlled < 0 ||
                     faction.profile.prestige < 0 || faction.profile.familyHeirlooms < 0 ||
                     faction.profile.imperialHeirlooms < 0))
                    return RejectRestore("Ruler profile contains negative progress values.");
                if (faction.profile != null &&
                    (faction.profile.settlements != faction.controlledSettlements ||
                     faction.profile.regionsControlled != faction.controlledRegions ||
                     faction.profile.prestige != faction.prestige ||
                     PrototypeVassalRules.GetRulerRank(faction.profile) != faction.rank))
                    return RejectRestore("Ruler profile and canonical faction progress/rank do not match.");
                if (faction.relations != null)
                {
                    var relationTargets = new HashSet<string>();
                    for (int relationIndex = 0; relationIndex < faction.relations.Count; relationIndex++)
                    {
                        PrototypeFactionRelation relation = faction.relations[relationIndex];
                        if (relation == null || string.IsNullOrEmpty(relation.factionId) ||
                            relation.factionId == faction.factionId || !relationTargets.Add(relation.factionId) ||
                            relation.opinion < -100 || relation.opinion > 100 || relation.trust < 0 ||
                            relation.trust > 100 || relation.grievance < 0 || relation.grievance > 100)
                            return RejectRestore("Faction diplomatic relation data is invalid.");
                    }
                }
                if (faction.vassalTerms != null &&
                    (!Enum.IsDefined(typeof(PrototypeTributePolicy), faction.vassalTerms.policy) ||
                     faction.vassalTerms.discontent < 0 || faction.vassalTerms.discontent > 100 ||
                     float.IsNaN(faction.vassalTerms.powerRatio) ||
                     float.IsInfinity(faction.vassalTerms.powerRatio) || faction.vassalTerms.powerRatio < 0f ||
                     float.IsNaN(faction.vassalTerms.warPressure) ||
                     float.IsInfinity(faction.vassalTerms.warPressure) ||
                     faction.vassalTerms.warPressure < 0f || faction.vassalTerms.warPressure > 50f))
                    return RejectRestore("Faction vassal terms contain invalid policy or numeric values.");
            }
            int playerCount = 0;
            for (int i = 0; i < savedFactions.Count; i++)
            {
                PrototypeFaction faction = savedFactions[i];
                if (faction.isPlayer)
                {
                    playerCount++;
                    if (faction.factionId != "PLAYER") return RejectRestore("Faction player identity is inconsistent.");
                }
                if (faction.relations != null)
                {
                    for (int relationIndex = 0; relationIndex < faction.relations.Count; relationIndex++)
                    {
                        PrototypeFactionRelation relation = faction.relations[relationIndex];
                        if (relation != null && !ids.Contains(relation.factionId)) return RejectRestore("Faction relation references a faction missing from the saved roster.");
                    }
                }
                string parent = faction.overlordId;
                if (faction.isEliminated && (!string.IsNullOrEmpty(parent) ||
                    (faction.vassalTerms != null && !IsEmptySerializedVassalTerms(faction.vassalTerms)) ||
                    faction.controlledSettlements != 0 || faction.controlledRegions != 0))
                    return RejectRestore("Eliminated faction retains political links or territorial holdings.");
                if (!string.IsNullOrEmpty(parent))
                {
                    PrototypeFaction savedParent = savedFactions.Find(x => x != null && x.factionId == parent);
                    if (!ids.Contains(parent) || savedParent == null || savedParent.isEliminated || parent == faction.factionId ||
                        faction.vassalTerms == null ||
                        (!string.IsNullOrEmpty(faction.vassalTerms.vassalId) &&
                         faction.vassalTerms.vassalId != faction.factionId)) return RejectRestore("Faction overlord or vassal record is missing, invalid, or inconsistent.");
                    string cursor = parent;
                    var visited = new HashSet<string> { faction.factionId };
                    while (!string.IsNullOrEmpty(cursor))
                    {
                        if (!visited.Add(cursor)) return RejectRestore("Faction hierarchy contains a cycle or broken ancestor link.");
                        PrototypeFaction ancestor = savedFactions.Find(x => x != null && x.factionId == cursor);
                        if (ancestor == null) return RejectRestore("Faction has vassal terms without an overlord.");
                        cursor = ancestor.overlordId;
                    }
                }
                else if (faction.vassalTerms != null && !IsEmptySerializedVassalTerms(faction.vassalTerms))
                    return RejectRestore("Independent faction retains active vassal terms: " + faction.factionId + ".");
            }
            if (playerCount != 1)
                return RejectRestore("Saved hierarchy does not contain exactly one player faction.");
            // Existing vassals remain valid after an overlord loses rank; capacity only
            // limits new submissions and must not invalidate an established save.
            factions = new List<PrototypeFaction>();
            for (int i = 0; i < savedFactions.Count; i++)
            {
                PrototypeFaction source = savedFactions[i];
                if (source == null) return RejectRestore("Saved faction hierarchy failed an integrity rule.");
                PrototypeFaction clone = new PrototypeFaction {
                    factionId = source.factionId, isPlayer = source.isPlayer, isEliminated = source.isEliminated,
                    rulerId = string.IsNullOrEmpty(source.rulerId) ? source.factionId + "_RULER_001" : source.rulerId,
                    reignNumber = source.reignNumber < 1 ? 1 : source.reignNumber,
                    previousRulerIds = source.previousRulerIds == null ? new List<string>() : new List<string>(source.previousRulerIds),
                    overlordId = source.overlordId,
                    rank = source.rank, prestige = source.prestige,
                    controlledSettlements = source.controlledSettlements, controlledRegions = source.controlledRegions,
                    selectedFamilyHeraldryId = source.selectedFamilyHeraldryId,
                    relations = CloneRelations(source.relations),
                    vassalTerms = string.IsNullOrEmpty(source.overlordId)
                        ? null : CloneVassalTerms(source.vassalTerms, source.factionId),
                    profile = source.profile == null ? new PrototypeRulerProfile() : new PrototypeRulerProfile {
                        settlements = source.profile.settlements, regionsControlled = source.profile.regionsControlled,
                        prestige = source.profile.prestige, familyHeirlooms = source.profile.familyHeirlooms,
                        imperialHeirlooms = source.profile.imperialHeirlooms
                    }
                };
                factions.Add(clone);
            }
            return true;
        }

        // Unity JsonUtility can materialize a null inline serializable class as an
        // empty default instance. Treat only that exact empty shape as null when an
        // independent faction has no overlord; meaningful orphaned terms remain invalid.
        private static bool IsEmptySerializedVassalTerms(PrototypeVassalRecord terms)
        {
            if (terms == null) return true;
            bool defaultPowerRatio = terms.powerRatio == 0f ||
                Math.Abs(terms.powerRatio - 1f) <= 0.0001f;
            return string.IsNullOrEmpty(terms.vassalId) &&
                terms.policy == PrototypeTributePolicy.Standard &&
                terms.discontent == 0 && defaultPowerRatio &&
                !terms.hasExistingOverlord && !terms.overlordPrestigeHigher &&
                !terms.isAdjacent && !terms.sharesEnemy && terms.warPressure == 0f;
        }

        private bool RejectRestore(string reason)
        {
            LastRestoreFailureReason = reason;
            return false;
        }

    }
}
