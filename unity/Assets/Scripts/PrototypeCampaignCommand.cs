using Eldoria.WorldPrototype;

namespace Eldoria
{
    public enum PrototypeCampaignCommandType
    {
        Recruit = 0,
        ClaimAdjacent = 1,
        UpgradeSpecialistFacility = 2,
        FundSettlementProject = 3,
        EstablishSettlement = 4,
        EnqueueFacilityConstruction = 5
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
        public int facilityType;
        public int woodCost, stoneCost, ironCost, foodCost, goldCost;
        public int settlementProjectCount;
        public int settlementX, settlementZ;
        public int constructionWorkHours;
    }

    /// <summary>
    /// Canonical construction economy shared by player and AI commands.
    /// Facility ids: 0 farm, 1 lumberyard, 2 quarry, 3 mine, 4 market, 5 pasture.
    /// </summary>
    public static class PrototypeCampaignFacilityRules
    {
        public const int ConstructionWorkHours = 24;

        public static bool TryGetTerms(int facilityType, out PrototypeResourceBundle cost,
            out int workHours)
        {
            cost = new PrototypeResourceBundle();
            workHours = ConstructionWorkHours;
            switch (facilityType)
            {
                // Preserve the established AI economy costs as the shared campaign rules.
                case 0: cost.wood=20; cost.gold=15; return true;
                case 1: cost.wood=30; cost.gold=25; return true;
                case 2: cost.wood=25; cost.gold=25; return true;
                case 3: cost.wood=35; cost.stone=15; cost.gold=30; return true;
                case 4: cost.wood=25; cost.stone=25; cost.gold=35; return true;
                case 5: cost.wood=30; cost.stone=15; cost.gold=25; return true;
                default: cost=null; workHours=0; return false;
            }
        }
    }

    /// <summary>
    /// Shared execution boundary for campaign commands. Eligibility and presentation
    /// remain in the caller; canonical resource and force mutations happen here.
    /// </summary>
    public static class PrototypeCampaignCommandExecutor
    {
        public const int SettlementProjectWoodCost = 30;
        public const int SettlementProjectStoneCost = 15;
        public const int SettlementProjectGoldCost = 20;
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
            PrototypeTerritoryTile ignoredUpgrade;
            return TryExecute(command, treasury, force, territoryWorld, campaignTurn,
                out claimedTile, out ignoredUpgrade, out reason);
        }

        public static bool TryExecute(PrototypeCampaignCommand command,
            PrototypeResourceBundle treasury, PrototypeForce force,
            PrototypeTerritoryWorld territoryWorld, int campaignTurn,
            out PrototypeTerritoryTile claimedTile, out PrototypeTerritoryTile upgradedTile,
            out string reason)
        {
            claimedTile = null;
            upgradedTile = null;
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
                case PrototypeCampaignCommandType.UpgradeSpecialistFacility:
                    if (treasury == null || territoryWorld == null)
                    {
                        reason = "Facility upgrade requires a treasury and territory world.";
                        return false;
                    }
                    if (command.woodCost < 0 || command.stoneCost < 0 ||
                        command.ironCost < 0 || command.foodCost < 0 || command.goldCost < 0)
                    {
                        reason = "Facility upgrade costs cannot be negative.";
                        return false;
                    }
                    if (treasury.wood < command.woodCost || treasury.stone < command.stoneCost ||
                        treasury.iron < command.ironCost || treasury.food < command.foodCost ||
                        treasury.gold < command.goldCost)
                    {
                        reason = "Insufficient resources for a specialist facility upgrade.";
                        return false;
                    }
                    if (!territoryWorld.TryUpgradeSpecialistFacility(
                        command.actorFactionId, command.facilityType, out upgradedTile))
                    {
                        reason = "No eligible specialist facility site is available.";
                        return false;
                    }
                    treasury.wood -= command.woodCost;
                    treasury.stone -= command.stoneCost;
                    treasury.iron -= command.ironCost;
                    treasury.food -= command.foodCost;
                    treasury.gold -= command.goldCost;
                    return true;
                case PrototypeCampaignCommandType.EnqueueFacilityConstruction:
                    if (treasury == null || territoryWorld == null)
                    {
                        reason = "Facility construction requires a treasury and territory world.";
                        return false;
                    }
                    PrototypeResourceBundle constructionCost;
                    int constructionHours;
                    if (!PrototypeCampaignFacilityRules.TryGetTerms(command.facilityType,
                        out constructionCost, out constructionHours))
                    {
                        reason = "Facility construction type is invalid.";
                        return false;
                    }
                    if (treasury.wood < constructionCost.wood || treasury.stone < constructionCost.stone ||
                        treasury.iron < constructionCost.iron || treasury.food < constructionCost.food ||
                        treasury.gold < constructionCost.gold)
                    {
                        reason = "Insufficient resources for canonical facility construction.";
                        return false;
                    }
                    if (!territoryWorld.TryEnqueueFacilityConstruction(command.actorFactionId,
                        command.settlementX, command.settlementZ, command.facilityType,
                        constructionHours, out reason)) return false;
                    treasury.wood -= constructionCost.wood;
                    treasury.stone -= constructionCost.stone;
                    treasury.iron -= constructionCost.iron;
                    treasury.food -= constructionCost.food;
                    treasury.gold -= constructionCost.gold;
                    return true;
                case PrototypeCampaignCommandType.FundSettlementProject:
                    if (treasury == null || territoryWorld == null ||
                        command.settlementProjectCount < 0 || command.settlementProjectCount >= 2 ||
                        territoryWorld.CountOwnedTiles(command.actorFactionId) <= 0)
                    {
                        reason = "Settlement project funding requires owned territory, a valid treasury, and an unfinished project stage.";
                        return false;
                    }
                    if (command.woodCost != SettlementProjectWoodCost ||
                        command.stoneCost != SettlementProjectStoneCost ||
                        command.ironCost != 0 || command.foodCost != 0 ||
                        command.goldCost != SettlementProjectGoldCost)
                    {
                        reason = "Settlement project costs must match the canonical rule.";
                        return false;
                    }
                    if (treasury.wood < SettlementProjectWoodCost ||
                        treasury.stone < SettlementProjectStoneCost ||
                        treasury.gold < SettlementProjectGoldCost)
                    {
                        reason = "Insufficient resources for settlement project funding.";
                        return false;
                    }
                    treasury.wood -= SettlementProjectWoodCost;
                    treasury.stone -= SettlementProjectStoneCost;
                    treasury.gold -= SettlementProjectGoldCost;
                    return true;
                case PrototypeCampaignCommandType.EstablishSettlement:
                    if (territoryWorld == null || command.settlementProjectCount != 2)
                    {
                        reason = "Settlement establishment requires exactly two funded project stages and a territory world.";
                        return false;
                    }
                    if (!territoryWorld.TryEstablishSettlement(
                        command.actorFactionId, campaignTurn, out claimedTile))
                    {
                        reason = "No eligible owned territory is available for settlement establishment.";
                        return false;
                    }
                    return true;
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
