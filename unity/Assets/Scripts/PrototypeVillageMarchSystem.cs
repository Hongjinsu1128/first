using System;
using System.Collections.Generic;
using Eldoria.WorldPrototype;

namespace Eldoria
{
    public enum PrototypeVillageMarchCommand { Raid, Skirmish, Assault, Reinforce, VassalStrike }
    public enum PrototypeVillageMarchStatus { Outbound, AwaitingResolution, Returning, ReadyToReturn, Completed }

    [Serializable]
    public sealed class PrototypeVillageMarchOrder
    {
        public string orderId;
        public string factionId;
        public string sourceSettlementId;
        public int sourceX, sourceZ;
        public string targetSettlementId;
        public string targetFactionId;
        public int targetX, targetZ;
        public PrototypeVillageMarchCommand command;
        public PrototypeVillageMarchStatus status;
        public PrototypeForce force = new PrototypeForce();
        public int hoursRemaining;
        public int travelHours;
        public int createdTurn;
        public float attackerLoss, defenderLoss;
        public bool captured;
    }

    public struct PrototypeVillageMarchBattle
    {
        public string orderId, attackerId, defenderId;
        public PrototypeCombatResult combat;
        public int attackerSurvivors, defenderSurvivors;
        public bool captured;
    }

    /// <summary>
    /// Travian-style settlement dispatch ledger. Troops are reserved from the
    /// source village before an order exists; the march record is the only
    /// in-transit copy. This system deliberately has no independently moving
    /// army GameObject or faction-wide field-army roster.
    /// </summary>
    [Serializable]
    public sealed class PrototypeVillageMarchSystem
    {
        public List<PrototypeVillageMarchOrder> orders = new List<PrototypeVillageMarchOrder>();
        public int nextOrderNumber = 1;

        public IReadOnlyList<PrototypeVillageMarchOrder> Orders => orders;

        public bool TryDispatch(PrototypeTerritoryWorld world, string factionId,
            int sourceX, int sourceZ, int targetX, int targetZ,
            PrototypeVillageMarchCommand command, PrototypeForce requestedForce,
            int travelHours, int currentTurn, out string orderId, out string reason)
        {
            orderId = string.Empty;
            reason = string.Empty;
            if (world == null || string.IsNullOrEmpty(factionId) || requestedForce == null ||
                travelHours < 1 || !Enum.IsDefined(typeof(PrototypeVillageMarchCommand), command))
            {
                reason = "출정 명령 정보가 올바르지 않습니다.";
                return false;
            }

            PrototypeTerritoryTile source = world.GetTile(sourceX, sourceZ);
            PrototypeTerritoryTile target = world.GetTile(targetX, targetZ);
            if (source == null || target == null || !source.isLand || !target.isLand ||
                source.ownerFactionId != factionId || string.IsNullOrEmpty(source.settlementId) ||
                string.IsNullOrEmpty(target.settlementId) || source == target)
            {
                reason = "출발 마을과 목표 마을을 확인할 수 없습니다.";
                return false;
            }

            bool isFriendly = target.ownerFactionId == factionId;
            if ((command == PrototypeVillageMarchCommand.Reinforce) != isFriendly)
            {
                reason = command == PrototypeVillageMarchCommand.Reinforce
                    ? "지원은 아군 마을에만 보낼 수 있습니다."
                    : "공격 명령의 목표는 적 마을이어야 합니다.";
                return false;
            }

            if (!HasValidPositiveForce(requestedForce))
            {
                reason = "출정 병력이 비어 있거나 잘못되었습니다.";
                return false;
            }
            if (!HasEnough(source, requestedForce))
            {
                reason = "출발 마을에 명령한 병력이 충분하지 않습니다.";
                return false;
            }

            PrototypeForce committed = CopyForce(requestedForce);
            RemoveForce(source, committed);
            int sequence = Math.Max(1, nextOrderNumber);
            nextOrderNumber = sequence == int.MaxValue ? 1 : sequence + 1;
            orderId = "MARCH_" + sequence.ToString("D8");
            orders.Add(new PrototypeVillageMarchOrder {
                orderId=orderId, factionId=factionId,
                sourceSettlementId=source.settlementId, sourceX=sourceX, sourceZ=sourceZ,
                targetSettlementId=target.settlementId, targetFactionId=target.ownerFactionId,
                targetX=targetX, targetZ=targetZ, command=command,
                status=PrototypeVillageMarchStatus.Outbound, force=committed,
                hoursRemaining=travelHours, travelHours=travelHours,
                createdTurn=Math.Max(0, currentTurn)
            });
            return true;
        }

