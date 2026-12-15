using System;
using System.Collections.Generic;
using UnityEngine;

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
        [SerializeField] private List<PrototypeWarRecord> wars = new List<PrototypeWarRecord>();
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
            if (hierarchySameRoot(hierarchy, attackerId, defenderId))
            {
                reason = "Factions under the same political root cannot declare war on each other.";
                return false;
            }
            if (GetActiveWar(attackerId, defenderId) != null)
            {
                reason = "These factions are already at war.";
                return false;
            }
            if (territory == null || !territory.AreFactionsAdjacent(attackerId, defenderId))
            {
                reason = "A declared border conflict requires adjacent territory.";
                return false;
            }
            wars.Add(new PrototypeWarRecord {
                attackerId=attackerId, defenderId=defenderId, declaredTurn=Mathf.Max(0, turn),
                warScore=0, battleCount=0, isActive=true, outcome=PrototypeWarOutcome.Ongoing
            });
            reason = "War declared along the shared frontier.";
            return true;
        }

        private static bool hierarchySameRoot(PrototypeFactionHierarchy hierarchy, string a, string b)
        {
            string rootA = hierarchy.GetPoliticalRoot(a);
            string rootB = hierarchy.GetPoliticalRoot(b);
            return string.IsNullOrEmpty(rootA) || string.IsNullOrEmpty(rootB) || rootA == rootB;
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
                int attackerStrength = attackerState.MilitaryStrength +
                    territory.GetFactionGarrisonMilitaryStrength(attacker.factionId);
                if (attackerStrength < 24) continue;

                List<string> neighbors = territory.GetAdjacentFactionIds(attacker.factionId);
                string chosenTarget = null;
                int chosenStrength = int.MaxValue;
                for (int n = 0; n < neighbors.Count; n++)
                {
                    PrototypeFaction candidate = hierarchy.Find(neighbors[n]);
                    if (candidate == null || candidate.isEliminated || !candidate.IsIndependent ||
                        HasActiveWarForFaction(candidate.factionId) ||
                        (diplomacy != null && diplomacy.BlocksWar(attacker.factionId, candidate.factionId, currentTurn)) ||
                        hierarchy.GetPoliticalRoot(candidate.factionId) == hierarchy.GetPoliticalRoot(attacker.factionId))
                        continue;
                    int strength = candidate.isPlayer ? Mathf.Max(1, playerMilitaryStrength) :
                        FindAiStrength(aiNations, candidate.factionId) +
                        territory.GetFactionGarrisonMilitaryStrength(candidate.factionId);
                    if (strength <= 0) continue;
                    if (strength < chosenStrength ||
                        (strength == chosenStrength && string.CompareOrdinal(candidate.factionId, chosenTarget) < 0))
                    {
                        chosenTarget = candidate.factionId;
                        chosenStrength = strength;
                    }
                }
                if (chosenTarget == null) continue;

                var decision = new PrototypeAiWarDecision {
                    attackerId=attacker.factionId, defenderId=chosenTarget,
                    attackerStrength=attackerStrength, defenderStrength=chosenStrength
                };
                if (attackerStrength >= chosenStrength * 1.5f)
                {
                    decision.declared = DeclareWar(hierarchy, territory, attacker.factionId,
                        chosenTarget, currentTurn, out decision.reason);
                }
                else decision.reason = "AI military advantage is below the declaration threshold.";
                decisions.Add(decision);
            }
            return decisions;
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

        public bool AddWarScore(string sideId, string opponentId, int scoreDelta)
        {
            PrototypeWarRecord war = GetActiveWar(sideId, opponentId);
            if (war == null) return false;
            if (sideId == war.attackerId) war.warScore = Mathf.Clamp(war.warScore + scoreDelta, -100, 100);
            else war.warScore = Mathf.Clamp(war.warScore - scoreDelta, -100, 100);
            war.battleCount++;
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
                if (transferX < 0 || transferZ < 0 || Mathf.Abs(war.warScore) < 10)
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
            war.endedTurn = Mathf.Max(0, currentTurn);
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
            if (Mathf.Abs(war.warScore) < 10)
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

        public List<string> EvaluateAiPeace(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, int currentTurn)
        {
            var concluded = new List<string>();
            if (hierarchy == null || territory == null) return concluded;
            var active = new List<PrototypeWarRecord>();
            for (int i = 0; i < wars.Count; i++)
                if (wars[i] != null && wars[i].isActive) active.Add(wars[i]);
            for (int i = 0; i < active.Count; i++)
            {
                PrototypeWarRecord war = active[i];
                PrototypeFaction a = hierarchy.Find(war.attackerId);
                PrototypeFaction b = hierarchy.Find(war.defenderId);
                if (a == null || b == null || a.isPlayer || b.isPlayer ||
                    a.isEliminated || b.isEliminated || Mathf.Abs(war.warScore) < 20)
                    continue;
                string reason;
                if (TryConcludePeaceWithBorderTransfer(war.attackerId, war.defenderId,
                    territory, currentTurn, out reason))
                    concluded.Add(war.attackerId + " / " + war.defenderId + ": " + reason);
            }
            return concluded;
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
            var activeFactions = new HashSet<string>();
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
                    hierarchy.Find(w.defenderId).isEliminated || !pairs.Add(key) ||
                    !activeFactions.Add(w.attackerId) || !activeFactions.Add(w.defenderId))) return false;
                if (w.isActive && w.outcome != PrototypeWarOutcome.Ongoing) return false;
                if (!w.isActive && w.endedTurn < w.declaredTurn) return false;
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
                war.endedTurn = Mathf.Max(war.declaredTurn, currentTurn);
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
