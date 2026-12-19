using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public string GetSelectedFacilityConstructionStatus(int facilityType)
        {
            if (facilityType < 0 || facilityType > 5 || territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return "건설 상태를 확인할 수 없습니다.";

            PrototypeTerritoryTile tile = territoryWorld.GetTile(
                selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" ||
                string.IsNullOrEmpty(tile.settlementId))
                return "우리 왕국 정착지를 선택하세요.";

            if (tile.constructionQueue == null || tile.constructionQueue.Count == 0)
                return "건설 예약 가능";

            for (int i = 0; i < tile.constructionQueue.Count; i++)
            {
                PrototypeSettlementConstructionOrder order = tile.constructionQueue[i];
                if (order == null || order.facilityType != facilityType) continue;
                return FormatFacilityConstructionStatus(order.remainingWorkHours, i);
            }
            return "건설 예약 가능";
        }

        public static string FormatFacilityConstructionStatus(int remainingWorkHours,
            int queuePosition)
        {
            if (queuePosition > 0)
            {
                string queuedDuration = remainingWorkHours < 0 ? "30초 작업" :
                    Mathf.Max(0, remainingWorkHours) + " 캠페인 시간";
                return "건설 대기 " + (queuePosition + 1) + "번째 · " + queuedDuration;
            }
            if (remainingWorkHours < 0)
            {
                int seconds = Mathf.Clamp(-remainingWorkHours, 1, 30);
                int elapsed = 30 - seconds;
                return "건설 중 · " + seconds + "초 남음 · " + elapsed + "/30초";
            }
            return "건설 중 · " + Mathf.Max(0, remainingWorkHours) +
                " 캠페인 시간 남음";
        }
    }
}
