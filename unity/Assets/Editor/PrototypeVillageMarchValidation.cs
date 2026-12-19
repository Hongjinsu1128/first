#if UNITY_EDITOR
using System.Collections.Generic;
using Eldoria;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    /// <summary>
    /// Exercises the village-march data lifecycle independently of the campaign
    /// loop. This is deliberately not described as end-to-end campaign integration.
    /// </summary>
    public static class PrototypeVillageMarchValidation
    {
        [MenuItem("Eldoria/Validation/Run Village March Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(2);
            var factionIds = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++)
                if (hierarchy.Factions[i] != null)
                    factionIds.Add(hierarchy.Factions[i].factionId);

            const int width = 32;
            const int height = 32;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;

            var world = new PrototypeTerritoryWorld();
            bool generated = world.Generate(width, height, 41827, factionIds, land, terrain);
            Check(generated, "A deterministic territory fixture is generated for village marches");
            if (!generated) return;

            PrototypeTerritoryTile source = FindCapital(world, "PLAYER");
            PrototypeTerritoryTile target = FindCapital(world, "AI_001");
            Check(source != null && target != null && source != target &&
                !string.IsNullOrEmpty(source.settlementId) &&
                !string.IsNullOrEmpty(target.settlementId),
                "Source and target are real sovereign capital settlements");
            if (source == null || target == null) return;

            source.garrisonSpearmen = 20;
            source.garrisonArchers = 0;
            source.garrisonCavalry = 0;
            source.garrisonRams = 0;
            source.garrisonCatapults = 0;
            target.garrisonSpearmen = 5;

            var marches = new PrototypeVillageMarchSystem();
            PrototypeForce dispatch = new PrototypeForce { spearman = 10 };
            string orderId;
            string reason;
            bool dispatched = marches.TryDispatch(world, "PLAYER",
                source.x, source.z, target.x, target.z,
                PrototypeVillageMarchCommand.Raid, dispatch, 1, 0,
                out orderId, out reason);
            PrototypeVillageMarchOrder order = marches.Find(orderId);
            Check(dispatched && order != null &&
                source.garrisonSpearmen == 10 &&
                order.force != null && order.force.spearman == 10 &&
                order.status == PrototypeVillageMarchStatus.Outbound,
                "Dispatch transfers only the commanded troops from the source garrison into an outbound order");
            if (!dispatched || order == null) return;

            var restoredMarches = new PrototypeVillageMarchSystem();
            bool restored = restoredMarches.Restore(marches.CreateSaveCopy(), world);
            PrototypeVillageMarchOrder restoredOrder = restoredMarches.Find(orderId);
            Check(restored && restoredOrder != null &&
                restoredOrder.status == PrototypeVillageMarchStatus.Outbound &&
                restoredOrder.force != null && restoredOrder.force.spearman == 10,
                "An in-flight village march survives save-copy and restore");

            List<string> arrivals = restoredMarches.AdvanceHour();
            restoredOrder = restoredMarches.Find(orderId);
            Check(arrivals.Contains(orderId) && restoredOrder != null &&
                restoredOrder.status == PrototypeVillageMarchStatus.AwaitingResolution &&
                restoredOrder.hoursRemaining == 0,
                "The march clock moves an outbound order to arrival resolution at the configured hour");

            PrototypeVillageMarchBattle battle;
            bool resolved = restoredMarches.TryResolveArrival(world, orderId,
                "plains", 1, out battle, out reason);
            restoredOrder = restoredMarches.Find(orderId);
            Check(resolved && battle.orderId == orderId &&
                battle.attackerId == "PLAYER" && battle.defenderId == "AI_001" &&
                restoredOrder != null && restoredOrder.status == PrototypeVillageMarchStatus.Returning &&
                restoredOrder.force != null,
                "Arrival resolves combat against the target settlement garrison and creates a returning order");
            if (!resolved || restoredOrder == null) return;

            int survivorsExpectedToReturn = restoredOrder.force.Total;
            List<string> returns = restoredMarches.AdvanceHour();
            bool returnReady = returns.Contains(orderId) &&
                restoredOrder.status == PrototypeVillageMarchStatus.ReadyToReturn;
            bool completed = restoredMarches.TryCompleteReturn(world, orderId, out reason);
            Check(returnReady && completed &&
                restoredOrder.status == PrototypeVillageMarchStatus.Completed &&
                restoredOrder.force != null && restoredOrder.force.Total == 0 &&
                source.garrisonSpearmen == 10 + survivorsExpectedToReturn,
                "Surviving troops complete their return to the source settlement garrison");

            var staleTargetMarches = new PrototypeVillageMarchSystem();
            int sourceBeforeStaleTarget = source.garrisonSpearmen;
            string staleTargetOrderId = string.Empty;
            bool staleTargetDispatched = staleTargetMarches.TryDispatch(world, "PLAYER",
                source.x, source.z, target.x, target.z,
                PrototypeVillageMarchCommand.Raid, new PrototypeForce { spearman = 1 },
                1, 0, out staleTargetOrderId, out reason);
            if (staleTargetDispatched) staleTargetMarches.AdvanceHour();
            target.ownerFactionId = string.Empty;
            PrototypeVillageMarchBattle staleTargetBattle;
            bool staleTargetResolved = staleTargetDispatched &&
                staleTargetMarches.TryResolveArrival(world, staleTargetOrderId,
                    "plains", 1, out staleTargetBattle, out reason);
            target.ownerFactionId = "AI_001";
            PrototypeVillageMarchOrder staleTargetOrder = staleTargetMarches.Find(staleTargetOrderId);
            bool reroutedToReturn = staleTargetDispatched && !staleTargetResolved &&
                staleTargetOrder != null &&
                staleTargetOrder.status == PrototypeVillageMarchStatus.Returning &&
                staleTargetOrder.hoursRemaining == 1;
            List<string> staleTargetReturns = staleTargetMarches.AdvanceHour();
            bool staleTargetReturned = staleTargetReturns.Contains(staleTargetOrderId) &&
                staleTargetMarches.TryCompleteReturn(world, staleTargetOrderId, out reason);
            Check(reroutedToReturn && staleTargetReturned &&
                source.garrisonSpearmen == sourceBeforeStaleTarget,
                "A target settlement changing ownership before arrival reroutes the surviving dispatch home instead of stranding it");

            var invalidMarches = new PrototypeVillageMarchSystem();
            int sourceBeforeInvalid = source.garrisonSpearmen;
            bool invalidAccepted = invalidMarches.TryDispatch(world, "PLAYER",
                source.x, source.z, target.x, target.z,
                PrototypeVillageMarchCommand.Assault,
                new PrototypeForce { spearman = 0 }, 1, 0,
                out orderId, out reason);
            Check(!invalidAccepted && source.garrisonSpearmen == sourceBeforeInvalid &&
                invalidMarches.Orders.Count == 0,
                "An empty dispatch is rejected without changing the source garrison or creating an order");
        }

        private static PrototypeTerritoryTile FindCapital(
            PrototypeTerritoryWorld world, string factionId)
        {
            if (world == null || world.tiles == null) return null;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile != null && tile.isCapital && tile.ownerFactionId == factionId)
                    return tile;
            }
            return null;
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA VILLAGE MARCH CHECK: PASS — " + label);
            else Debug.LogError("ELDORIA VILLAGE MARCH CHECK FAILED: " + label);
        }
    }
}
#endif
