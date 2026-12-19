using System;
using System.Collections.Generic;

namespace Eldoria
{
    /// <summary>
    /// Commits the cross-system consequences of a faction losing its final holding.
    /// Territory is the precondition; political, war, diplomatic and army state then
    /// transition together through this single deterministic entry point.
    /// </summary>
    public static class PrototypePoliticalTransitionSystem
    {
        public static bool TryFinalizeElimination(
            PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory,
            PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy,
            PrototypeCampaignArmySystem armies,
            string factionId,
            int currentTurn,
            out List<string> events,
            out string reason)
        {
            events = new List<string>();
            reason = string.Empty;
            PrototypeFaction faction = hierarchy == null ? null : hierarchy.Find(factionId);
            if (faction == null || territory == null ||
                territory.factionIds == null || !territory.factionIds.Contains(factionId))
            {
                reason = "The faction or its territorial record does not exist.";
                return false;
            }
            if (territory.CountOwnedTiles(factionId) != 0)
            {
                reason = "A faction cannot be eliminated while it still owns territory.";
                return false;
            }

            List<PrototypeFaction> directVassals = hierarchy.GetDirectVassals(factionId);
            if (!territory.MarkFactionEliminated(factionId))
            {
                reason = "The territory layer rejected the elimination marker.";
                return false;
            }
            if (!faction.isEliminated && !hierarchy.MarkEliminated(factionId))
            {
                reason = "The political hierarchy rejected the elimination transition.";
                return false;
            }

            for (int i = 0; i < directVassals.Count; i++)
            {
                PrototypeFaction vassal = directVassals[i];
                if (vassal != null && !vassal.isEliminated && vassal.IsIndependent)
                    events.Add(vassal.factionId +
                        " became independent after its overlord's sovereign line ended.");
            }

            if (wars != null)
            {
                wars.ConcludeWarsForEliminatedFaction(factionId, currentTurn);
                events.AddRange(wars.ReconcileSovereignWars(hierarchy, currentTurn));
            }
            events.AddRange(ReconcileWarDiplomacy(hierarchy, wars, diplomacy, currentTurn));
            if (armies != null) armies.RemoveArmy(factionId);

            reason = "Territorial, political, war, diplomatic and army state finalized.";
            return true;
        }

        /// <summary>
        /// Restores a historically eliminated faction from a legitimate neutral enclave.
        /// Both territory and political identity must be eligible before either is changed.
        /// </summary>
        public static bool TryReconstructFaction(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, string factionId, string successorRulerId,
            int currentTurn, out List<string> events, out string reason,
            PrototypeCampaignArmySystem armies = null)
        {
            events = new List<string>();
            reason = string.Empty;
            PrototypeFaction faction = hierarchy == null ? null : hierarchy.Find(factionId);
            if (faction == null || territory == null || !faction.isEliminated ||
                !territory.IsFactionEliminated(factionId) ||
                !hierarchy.CanReestablishEliminatedFaction(factionId, successorRulerId))
            {
                reason = "Reconstruction requires an eliminated faction, an unused successor identity and a matching territorial record.";
                return false;
            }
            List<PrototypeTerritoryTile> reclaimed;
            if (!territory.TryReconstructEliminatedFaction(factionId, currentTurn, out reclaimed))
            {
                reason = "No connected four-tile neutral enclave with surviving settlement or family legitimacy is available.";
                return false;
            }
            int settlements = territory.CountOwnedSettlements(factionId);
            int regions = territory.CountOwnedRegions(factionId);
            int familyHeirlooms = territory.CountOwnedFamilyHeirlooms(factionId);
            int imperialHeirlooms = territory.CountOwnedImperialHeirlooms(factionId);
            if (!hierarchy.TryReestablishEliminatedFaction(factionId, successorRulerId,
                settlements, regions, 0, familyHeirlooms, imperialHeirlooms))
            {
                reason = "Political hierarchy rejected the reconstruction after territorial validation.";
                return false;
            }
            if (armies != null &&
                !armies.TryRestoreReconstructedFactionArmy(hierarchy, territory, factionId))
            {
                reason = "The reconstructed sovereign has no valid owned tile for its campaign army.";
                return false;
            }
            events.Add(factionId + " was reconstructed around a surviving settlement or family legacy.");
            events.Add("A new ruler assumed the historic faction identity; " + reclaimed.Count +
                " neutral tiles were reclaimed without displacing another realm.");
            reason = "Faction reconstruction completed with connected territory and a new sovereign ruler.";
            return true;
        }

