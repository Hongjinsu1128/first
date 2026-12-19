using System;
using System.Collections.Generic;

namespace Eldoria
{
    public enum PrototypeTreatyType { None, NonAggression, TradePact, Alliance }

    [Serializable]
    public sealed class PrototypeDiplomacyRelation
    {
        public string factionA;
        public string factionB;
        public int relationScore;
        public PrototypeTreatyType treaty;
        public int startTurn;
        public int endTurn;
        public int lastInteractionTurn;
        public int lastWarConclusionTurn = -1;
    }

    [Serializable]
    public sealed class PrototypeDiplomacySystem
    {
        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        public List<PrototypeDiplomacyRelation> relations =
            new List<PrototypeDiplomacyRelation>();

        public IReadOnlyList<PrototypeDiplomacyRelation> Relations => relations;

        private static string PairKey(string a, string b)
        {
            return string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
        }

        private PrototypeDiplomacyRelation FindRelation(string a, string b)
        {
            string key = PairKey(a, b);
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation r = relations[i];
                if (r != null && PairKey(r.factionA, r.factionB) == key) return r;
            }
            return null;
        }

        private static int GetElapsedTurns(int currentTurn, int previousTurn)
        {
            long elapsed = (long)currentTurn - previousTurn;
            if (elapsed <= 0L) return 0;
            return elapsed > int.MaxValue ? int.MaxValue : (int)elapsed;
        }

        private static int GetRemainingTurns(int endTurn, int currentTurn)
        {
            long remaining = (long)endTurn - currentTurn;
            if (remaining <= 0L) return 0;
            return remaining > int.MaxValue ? int.MaxValue : (int)remaining;
        }

