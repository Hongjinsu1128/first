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
        EnqueueFacilityConstruction = 5,
        UpgradeSettlementDefense = 6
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
        // Number of recruitment batches; zero preserves legacy single-batch AI commands.
        public int recruitmentCount;
        public int facilityType;
        public int woodCost, stoneCost, ironCost, foodCost, goldCost;
        public int settlementProjectCount;
        // AI may target an economically preferred reachable region; player defaults preserve global deterministic selection.
        public bool usePreferredFrontierRegion;
        public int preferredFrontierRegionIndex;
        // AI settlement projects can reserve a development region; player defaults keep global placement.
        public bool usePreferredSettlementRegion;
        public int preferredSettlementRegionIndex;
        public int settlementX, settlementZ;
        public int constructionWorkHours;
        public bool upgradeWalls;
    }

    /// <summary>
    /// Canonical construction economy shared by player and AI commands.
    /// Facility ids: 0–5 economy, 6 barracks, 7 cavalry stable, 8 workshop, 9 smithy, 10 lord castle.
    /// </summary>
    public static class PrototypeCampaignFacilityRules
    {
        public const int Farm = 0;
        public const int Lumberyard = 1;
        public const int Quarry = 2;
        public const int Mine = 3;
        public const int Market = 4;
        public const int Pasture = 5;
        public const int Barracks = 6;
        public const int CavalryStable = 7;
        public const int Workshop = 8;
        public const int Smithy = 9;
        public const int LordCastle = 10;

        public static bool RequiresLocalLordCastle(int facilityType, int targetLevel)
        {
            return facilityType >= Barracks && facilityType <= Smithy && targetLevel > 1;
        }

        public static int GetRequiredLocalLordCastleLevel(int facilityType, int targetLevel)
        {
            return RequiresLocalLordCastle(facilityType, targetLevel)
                ? targetLevel - 1 : 0;
        }

        public static int ConstructionWorkHours => System.Math.Max(1, PrototypeCampaignBalanceSettings.Current.constructionWorkHours);

        public static int GetConstructionWorkHours(int targetLevel)
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            switch (targetLevel)
            {
                case 1: return System.Math.Max(1, balance.constructionWorkHours);
                case 2: return System.Math.Max(1, balance.constructionLevel2WorkHours);
                case 3: return System.Math.Max(1, balance.constructionLevel3WorkHours);
                case 4: return System.Math.Max(1, balance.constructionLevel4WorkHours);
                case 5: return System.Math.Max(1, balance.constructionLevel5WorkHours);
                default: return System.Math.Max(1, balance.constructionLevel5WorkHours);
            }
        }

        public static bool TryGetTerms(int facilityType, out PrototypeResourceBundle cost,
            out int workHours)
        {
            cost = new PrototypeResourceBundle();
            workHours = ConstructionWorkHours;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            switch (facilityType)
            {
                case 0: cost.wood=NonNegative(balance.farmWood); cost.gold=NonNegative(balance.farmGold); return true;
                case 1: cost.wood=NonNegative(balance.lumberyardWood); cost.gold=NonNegative(balance.lumberyardGold); return true;
                case 2: cost.wood=NonNegative(balance.quarryWood); cost.gold=NonNegative(balance.quarryGold); return true;
                case 3: cost.wood=NonNegative(balance.mineWood); cost.stone=NonNegative(balance.mineStone); cost.gold=NonNegative(balance.mineGold); return true;
                case 4: cost.wood=NonNegative(balance.marketWood); cost.stone=NonNegative(balance.marketStone); cost.gold=NonNegative(balance.marketGold); return true;
                case 5: cost.wood=NonNegative(balance.pastureWood); cost.stone=NonNegative(balance.pastureStone); cost.gold=NonNegative(balance.pastureGold); return true;
                case 6: cost.wood=NonNegative(balance.barracksWood); cost.stone=NonNegative(balance.barracksStone); cost.gold=NonNegative(balance.barracksGold); return true;
                case 7: cost.wood=NonNegative(balance.cavalryStableWood); cost.stone=NonNegative(balance.cavalryStableStone); cost.gold=NonNegative(balance.cavalryStableGold); return true;
                case 8: cost.wood=NonNegative(balance.workshopWood); cost.stone=NonNegative(balance.workshopStone); cost.iron=NonNegative(balance.workshopIron); cost.gold=NonNegative(balance.workshopGold); return true;
                case 9: cost.wood=NonNegative(balance.smithyWood); cost.stone=NonNegative(balance.smithyStone); cost.iron=NonNegative(balance.smithyIron); cost.gold=NonNegative(balance.smithyGold); return true;
                case 10: cost.wood=NonNegative(balance.lordCastleWood); cost.stone=NonNegative(balance.lordCastleStone); cost.iron=NonNegative(balance.lordCastleIron); cost.gold=NonNegative(balance.lordCastleGold); return true;
                default: cost=null; workHours=0; return false;
            }
        }

        public static bool TryGetDefenseUpgradeTerms(bool upgradeWalls, int currentLevel,
            out PrototypeResourceBundle cost)
        {
            cost = null;
            if (currentLevel < 0 || currentLevel >= 10) return false;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int level = currentLevel;
            cost = new PrototypeResourceBundle {
                wood=NonNegative((upgradeWalls ? balance.wallWoodBase : balance.defenseWoodBase) +
                    (upgradeWalls ? balance.wallWoodPerLevel : balance.defenseWoodPerLevel) * level),
                stone=NonNegative((upgradeWalls ? balance.wallStoneBase : balance.defenseStoneBase) +
                    (upgradeWalls ? balance.wallStonePerLevel : balance.defenseStonePerLevel) * level),
                iron=NonNegative((upgradeWalls ? balance.wallIronBase : balance.defenseIronBase) +
                    (upgradeWalls ? balance.wallIronPerLevel : balance.defenseIronPerLevel) * level),
                gold=NonNegative(balance.fortificationGoldBase + balance.fortificationGoldPerLevel * level)
            };
            return true;
        }

        private static int NonNegative(int value) { return System.Math.Max(0, value); }
    }

    /// <summary>
    /// Shared execution boundary for campaign commands. Eligibility and presentation
    /// remain in the caller; canonical resource and force mutations happen here.
    /// </summary>
    public static class PrototypeCampaignCommandExecutor
    {
        public static int FrontierClaimWoodCost => System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.frontierClaimWood);
        public static int FrontierClaimFoodCost => System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.frontierClaimFood);
        public static int FrontierClaimGoldCost => System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.frontierClaimGold);

        public static int SettlementProjectWoodCost => System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.settlementProjectWood);
        public static int SettlementProjectStoneCost => System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.settlementProjectStone);
        public static int SettlementProjectGoldCost => System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.settlementProjectGold);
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
                    int requiredBuilding = PrototypeRecruitmentRules.GetRequiredBuilding(command.unitType);
                    if (territoryWorld != null && requiredBuilding >= 0 &&
                        !territoryWorld.HasFacilityLevel(command.actorFactionId, requiredBuilding))
                    {
                        reason = PrototypeRecruitmentRules.GetRequiredBuildingName(command.unitType) +
                            " 건설이 완료되어야 해당 병종을 모집할 수 있습니다.";
                        return false;
                    }
                    return command.recruitmentCount <= 0
                        ? PrototypeRecruitmentRules.TryRecruit(treasury, force, command.unitType, out reason)
                        : PrototypeRecruitmentRules.TryRecruit(treasury, force, command.unitType,
                            command.recruitmentCount, out reason);
                case PrototypeCampaignCommandType.UpgradeSpecialistFacility:
                    if (treasury == null || territoryWorld == null)
                    {
                        reason = "Facility upgrade requires a treasury and territory world.";
                        return false;
                    }
                    PrototypeResourceBundle upgradeCost;
                    if (!PrototypeCampaignFacilityRules.TryGetTerms(command.facilityType,
                        out upgradeCost, out _))
                    {
                        reason = "Specialist facility type is invalid.";
                        return false;
                    }
                    if (treasury.wood < upgradeCost.wood || treasury.stone < upgradeCost.stone ||
                        treasury.iron < upgradeCost.iron || treasury.food < upgradeCost.food ||
                        treasury.gold < upgradeCost.gold)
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
                    treasury.wood -= upgradeCost.wood;
                    treasury.stone -= upgradeCost.stone;
                    treasury.iron -= upgradeCost.iron;
                    treasury.food -= upgradeCost.food;
                    treasury.gold -= upgradeCost.gold;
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
                case PrototypeCampaignCommandType.UpgradeSettlementDefense:
                    if (treasury == null || territoryWorld == null)
                    {
                        reason = "Settlement defense upgrade requires a treasury and territory world.";
                        return false;
                    }
                    PrototypeTerritoryTile defenseTile;
                    int defenseWood, defenseStone, defenseIron, defenseGold;
                    if (!territoryWorld.TryUpgradeSettlementDefense(command.actorFactionId,
                        command.upgradeWalls, treasury.wood, treasury.stone, treasury.iron,
                        treasury.gold, out defenseTile, out defenseWood, out defenseStone,
                        out defenseIron, out defenseGold))
                    {
                        reason = "No threatened settlement has an affordable defense upgrade.";
                        return false;
                    }
                    treasury.wood -= defenseWood;
                    treasury.stone -= defenseStone;
                    treasury.iron -= defenseIron;
                    treasury.gold -= defenseGold;
                    upgradedTile = defenseTile;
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
                        command.actorFactionId, campaignTurn,
                        command.usePreferredSettlementRegion ? command.preferredSettlementRegionIndex : -1,
                        out claimedTile))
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
                    if (treasury.wood < FrontierClaimWoodCost || treasury.food < FrontierClaimFoodCost || treasury.gold < FrontierClaimGoldCost)
                    {
                        reason = "Insufficient resources for a frontier claim.";
                        return false;
                    }
                    if (!territoryWorld.TryClaimAdjacent(
                        command.actorFactionId, campaignTurn,
                        command.usePreferredFrontierRegion ? command.preferredFrontierRegionIndex : -1,
                        out claimedTile))
                    {
                        reason = "No eligible adjacent frontier tile is available.";
                        return false;
                    }
                    treasury.wood -= FrontierClaimWoodCost;
                    treasury.food -= FrontierClaimFoodCost;
                    treasury.gold -= FrontierClaimGoldCost;
                    return true;
                default:
                    reason = "Unsupported campaign command.";
                    return false;
            }
        }
    }
}