        /// <summary>
        /// Establishes vassalage and reconciles sovereign-only war and diplomacy state
        /// as one political transition. All callers use the hierarchy's canonical
        /// acceptance calculation; no caller may assign overlordId directly.
        /// </summary>
        public static bool TryAcceptIndependentVassal(
            PrototypeFactionHierarchy hierarchy, PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy, string overlordId, string candidateId,
            PrototypeVassalRecord relationship, int currentTurn,
            out int acceptanceScore, out List<string> events, out string reason)
        {
            acceptanceScore = 0;
            events = new List<string>();
            reason = string.Empty;
            PrototypeFaction overlord = hierarchy == null ? null : hierarchy.Find(overlordId);
            PrototypeFaction candidate = hierarchy == null ? null : hierarchy.Find(candidateId);
            if (overlord == null || candidate == null || overlord == candidate ||
                overlord.isEliminated || candidate.isEliminated ||
                !overlord.IsIndependent || !candidate.IsIndependent ||
                hierarchy.AreInSameRealm(overlordId, candidateId))
            {
                reason = "Vassalage requires two living, independent sovereigns from different realms.";
                return false;
            }
            if (!hierarchy.TryAcceptVassal(overlordId, candidateId, relationship,
                out acceptanceScore, out reason))
                return false;

            events.Add(candidateId + " entered vassalage under " + overlordId + ".");
            if (wars != null)
                events.AddRange(wars.ReconcileSovereignWars(hierarchy,
                    currentTurn < 0 ? 0 : currentTurn));
            events.AddRange(ReconcileWarDiplomacy(hierarchy, wars, diplomacy, currentTurn));
            reason = "Vassalage accepted; sovereign wars and diplomatic relations reconciled.";
            return true;
        }

        public static bool TryAcceptDefeatedVassal(
            PrototypeFactionHierarchy hierarchy, PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy, string overlordId, string defeatedId,
            int warScore, bool sharesFrontier, int currentTurn,
            out int acceptanceScore, out List<string> events, out string reason)
        {
            acceptanceScore = 0;
            events = new List<string>();
            reason = string.Empty;
            PrototypeFaction overlord = hierarchy == null ? null : hierarchy.Find(overlordId);
            PrototypeFaction defeated = hierarchy == null ? null : hierarchy.Find(defeatedId);
            if (warScore < PrototypeCampaignBalanceSettings.Current.aiWarSubmissionScoreThreshold || overlord == null || defeated == null ||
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
                discontent = warScore >= PrototypeCampaignBalanceSettings.Current.aiDefeatedVassalHighWarScore ? PrototypeCampaignBalanceSettings.Current.aiDefeatedVassalHighDiscontent : warScore >= PrototypeCampaignBalanceSettings.Current.aiDefeatedVassalMediumWarScore ? PrototypeCampaignBalanceSettings.Current.aiDefeatedVassalMediumDiscontent : PrototypeCampaignBalanceSettings.Current.aiDefeatedVassalLowDiscontent,
                powerRatio = powerRatio, hasExistingOverlord = false,
                overlordPrestigeHigher = overlord.prestige > defeated.prestige,
                isAdjacent = sharesFrontier, sharesEnemy = false, warPressure = PrototypeCampaignBalanceSettings.Current.vassalWarPressureCap
            };
            return TryAcceptIndependentVassal(hierarchy, wars, diplomacy,
                overlordId, defeatedId, terms, currentTurn,
                out acceptanceScore, out events, out reason);
        }

        public static bool TryReleaseVassal(
            PrototypeFactionHierarchy hierarchy, PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy, string overlordId, string vassalId,
            int currentTurn, out List<string> events, out string reason)
        {
            events = new List<string>();
            reason = string.Empty;
            PrototypeFaction overlord = hierarchy == null ? null : hierarchy.Find(overlordId);
            PrototypeFaction vassal = hierarchy == null ? null : hierarchy.Find(vassalId);
            if (overlord == null || vassal == null || overlord.isEliminated ||
                vassal.isEliminated || vassal.overlordId != overlordId)
            {
                reason = "The requested direct vassal relationship does not exist.";
                return false;
            }
            if (!hierarchy.ReleaseVassal(overlordId, vassalId))
            {
                reason = "The political hierarchy rejected the release.";
                return false;
            }
            events.Add(vassalId + " regained independence from " + overlordId + ".");
            if (diplomacy != null)
                events.Add(diplomacy.RecordIndependence(overlordId, vassalId, currentTurn));
            if (wars != null) events.AddRange(wars.ReconcileSovereignWars(hierarchy, currentTurn));
            events.AddRange(ReconcileWarDiplomacy(hierarchy, wars, diplomacy, currentTurn));
            reason = "Vassalage, sovereign war status and diplomatic relations reconciled.";
            return true;
        }

