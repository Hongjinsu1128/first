using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public string GetSelectedSettlementEconomySummary()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return "정착지 경제 정보 없음";

            PrototypeTerritoryTile tile = territoryWorld.GetTile(
                selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" ||
                string.IsNullOrEmpty(tile.settlementId))
                return "우리 왕국 정착지를 선택하면 생산 현황이 표시됩니다.";

            int regionIndex = territoryWorld.GetRegionIndex(tile.x, tile.z);
            PrototypeTerritoryRegionOverview region = territoryWorld.GetRegionOverview(regionIndex);
            if (region == null || region.settlements == null)
                return "정착지 생산 정보를 불러올 수 없습니다.";

            for (int i = 0; i < region.settlements.Count; i++)
            {
                PrototypeSettlementOverview settlement = region.settlements[i];
                if (settlement == null || settlement.factionId != "PLAYER" ||
                    settlement.settlementId != tile.settlementId) continue;

                return FormatSettlementEconomySummary(settlement.hourlyFood,
                    settlement.hourlyWood, settlement.hourlyStone,
                    settlement.hourlyIron, settlement.hourlyGold);
            }
            return "정착지 생산 정보를 불러올 수 없습니다.";
        }

        public static string FormatSettlementEconomySummary(
            int food, int wood, int stone, int iron, int gold)
        {
            return "정착지 시간당 생산  식량 +" + food +
                " · 목재 +" + wood + " · 석재 +" + stone +
                " · 철 +" + iron + " · 금화 +" + gold;
        }
    }
}