        private static int GetTreatyEndTurn(int startTurn, PrototypeTreatyType treaty)
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int duration = treaty == PrototypeTreatyType.Alliance ? balance.allianceDurationHours : balance.otherTreatyDurationHours;
            long endTurn = (long)startTurn + duration;
            return endTurn > int.MaxValue ? int.MaxValue : (int)endTurn;
        }

        private PrototypeDiplomacyRelation GetOrCreate(string a, string b)
        {
            PrototypeDiplomacyRelation relation = FindRelation(a, b);
            if (relation != null) return relation;
            string first = string.CompareOrdinal(a, b) <= 0 ? a : b;
            string second = first == a ? b : a;
            relation = new PrototypeDiplomacyRelation {
                factionA=first, factionB=second, relationScore=0,
                treaty=PrototypeTreatyType.None, startTurn=-1, endTurn=-1, lastInteractionTurn=-1, lastWarConclusionTurn=-1
            };
            relations.Add(relation);
            return relation;
        }

        public int GetRelationScore(string factionA, string factionB)
        {
            PrototypeDiplomacyRelation relation = FindRelation(factionA, factionB);
            return relation == null ? 0 : relation.relationScore;
        }

        public PrototypeTreatyType GetTreaty(string factionA, string factionB, int currentTurn)
        {
            PrototypeDiplomacyRelation relation = FindRelation(factionA, factionB);
            if (relation == null || relation.treaty == PrototypeTreatyType.None ||
                relation.endTurn <= currentTurn) return PrototypeTreatyType.None;
            return relation.treaty;
        }

        public bool BlocksWar(string factionA, string factionB, int currentTurn)
        {
            return GetTreaty(factionA, factionB, currentTurn) != PrototypeTreatyType.None;
        }

        public bool TryOfferTreaty(PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory,
            PrototypeWarSystem wars, string proposerId, string targetId, PrototypeTreatyType treaty,
            int currentTurn, out int acceptanceScore, out string reason)
        {
            acceptanceScore = 0;
            PrototypeFaction proposer = hierarchy == null ? null : hierarchy.Find(proposerId);
            PrototypeFaction target = hierarchy == null ? null : hierarchy.Find(targetId);
            if (proposer == null || target == null || proposer == target ||
                proposer.isEliminated || target.isEliminated ||
                treaty == PrototypeTreatyType.None || !Enum.IsDefined(typeof(PrototypeTreatyType), treaty))
            {
                reason = "Invalid diplomatic target or treaty.";
                return false;
            }
            if (!proposer.IsIndependent || !target.IsIndependent)
            {
                reason = "Only independent sovereign rulers may negotiate external treaties.";
                return false;
            }
            if (hierarchy.GetPoliticalRoot(proposerId) == hierarchy.GetPoliticalRoot(targetId))
            {
                reason = "Factions under the same political root do not negotiate sovereign treaties.";
                return false;
            }
            if (wars != null && wars.GetActiveWar(proposerId, targetId) != null)
            {
                reason = "A peace treaty must end the active war before diplomatic treaties can be formed.";
                return false;
            }
            bool adjacent = territory != null && territory.AreFactionsAdjacent(proposerId, targetId);
            if (!adjacent)
            {
                reason = "This prototype treaty requires a shared land frontier.";
                return false;
            }

            PrototypeDiplomacyRelation relation = GetOrCreate(proposerId, targetId);
            bool sharedEnemy = wars != null && wars.SharesActiveEnemy(proposerId, targetId);
            int powerBonus = Clamp((int)Math.Round(
                (proposer.prestige - target.prestige) / (float)Math.Max(1, PrototypeCampaignBalanceSettings.Current.treatyPrestigeDivisor)),
                PrototypeCampaignBalanceSettings.Current.treatyPrestigeBonusMinimum,
                PrototypeCampaignBalanceSettings.Current.treatyPrestigeBonusMaximum);
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            acceptanceScore = relation.relationScore + balance.treatyBaseAcceptanceScore + powerBonus +
                (sharedEnemy ? balance.treatySharedEnemyAcceptanceBonus : 0);
            int threshold = treaty == PrototypeTreatyType.NonAggression ? balance.nonAggressionAcceptanceThreshold :
                treaty == PrototypeTreatyType.TradePact ? balance.tradePactAcceptanceThreshold : balance.allianceAcceptanceThreshold;
            if (acceptanceScore < threshold)
            {
                relation.relationScore = Clamp(relation.relationScore - PrototypeCampaignBalanceSettings.Current.rejectedTreatyRelationPenalty, -100, 100);
                relation.lastInteractionTurn = Math.Max(0, currentTurn);
                reason = "Treaty rejected. Acceptance score " + acceptanceScore + " / " + threshold + ".";
                return false;
            }

            relation.treaty = treaty;
            relation.startTurn = Math.Max(0, currentTurn);
            relation.endTurn = GetTreatyEndTurn(relation.startTurn, treaty);
            relation.lastInteractionTurn = relation.startTurn;
            relation.relationScore = Clamp(relation.relationScore + PrototypeCampaignBalanceSettings.Current.formedTreatyRelationBonus, -100, 100);
            reason = treaty + " formed until campaign turn " + relation.endTurn +
                " (acceptance score " + acceptanceScore + ").";
            return true;
        }

        public string RecordIndependence(string formerOverlordId, string independentFactionId,
            int currentTurn)
        {
            if (string.IsNullOrEmpty(formerOverlordId) ||
                string.IsNullOrEmpty(independentFactionId) ||
                formerOverlordId == independentFactionId)
                return "Invalid signatories for an independence relation.";

            int safeTurn = Math.Max(0, currentTurn);
            PrototypeDiplomacyRelation relation = GetOrCreate(
                formerOverlordId, independentFactionId);
            relation.relationScore = Clamp(relation.relationScore + PrototypeCampaignBalanceSettings.Current.independenceRelationBonus, -100, 100);
            relation.lastInteractionTurn = safeTurn;
            return independentFactionId + " established independent relations with " +
                formerOverlordId + " (relations " + relation.relationScore + ").";
        }

        public bool BreakTreaty(string factionA, string factionB, int currentTurn, out string reason)
        {
            PrototypeDiplomacyRelation relation = FindRelation(factionA, factionB);
            if (relation == null || GetTreaty(factionA, factionB, currentTurn) == PrototypeTreatyType.None)
            {
                reason = "No active treaty exists.";
                return false;
            }
            relation.treaty = PrototypeTreatyType.None;
            relation.endTurn = Math.Max(0, currentTurn);
            relation.lastInteractionTurn = Math.Max(0, currentTurn);
            relation.relationScore = Clamp(relation.relationScore - PrototypeCampaignBalanceSettings.Current.brokenTreatyRelationPenalty, -100, 100);
            reason = "Treaty broken. Relations deteriorated.";
            return true;
        }

        public void AdvanceHour(int currentTurn, PrototypeTerritoryWorld territory,
            PrototypeWarSystem wars, PrototypeFactionHierarchy hierarchy)
        {
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null) continue;
                if (relation.treaty != PrototypeTreatyType.None && relation.endTurn <= currentTurn)
                {
                    relation.treaty = PrototypeTreatyType.None;
                    relation.relationScore = Clamp(relation.relationScore - PrototypeCampaignBalanceSettings.Current.expiredTreatyRelationPenalty, -100, 100);
                }
                bool atWar = wars != null &&
                    wars.GetActiveWar(relation.factionA, relation.factionB) != null;
                bool adjacent = territory != null &&
                    territory.AreFactionsAdjacent(relation.factionA, relation.factionB);
                PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
                int driftInterval = atWar ? balance.wartimeRelationDriftInterval :
                    (adjacent ? balance.adjacentRelationDriftInterval : balance.distantRelationDriftInterval);
                if (GetElapsedTurns(currentTurn, relation.lastInteractionTurn) >= driftInterval)
                {
                    if (atWar)
                        relation.relationScore = Clamp(relation.relationScore + PrototypeCampaignBalanceSettings.Current.wartimeRelationDrift, -100, 100);
                    else if (adjacent)
                        relation.relationScore = Clamp(relation.relationScore + PrototypeCampaignBalanceSettings.Current.adjacentRelationDrift, -100, 100);
                    else if (relation.treaty == PrototypeTreatyType.None)
                        relation.relationScore = Clamp(relation.relationScore + PrototypeCampaignBalanceSettings.Current.distantRelationDrift, -100, 100);
                    relation.lastInteractionTurn = currentTurn;
                }
            }
            EvaluateAiTreaties(currentTurn, territory, wars, hierarchy);
        }

        public List<string> ReconcilePoliticalRelations(PrototypeFactionHierarchy hierarchy, int currentTurn)
        {
            var changes = new List<string>();
            if (hierarchy == null) return changes;
            for (int i = relations.Count - 1; i >= 0; i--)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null) { relations.RemoveAt(i); continue; }
                PrototypeFaction factionA = hierarchy.Find(relation.factionA);
                PrototypeFaction factionB = hierarchy.Find(relation.factionB);
                if (factionA == null || factionB == null ||
                    factionA.isEliminated || factionB.isEliminated)
                {
                    if (relation.treaty != PrototypeTreatyType.None)
                        changes.Add(relation.factionA + " and " + relation.factionB +
                            " lost their treaty after a signatory was eliminated.");
                    relations.RemoveAt(i);
                    continue;
                }
                if (relation.treaty == PrototypeTreatyType.None) continue;
                string rootA = hierarchy.GetPoliticalRoot(relation.factionA);
                string rootB = hierarchy.GetPoliticalRoot(relation.factionB);
                bool sameRealm = !string.IsNullOrEmpty(rootA) && rootA == rootB;
                bool lostSovereignty = !factionA.IsIndependent || !factionB.IsIndependent;
                if (!sameRealm && !lostSovereignty) continue;
                relation.treaty = PrototypeTreatyType.None;
                relation.endTurn = Math.Max(0, currentTurn);
                relation.relationScore = Clamp(relation.relationScore + PrototypeCampaignBalanceSettings.Current.sovereignRelationBonus, -100, 100);
                relation.lastInteractionTurn = Math.Max(0, currentTurn);
                changes.Add(relation.factionA + " and " + relation.factionB +
                    (sameRealm ? " ended sovereign treaties after entering the same realm." :
                    " ended sovereign treaties after a signatory lost independence."));
            }
            return changes;
        }

        public string RecordWarConclusion(string factionA, string factionB, int battleCount,
            bool whitePeace, int currentTurn)
        {
            if (string.IsNullOrEmpty(factionA) || string.IsNullOrEmpty(factionB) ||
                factionA == factionB)
                return "Invalid signatories for war conclusion diplomacy.";
            int safeTurn = Math.Max(0, currentTurn);
            int safeBattleCount = Math.Max(0, battleCount);
            PrototypeDiplomacyRelation relation = GetOrCreate(factionA, factionB);
            if (relation.lastWarConclusionTurn == safeTurn)
                return factionA + " and " + factionB + " already recorded a peace outcome this turn.";
            if (relation.treaty != PrototypeTreatyType.None)
            {
                relation.treaty = PrototypeTreatyType.None;
                relation.endTurn = safeTurn;
            }
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int impact = whitePeace ? balance.whitePeaceRelationImpact :
                Clamp(balance.costlyPeaceBaseImpact + safeBattleCount * balance.costlyPeacePerBattleImpact,
                    balance.costlyPeaceBaseImpact, balance.costlyPeaceMaximumImpact);
            relation.relationScore = Clamp(relation.relationScore - impact, -100, 100);
            relation.lastInteractionTurn = safeTurn;
            relation.lastWarConclusionTurn = safeTurn;
            return whitePeace
                ? factionA + " and " + factionB + " ended their war with a cold peace (relations " +
                    relation.relationScore + ")."
                : factionA + " and " + factionB + " signed a costly peace after " + safeBattleCount +
                    " battles (relations " + relation.relationScore + ").";
        }

        private void EvaluateAiTreaties(int currentTurn, PrototypeTerritoryWorld territory,
            PrototypeWarSystem wars, PrototypeFactionHierarchy hierarchy)
        {
            if (territory == null || hierarchy == null) return;
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction a = hierarchy.Factions[i];
                if (a == null || a.isPlayer || !a.IsIndependent) continue;
                List<string> neighbors = territory.GetAdjacentFactionIds(a.factionId);
                for (int n = 0; n < neighbors.Count; n++)
                {
                    PrototypeFaction b = hierarchy.Find(neighbors[n]);
                    if (b == null || b.isPlayer || !b.IsIndependent ||
                        (wars != null && wars.GetActiveWar(a.factionId, b.factionId) != null)) continue;
                    PrototypeDiplomacyRelation relation = GetOrCreate(a.factionId, b.factionId);
                    if (relation.treaty != PrototypeTreatyType.None && relation.endTurn > currentTurn) continue;
                    bool sharedEnemy = wars != null && wars.SharesActiveEnemy(a.factionId, b.factionId);
                    int doctrineA = GetDiplomaticDoctrine(a.factionId);
                    int doctrineB = GetDiplomaticDoctrine(b.factionId);
                    bool mercantile = doctrineA == 1 || doctrineB == 1;
                    bool martial = doctrineA == 3 || doctrineB == 3;
                    PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
                    int allianceThreshold = martial ? balance.aiAllianceThresholdMartial : balance.aiAllianceThresholdNormal;
                    int tradeThreshold = mercantile ? balance.aiTradeThresholdMercantile :
                        (martial ? balance.aiTradeThresholdMartial : balance.aiTradeThresholdNormal);
                    int nonAggressionThreshold = martial ? balance.aiNonAggressionThresholdMartial :
                        balance.aiNonAggressionThresholdNormal;
                    PrototypeTreatyType desired = sharedEnemy &&
                        relation.relationScore >= allianceThreshold
                        ? PrototypeTreatyType.Alliance
                        : relation.relationScore >= tradeThreshold ? PrototypeTreatyType.TradePact
                        : relation.relationScore >= nonAggressionThreshold
                            ? PrototypeTreatyType.NonAggression
                            : PrototypeTreatyType.None;
                    if (desired == PrototypeTreatyType.None) continue;
                    relation.treaty = desired;
                    relation.startTurn = Math.Max(0, currentTurn);
                    relation.endTurn = GetTreatyEndTurn(relation.startTurn, desired);
                    relation.lastInteractionTurn = relation.startTurn;
                }
            }
        }

        private static int GetDiplomaticDoctrine(string factionId)
        {
            unchecked
            {
                uint hash = 2166136261u;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++)
                        hash = (hash ^ factionId[i]) * 16777619u;
                return (int)(hash % 4u);
            }
        }

        public int GetTradeIncomeBonus(string factionId, int currentTurn)
        {
            int bonus = 0;
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null || (relation.factionA != factionId && relation.factionB != factionId) ||
                    GetTreaty(relation.factionA, relation.factionB, currentTurn) != PrototypeTreatyType.TradePact)
                    continue;
                bonus += PrototypeCampaignBalanceSettings.Current.tradeIncomePerPact;
            }
            return bonus;
        }

        public string GetSummaryForFaction(string factionId, int currentTurn)
        {
            int nap = 0, trade = 0, alliances = 0;
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null || (relation.factionA != factionId && relation.factionB != factionId)) continue;
                switch (GetTreaty(relation.factionA, relation.factionB, currentTurn))
                {
                    case PrototypeTreatyType.NonAggression: nap++; break;
                    case PrototypeTreatyType.TradePact: trade++; break;
                    case PrototypeTreatyType.Alliance: alliances++; break;
                }
            }
            return "TREATIES  NAP " + nap + "  |  TRADE " + trade + "  |  ALLIANCE " + alliances;
        }

        public string GetDetailedSummaryForFaction(string factionId, int currentTurn)
        {
            if (string.IsNullOrEmpty(factionId)) return "DIPLOMACY: invalid faction";
            var entries = new List<string>();
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null ||
                    (relation.factionA != factionId && relation.factionB != factionId)) continue;
                PrototypeTreatyType activeTreaty = GetTreaty(
                    relation.factionA, relation.factionB, currentTurn);
                if (activeTreaty == PrototypeTreatyType.None) continue;
                string partner = relation.factionA == factionId
                    ? relation.factionB : relation.factionA;
                int remaining = GetRemainingTurns(relation.endTurn, currentTurn);
                entries.Add(partner + " " + activeTreaty.ToString().ToUpperInvariant() +
                    " (REL " + relation.relationScore +
                    ", " + remaining + "H LEFT)");
            }
            entries.Sort(StringComparer.Ordinal);
            return entries.Count == 0 ? factionId + "  |  NO ACTIVE TREATIES" :
                factionId + "  |  " + string.Join("  |  ", entries.ToArray());
        }

        public List<string> GetIntegrityIssues(PrototypeFactionHierarchy hierarchy)
        {
            var issues = new List<string>();
            var keys = new HashSet<string>();
            if (hierarchy == null)
            {
                issues.Add("Diplomacy validation requires faction hierarchy.");
                return issues;
            }
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null)
                {
                    issues.Add("Diplomacy relation " + i + " is null.");
                    continue;
                }
                if (string.IsNullOrEmpty(relation.factionA) ||
                    string.IsNullOrEmpty(relation.factionB) ||
                    relation.factionA == relation.factionB ||
                    hierarchy.Find(relation.factionA) == null ||
                    hierarchy.Find(relation.factionB) == null ||
                    !keys.Add(PairKey(relation.factionA, relation.factionB)))
                    issues.Add("Diplomacy relation " + i + " has invalid or duplicate signatories.");
                if (relation.relationScore < -100 || relation.relationScore > 100 ||
                    !Enum.IsDefined(typeof(PrototypeTreatyType), relation.treaty) ||
                    relation.startTurn < -1 || relation.endTurn < -1 ||
                    relation.lastInteractionTurn < -1 || relation.lastWarConclusionTurn < -1 ||
                    (relation.treaty != PrototypeTreatyType.None &&
                     relation.endTurn <= relation.startTurn))
                    issues.Add("Diplomacy relation " + i + " has invalid timeline or score values.");
            }
            return issues;
        }

        public List<PrototypeDiplomacyRelation> CreateSaveCopy()
        {
            var copy = new List<PrototypeDiplomacyRelation>(relations.Count);
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation r = relations[i];
                copy.Add(r == null ? null : new PrototypeDiplomacyRelation {
                    factionA=r.factionA, factionB=r.factionB, relationScore=r.relationScore,
                    treaty=r.treaty, startTurn=r.startTurn, endTurn=r.endTurn,
                    lastInteractionTurn=r.lastInteractionTurn,
                    lastWarConclusionTurn=r.lastWarConclusionTurn
                });
            }
            return copy;
        }

        public bool Restore(List<PrototypeDiplomacyRelation> saved, PrototypeFactionHierarchy hierarchy)
        {
            if (saved == null || hierarchy == null) return false;
            var keys = new HashSet<string>();
            var copy = new List<PrototypeDiplomacyRelation>(saved.Count);
            for (int i = 0; i < saved.Count; i++)
            {
                PrototypeDiplomacyRelation r = saved[i];
                if (r == null || string.IsNullOrEmpty(r.factionA) || string.IsNullOrEmpty(r.factionB) ||
                    r.factionA == r.factionB || hierarchy.Find(r.factionA) == null ||
                    hierarchy.Find(r.factionB) == null || r.relationScore < -100 || r.relationScore > 100 ||
                    !Enum.IsDefined(typeof(PrototypeTreatyType), r.treaty) ||
                    r.startTurn < -1 || r.endTurn < -1 || r.lastInteractionTurn < -1 ||
                    r.lastWarConclusionTurn < -1 ||
                    (r.treaty != PrototypeTreatyType.None && r.endTurn <= r.startTurn) ||
                    !keys.Add(PairKey(r.factionA, r.factionB))) return false;
                copy.Add(new PrototypeDiplomacyRelation {
                    factionA=r.factionA, factionB=r.factionB, relationScore=r.relationScore,
                    treaty=r.treaty, startTurn=r.startTurn, endTurn=r.endTurn,
                    lastInteractionTurn=r.lastInteractionTurn,
                    lastWarConclusionTurn=r.lastWarConclusionTurn
                });
            }
            relations = copy;
            return true;
        }
    }
}
