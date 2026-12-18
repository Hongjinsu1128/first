using System;
using System.Collections.Generic;

namespace Eldoria
{
    public enum PrototypeCampaignOutcome { InProgress, Victory, Defeat }

    [Serializable]
    public sealed class PrototypeCampaignEndgameState
    {
        public PrototypeCampaignOutcome outcome = PrototypeCampaignOutcome.InProgress;
        public int endTurn = -1;
        public int lastEvaluatedTurn;
        public int elapsedTurns;
        public string message = "The struggle for the continent continues.";

        public void Reset()
        {
            outcome = PrototypeCampaignOutcome.InProgress;
            endTurn = -1;
            lastEvaluatedTurn = 0;
            elapsedTurns = 0;
            message = "The struggle for the continent continues.";
        }
    }

    public static class PrototypeCampaignEndgameRules
    {
        public static bool Evaluate(PrototypeTerritoryWorld territory,
            PrototypeFactionHierarchy hierarchy, PrototypeCampaignArmySystem armies,
            PrototypeCampaignEndgameState state, int currentTurn)
        {
            if (territory == null || hierarchy == null || state == null ||
                state.outcome != PrototypeCampaignOutcome.InProgress) return false;

            state.lastEvaluatedTurn = Math.Max(state.lastEvaluatedTurn, currentTurn);
            state.elapsedTurns = Math.Max(0, currentTurn);
            PrototypeFaction player = hierarchy.Find("PLAYER");
            if (player == null || player.isEliminated ||
                territory.IsFactionEliminated("PLAYER") || territory.CountOwnedTiles("PLAYER") <= 0)
            {
                state.outcome = PrototypeCampaignOutcome.Defeat;
                state.endTurn = Math.Max(0, currentTurn);
                state.message = "DEFEAT — your sovereign realm has fallen.";
                return true;
            }

            var coalition = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isEliminated) continue;
                if (hierarchy.GetPoliticalRoot(faction.factionId) == "PLAYER")
                    coalition.Add(faction.factionId);
            }

            int climateZones = territory.CountCoalitionSettledClimateZones(coalition);
            bool hostileRealmsDefeated = true;
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isEliminated || coalition.Contains(faction.factionId)) continue;
                if (territory.CountOwnedTiles(faction.factionId) > 0)
                {
                    hostileRealmsDefeated = false;
                    break;
                }
                // A realm with no holdings is not fully defeated while its
                // sovereign field army still exists, even if it is regrouping,
                // defending, occupying, or supporting rather than marching.
                PrototypeCampaignArmyState army = armies == null ? null : armies.FindArmy(faction.factionId);
                if (army != null)
                {
                    hostileRealmsDefeated = false;
                    break;
                }
            }

            if (player.rank == PrototypeRulerRank.King && climateZones >= 4 && hostileRealmsDefeated)
            {
                state.outcome = PrototypeCampaignOutcome.Victory;
                state.endTurn = Math.Max(0, currentTurn);
                state.message = "VICTORY — your royal coalition has secured continental hegemony.";
                return true;
            }
            return false;
        }
    }
}