        /// <summary>Advances only order clocks; the caller resolves newly arrived orders.</summary>
        public List<string> AdvanceHour()
        {
            var ready = new List<string>();
            if (orders == null) return ready;
            for (int i = 0; i < orders.Count; i++)
            {
                PrototypeVillageMarchOrder order = orders[i];
                if (order == null) continue;
                if (order.status != PrototypeVillageMarchStatus.Outbound &&
                    order.status != PrototypeVillageMarchStatus.Returning) continue;
                order.hoursRemaining = Math.Max(0, order.hoursRemaining - 1);
                if (order.hoursRemaining != 0) continue;
                if (order.status == PrototypeVillageMarchStatus.Outbound)
                    order.status = PrototypeVillageMarchStatus.AwaitingResolution;
                else
                    order.status = PrototypeVillageMarchStatus.ReadyToReturn;
                ready.Add(order.orderId);
            }
            return ready;
        }

        public bool TryResolveArrival(PrototypeTerritoryWorld world, string orderId,
            string terrain, int returnTravelHours, out PrototypeVillageMarchBattle battle,
            out string reason)
        {
            battle = new PrototypeVillageMarchBattle();
            reason = string.Empty;
            PrototypeVillageMarchOrder order = Find(orderId);
            if (world == null || order == null ||
                order.status != PrototypeVillageMarchStatus.AwaitingResolution ||
                returnTravelHours < 1)
            {
                reason = "도착한 출정 명령을 찾을 수 없습니다.";
                return false;
            }

            PrototypeTerritoryTile target = world.GetTile(order.targetX, order.targetZ);
            if (target == null || target.settlementId != order.targetSettlementId ||
                target.ownerFactionId != order.targetFactionId)
            {
                // The dispatched force remains owned by this order. If the target
                // disappears or changes hands before arrival, never strand the troops
                // in AwaitingResolution; route the surviving force back to a friendly
                // settlement through the normal return phase.
                order.status = PrototypeVillageMarchStatus.Returning;
                order.hoursRemaining = returnTravelHours;
                order.travelHours = returnTravelHours;
                reason = "출정 이후 목표 마을이 변경되어 생존 병력이 귀환합니다.";
                return false;
            }

            if (order.command == PrototypeVillageMarchCommand.Reinforce)
            {
                if (target.ownerFactionId != order.factionId)
                {
                    reason = "지원 도착 전에 목표 마을의 소유권이 변경되었습니다.";
                    return false;
                }
                AddForce(target, order.force);
                order.force = new PrototypeForce();
                order.status = PrototypeVillageMarchStatus.Completed;
                battle.orderId = order.orderId;
                battle.attackerId = order.factionId;
                battle.defenderId = order.factionId;
                battle.attackerSurvivors = 0;
                battle.defenderSurvivors = world.GetSettlementGarrisonForceSnapshot(
                    target.ownerFactionId, target.x, target.z).Total;
                return true;
            }

            PrototypeForce defenders = world.GetSettlementGarrisonForceSnapshot(
                target.ownerFactionId, target.x, target.z);
            PrototypeCombatResult combat = PrototypeCombatRules.Resolve(
                ToCombatCommand(order.command), order.force, defenders,
                target.wallLevel, target.buildingLevel, target.loyalty,
                terrain ?? "plains", defenders.Total > 0);

            PrototypeForce survivingAttackers = CopyForce(order.force);
            PrototypeForce survivingDefenders = CopyForce(defenders);
            survivingAttackers.ApplyLoss(combat.attackerLoss);
            survivingDefenders.ApplyLoss(combat.defenderLoss);
            SetGarrison(target, survivingDefenders);
            target.wallLevel = Math.Max(0, target.wallLevel - Math.Max(0, combat.wallReduction));
            target.buildingLevel = Math.Max(0, target.buildingLevel - Math.Max(0, combat.buildingDamage));
            target.loyalty = Math.Max(0, Math.Min(100, target.loyalty + combat.loyaltyDelta));

            order.force = survivingAttackers;
            order.attackerLoss = combat.attackerLoss;
            order.defenderLoss = combat.defenderLoss;
            order.captured = combat.captured;
            order.status = PrototypeVillageMarchStatus.Returning;
            order.hoursRemaining = returnTravelHours;
            order.travelHours = returnTravelHours;
            battle.orderId = order.orderId;
            battle.attackerId = order.factionId;
            battle.defenderId = order.targetFactionId;
            battle.combat = combat;
            battle.attackerSurvivors = survivingAttackers.Total;
            battle.defenderSurvivors = survivingDefenders.Total;
            battle.captured = combat.captured;
            return true;
        }

