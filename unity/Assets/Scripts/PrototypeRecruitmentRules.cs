using System;
using Eldoria.WorldPrototype;

namespace Eldoria
{
    public static class PrototypeRecruitmentRules
    {
        public static string GetCostSummary(string unitType)
        {
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen": return "5 Spearmen  •  W10 I5 F30 G15";
                case "archers": return "5 Archers  •  W15 I3 F30 G15";
                case "cavalry": return "2 Cavalry  •  W10 I15 F50 G35";
                case "ram": return "1 Ram  •  W30 I10 F30 G25";
                case "catapult": return "1 Catapult  •  W40 I15 F40 G35";
                default: return "Unknown unit";
            }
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

            int wood, iron, food, gold, amount;
            switch ((unitType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "spearmen": wood=10; iron=5; food=30; gold=15; amount=5; break;
                case "archers": wood=15; iron=3; food=30; gold=15; amount=5; break;
                case "cavalry": wood=10; iron=15; food=50; gold=35; amount=2; break;
                case "ram": wood=30; iron=10; food=30; gold=25; amount=1; break;
                case "catapult": wood=40; iron=15; food=40; gold=35; amount=1; break;
                default:
                    reason = "Unknown unit type.";
                    return false;
            }

            if (treasury.wood < wood || treasury.iron < iron ||
                treasury.food < food || treasury.gold < gold)
            {
                reason = "Insufficient resources for " + unitType + ".";
                return false;
            }

            treasury.wood -= wood;
            treasury.iron -= iron;
            treasury.food -= food;
            treasury.gold -= gold;
            switch (unitType.Trim().ToLowerInvariant())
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
    }
}
