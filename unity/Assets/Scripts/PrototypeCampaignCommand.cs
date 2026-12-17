using Eldoria.WorldPrototype;

namespace Eldoria
{
    public enum PrototypeCampaignCommandType
    {
        Recruit = 0,
        ClaimAdjacent = 1
    }

    /// <summary>
    /// A deterministic intent submitted by either the player adapter or an AI planner.
    /// The command contains no Unity objects and does not mutate campaign state itself.
    /// </summary>
    public struct PrototypeCampaignCommand
    {
        public string actorFactionId;
        public PrototypeCampaignCommandType type;
        public string unitType;
    }

    /// <summary>
    /// Shared execution boundary for campaign commands. Eligibility and presentation
    /// remain in the caller; canonical resource and force mutations happen here.
    /// </summary>
    public static class PrototypeCampaignCommandExecutor
    {
        public static bool TryExecute(PrototypeCampaignCommand command,
            PrototypeResourceBundle treasury, PrototypeForce force, out string reason)
        {
            PrototypeTerritoryTile ignoredTile;
            return TryExecute(command, treasury, force, null, 0, out ignoredTile, out reason);
        }

        public static bool TryExecute(PrototypeCampaignCommand command,
            PrototypeResourceBundle treasury, PrototypeForce force,
            PrototypeTerritoryWorld territoryWorld, int campaignTurn,
            out PrototypeTerritoryTile claimedTile, out string reason)
        {
            claimedTile = null;
            reason = string.Empty;
            if (string.IsNullOrWhiteSpace(command.actorFactionId))
            {
                reason = "Campaign command actor is invalid.";
                return false;
            }

            switch (command.type)
            {
                case PrototypeCampaignCommandType.Recruit:
                    return PrototypeRecruitmentRules.TryRecruit(
                        treasury, force, command.unitType, out reason);
                case PrototypeCampaignCommandType.ClaimAdjacent:
                    if (treasury == null || territoryWorld == null)
                    {
                        reason = "Frontier claim requires a treasury and territory world.";
                        return false;
                    }
                    if (treasury.wood < 10 || treasury.food < 5 || treasury.gold < 5)
                    {
                        reason = "Insufficient resources for a frontier claim.";
                        return false;
                    }
                    if (!territoryWorld.TryClaimAdjacent(
                        command.actorFactionId, campaignTurn, out claimedTile))
                    {
                        reason = "No eligible adjacent frontier tile is available.";
                        return false;
                    }
                    treasury.wood -= 10;
                    treasury.food -= 5;
                    treasury.gold -= 5;
                    return true;
                default:
                    reason = "Unsupported campaign command.";
                    return false;
            }
        }
    }
}
