using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
                public bool TryPlunderFactionResources(string factionId, float share, out PrototypeResourceBundle loot)
                {
                    loot = new PrototypeResourceBundle();
                    if (!IsCampaignRunning() || aiNationSimulation == null ||
                        !IsPlayerAtWarWith(factionId) || !aiNationSimulation.TryLootResources(factionId, share, out loot))
                        return false;
                    AddPlayerResources(loot);
                    RecordCampaignEvent("PLAYER raided " + factionId + " and seized W" + loot.wood +
                        " S" + loot.stone + " I" + loot.iron + " F" + loot.food + " G" + loot.gold + ".");
                    return true;
                }
        
        

                public bool TryPlayerClaimAdjacent()
                {
                    if (!IsCampaignRunning() || territoryWorld == null ||
                        factionHierarchy == null || factionHierarchy.Find("PLAYER") == null ||
                        factionHierarchy.Find("PLAYER").isEliminated) return false;
                    var command = new PrototypeCampaignCommand {
                        actorFactionId = "PLAYER",
                        type = PrototypeCampaignCommandType.ClaimAdjacent
                    };
                    PrototypeTerritoryTile tile;
                    string reason;
                    if (!gameSession.TryExecutePlayerCommand(command, null, territoryWorld,
                        territoryWorld.turn, out tile, out _, out reason)) return false;
                    PrototypeFaction player = factionHierarchy == null ? null : factionHierarchy.Find("PLAYER");
                    if (player != null && !string.IsNullOrEmpty(tile.settlementId)) player.prestige += 12;
                    SyncPlayerFactionProgress();
                    BuildTerritoryBorders();
                    RecordCampaignEvent("PLAYER claimed frontier tile " + (tile.x + 1) + "," + (tile.z + 1) + ".");
                    return true;
                }

                public bool TryQueuePlayerFacilityAtSelectedSettlement(int facilityType, out string reason)
                {
                    if (selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                    {
                        reason = "Select one of your settlements on the map before ordering construction.";
                        return false;
                    }
                    return TryQueuePlayerFacilityConstruction(selectedTerritoryX, selectedTerritoryZ,
                        facilityType, 0, 0, 0, 0, 0, 1, out reason);
                }

                public bool TryQueuePlayerFacilityConstruction(int settlementX, int settlementZ,
                    int facilityType, int woodCost, int stoneCost, int ironCost,
                    int foodCost, int goldCost, int workHours, out string reason)
                {
                    if (!IsCampaignRunning() || territoryWorld == null || factionHierarchy == null ||
                        factionHierarchy.Find("PLAYER") == null || factionHierarchy.Find("PLAYER").isEliminated)
                    {
                        reason = "The player realm is not available for construction.";
                        return false;
                    }
                    var command = new PrototypeCampaignCommand {
                        actorFactionId="PLAYER",
                        type=PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                        facilityType=facilityType,
                        settlementX=settlementX, settlementZ=settlementZ,
                        constructionWorkHours=workHours,
                        woodCost=woodCost, stoneCost=stoneCost, ironCost=ironCost,
                        foodCost=foodCost, goldCost=goldCost
                    };
                    PrototypeTerritoryTile ignoredTile;
                    if (!gameSession.TryExecutePlayerCommand(command, null, territoryWorld,
                        territoryWorld.turn, out ignoredTile, out _, out reason)) return false;
                    RecordCampaignEvent("PLAYER queued facility " + facilityType + " construction at (" +
                        (settlementX + 1) + "," + (settlementZ + 1) + ").");
                    return true;
                }

                public bool CanRecruitPlayerUnit(string unitType)
                {
                    return CanRecruitPlayerUnit(unitType, 1);
                }

                public bool CanRecruitPlayerUnit(string unitType, int recruitmentCount)
                {
                    if (recruitmentCount < 1 || recruitmentCount > 999) return false;
                    if (!IsCampaignRunning() || territoryWorld == null ||
                        factionHierarchy == null || factionHierarchy.Find("PLAYER") == null ||
                        factionHierarchy.Find("PLAYER").isEliminated) return false;
                    PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
                    if (army == null) return false;
                    int currentX = Mathf.Clamp(Mathf.FloorToInt(army.transform.position.x / Mathf.Max(0.2f, cellSize)),
                        0, territoryWorld.width - 1);
                    int currentZ = Mathf.Clamp(Mathf.FloorToInt(army.transform.position.z / Mathf.Max(0.2f, cellSize)),
                        0, territoryWorld.height - 1);
                    PrototypeTerritoryTile rally = null;
                    int bestDistance = int.MaxValue;
                    for (int i = 0; i < territoryWorld.tiles.Count; i++)
                    {
                        PrototypeTerritoryTile candidate = territoryWorld.tiles[i];
                        if (candidate == null || candidate.ownerFactionId != "PLAYER" ||
                            string.IsNullOrEmpty(candidate.settlementId)) continue;
                        int distance = Mathf.Abs(candidate.x-currentX)+Mathf.Abs(candidate.z-currentZ);
                        if (distance < bestDistance) { bestDistance=distance; rally=candidate; }
                    }
                    if (rally == null) return false;
                    int requiredBuilding = PrototypeRecruitmentRules.GetRequiredBuilding(unitType);
                    if (requiredBuilding < 0) return false;
                    int localLevel = requiredBuilding == 6 ? rally.barracksLevel :
                        requiredBuilding == 7 ? rally.cavalryStableLevel :
                        requiredBuilding == 8 ? rally.workshopLevel :
                        requiredBuilding == 9 ? rally.smithyLevel :
                        requiredBuilding == 10 ? rally.lordCastleLevel : 0;
                    if (localLevel < 1) return false;
                    PrototypeResourceBundle cost;
                    int amount;
                    if (!PrototypeRecruitmentRules.TryGetTerms(unitType, out cost, out amount))
                        return false;
                    long woodCost = ((long)cost.wood * recruitmentCount + amount - 1L) / amount;
                    long ironCost = ((long)cost.iron * recruitmentCount + amount - 1L) / amount;
                    long foodCost = ((long)cost.food * recruitmentCount + amount - 1L) / amount;
                    long goldCost = ((long)cost.gold * recruitmentCount + amount - 1L) / amount;
                    return rally.resourceWood >= woodCost &&
                        rally.resourceIron >= ironCost &&
                        rally.resourceFood >= foodCost &&
                        goldStock >= goldCost;
                }

                public bool TryRecruitPlayerUnit(string unitType, out string reason)
                {
                    return TryRecruitPlayerUnit(unitType, 1, out reason);
                }

                public bool TryRecruitPlayerUnit(string unitType, int recruitmentCount, out string reason)
                {
                    if (recruitmentCount < 1 || recruitmentCount > 999)
                    {
                        reason = "모집 수량은 1~999 사이로 입력하세요.";
                        return false;
                    }
                    if (!IsCampaignRunning() || territoryWorld == null || factionHierarchy == null ||
                        factionHierarchy.Find("PLAYER") == null || factionHierarchy.Find("PLAYER").isEliminated)
                    {
                        reason = "The player realm is not available for recruitment.";
                        return false;
                    }
                    PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
                    if (army == null)
                    {
                        reason = "The field army is unavailable.";
                        return false;
                    }
                    int currentX = Mathf.Clamp(Mathf.FloorToInt(army.transform.position.x / Mathf.Max(0.2f, cellSize)),
                        0, territoryWorld.width - 1);
                    int currentZ = Mathf.Clamp(Mathf.FloorToInt(army.transform.position.z / Mathf.Max(0.2f, cellSize)),
                        0, territoryWorld.height - 1);
                    PrototypeTerritoryTile rally = null;
                    int bestDistance = int.MaxValue;
                    for (int i = 0; i < territoryWorld.tiles.Count; i++)
                    {
                        PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                        if (tile == null || tile.ownerFactionId != "PLAYER" ||
                            string.IsNullOrEmpty(tile.settlementId)) continue;
                        int distance = Mathf.Abs(tile.x - currentX) + Mathf.Abs(tile.z - currentZ);
                        if (distance < bestDistance) { bestDistance = distance; rally = tile; }
                    }
                    if (rally == null)
                    {
                        reason = "No friendly settlement is available as a recruitment center.";
                        return false;
                    }
        
                    bool reconstitutingDefeatedArmy = army.IsDefeated;
                    PrototypeForce force = army.GetForceSnapshot();
                    int oldSpearmen=force.spearman, oldArchers=force.archer, oldCavalry=force.cavalry;
                    int oldRams=force.ram, oldCatapults=force.catapult;
                    var command = new PrototypeCampaignCommand {
                        actorFactionId = "PLAYER",
                        type = PrototypeCampaignCommandType.Recruit,
                        unitType = unitType,
                        recruitmentCount = recruitmentCount,
                        settlementX = rally.x,
                        settlementZ = rally.z
                    };
                    PrototypeTerritoryTile ignoredClaim;
                    PrototypeTerritoryTile ignoredUpgrade;
                    if (!gameSession.TryExecutePlayerCommand(command, force, territoryWorld,
                        territoryWorld.turn, out ignoredClaim, out ignoredUpgrade, out reason)) return false;
                    army.AddPlayerUnits(force.spearman-oldSpearmen, force.archer-oldArchers,
                        force.cavalry-oldCavalry, force.ram-oldRams, force.catapult-oldCatapults);
                    if (reconstitutingDefeatedArmy)
                    {
                        Vector3 rallyPosition = GetNearestPlayerOwnedWorldPosition(army.transform.position);
                        army.SetCampaignPosition(rallyPosition);
                        reason += " Your field army was reconstituted at " + rally.settlementId + ".";
                    }
                    else
                        reason += " Recruits from " + rally.settlementId + " joined the field army without interrupting its orders.";
                    RecordCampaignEvent("PLAYER recruited " + unitType + " at " + rally.settlementId + ".");
                    return true;
                }
        
        
    }
}
