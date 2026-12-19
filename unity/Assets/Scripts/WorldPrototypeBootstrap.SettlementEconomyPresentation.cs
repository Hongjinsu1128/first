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

            PrototypeSettlementOverview settlement =
                territoryWorld.GetFactionSettlementOverview("PLAYER", tile.settlementId);
            if (settlement == null)
                return "정착지 생산 정보를 불러올 수 없습니다.";

            return FormatSettlementEconomySummary(settlement.hourlyFood,
                settlement.hourlyWood, settlement.hourlyStone,
                settlement.hourlyIron, settlement.hourlyGold);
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