        public bool TryCompleteReturn(PrototypeTerritoryWorld world, string orderId,
            out string reason)
        {
            reason = string.Empty;
            PrototypeVillageMarchOrder order = Find(orderId);
            if (world == null || order == null ||
                order.status != PrototypeVillageMarchStatus.ReadyToReturn)
            {
                reason = "귀환 완료 상태의 출정 명령을 찾을 수 없습니다.";
                return false;
            }

            PrototypeTerritoryTile destination = world.GetTile(order.sourceX, order.sourceZ);
            if (destination == null || destination.ownerFactionId != order.factionId ||
                string.IsNullOrEmpty(destination.settlementId))
                destination = FindNearestOwnedSettlement(world, order.factionId,
                    order.sourceX, order.sourceZ);
            if (destination == null)
            {
                reason = "귀환 병력을 수용할 아군 마을이 없습니다.";
                return false;
            }

            AddForce(destination, order.force);
            order.force = new PrototypeForce();
            order.status = PrototypeVillageMarchStatus.Completed;
            return true;
        }

        public PrototypeVillageMarchOrder Find(string orderId)
        {
            if (string.IsNullOrEmpty(orderId) || orders == null) return null;
            for (int i = 0; i < orders.Count; i++)
                if (orders[i] != null && orders[i].orderId == orderId) return orders[i];
            return null;
        }

        public List<PrototypeVillageMarchOrder> CreateSaveCopy()
        {
            var copy = new List<PrototypeVillageMarchOrder>();
            if (orders == null) return copy;
            for (int i = 0; i < orders.Count; i++)
            {
                PrototypeVillageMarchOrder o = orders[i];
                if (o == null) { copy.Add(null); continue; }
                copy.Add(new PrototypeVillageMarchOrder {
                    orderId=o.orderId, factionId=o.factionId,
                    sourceSettlementId=o.sourceSettlementId, sourceX=o.sourceX, sourceZ=o.sourceZ,
                    targetSettlementId=o.targetSettlementId, targetFactionId=o.targetFactionId,
                    targetX=o.targetX, targetZ=o.targetZ, command=o.command, status=o.status,
                    force=CopyForce(o.force), hoursRemaining=o.hoursRemaining, travelHours=o.travelHours,
                    createdTurn=o.createdTurn, attackerLoss=o.attackerLoss,
                    defenderLoss=o.defenderLoss, captured=o.captured
                });
            }
            return copy;
        }

        public bool Restore(List<PrototypeVillageMarchOrder> saved, PrototypeTerritoryWorld world)
        {
            if (saved == null || world == null || saved.Count > 10000) return false;
            var ids = new HashSet<string>();
            var copy = new List<PrototypeVillageMarchOrder>(saved.Count);
            int highestSequence = 0;
            for (int i = 0; i < saved.Count; i++)
            {
                PrototypeVillageMarchOrder o = saved[i];
                if (o == null || string.IsNullOrEmpty(o.orderId) ||
                    string.IsNullOrEmpty(o.factionId) || !ids.Add(o.orderId) ||
                    !Enum.IsDefined(typeof(PrototypeVillageMarchCommand), o.command) ||
                    !Enum.IsDefined(typeof(PrototypeVillageMarchStatus), o.status) ||
                    o.hoursRemaining < 0 || o.travelHours < 1 || o.createdTurn < 0 || !ValidForce(o.force) ||
                    float.IsNaN(o.attackerLoss) || float.IsInfinity(o.attackerLoss) ||
                    float.IsNaN(o.defenderLoss) || float.IsInfinity(o.defenderLoss) ||
                    o.attackerLoss < 0f || o.attackerLoss > 1f ||
                    o.defenderLoss < 0f || o.defenderLoss > 1f ||
                    world.GetTile(o.sourceX, o.sourceZ) == null ||
                    world.GetTile(o.targetX, o.targetZ) == null)
                    return false;
                int parsed;
                if (o.orderId.StartsWith("MARCH_", StringComparison.Ordinal) &&
                    int.TryParse(o.orderId.Substring(6), out parsed))
                    highestSequence = Math.Max(highestSequence, parsed);
                copy.Add(new PrototypeVillageMarchOrder {
                    orderId=o.orderId, factionId=o.factionId,
                    sourceSettlementId=o.sourceSettlementId, sourceX=o.sourceX, sourceZ=o.sourceZ,
                    targetSettlementId=o.targetSettlementId, targetFactionId=o.targetFactionId,
                    targetX=o.targetX, targetZ=o.targetZ, command=o.command, status=o.status,
                    force=CopyForce(o.force), hoursRemaining=o.hoursRemaining, travelHours=o.travelHours,
                    createdTurn=o.createdTurn, attackerLoss=o.attackerLoss,
                    defenderLoss=o.defenderLoss, captured=o.captured
                });
            }
            orders = copy;
            nextOrderNumber = Math.Max(1, highestSequence == int.MaxValue ? 1 : highestSequence + 1);
            return true;
        }

