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


        public int[] GetPlayerSettlementOptionCoordinates()
        {
            if (territoryWorld == null || territoryWorld.tiles == null) return new int[0];
            var coordinates = new System.Collections.Generic.List<int>();
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || tile.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                coordinates.Add(tile.x);
                coordinates.Add(tile.z);
            }
            return coordinates.ToArray();
        }

        public string[] GetPlayerSettlementOptionLabels()
        {
            if (territoryWorld == null || territoryWorld.tiles == null) return new string[0];
            var labels = new System.Collections.Generic.List<string>();
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || tile.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                labels.Add(tile.settlementId + " (" + (tile.x + 1) + "," + (tile.z + 1) + ")");
            }
            return labels.ToArray();
        }

        public bool TryDispatchSelectedSettlementResources(int destinationX, int destinationZ,
            int wood, int stone, int iron, int food, out string reason)
        {
            reason = string.Empty;
            PrototypeTerritoryTile origin = GetSelectedPlayerSettlement();
            if (!IsCampaignRunning() || territoryWorld == null || origin == null)
            {
                reason = "출발 마을을 선택하세요.";
                return false;
            }
            var cargo = new PrototypeResourceBundle {
                wood=Mathf.Max(0,wood), stone=Mathf.Max(0,stone),
                iron=Mathf.Max(0,iron), food=Mathf.Max(0,food)
            };
            if (!territoryWorld.TryDispatchMarketTransport("PLAYER", origin.x, origin.z,
                destinationX, destinationZ, cargo, out reason)) return false;
            RecordCampaignEvent(origin.settlementId + " dispatched a merchant caravan to " +
                (destinationX + 1) + "," + (destinationZ + 1) + ".");
            return true;
        }

        public string GetSelectedSettlementTransportSummary()
        {
            PrototypeTerritoryTile origin = GetSelectedPlayerSettlement();
            if (origin == null || origin.marketTransportOrders == null ||
                origin.marketTransportOrders.Count == 0) return "운송 중인 상인 없음";
            var lines = new System.Collections.Generic.List<string>();
            for (int i = 0; i < origin.marketTransportOrders.Count; i++)
            {
                PrototypeMarketTransportOrder order = origin.marketTransportOrders[i];
                if (order == null) continue;
                lines.Add("도착 " + (order.destinationX + 1) + "," + (order.destinationZ + 1) +
                    " · " + order.remainingHours + "시간 · 목재 " + order.wood +
                    " 석재 " + order.stone + " 철 " + order.iron + " 식량 " + order.food);
            }
            return lines.Count == 0 ? "운송 중인 상인 없음" : string.Join("\n", lines.ToArray());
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
