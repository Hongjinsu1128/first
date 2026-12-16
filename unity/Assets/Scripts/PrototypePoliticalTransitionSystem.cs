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

            var concludedWars = new List<PrototypeWarRecord>();
            if (wars != null)
            {
                for (int i = 0; i < wars.Wars.Count; i++)
                {
                    PrototypeWarRecord war = wars.Wars[i];
                    if (war != null && war.isActive &&
                        (war.attackerId == factionId || war.defenderId == factionId))
                        concludedWars.Add(war);
                }
                wars.ConcludeWarsForEliminatedFaction(factionId, currentTurn);
                for (int i = 0; i < concludedWars.Count; i++)
                {
                    PrototypeWarRecord war = concludedWars[i];
                    if (diplomacy != null)
                        events.Add(diplomacy.RecordWarConclusion(
                            war.attackerId, war.defenderId, war.battleCount, false, currentTurn));
                }
                List<string> sovereignChanges =
                    wars.ReconcileSovereignWars(hierarchy, currentTurn);
                events.AddRange(sovereignChanges);
            }

            if (diplomacy != null)
                events.AddRange(diplomacy.ReconcilePoliticalRelations(hierarchy, currentTurn));
            if (armies != null) armies.RemoveArmy(factionId);

            reason = "Territorial, political, war, diplomatic and army state finalized.";
            return true;
        }
    }
}