        private static string ToCombatCommand(PrototypeVillageMarchCommand command)
        {
            switch (command)
            {
                case PrototypeVillageMarchCommand.Raid: return "raid";
                case PrototypeVillageMarchCommand.Skirmish: return "skirmish";
                case PrototypeVillageMarchCommand.VassalStrike: return "vassal_strike";
                default: return "assault";
            }
        }

        private static bool HasValidPositiveForce(PrototypeForce f)
        {
            return ValidForce(f) && f.Total > 0;
        }

        private static bool ValidForce(PrototypeForce f)
        {
            return f != null && f.spearman >= 0 && f.archer >= 0 &&
                f.cavalry >= 0 && f.ram >= 0 && f.catapult >= 0;
        }

        private static bool HasEnough(PrototypeTerritoryTile tile, PrototypeForce f)
        {
            return tile.garrisonSpearmen >= f.spearman && tile.garrisonArchers >= f.archer &&
                tile.garrisonCavalry >= f.cavalry && tile.garrisonRams >= f.ram &&
                tile.garrisonCatapults >= f.catapult;
        }

        private static void RemoveForce(PrototypeTerritoryTile tile, PrototypeForce f)
        {
            tile.garrisonSpearmen -= f.spearman; tile.garrisonArchers -= f.archer;
            tile.garrisonCavalry -= f.cavalry; tile.garrisonRams -= f.ram;
            tile.garrisonCatapults -= f.catapult;
        }

        private static void AddForce(PrototypeTerritoryTile tile, PrototypeForce f)
        {
            tile.garrisonSpearmen = SaturatingAdd(tile.garrisonSpearmen, f.spearman);
            tile.garrisonArchers = SaturatingAdd(tile.garrisonArchers, f.archer);
            tile.garrisonCavalry = SaturatingAdd(tile.garrisonCavalry, f.cavalry);
            tile.garrisonRams = SaturatingAdd(tile.garrisonRams, f.ram);
            tile.garrisonCatapults = SaturatingAdd(tile.garrisonCatapults, f.catapult);
        }

        private static void SetGarrison(PrototypeTerritoryTile tile, PrototypeForce f)
        {
            tile.garrisonSpearmen=f.spearman; tile.garrisonArchers=f.archer;
            tile.garrisonCavalry=f.cavalry; tile.garrisonRams=f.ram;
            tile.garrisonCatapults=f.catapult;
        }

        private static PrototypeForce CopyForce(PrototypeForce f)
        {
            return f == null ? new PrototypeForce() : new PrototypeForce {
                spearman=f.spearman, archer=f.archer, cavalry=f.cavalry,
                ram=f.ram, catapult=f.catapult
            };
        }

        private static PrototypeTerritoryTile FindNearestOwnedSettlement(
            PrototypeTerritoryWorld world, string factionId, int x, int z)
        {
            PrototypeTerritoryTile best = null;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                int distance = Math.Abs(tile.x - x) + Math.Abs(tile.z - z);
                if (distance >= bestDistance) continue;
                best = tile;
                bestDistance = distance;
            }
            return best;
        }

        private static int SaturatingAdd(int a, int b)
        {
            long value = (long)Math.Max(0, a) + Math.Max(0, b);
            return value > int.MaxValue ? int.MaxValue : (int)value;
        }
    }
}