        /// <summary>
        /// Audits one complete campaign snapshot. Each subsystem may be locally valid
        /// while disagreeing with another subsystem, so persistence and diagnostics
        /// must evaluate their shared political and territorial invariants together.
        /// </summary>
        public static List<string> GetCampaignIntegrityIssues(
            PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory,
            PrototypeWarSystem wars, PrototypeDiplomacySystem diplomacy,
            PrototypeCampaignArmySystem armies, int currentTurn,
            bool allowEliminatedPlayer = false)
        {
            var issues = new List<string>();
            if (hierarchy == null)
            {
                issues.Add("Campaign integrity requires a faction hierarchy.");
                return issues;
            }
            if (territory == null)
                issues.Add("Campaign integrity requires a territory world.");
            if (wars == null)
                issues.Add("Campaign integrity requires a war system.");
            if (diplomacy == null)
                issues.Add("Campaign integrity requires a diplomacy system.");

            issues.AddRange(hierarchy.GetIntegrityIssues(allowEliminatedPlayer));
            PrototypeFaction playerFaction = hierarchy.Find("PLAYER");
            if (playerFaction == null || playerFaction.isEliminated != allowEliminatedPlayer)
                issues.Add("Player elimination state does not match the campaign outcome.");
            if (territory != null)
            {
                if (territory.factionIds == null ||
                    territory.factionIds.Count != hierarchy.Factions.Count)
                    issues.Add("Territory faction roster does not match the political hierarchy.");
                else
                {
                    for (int i = 0; i < hierarchy.Factions.Count; i++)
                    {
                        PrototypeFaction faction = hierarchy.Factions[i];
                        if (faction == null || !territory.factionIds.Contains(faction.factionId) ||
                            faction.isEliminated != territory.IsFactionEliminated(faction.factionId) ||
                            !territory.HasValidFactionTerritory(faction.factionId))
                            issues.Add("Political and territorial lifecycle disagree for " +
                                (faction == null ? "<null>" : faction.factionId) + ".");
                    }
                }
                if (!territory.HasValidTerritoryOwnership())
                    issues.Add("Territory ownership, capital, or connected-realm integrity failed.");
            }

            if (wars != null)
            {
                issues.AddRange(wars.GetRecordIntegrityIssues());
                issues.AddRange(wars.GetWarQueueIntegrityIssues(hierarchy));
                for (int i = 0; i < wars.Wars.Count; i++)
                {
                    PrototypeWarRecord war = wars.Wars[i];
                    if (war == null || !war.isActive) continue;
                    if (!hierarchy.IsSovereign(war.attackerId) ||
                        !hierarchy.IsSovereign(war.defenderId) ||
                        hierarchy.AreInSameRealm(war.attackerId, war.defenderId))
                        issues.Add("Active war " + i +
                            " has a non-sovereign signatory or two signatories in the same realm.");
                }
            }

            if (diplomacy != null)
            {
                issues.AddRange(diplomacy.GetIntegrityIssues(hierarchy));
                int safeTurn = currentTurn < 0 ? 0 : currentTurn;
                for (int i = 0; i < diplomacy.Relations.Count; i++)
                {
                    PrototypeDiplomacyRelation relation = diplomacy.Relations[i];
                    if (relation == null || relation.treaty == PrototypeTreatyType.None ||
                        relation.endTurn <= safeTurn) continue;
                    if (!hierarchy.IsSovereign(relation.factionA) ||
                        !hierarchy.IsSovereign(relation.factionB) ||
                        hierarchy.AreInSameRealm(relation.factionA, relation.factionB))
                        issues.Add("Active treaty " + i +
                            " has a non-sovereign signatory or signatories in the same realm.");
                }
            }

            if (armies != null)
            {
                if (territory == null)
                    issues.Add("Campaign armies cannot be validated without territory.");
                else issues.AddRange(armies.GetArmyIntegrityIssues(hierarchy, territory));
            }
            return issues;
        }

        public static List<string> ReconcileWarDiplomacy(
            PrototypeFactionHierarchy hierarchy, PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy, int currentTurn)
        {
            var events = new List<string>();
            if (hierarchy == null || diplomacy == null) return events;
            int safeTurn = currentTurn < 0 ? 0 : currentTurn;
            if (wars != null)
            {
                for (int i = 0; i < wars.Wars.Count; i++)
                {
                    PrototypeWarRecord war = wars.Wars[i];
                    if (war == null || war.isActive || war.endedTurn < 0 ||
                        war.endedTurn > safeTurn || war.outcome == PrototypeWarOutcome.Ongoing) continue;
                    PrototypeFaction attacker = hierarchy.Find(war.attackerId);
                    PrototypeFaction defender = hierarchy.Find(war.defenderId);
                    if (attacker == null || defender == null ||
                        attacker.isEliminated || defender.isEliminated) continue;
                    bool alreadyRecorded = false;
                    for (int r = 0; r < diplomacy.Relations.Count; r++)
                    {
                        PrototypeDiplomacyRelation relation = diplomacy.Relations[r];
                        if (relation == null || relation.lastWarConclusionTurn < war.endedTurn) continue;
                        bool samePair =
                            (relation.factionA == war.attackerId && relation.factionB == war.defenderId) ||
                            (relation.factionA == war.defenderId && relation.factionB == war.attackerId);
                        if (samePair) { alreadyRecorded = true; break; }
                    }
                    if (alreadyRecorded) continue;
                    events.Add(diplomacy.RecordWarConclusion(
                        war.attackerId, war.defenderId, war.battleCount,
                        war.outcome == PrototypeWarOutcome.WhitePeace, safeTurn));
                }
            }
            events.AddRange(diplomacy.ReconcilePoliticalRelations(hierarchy, safeTurn));
            return events;
        }
    }
}
