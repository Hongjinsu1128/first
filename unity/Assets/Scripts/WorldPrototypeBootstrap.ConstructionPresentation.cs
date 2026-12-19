using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public string GetSelectedFacilityConstructionStatus(int facilityType)
        {
            if (facilityType < 0 || facilityType > 10 || territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return "건설 상태를 확인할 수 없습니다.";

            PrototypeTerritoryTile tile = territoryWorld.GetTile(
                selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" ||
                string.IsNullOrEmpty(tile.settlementId))
                return "우리 왕국 정착지를 선택하세요.";

            int currentLevel = GetSelectedFacilityLevel(facilityType);
            int queuedLevel = currentLevel;
            int effectiveCastleLevel = tile.lordCastleLevel;
            if (tile.constructionQueue != null)
            {
                for (int i = 0; i < tile.constructionQueue.Count; i++)
                {
                    PrototypeSettlementConstructionOrder queued = tile.constructionQueue[i];
                    if (queued == null) continue;
                    if (queued.facilityType == facilityType) queuedLevel = queued.targetLevel;
                    if (queued.facilityType == 10)
                        effectiveCastleLevel = Mathf.Max(effectiveCastleLevel, queued.targetLevel);
                }
            }
            if (facilityType != 10 && queuedLevel > 0 &&
                effectiveCastleLevel < queuedLevel)
                return "영주성 레벨 " + queuedLevel + " 필요";

            if (tile.constructionQueue == null || tile.constructionQueue.Count == 0)
                return "건설 예약 가능";

            for (int i = 0; i < tile.constructionQueue.Count; i++)
            {
                PrototypeSettlementConstructionOrder order = tile.constructionQueue[i];
                if (order == null || order.facilityType != facilityType) continue;
                return FormatFacilityConstructionStatus(order.remainingWorkHours, i, Mathf.RoundToInt(prototypeHourSeconds));
            }
            return "건설 예약 가능";
        }

        public static string FormatFacilityConstructionStatus(int remainingWorkHours,
            int queuePosition, int campaignHourSeconds)
        {
            int hours = Mathf.Max(0, remainingWorkHours);
            int realMinutes = Mathf.CeilToInt(hours * Mathf.Max(5f, campaignHourSeconds) / 60f);
            string duration = hours + " 캠페인 시간 · 실제 약 " + realMinutes + "분";
            if (queuePosition > 0)
                return "건설 대기 " + (queuePosition + 1) + "번째 · " + duration;
            return "건설 중 · " + duration + " 남음";
        }
    }
}
