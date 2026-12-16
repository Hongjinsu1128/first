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
            if (wars != null) events.AddRange(wars.ReconcileSovereignWars(hierarchy, currentTurn));
            events.AddRange(ReconcileWarDiplomacy(hierarchy, wars, diplomacy, currentTurn));
            reason = "Vassalage, sovereign war status and diplomatic relations reconciled.";
            return true;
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
