using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        private float firstUpgradeConstructionSecondAccumulator;

        private void AdvanceRealtimeSettlementConstruction(float elapsedSeconds)
        {
            if (territoryWorld == null || elapsedSeconds <= 0f || Time.timeScale <= 0f)
                return;

            firstUpgradeConstructionSecondAccumulator += elapsedSeconds;
            int wholeSeconds = Mathf.FloorToInt(firstUpgradeConstructionSecondAccumulator);
            if (wholeSeconds <= 0) return;
            firstUpgradeConstructionSecondAccumulator -= wholeSeconds;

            List<PrototypeCompletedSettlementConstruction> completedOrders =
                new List<PrototypeCompletedSettlementConstruction>();
            int completed = territoryWorld.AdvanceSettlementConstructionSeconds(
                wholeSeconds, completedOrders);
            if (completed <= 0) return;

            for (int i = 0; i < completedOrders.Count; i++)
            {
                PrototypeCompletedSettlementConstruction order = completedOrders[i];
                if (order != null &&
                    PrototypeCampaignConstructionRewards.ApplyCompletedFacility(
                        order.factionId, order.facilityType, factionHierarchy, aiNationSimulation))
                {
                    if (order.factionId == "PLAYER") SyncPlayerFactionProgress();
                    RecordCampaignEvent(order.factionId +
                        " completed a market and gained 20 prestige.");
                }
            }

            BuildCampaignSettlementMarkers();
            RecordCampaignEvent(completed + " settlement construction project(s) completed.");
        }
    }
}
