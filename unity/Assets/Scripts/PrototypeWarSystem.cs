using System;
using System.Collections.Generic;

namespace Eldoria
{
    public enum PrototypeWarOutcome { Ongoing, AttackerVictory, DefenderVictory, WhitePeace }

    [Serializable]
    public sealed class PrototypeWarRecord
    {
        public string attackerId;
        public string defenderId;
        public int declaredTurn;
        public int endedTurn = -1;
        public int warScore;
        public int battleCount;
        public bool isActive = true;
        public PrototypeWarOutcome outcome = PrototypeWarOutcome.Ongoing;
    }

    public struct PrototypeAiWarDecision
    {
        public string attackerId;
        public string defenderId;
        public int attackerStrength;
        public int defenderStrength;
        public bool declared;
        public string reason;
    }

    /// <summary>
    /// Campaign war state and negotiated border settlement.
    /// Battle resolution remains owned by the combat layer and feeds AddWarScore.
    /// </summary>
    [Serializable]
    public sealed class PrototypeWarSystem
    {

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value)) return min;
            return Math.Max(min, Math.Min(max, value));
        }

        private static float Lerp(float from, float to, float amount)
        {
            amount = Clamp(amount, 0f, 1f);
            return from + (to - from) * amount;
        }

        private static bool Approximately(float a, float b)
        {
            return Math.Abs(b - a) < Math.Max(0.000001f * Math.Max(Math.Abs(a), Math.Abs(b)),
                float.Epsilon * 8f);
        }

        public List<PrototypeWarRecord> wars = new List<PrototypeWarRecord>();
        public IReadOnlyList<PrototypeWarRecord> Wars => wars;

        public PrototypeWarRecord GetActiveWar(string factionA, string factionB)
        {
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord w = wars[i];
                if (w == null || !w.isActive) continue;
                if ((w.attackerId == factionA && w.defenderId == factionB) ||
                    (w.attackerId == factionB && w.defenderId == factionA)) return w;
            }
            return null;
        }

        public bool DeclareWar(PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory,
            string attackerId, string defenderId, int turn, out string reason)
        {
            PrototypeFaction attacker = hierarchy == null ? null : hierarchy.Find(attackerId);
            PrototypeFaction defender = hierarchy == null ? null : hierarchy.Find(defenderId);
            if (attacker == null || defender == null || attacker == defender ||
                attacker.isEliminated || defender.isEliminated)
            {
                reason = "Unknown faction or invalid target.";
                return false;
            }
            if (!hierarchy.IsSovereign(attackerId) || !hierarchy.IsSovereign(defenderId))
            {
                reason = "Only independent sovereign rulers may declare external wars; vassals act through their political realm.";
                return false;
            }
            if (hierarchy.AreInSameRealm(attackerId, defenderId))
            {
                reason = "Factions under the same political root cannot declare war on each other.";
                return false;
            }
            if (GetActiveWar(attackerId, defenderId) != null)
            {
                reason = "These factions are already at war.";
                return false;
            }
            if (!attacker.isPlayer && GetActiveWarForFaction(hierarchy, attackerId) != null)
            {
                reason = "This sovereign already commands an active campaign front; conclude that war before opening another AI front.";
                return false;
            }
            if (!defender.isPlayer && GetActiveWarForFaction(hierarchy, defenderId) != null)
            {
                reason = "The opposing AI sovereign is already committed to another campaign front.";
                return false;
            }
            if (!HasSharedRealmFrontier(hierarchy, territory, attackerId, defenderId))
            {
                reason = "A declared border conflict requires adjacent territory within the two political realms.";
                return false;
            }
            wars.Add(new PrototypeWarRecord {
                attackerId=attackerId, defenderId=defenderId, declaredTurn=Math.Max(0, turn),
                warScore=0, battleCount=0, isActive=true, outcome=PrototypeWarOutcome.Ongoing
            });
            reason = "War declared along the shared frontier.";
            return true;
        }

        public List<string> ReconcileSovereignWars(PrototypeFactionHierarchy hierarchy, int currentTurn)
        {
            var changes = new List<string>();
            if (hierarchy == null) return changes;
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive) continue;
                PrototypeFaction attacker = hierarchy.Find(war.attackerId);
                PrototypeFaction defender = hierarchy.Find(war.defenderId);
                bool invalidSignatory = attacker == null || defender == null ||
                    attacker.isEliminated || defender.isEliminated ||
                    !hierarchy.IsSovereign(war.attackerId) || !hierarchy.IsSovereign(war.defenderId);
                bool sameRealm = !invalidSignatory &&
                    hierarchy.AreInSameRealm(war.attackerId, war.defenderId);
                if (!invalidSignatory && !sameRealm) continue;
                war.isActive = false;
                war.outcome = PrototypeWarOutcome.WhitePeace;
                war.endedTurn = Math.Max(war.declaredTurn, currentTurn);
                changes.Add(war.attackerId + " and " + war.defenderId +
                    (sameRealm ? " ended hostilities after entering the same political realm." :
                    " ended hostilities after a war signatory lost sovereign status."));
            }
            return changes;
        }

        public PrototypeWarRecord GetActiveWarForFaction(PrototypeFactionHierarchy hierarchy, string factionId)
        {
            if (hierarchy == null) return null;
            string rootId = hierarchy.GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId)) return null;

            // A war is an active front only when it is the primary war for both
            // sovereign realms. A player may queue several wars, but the opposing
            // sovereign must not mobilize a war that the player has not reached yet.
            PrototypeWarRecord primary = GetEarliestActiveWarForRoot(hierarchy, rootId);
            if (primary == null) return null;
            string opponentRoot = primary.attackerId == rootId
                ? primary.defenderId : primary.attackerId;
            return GetEarliestActiveWarForRoot(hierarchy, opponentRoot) == primary
                ? primary : null;
        }

        private PrototypeWarRecord GetEarliestActiveWarForRoot(
            PrototypeFactionHierarchy hierarchy, string rootId)
        {
            if (hierarchy == null || string.IsNullOrEmpty(rootId)) return null;
            PrototypeWarRecord primary = null;
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive ||
                    (war.attackerId != rootId && war.defenderId != rootId)) continue;
                if (!hierarchy.IsSovereign(war.attackerId) ||
                    !hierarchy.IsSovereign(war.defenderId) ||
                    hierarchy.AreInSameRealm(war.attackerId, war.defenderId)) continue;
                if (primary == null || war.declaredTurn < primary.declaredTurn ||
                    (war.declaredTurn == primary.declaredTurn &&
                     string.CompareOrdinal(war.attackerId + "|" + war.defenderId,
                        primary.attackerId + "|" + primary.defenderId) < 0))
                    primary = war;
            }
            return primary;
        }

        public List<PrototypeWarRecord> GetQueuedWarsForFaction(
            PrototypeFactionHierarchy hierarchy, string factionId)
        {
            var queued = new List<PrototypeWarRecord>();
            if (hierarchy == null) return queued;
            string rootId = hierarchy.GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId)) return queued;
            PrototypeWarRecord primary = GetActiveWarForFaction(hierarchy, rootId);
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive || war == primary ||
                    (war.attackerId != rootId && war.defenderId != rootId) ||
                    !hierarchy.IsSovereign(war.attackerId) ||
                    !hierarchy.IsSovereign(war.defenderId) ||
                    hierarchy.AreInSameRealm(war.attackerId, war.defenderId)) continue;
                queued.Add(war);
            }
            queued.Sort((a, b) => {
                int turnOrder = a.declaredTurn.CompareTo(b.declaredTurn);
                if (turnOrder != 0) return turnOrder;
                return string.CompareOrdinal(a.attackerId + "|" + a.defenderId,
                    b.attackerId + "|" + b.defenderId);
            });
            return queued;
        }

        public string GetRealmWarOpponent(PrototypeFactionHierarchy hierarchy, string factionId)
        {
            PrototypeWarRecord war = GetActiveWarForFaction(hierarchy, factionId);
            if (war == null) return string.Empty;
            string rootId = hierarchy.GetPoliticalRoot(factionId);
            return war.attackerId == rootId ? war.defenderId : war.attackerId;
        }

        private static bool hierarchySameRoot(PrototypeFactionHierarchy hierarchy, string a, string b)
        {
            return !hierarchy.IsSovereign(a) || !hierarchy.IsSovereign(b) ||
                hierarchy.AreInSameRealm(a, b);
        }

        public List<PrototypeAiWarDecision> EvaluateAiBorderWars(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, IReadOnlyList<PrototypeAiNationState> aiNations,
            int playerMilitaryStrength, int currentTurn, PrototypeDiplomacySystem diplomacy = null)
        {
            var decisions = new List<PrototypeAiWarDecision>();
            if (hierarchy == null || territory == null || aiNations == null) return decisions;
            for (int i = 0; i < aiNations.Count; i++)
            {
                PrototypeAiNationState attackerState = aiNations[i];
                if (attackerState == null) continue;
                PrototypeFaction attacker = hierarchy.Find(attackerState.factionId);
                if (attacker == null || attacker.isPlayer || attacker.isEliminated || !attacker.IsIndependent ||
                    HasActiveWarForFaction(attacker.factionId)) continue;

                int realmSettlements = GetRealmSettlementCount(hierarchy, attacker.factionId);
                int attackerStrength = GetRealmMilitaryStrength(hierarchy, territory, aiNations,
                    attacker.factionId, playerMilitaryStrength);
                int attackerFood = GetRealmFood(hierarchy, aiNations, attacker.factionId);
                PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
                int minimumFoodReserve = Clamp(balance.aiWarFoodReserveBase + realmSettlements * balance.aiWarFoodReservePerSettlement,
                    balance.aiWarFoodReserveMinimum, balance.aiWarFoodReserveMaximum);
                if (attackerStrength < balance.aiWarMinimumMilitaryStrength || attackerFood < minimumFoodReserve) continue;

                List<string> neighbors = territory.GetAdjacentFactionIds(attacker.factionId);
                var consideredRoots = new HashSet<string>();
                string chosenTarget = null;
                int chosenStrength = 0;
                int chosenBorder = 0;
                float bestScore = float.NegativeInfinity;
                int relationScore = 0;
                float aggression = GetDeterministicAggression(attacker.factionId);
                float declarationRatio = Lerp(balance.aiWarDeclarationRatioCautious, balance.aiWarDeclarationRatioAggressive, aggression);

                for (int n = 0; n < neighbors.Count; n++)
                {
                    string candidateRootId = hierarchy.GetPoliticalRoot(neighbors[n]);
                    if (string.IsNullOrEmpty(candidateRootId) || !consideredRoots.Add(candidateRootId)) continue;
                    PrototypeFaction candidate = hierarchy.Find(candidateRootId);
                    if (candidate == null || candidate.isEliminated || !candidate.IsIndependent ||
                        HasActiveWarForFaction(candidateRootId) ||
                        (diplomacy != null && diplomacy.BlocksWar(attacker.factionId, candidateRootId, currentTurn)) ||
                        hierarchy.AreInSameRealm(candidateRootId, attacker.factionId))
                        continue;

                    int strength = GetRealmMilitaryStrength(hierarchy, territory, aiNations,
                        candidateRootId, playerMilitaryStrength);
                    if (strength <= 0) continue;

                    int borderTiles = CountSharedRealmBorderTiles(hierarchy, territory,
                        attacker.factionId, candidateRootId);
                    if (borderTiles <= 0) continue;
                    int relation = diplomacy == null ? 0 :
                        diplomacy.GetRelationScore(attacker.factionId, candidateRootId);
                    float powerRatio = attackerStrength / (float)Math.Max(1, strength);
                    float targetValue = GetRealmStrategicTargetValue(hierarchy, territory, candidateRootId);
                    int targetFood = candidate.isPlayer ? 0 : GetRealmFood(hierarchy, aiNations, candidateRootId);
                    int targetReserve = Clamp(balance.aiWarFoodReserveBase + GetRealmSettlementCount(hierarchy, candidateRootId) * balance.aiWarFoodReservePerSettlement,
                        balance.aiWarFoodReserveMinimum, balance.aiWarFoodReserveMaximum);
                    float targetSupplyPressure = candidate.isPlayer ? 0f :
                        Clamp((targetReserve - targetFood) / balance.aiWarTargetSupplyDivisor, 0f, balance.aiWarTargetSupplyScoreCap);
                    float score = borderTiles * balance.aiWarBorderTileScore + targetValue * aggression +
                        targetSupplyPressure * aggression +
                        Clamp((powerRatio - 1f) * balance.aiWarPowerRatioScore,
                            balance.aiWarPowerScoreMinimum, balance.aiWarPowerScoreMaximum) -
                        Math.Max(0, relation) * balance.aiWarPositiveRelationPenalty +
                        Math.Max(0, -relation) * balance.aiWarNegativeRelationBonus;
                    score -= Math.Max(0, borderTiles - balance.aiWarBorderExpansionSoftLimit) * balance.aiWarBorderExpansionPenalty;
                    if (candidate.isPlayer) score -= balance.aiWarPlayerTargetPenalty;

                    if (score > bestScore ||
                        (Approximately(score, bestScore) &&
                         string.CompareOrdinal(candidateRootId, chosenTarget) < 0))
                    {
                        bestScore = score;
                        chosenTarget = candidateRootId;
                        chosenStrength = strength;
                        chosenBorder = borderTiles;
                        relationScore = relation;
                    }
                }
                if (chosenTarget == null) continue;

                float finalRatio = attackerStrength / (float)Math.Max(1, chosenStrength);
                var decision = new PrototypeAiWarDecision {
                    attackerId=attacker.factionId, defenderId=chosenTarget,
                    attackerStrength=attackerStrength, defenderStrength=chosenStrength
                };
                if (finalRatio >= declarationRatio && (relationScore <= PrototypeCampaignBalanceSettings.Current.aiWarPlayerRelationDeclarationThreshold ||
                    aggression >= PrototypeCampaignBalanceSettings.Current.aiWarAggressionDeclarationThreshold))
                {
                    decision.declared = DeclareWar(hierarchy, territory, attacker.factionId,
                        chosenTarget, currentTurn, out decision.reason);
                    if (decision.declared)
                        decision.reason = "Strategic realm conquest: " + chosenBorder +
                            " shared border tiles, realm power " + attackerStrength + " vs " +
                            chosenStrength + ", relation " + relationScore + ".";
                }
                else
                    decision.reason = "War postponed: realm frontier has " + chosenBorder +
                        " border tiles; combined realm power " + attackerStrength + " vs " +
                        chosenStrength + " and relation " + relationScore + ".";
                decisions.Add(decision);
            }
            return decisions;
        }

        private static int GetRealmSettlementCount(PrototypeFactionHierarchy hierarchy, string factionId)
        {
            int total = 0;
            List<PrototypeFaction> members = hierarchy.GetRealmMembers(factionId);
            for (int i = 0; i < members.Count; i++)
                total += Math.Max(0, members[i].controlledSettlements);
            return total;
        }

        private static int GetRealmFood(PrototypeFactionHierarchy hierarchy,
            IReadOnlyList<PrototypeAiNationState> nations, string factionId)
        {
            int total = 0;
            List<PrototypeFaction> members = hierarchy.GetRealmMembers(factionId);
            for (int m = 0; m < members.Count; m++)
                for (int i = 0; i < nations.Count; i++)
                    if (nations[i] != null && nations[i].factionId == members[m].factionId)
                        total += Math.Max(0, nations[i].food);
            return total;
        }

        private static int GetRealmMilitaryStrength(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, IReadOnlyList<PrototypeAiNationState> nations,
            string factionId, int playerMilitaryStrength)
        {
            int total = 0;
            List<PrototypeFaction> members = hierarchy.GetRealmMembers(factionId);
            for (int m = 0; m < members.Count; m++)
            {
                PrototypeFaction member = members[m];
                if (member.isPlayer) total += Math.Max(0, playerMilitaryStrength);
                else
                    for (int i = 0; i < nations.Count; i++)
                        if (nations[i] != null && nations[i].factionId == member.factionId)
                            total += Math.Max(0, nations[i].MilitaryStrength);
                total += territory.GetFactionGarrisonMilitaryStrength(member.factionId);
            }
            return total;
        }

        public static bool HasSharedRealmFrontier(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, string factionA, string factionB)
        {
            if (hierarchy == null || territory == null ||
                string.IsNullOrEmpty(factionA) || string.IsNullOrEmpty(factionB))
                return false;
            string rootA = hierarchy.GetPoliticalRoot(factionA);
            string rootB = hierarchy.GetPoliticalRoot(factionB);
            return !string.IsNullOrEmpty(rootA) && !string.IsNullOrEmpty(rootB) &&
                rootA != rootB &&
                CountSharedRealmBorderTiles(hierarchy, territory, rootA, rootB) > 0;
        }

        private static int CountSharedRealmBorderTiles(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, string factionA, string factionB)
        {
            int count = 0;
            if (territory == null || territory.tiles == null) return count;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || hierarchy.GetPoliticalRoot(tile.ownerFactionId) != factionA) continue;
                PrototypeTerritoryTile neighbor = territory.GetTile(tile.x - 1, tile.z);
                if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == factionB) count++;
                neighbor = territory.GetTile(tile.x + 1, tile.z);
                if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == factionB) count++;
                neighbor = territory.GetTile(tile.x, tile.z - 1);
                if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == factionB) count++;
                neighbor = territory.GetTile(tile.x, tile.z + 1);
                if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == factionB) count++;
            }
            return count;
        }

        private static float GetRealmStrategicTargetValue(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, string factionId)
        {
            float value = 0f;
            if (territory == null || territory.tiles == null) return value;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || hierarchy.GetPoliticalRoot(tile.ownerFactionId) != factionId) continue;
                if (tile.isCapital) value += PrototypeCampaignBalanceSettings.Current.aiWarCapitalTargetValue;
                value += Math.Max(0, tile.settlementTier - 1) * PrototypeCampaignBalanceSettings.Current.aiWarSettlementTierValue;
                value += Clamp(tile.settlementPopulation / 1000f, 0f, 5f) * PrototypeCampaignBalanceSettings.Current.aiWarPopulationValuePerThousand;
                value += Clamp(tile.settlementProsperity / 100f, 0f, 1f) * PrototypeCampaignBalanceSettings.Current.aiWarProsperityValue;
                value += Clamp(tile.settlementDevelopmentLevel, 0, 5) * PrototypeCampaignBalanceSettings.Current.aiWarDevelopmentLevelValue;
                if (!string.IsNullOrEmpty(tile.settlementId)) value += PrototypeCampaignBalanceSettings.Current.aiWarSettlementPresenceValue;
            }
            return value;
        }

        private static int FindAiFood(IReadOnlyList<PrototypeAiNationState> nations, string factionId)
        {
            if (nations == null) return 0;
            for (int i = 0; i < nations.Count; i++)
                if (nations[i] != null && nations[i].factionId == factionId)
                    return nations[i].food;
            return 0;
        }

        private static int CountSharedBorderTiles(PrototypeTerritoryWorld territory,
            string factionA, string factionB)
        {
            int count = 0;
            if (territory == null || territory.tiles == null) return count;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.ownerFactionId != factionA) continue;
                PrototypeTerritoryTile neighbor;
                neighbor = territory.GetTile(tile.x - 1, tile.z);
                if (neighbor != null && neighbor.ownerFactionId == factionB) count++;
                neighbor = territory.GetTile(tile.x + 1, tile.z);
                if (neighbor != null && neighbor.ownerFactionId == factionB) count++;
                neighbor = territory.GetTile(tile.x, tile.z - 1);
                if (neighbor != null && neighbor.ownerFactionId == factionB) count++;
                neighbor = territory.GetTile(tile.x, tile.z + 1);
                if (neighbor != null && neighbor.ownerFactionId == factionB) count++;
            }
            return count;
        }

        private static float GetStrategicTargetValue(PrototypeTerritoryWorld territory, string factionId)
        {
            float value = 0f;
            if (territory == null || territory.tiles == null) return value;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                if (tile.isCapital) value += PrototypeCampaignBalanceSettings.Current.aiWarCapitalTargetValue;
                value += Math.Max(0, tile.settlementTier - 1) * PrototypeCampaignBalanceSettings.Current.aiWarSettlementTierValue;
                value += Clamp(tile.settlementPopulation / 1000f, 0f, 5f) * PrototypeCampaignBalanceSettings.Current.aiWarPopulationValuePerThousand;
                value += Clamp(tile.settlementProsperity / 100f, 0f, 1f) * PrototypeCampaignBalanceSettings.Current.aiWarProsperityValue;
                value += Clamp(tile.settlementDevelopmentLevel, 0, 5) * PrototypeCampaignBalanceSettings.Current.aiWarDevelopmentLevelValue;
                if (!string.IsNullOrEmpty(tile.settlementId)) value += PrototypeCampaignBalanceSettings.Current.aiWarSettlementPresenceValue;
            }
            return value;
        }

        private static float GetDeterministicAggression(string factionId)
        {
            unchecked
            {
                int hash = 23;
                if (!string.IsNullOrEmpty(factionId))
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 31 + factionId[i];
                uint stable = (uint)hash;
                return PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiWarAggressionBase + (stable % 1000u) / 1000f * PrototypeCampaignBalanceSettings.Current.aiWarAggressionSpread, 0f, 1f);
            }
        }

        private bool HasActiveWarForFaction(string factionId)
        {
            for (int i = 0; i < wars.Count; i++)
                if (wars[i] != null && wars[i].isActive &&
                    (wars[i].attackerId == factionId || wars[i].defenderId == factionId)) return true;
            return false;
        }

        private static int FindAiStrength(IReadOnlyList<PrototypeAiNationState> aiNations, string factionId)
        {
            for (int i = 0; i < aiNations.Count; i++)
                if (aiNations[i] != null && aiNations[i].factionId == factionId)
                    return aiNations[i].MilitaryStrength;
            return 0;
        }

        public bool IsFactionAtWar(string factionId)
        {
            return HasActiveWarForFaction(factionId);
        }

        public bool SharesActiveEnemy(string factionA, string factionB)
        {
            var enemies = new HashSet<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord w = wars[i];
                if (w == null || !w.isActive) continue;
                if (w.attackerId == factionA) enemies.Add(w.defenderId);
                else if (w.defenderId == factionA) enemies.Add(w.attackerId);
            }
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord w = wars[i];
                if (w == null || !w.isActive) continue;
                if ((w.attackerId == factionB && enemies.Contains(w.defenderId)) ||
                    (w.defenderId == factionB && enemies.Contains(w.attackerId))) return true;
            }
            return false;
        }

        private static int GetElapsedTurns(int currentTurn, int startTurn)
        {
            long elapsed = (long)currentTurn - startTurn;
            if (elapsed <= 0L) return 0;
            return elapsed > int.MaxValue ? int.MaxValue : (int)elapsed;
        }

        private static void ApplyWarScoreDelta(PrototypeWarRecord war, string sideId, int scoreDelta)
        {
            long signedDelta = sideId == war.attackerId ? (long)scoreDelta : -(long)scoreDelta;
            long updated = (long)war.warScore + signedDelta;
            war.warScore = (int)Math.Max(-100L, Math.Min(100L, updated));
        }

        private static void IncrementBattleCount(PrototypeWarRecord war)
        {
            if (war.battleCount < int.MaxValue) war.battleCount++;
        }

        public bool AddWarScore(string sideId, string opponentId, int scoreDelta)
        {
            PrototypeWarRecord war = GetActiveWar(sideId, opponentId);
            if (war == null) return false;
            ApplyWarScoreDelta(war, sideId, scoreDelta);
            IncrementBattleCount(war);
            return true;
        }

        public bool AddRealmWarScore(PrototypeFactionHierarchy hierarchy,
            string sideId, string opponentId, int scoreDelta)
        {
            if (hierarchy == null) return false;
            string sideRoot = hierarchy.GetPoliticalRoot(sideId);
            string opponentRoot = hierarchy.GetPoliticalRoot(opponentId);
            if (string.IsNullOrEmpty(sideRoot) || string.IsNullOrEmpty(opponentRoot)) return false;
            return AddWarScore(sideRoot, opponentRoot, scoreDelta);
        }

        public bool AddRealmTerritorialWarScore(PrototypeFactionHierarchy hierarchy,
            string sideId, string opponentId, int scoreDelta)
        {
            if (hierarchy == null) return false;
            string sideRoot = hierarchy.GetPoliticalRoot(sideId);
            string opponentRoot = hierarchy.GetPoliticalRoot(opponentId);
            if (string.IsNullOrEmpty(sideRoot) || string.IsNullOrEmpty(opponentRoot)) return false;
            return AddTerritorialWarScore(sideRoot, opponentRoot, scoreDelta);
        }

        public bool AddTerritorialWarScore(string sideId, string opponentId, int scoreDelta)
        {
            PrototypeWarRecord war = GetActiveWar(sideId, opponentId);
            if (war == null) return false;
            ApplyWarScoreDelta(war, sideId, scoreDelta);
            return true;
        }

        public bool TryConcludePeace(string proposerId, string opponentId, PrototypeTerritoryWorld territory,
            int transferX, int transferZ, int currentTurn, out string reason)
        {
            PrototypeWarRecord war = GetActiveWar(proposerId, opponentId);
            if (war == null)
            {
                reason = "No active war exists between these factions.";
                return false;
            }

            bool requestsTransfer = transferX >= 0 || transferZ >= 0;
            if (requestsTransfer)
            {
                if (transferX < 0 || transferZ < 0 || Math.Abs(war.warScore) < 10)
                {
                    reason = "A territorial settlement requires a valid tile and a decisive war score.";
                    return false;
                }
                string winner = war.warScore > 0 ? war.attackerId : war.defenderId;
                string loser = war.warScore > 0 ? war.defenderId : war.attackerId;
                if (territory == null || !territory.TryTransferBorderTile(loser, winner, transferX, transferZ))
                {
                    reason = "The proposed tile is not a transferable connected border holding.";
                    return false;
                }
                war.outcome = war.warScore > 0
                    ? PrototypeWarOutcome.AttackerVictory : PrototypeWarOutcome.DefenderVictory;
            }
            else
            {
                war.outcome = war.warScore > 0 ? PrototypeWarOutcome.AttackerVictory :
                    war.warScore < 0 ? PrototypeWarOutcome.DefenderVictory : PrototypeWarOutcome.WhitePeace;
            }

            war.isActive = false;
            war.endedTurn = Math.Max(war.declaredTurn, currentTurn);
            reason = requestsTransfer ? "Peace accepted; border territory transferred." : "Peace accepted; hostilities ended.";
            return true;
        }

        public bool TryConcludePeaceWithBorderTransfer(string proposerId, string opponentId,
            PrototypeTerritoryWorld territory, int currentTurn, out string reason)
        {
            PrototypeWarRecord war = GetActiveWar(proposerId, opponentId);
            if (war == null || territory == null)
            {
                reason = "No active border war is available for a territorial settlement.";
                return false;
            }
            if (Math.Abs(war.warScore) < 10)
            {
                reason = "A territorial settlement requires a decisive war score.";
                return false;
            }
            string loser = war.warScore > 0 ? war.defenderId : war.attackerId;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.ownerFactionId != loser || tile.isCapital) continue;
                if (TryConcludePeace(proposerId, opponentId, territory, tile.x, tile.z, currentTurn, out reason))
                    return true;
            }
            reason = "No connected non-capital border tile can be transferred under the current front line.";
            return false;
        }

        public bool TryConcludeRealmPeace(PrototypeFactionHierarchy hierarchy,
            string proposerId, string opponentId, PrototypeTerritoryWorld territory,
            int transferX, int transferZ, int currentTurn, out string reason)
        {
            if (hierarchy == null)
            {
                reason = "Political hierarchy is unavailable.";
                return false;
            }
            string proposerRoot = hierarchy.GetPoliticalRoot(proposerId);
            string opponentRoot = hierarchy.GetPoliticalRoot(opponentId);
            if (string.IsNullOrEmpty(proposerRoot) || string.IsNullOrEmpty(opponentRoot))
            {
                reason = "A realm member has no valid sovereign ruler.";
                return false;
            }
            if (transferX < 0 && transferZ < 0)
                return TryConcludePeace(proposerRoot, opponentRoot, territory,
                    -1, -1, currentTurn, out reason);
            return TryConcludeRealmPeaceAtTile(hierarchy, proposerRoot, opponentRoot,
                territory, transferX, transferZ, currentTurn, out reason);
        }

        public bool TryConcludeRealmPeaceWithBorderTransfer(
            PrototypeFactionHierarchy hierarchy, string proposerId, string opponentId,
            PrototypeTerritoryWorld territory, int currentTurn, out string reason)
        {
            if (hierarchy == null || territory == null)
            {
                reason = "Political hierarchy or territory is unavailable.";
                return false;
            }
            string proposerRoot = hierarchy.GetPoliticalRoot(proposerId);
            string opponentRoot = hierarchy.GetPoliticalRoot(opponentId);
            if (string.IsNullOrEmpty(proposerRoot) || string.IsNullOrEmpty(opponentRoot))
            {
                reason = "A realm member has no valid sovereign ruler.";
                return false;
            }
            PrototypeWarRecord war = GetActiveWar(proposerRoot, opponentRoot);
            if (war == null || Math.Abs(war.warScore) < 10)
            {
                reason = "A territorial settlement requires an active war and decisive war score.";
                return false;
            }

            string loserRoot = war.warScore > 0 ? war.defenderId : war.attackerId;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.isCapital ||
                    hierarchy.GetPoliticalRoot(tile.ownerFactionId) != loserRoot) continue;
                if (TryConcludeRealmPeaceAtTile(hierarchy, proposerRoot, opponentRoot,
                    territory, tile.x, tile.z, currentTurn, out reason))
                    return true;
            }
            reason = "No connected non-capital holding can be transferred across the current realm frontier.";
            return false;
        }

        private bool TryConcludeRealmPeaceAtTile(PrototypeFactionHierarchy hierarchy,
            string proposerRoot, string opponentRoot, PrototypeTerritoryWorld territory,
            int transferX, int transferZ, int currentTurn, out string reason)
        {
            PrototypeWarRecord war = GetActiveWar(proposerRoot, opponentRoot);
            if (war == null || territory == null ||
                transferX < 0 || transferZ < 0 ||
                Math.Abs(war.warScore) < 10)
            {
                reason = "A territorial settlement requires an active war, a valid tile and decisive war score.";
                return false;
            }
            PrototypeTerritoryTile tile = territory.GetTile(transferX, transferZ);
            string winnerRoot = war.warScore > 0 ? war.attackerId : war.defenderId;
            string loserRoot = war.warScore > 0 ? war.defenderId : war.attackerId;
            if (tile == null || tile.isCapital ||
                hierarchy.GetPoliticalRoot(tile.ownerFactionId) != loserRoot)
            {
                reason = "The proposed tile is not a non-capital holding of the defeated political realm.";
                return false;
            }

            PrototypeTerritoryTile[] neighbors = {
                territory.GetTile(transferX - 1, transferZ),
                territory.GetTile(transferX + 1, transferZ),
                territory.GetTile(transferX, transferZ - 1),
                territory.GetTile(transferX, transferZ + 1)
            };
            bool transferred = false;
            for (int i = 0; i < neighbors.Length; i++)
            {
                PrototypeTerritoryTile neighbor = neighbors[i];
                if (neighbor == null || string.IsNullOrEmpty(neighbor.ownerFactionId) ||
                    hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) != winnerRoot)
                    continue;
                if (!territory.TryTransferBorderTile(
                    tile.ownerFactionId, neighbor.ownerFactionId, transferX, transferZ))
                    continue;
                transferred = true;
                break;
            }
            if (!transferred)
            {
                reason = "The proposed tile cannot join a connected holding in the victorious realm.";
                return false;
            }

            war.outcome = war.warScore > 0
                ? PrototypeWarOutcome.AttackerVictory : PrototypeWarOutcome.DefenderVictory;
            war.isActive = false;
            war.endedTurn = Math.Max(war.declaredTurn, currentTurn);
            reason = "Peace accepted; a connected border holding transferred within the victorious realm.";
            return true;
        }

        public string GetFactionWarSummary(string factionId)
        {
            var parts = new List<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord w = wars[i];
                if (w == null || !w.isActive || (w.attackerId != factionId && w.defenderId != factionId)) continue;
                string opponent = w.attackerId == factionId ? w.defenderId : w.attackerId;
                int relativeScore = w.attackerId == factionId ? w.warScore : -w.warScore;
                parts.Add(opponent + " (" + (relativeScore >= 0 ? "+" : "") + relativeScore + ")");
            }
            return parts.Count == 0 ? "No active wars" : string.Join(", ", parts.ToArray());
        }

        public string GetFactionWarSummary(PrototypeFactionHierarchy hierarchy, string factionId)
        {
            if (hierarchy == null) return "Political hierarchy unavailable";
            string rootId = hierarchy.GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(rootId)) return "No valid political realm";
            var parts = new List<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive ||
                    (war.attackerId != rootId && war.defenderId != rootId)) continue;
                string opponent = war.attackerId == rootId ? war.defenderId : war.attackerId;
                int relativeScore = war.attackerId == rootId ? war.warScore : -war.warScore;
                bool invalidSignatory = !hierarchy.IsSovereign(war.attackerId) ||
                    !hierarchy.IsSovereign(war.defenderId) ||
                    hierarchy.AreInSameRealm(war.attackerId, war.defenderId);
                bool queuedRoot = GetActiveWarForFaction(hierarchy, rootId) != war;
                bool queuedOpponent = opponent != "PLAYER" &&
                    GetActiveWarForFaction(hierarchy, opponent) != war;
                string queueLabel = invalidSignatory
                    ? " — INVALID / PENDING CLEANUP"
                    : queuedRoot || queuedOpponent ? " — QUEUED" : string.Empty;
                parts.Add(opponent + " (" + (relativeScore >= 0 ? "+" : "") +
                    relativeScore + ")" + queueLabel);
            }
            string prefix = rootId == factionId ? string.Empty : "Serving " + rootId + " — ";
            return prefix + (parts.Count == 0 ? "No active realm wars" : string.Join(", ", parts.ToArray()));
        }

        private static string TryApplyAiVictorySubmission(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy, PrototypeWarRecord war, int currentTurn,
            bool sharesFrontierBeforePeace)
        {
            if (hierarchy == null || territory == null || war == null || war.isActive ||
                Math.Abs(war.warScore) < PrototypeCampaignBalanceSettings.Current.aiWarSubmissionScoreThreshold) return string.Empty;
            string winnerId = war.warScore > 0 ? war.attackerId : war.defenderId;
            string loserId = war.warScore > 0 ? war.defenderId : war.attackerId;
            bool winnerIsAttacker = war.warScore > 0;
            bool validVictory = winnerIsAttacker
                ? war.outcome == PrototypeWarOutcome.AttackerVictory
                : war.outcome == PrototypeWarOutcome.DefenderVictory;
            if (!validVictory) return string.Empty;
            int submissionScore;
            string submissionReason;
            List<string> transitionEvents;
            bool submitted = PrototypePoliticalTransitionSystem.TryAcceptDefeatedVassal(
                hierarchy, wars, diplomacy, winnerId, loserId, Math.Abs(war.warScore),
                sharesFrontierBeforePeace, currentTurn,
                out submissionScore, out transitionEvents, out submissionReason);
            return submitted
                ? loserId + " submitted as a vassal of " + winnerId +
                    " (acceptance " + submissionScore + ")."
                : loserId + " remained independent: " + submissionReason;
        }

        public List<string> EvaluateAiPeace(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, int currentTurn,
            PrototypeDiplomacySystem diplomacy = null)
        {
            var concluded = new List<string>();
            if (hierarchy == null || territory == null) return concluded;
            var active = new List<PrototypeWarRecord>();
            for (int i = 0; i < wars.Count; i++)
                if (wars[i] != null && wars[i].isActive) active.Add(wars[i]);
            for (int i = 0; i < active.Count; i++)
            {
                PrototypeWarRecord war = active[i];
                if (GetActiveWarForFaction(hierarchy, war.attackerId) != war ||
                    GetActiveWarForFaction(hierarchy, war.defenderId) != war) continue;
                PrototypeFaction a = hierarchy.Find(war.attackerId);
                PrototypeFaction b = hierarchy.Find(war.defenderId);
                if (a == null || b == null || a.isPlayer || b.isPlayer ||
                    a.isEliminated || b.isEliminated) continue;

                int warDuration = GetElapsedTurns(currentTurn, war.declaredTurn);
                bool sharesFrontierBeforePeace = HasSharedRealmFrontier(
                    hierarchy, territory, war.attackerId, war.defenderId);
                string reason;
                if (Math.Abs(war.warScore) >= PrototypeCampaignBalanceSettings.Current.aiWarPeaceBorderTransferScoreThreshold)
                {
                    if (TryConcludeRealmPeaceWithBorderTransfer(hierarchy,
                        war.attackerId, war.defenderId, territory, currentTurn, out reason))
                    {
                        string submission = TryApplyAiVictorySubmission(hierarchy, territory, this,
                            diplomacy, war, currentTurn, sharesFrontierBeforePeace);
                        concluded.Add(war.attackerId + " / " + war.defenderId + ": " + reason +
                            (string.IsNullOrEmpty(submission) ? string.Empty : " " + submission));
                    }
                    else if (warDuration >= PrototypeCampaignBalanceSettings.Current.aiWarProlongedPeaceDuration &&
                        TryConcludePeace(war.attackerId, war.defenderId, territory,
                            -1, -1, currentTurn, out reason))
                    {
                        string submission = TryApplyAiVictorySubmission(hierarchy, territory, this,
                            diplomacy, war, currentTurn, sharesFrontierBeforePeace);
                        concluded.Add(war.attackerId + " / " + war.defenderId +
                            ": prolonged war ended without a safe border transfer." +
                            (string.IsNullOrEmpty(submission) ? string.Empty : " " + submission));
                    }
                }
                else
                {
                    PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
                    int stalemateLimit = war.battleCount >= balance.aiWarStalemateManyBattleThreshold
                        ? balance.aiWarStalemateManyBattlesLimit
                        : war.battleCount >= balance.aiWarStalemateMediumBattleThreshold
                            ? balance.aiWarStalemateMediumBattlesLimit
                            : balance.aiWarStalemateFewBattlesLimit;
                    if (warDuration >= stalemateLimit &&
                        TryConcludePeace(war.attackerId, war.defenderId, territory,
                            -1, -1, currentTurn, out reason))
                    {
                        concluded.Add(war.attackerId + " / " + war.defenderId +
                            ": war exhaustion peace after " + warDuration +
                            " campaign hours and " + war.battleCount + " battles.");
                    }
                }
            }
            return concluded;
        }

        public PrototypeWarRecord GetNextQueuedWarForFaction(
            PrototypeFactionHierarchy hierarchy, string factionId)
        {
            List<PrototypeWarRecord> queued = GetQueuedWarsForFaction(hierarchy, factionId);
            return queued.Count == 0 ? null : queued[0];
        }

        public int GetQueuedWarPosition(PrototypeFactionHierarchy hierarchy,
            string factionId, string opponentId)
        {
            if (string.IsNullOrEmpty(opponentId)) return -1;
            List<PrototypeWarRecord> queued = GetQueuedWarsForFaction(hierarchy, factionId);
            for (int i = 0; i < queued.Count; i++)
            {
                PrototypeWarRecord war = queued[i];
                string opponent = war.attackerId == hierarchy.GetPoliticalRoot(factionId)
                    ? war.defenderId : war.attackerId;
                if (opponent == opponentId) return i + 1;
            }
            return -1;
        }

        public int GetQueuedWarCount(PrototypeFactionHierarchy hierarchy)
        {
            if (hierarchy == null) return 0;
            int count = 0;
            var seen = new HashSet<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive) continue;
                string[] roots = { war.attackerId, war.defenderId };
                for (int r = 0; r < roots.Length; r++)
                {
                    string rootId = roots[r];
                    if (!hierarchy.IsSovereign(rootId) || !seen.Add(rootId)) continue;
                    count += GetQueuedWarsForFaction(hierarchy, rootId).Count;
                }
            }
            return count;
        }

        public int GetOldestQueuedWarAge(PrototypeFactionHierarchy hierarchy, int currentTurn)
        {
            if (hierarchy == null) return 0;
            int oldest = 0;
            var seen = new HashSet<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive) continue;
                string[] roots = { war.attackerId, war.defenderId };
                for (int r = 0; r < roots.Length; r++)
                {
                    string rootId = roots[r];
                    if (!hierarchy.IsSovereign(rootId) || !seen.Add(rootId)) continue;
                    List<PrototypeWarRecord> queued = GetQueuedWarsForFaction(hierarchy, rootId);
                    for (int q = 0; q < queued.Count; q++)
                        oldest = Math.Max(oldest, GetElapsedTurns(currentTurn, queued[q].declaredTurn));
                }
            }
            return oldest;
        }

        public List<string> GetWarQueueIntegrityIssues(PrototypeFactionHierarchy hierarchy)
        {
            var issues = new List<string>();
            if (hierarchy == null)
            {
                issues.Add("War queue validation requires faction hierarchy.");
                return issues;
            }
            var checkedRoots = new HashSet<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive) continue;
                string[] roots = { war.attackerId, war.defenderId };
                for (int r = 0; r < roots.Length; r++)
                {
                    string rootId = roots[r];
                    if (!hierarchy.IsSovereign(rootId) || !checkedRoots.Add(rootId)) continue;
                    PrototypeWarRecord primary = GetActiveWarForFaction(hierarchy, rootId);
                    List<PrototypeWarRecord> queued = GetQueuedWarsForFaction(hierarchy, rootId);
                    if (primary == null)
                    {
                        issues.Add(rootId + " has active wars but no valid primary front.");
                        continue;
                    }
                    int previousTurn = primary.declaredTurn;
                    string previousKey = primary.attackerId + "|" + primary.defenderId;
                    for (int q = 0; q < queued.Count; q++)
                    {
                        PrototypeWarRecord next = queued[q];
                        string nextKey = next.attackerId + "|" + next.defenderId;
                        if (next.declaredTurn < previousTurn ||
                            (next.declaredTurn == previousTurn &&
                             string.CompareOrdinal(nextKey, previousKey) < 0))
                            issues.Add(rootId + " has a non-deterministic queued war order.");
                        previousTurn = next.declaredTurn;
                        previousKey = nextKey;
                    }
                }
            }
            return issues;
        }

        public List<string> GetRecordIntegrityIssues()
        {
            var issues = new List<string>();
            var activePairs = new HashSet<string>();
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null)
                {
                    issues.Add("War record " + i + " is null.");
                    continue;
                }
                if (string.IsNullOrEmpty(war.attackerId) ||
                    string.IsNullOrEmpty(war.defenderId) || war.attackerId == war.defenderId)
                    issues.Add("War record " + i + " has invalid signatory IDs.");
                if (war.declaredTurn < 0 || war.battleCount < 0 ||
                    war.warScore < -100 || war.warScore > 100 ||
                    !Enum.IsDefined(typeof(PrototypeWarOutcome), war.outcome))
                    issues.Add("War record " + i + " has invalid campaign values.");
                if (war.isActive)
                {
                    if (war.endedTurn != -1)
                        issues.Add("Active war record " + i + " retains an ended-turn value.");
                    if (war.outcome != PrototypeWarOutcome.Ongoing)
                        issues.Add("Active war record " + i + " has a concluded outcome.");
                    if (!string.IsNullOrEmpty(war.attackerId) &&
                        !string.IsNullOrEmpty(war.defenderId) &&
                        war.attackerId != war.defenderId)
                    {
                        string key = string.CompareOrdinal(war.attackerId, war.defenderId) < 0
                            ? war.attackerId + "|" + war.defenderId
                            : war.defenderId + "|" + war.attackerId;
                        if (!activePairs.Add(key))
                            issues.Add("Duplicate active war pair: " + war.attackerId +
                                " / " + war.defenderId + ".");
                    }
                }
                else
                {
                    if (war.endedTurn < war.declaredTurn)
                        issues.Add("Concluded war record " + i + " ends before it was declared.");
                    if (war.outcome == PrototypeWarOutcome.Ongoing)
                        issues.Add("Concluded war record " + i + " retains an ongoing outcome.");
                }
            }
            return issues;
        }

        public List<PrototypeWarRecord> CreateSaveCopy()
        {
            var copy = new List<PrototypeWarRecord>(wars.Count);
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord w = wars[i];
                copy.Add(w == null ? null : new PrototypeWarRecord {
                    attackerId=w.attackerId, defenderId=w.defenderId, declaredTurn=w.declaredTurn,
                    endedTurn=w.endedTurn, warScore=w.warScore, battleCount=w.battleCount,
                    isActive=w.isActive, outcome=w.outcome
                });
            }
            return copy;
        }

        public bool Restore(List<PrototypeWarRecord> saved, PrototypeFactionHierarchy hierarchy)
        {
            if (saved == null || hierarchy == null) return false;
            var pairs = new HashSet<string>();
            var copy = new List<PrototypeWarRecord>(saved.Count);
            for (int i = 0; i < saved.Count; i++)
            {
                PrototypeWarRecord w = saved[i];
                if (w == null || string.IsNullOrEmpty(w.attackerId) || string.IsNullOrEmpty(w.defenderId) ||
                    w.attackerId == w.defenderId || hierarchy.Find(w.attackerId) == null ||
                    hierarchy.Find(w.defenderId) == null || w.declaredTurn < 0 || w.battleCount < 0 ||
                    w.warScore < -100 || w.warScore > 100 ||
                    !Enum.IsDefined(typeof(PrototypeWarOutcome), w.outcome)) return false;
                string key = string.CompareOrdinal(w.attackerId, w.defenderId) < 0
                    ? w.attackerId + "|" + w.defenderId : w.defenderId + "|" + w.attackerId;
                if (w.isActive && (hierarchy.Find(w.attackerId).isEliminated ||
                    hierarchy.Find(w.defenderId).isEliminated || !pairs.Add(key))) return false;
                if (w.isActive && (w.outcome != PrototypeWarOutcome.Ongoing ||
                    w.endedTurn != -1)) return false;
                if (!w.isActive && (w.endedTurn < w.declaredTurn ||
                    w.outcome == PrototypeWarOutcome.Ongoing)) return false;
                copy.Add(new PrototypeWarRecord {
                    attackerId=w.attackerId, defenderId=w.defenderId, declaredTurn=w.declaredTurn,
                    endedTurn=w.endedTurn, warScore=w.warScore, battleCount=w.battleCount,
                    isActive=w.isActive, outcome=w.outcome
                });
            }
            wars = copy;
            return true;
        }

        public void ConcludeWarsForEliminatedFaction(string factionId, int currentTurn)
        {
            if (string.IsNullOrEmpty(factionId)) return;
            for (int i = 0; i < wars.Count; i++)
            {
                PrototypeWarRecord war = wars[i];
                if (war == null || !war.isActive ||
                    (war.attackerId != factionId && war.defenderId != factionId)) continue;
                war.isActive = false;
                war.endedTurn = Math.Max(war.declaredTurn, currentTurn);
                war.outcome = war.attackerId == factionId
                    ? PrototypeWarOutcome.DefenderVictory : PrototypeWarOutcome.AttackerVictory;
            }
        }

        public int CountActiveWars()
        {
            int count = 0;
            for (int i = 0; i < wars.Count; i++) if (wars[i] != null && wars[i].isActive) count++;
            return count;
        }

        public string GetSummary()
        {
            return "ACTIVE WARS " + CountActiveWars() + "  |  HISTORICAL WARS " + wars.Count;
        }
    }
}
