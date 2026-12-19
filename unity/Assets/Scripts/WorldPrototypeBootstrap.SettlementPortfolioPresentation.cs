using System.Collections.Generic;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public string GetPlayerSettlementPortfolioSummary()
        {
            if (territoryWorld == null)
                return "왕국 정착지 통계 없음";

            List<PrototypeSettlementOverview> settlements =
                territoryWorld.GetFactionSettlementOverviews("PLAYER");
            if (settlements == null || settlements.Count == 0)
                return "우리 왕국 정착지 없음";

            long population = 0;
            long food = 0, wood = 0, stone = 0, iron = 0, gold = 0;
            int queuedOrders = 0;
            int facilityLevels = 0;
            for (int i = 0; i < settlements.Count; i++)
            {
                PrototypeSettlementOverview settlement = settlements[i];
                if (settlement == null) continue;
                population += settlement.population;
                food += settlement.hourlyFood;
                wood += settlement.hourlyWood;
                stone += settlement.hourlyStone;
                iron += settlement.hourlyIron;
                gold += settlement.hourlyGold;
                queuedOrders += settlement.constructionQueueCount;
                facilityLevels += settlement.farmLevel + settlement.lumberyardLevel +
                    settlement.quarryLevel + settlement.mineLevel +
                    settlement.marketLevel + settlement.pastureLevel;
            }

            return FormatPlayerSettlementPortfolioSummary(settlements.Count,
                population, food, wood, stone, iron, gold, queuedOrders, facilityLevels);
        }

        public static string FormatPlayerSettlementPortfolioSummary(
            int settlementCount, long population, long food, long wood,
            long stone, long iron, long gold, int queuedOrders, int facilityLevels)
        {
            if (settlementCount <= 0)
                return "우리 왕국 정착지 없음";

            return "왕국 전체 " + settlementCount + "곳 · 인구 " +
                population.ToString("N0") + " · 시간당 식량 +" + food +
                " 목재 +" + wood + " 석재 +" + stone + " 철 +" + iron +
                " 금화 +" + gold + " · 건설 대기 " + queuedOrders +
                "건 · 시설 레벨 합계 " + facilityLevels;
        }
    }
}
