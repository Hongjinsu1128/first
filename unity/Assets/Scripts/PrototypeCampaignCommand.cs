using Eldoria.WorldPrototype;

namespace Eldoria
{
    public enum PrototypeCampaignCommandType
    {
        Recruit = 0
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
                default:
                    reason = "Unsupported campaign command.";
                    return false;
            }
        }
    }
}
