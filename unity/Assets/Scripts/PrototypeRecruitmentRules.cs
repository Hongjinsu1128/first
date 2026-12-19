using System;
using Eldoria.WorldPrototype;

namespace Eldoria
{
    public static class PrototypeRecruitmentRules
    {
        public static bool TryGetTerms(string unitType, out PrototypeResourceBundle cost, out int amount)
        {
            cost = new PrototypeResourceBundle();
            amount = 0;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen":
                    cost.wood=NonNegative(balance.spearmenWood); cost.iron=NonNegative(balance.spearmenIron);
                    cost.food=NonNegative(balance.spearmenFood); cost.gold=NonNegative(balance.spearmenGold);
                    amount=Positive(balance.spearmenAmount); return true;
                case "archers":
                    cost.wood=NonNegative(balance.archersWood); cost.iron=NonNegative(balance.archersIron);
                    cost.food=NonNegative(balance.archersFood); cost.gold=NonNegative(balance.archersGold);
                    amount=Positive(balance.archersAmount); return true;
                case "cavalry":
                    cost.wood=NonNegative(balance.cavalryWood); cost.iron=NonNegative(balance.cavalryIron);
                    cost.food=NonNegative(balance.cavalryFood); cost.gold=NonNegative(balance.cavalryGold);
                    amount=Positive(balance.cavalryAmount); return true;
                case "ram":
                    cost.wood=NonNegative(balance.ramWood); cost.iron=NonNegative(balance.ramIron);
                    cost.food=NonNegative(balance.ramFood); cost.gold=NonNegative(balance.ramGold);
                    amount=Positive(balance.ramAmount); return true;
                case "catapult":
                    cost.wood=NonNegative(balance.catapultWood); cost.iron=NonNegative(balance.catapultIron);
                    cost.food=NonNegative(balance.catapultFood); cost.gold=NonNegative(balance.catapultGold);
                    amount=Positive(balance.catapultAmount); return true;
                default: cost=null; return false;
            }
        }

        public static int GetRequiredBuilding(string unitType)
        {
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen":
                case "archers": return PrototypeCampaignFacilityRules.Barracks; // Barracks
                case "cavalry": return PrototypeCampaignFacilityRules.CavalryStable; // Cavalry stable
                case "ram":
                case "catapult": return PrototypeCampaignFacilityRules.Workshop; // Workshop
                default: return -1;
            }
        }

        public static string GetRequiredBuildingName(string unitType)
        {
            switch (GetRequiredBuilding(unitType))
            {
                case PrototypeCampaignFacilityRules.Barracks: return "병영";
                case PrototypeCampaignFacilityRules.CavalryStable: return "기병대";
                case PrototypeCampaignFacilityRules.Workshop: return "공방";
                default: return "모집 건물";
            }
        }

        public static int GetRecruitmentAmount(string unitType)
        {
            PrototypeResourceBundle ignoredCost;
            int amount;
            return TryGetTerms(unitType, out ignoredCost, out amount) ? amount : 0;
        }

        public static string GetCostSummary(string unitType)
        {
            PrototypeResourceBundle cost;
            int amount;
            if (!TryGetTerms(unitType, out cost, out amount)) return "Unknown unit";
            string name;
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen": name="Spearmen"; break;
                case "archers": name="Archers"; break;
                case "cavalry": name="Cavalry"; break;
                case "ram": name="Ram"; break;
                default: name="Catapult"; break;
            }
            return amount + " " + name + "  •  W" + cost.wood + " I" + cost.iron +
                " F" + cost.food + " G" + cost.gold;
        }

        public static bool TryRecruit(PrototypeResourceBundle treasury, PrototypeForce force,
            string unitType, out string reason)
        {
            reason = string.Empty;
            if (treasury == null || force == null)
            {
                reason = "Recruitment data is unavailable.";
                return false;
            }

            PrototypeResourceBundle cost;
            int amount;
            if (!TryGetTerms(unitType, out cost, out amount))
            {
                reason = "Unknown unit type.";
                return false;
            }
            if (treasury.wood < cost.wood || treasury.iron < cost.iron ||
                treasury.food < cost.food || treasury.gold < cost.gold)
            {
                reason = "Insufficient resources for " + unitType + ".";
                return false;
            }

            treasury.wood -= cost.wood;
            treasury.iron -= cost.iron;
            treasury.food -= cost.food;
            treasury.gold -= cost.gold;
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen": force.spearman += amount; break;
                case "archers": force.archer += amount; break;
                case "cavalry": force.cavalry += amount; break;
                case "ram": force.ram += amount; break;
                case "catapult": force.catapult += amount; break;
            }
            reason = "Recruited " + amount + " " + unitType + ".";
            return true;
        }

        private static int NonNegative(int value) { return Math.Max(0, value); }
        private static int Positive(int value) { return Math.Max(1, value); }
    }
}
