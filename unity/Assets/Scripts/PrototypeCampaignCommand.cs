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
    /// Central mutable tuning values for campaign construction and recruitment.
    /// Gameplay rules read this shared object at execution time; save data stores
    /// campaign state, not these balance defaults.
    /// </summary>
    [System.Serializable]
    public sealed class PrototypeCampaignBalanceSettings
    {
        private static PrototypeCampaignBalanceSettings current = CreateDefaults();
        public static PrototypeCampaignBalanceSettings Current
        {
            get { if (current == null) current = CreateDefaults(); return current; }
            set { current = value ?? CreateDefaults(); }
        }

        // Balance patch: ordinary facility upgrades now take 2 campaign hours (was 6; originally 24).
        // The existing first-ever player upgrade 30-second onboarding exception remains unchanged.
        public int constructionWorkHours = 2;
        public int farmWood = 20, farmGold = 15;
        public int lumberyardWood = 30, lumberyardGold = 25;
        public int quarryWood = 25, quarryGold = 25;
        public int mineWood = 35, mineStone = 15, mineGold = 30;
        public int marketWood = 25, marketStone = 25, marketGold = 35;
        public int pastureWood = 30, pastureStone = 15, pastureGold = 25;

        public int spearmenWood = 10, spearmenIron = 5, spearmenFood = 30, spearmenGold = 15, spearmenAmount = 5;
        public int archersWood = 15, archersIron = 3, archersFood = 30, archersGold = 15, archersAmount = 5;
        public int cavalryWood = 10, cavalryIron = 15, cavalryFood = 50, cavalryGold = 35, cavalryAmount = 2;
        public int ramWood = 30, ramIron = 10, ramFood = 30, ramGold = 25, ramAmount = 1;
        public int catapultWood = 40, catapultIron = 15, catapultFood = 40, catapultGold = 35, catapultAmount = 1;
        public int garrisonSpearmenFood = 20, garrisonSpearmenIron = 6, garrisonSpearmenGold = 14, garrisonSpearmenAmount = 4;
        public int garrisonArchersFood = 24, garrisonArchersIron = 9, garrisonArchersGold = 18, garrisonArchersAmount = 3;
        public int settlementProjectWood = 30, settlementProjectStone = 15, settlementProjectGold = 20;
        public int wallWoodBase = 18, wallWoodPerLevel = 12, wallStoneBase = 22, wallStonePerLevel = 14;
        public int wallIronBase = 2, wallIronPerLevel = 2;
        public int defenseWoodBase = 24, defenseWoodPerLevel = 15, defenseStoneBase = 14, defenseStonePerLevel = 10;
        public int defenseIronBase = 5, defenseIronPerLevel = 4;
        public int fortificationGoldBase = 12, fortificationGoldPerLevel = 10;

        public static PrototypeCampaignBalanceSettings CreateDefaults()
        {
            return new PrototypeCampaignBalanceSettings();
        }
    }

    /// <summary>
    /// Canonical construction economy shared by player and AI commands.
    /// Facility ids: 0 farm, 1 lumberyard, 2 quarry, 3 mine, 4 market, 5 pasture.
    /// </summary>
    public static class PrototypeCampaignFacilityRules
    {
        public static int ConstructionWorkHours => System.Math.Max(1, PrototypeCampaignBalanceSettings.Current.constructionWorkHours);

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
        public const int FrontierClaimWoodCost = 10;
        public const int FrontierClaimFoodCost = 5;
        public const int FrontierClaimGoldCost = 5;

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
                    return PrototypeRecruitmentRules.TryRecruit(
                        treasury, force, command.unitType, out reason);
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
