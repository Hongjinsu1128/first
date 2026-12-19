#if UNITY_EDITOR
using System.Collections.Generic;
using Eldoria.WorldPrototype;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeSettlementBuildingValidation
    {
        public static void Run()
        {
            var world = new PrototypeTerritoryWorld();
            const int size = 32;
            var land = new bool[size * size];
            var terrain = new int[size * size];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            Check(world.Generate(size, size, 77123,
                new List<string> { "PLAYER", "AI_001" }, land, terrain),
                "Building validation fixture generates a legal two-realm world");
            if (world.tiles == null || world.tiles.Count == 0) return;

            PrototypeTerritoryTile capital = null;
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == "PLAYER")
                { capital = world.tiles[i]; break; }
            Check(capital != null, "Player capital exists for building construction checks");
            if (capital == null) return;

            capital.garrisonSpearmen = 7;
            capital.garrisonArchers = 3;
            capital.garrisonCavalry = 2;
            capital.garrisonRams = 1;
            capital.garrisonCatapults = 1;
            PrototypeTerritoryTile garrisonTestTown = null;
            PrototypeTerritoryTile[] garrisonNeighbors = {
                world.GetTile(capital.x - 1, capital.z),
                world.GetTile(capital.x + 1, capital.z),
                world.GetTile(capital.x, capital.z - 1),
                world.GetTile(capital.x, capital.z + 1)
            };
            for (int i = 0; i < garrisonNeighbors.Length; i++)
            {
                PrototypeTerritoryTile candidate = garrisonNeighbors[i];
                if (candidate == null || !candidate.isLand ||
                    !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                    !string.IsNullOrEmpty(candidate.settlementId)) continue;
                garrisonTestTown = candidate;
                break;
            }
            Check(garrisonTestTown != null,
                "A connected secondary settlement can be prepared for all-unit garrison aggregation");
            if (garrisonTestTown != null)
            {
                garrisonTestTown.ownerFactionId = "PLAYER";
                garrisonTestTown.settlementId = "GARRISON_TEST_TOWN";
                garrisonTestTown.garrisonSpearmen = 4;
                garrisonTestTown.garrisonArchers = 2;
                garrisonTestTown.garrisonCavalry = 3;
                garrisonTestTown.garrisonRams = 2;
                garrisonTestTown.garrisonCatapults = 1;
            }
            PrototypeForce garrisonSnapshot = world.GetFactionGarrisonForceSnapshot("PLAYER");
            Check(garrisonTestTown != null &&
                garrisonSnapshot.spearman == capital.garrisonSpearmen + garrisonTestTown.garrisonSpearmen &&
                garrisonSnapshot.archer == capital.garrisonArchers + garrisonTestTown.garrisonArchers &&
                garrisonSnapshot.cavalry == capital.garrisonCavalry + garrisonTestTown.garrisonCavalry &&
                garrisonSnapshot.ram == capital.garrisonRams + garrisonTestTown.garrisonRams &&
                garrisonSnapshot.catapult == capital.garrisonCatapults + garrisonTestTown.garrisonCatapults,
                "Settlement garrison aggregation includes all five unit types across connected owned settlements");
            if (garrisonTestTown != null)
            {
                garrisonTestTown.ownerFactionId = string.Empty;
                garrisonTestTown.settlementId = string.Empty;
                garrisonTestTown.garrisonSpearmen = garrisonTestTown.garrisonArchers = 0;
                garrisonTestTown.garrisonCavalry = garrisonTestTown.garrisonRams =
                    garrisonTestTown.garrisonCatapults = 0;
            }

            // The castle-scope test needs the capital plus exactly two additional
            // owned sites. Build them as an orthogonally connected chain so the fixture
            // obeys the same realm-continuity invariant as a real campaign.
            var fixtureSites = new List<PrototypeTerritoryTile>();
            var frontier = new Queue<PrototypeTerritoryTile>();
            var visited = new HashSet<int>();
            frontier.Enqueue(capital);
            visited.Add(capital.z * world.width + capital.x);
            while (frontier.Count > 0 && fixtureSites.Count < 2)
            {
                PrototypeTerritoryTile current = frontier.Dequeue();
                PrototypeTerritoryTile[] neighbors = {
                    world.GetTile(current.x - 1, current.z),
                    world.GetTile(current.x + 1, current.z),
                    world.GetTile(current.x, current.z - 1),
                    world.GetTile(current.x, current.z + 1)
                };
                for (int n = 0; n < neighbors.Length && fixtureSites.Count < 2; n++)
                {
                    PrototypeTerritoryTile candidate = neighbors[n];
                    if (candidate == null || !candidate.isLand ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        !string.IsNullOrEmpty(candidate.settlementId) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId)) continue;
                    int index = candidate.z * world.width + candidate.x;
                    if (!visited.Add(index)) continue;
                    candidate.ownerFactionId = "PLAYER";
                    candidate.claimedTurn = world.turn;
                    fixtureSites.Add(candidate);
                    frontier.Enqueue(candidate);
                }
            }
            var treasury = new PrototypeResourceBundle {
                wood=100000, stone=100000, iron=100000, food=100000, gold=100000
            };
            var force = new PrototypeForce();

            // Economic development is independent from the military/castle tier.
            capital.farmLevel = 2;
            Check(Queue(world, treasury, capital, 0),
                "Economic facilities can advance beyond level one without a lord castle");
            world.AdvanceSettlementConstruction(
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(3));
            Check(capital.farmLevel == 3,
                "Economic facility level three completes without a lord castle");

            PrototypeTerritoryTile localCastleSite = null;
            PrototypeTerritoryTile remoteCastleSite = null;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile candidate = world.tiles[i];
                if (candidate == null || candidate.ownerFactionId != "PLAYER" ||
                    candidate == capital || !string.IsNullOrEmpty(candidate.settlementId))
                    continue;
                if (localCastleSite == null) localCastleSite = candidate;
                else { remoteCastleSite = candidate; break; }
            }
            if (localCastleSite != null && remoteCastleSite != null)
            {
                localCastleSite.settlementId = "VALIDATION_LOCAL_CASTLE";
                localCastleSite.barracksLevel = 1;
                localCastleSite.lordCastleLevel = 1;
                remoteCastleSite.settlementId = "VALIDATION_NO_CASTLE";
                remoteCastleSite.barracksLevel = 1;
                remoteCastleSite.lordCastleLevel = 0;
                Check(Queue(world, treasury, localCastleSite, 6),
                    "A settlement's own lord castle unlocks its military building tier");
                Check(!Queue(world, treasury, remoteCastleSite, 6),
                    "A different settlement's lord castle never unlocks this settlement's military building tier");
                world.AdvanceSettlementConstruction(
                    PrototypeCampaignFacilityRules.GetConstructionWorkHours(2));
                Check(localCastleSite.barracksLevel == 2 &&
                    remoteCastleSite.barracksLevel == 1,
                    "Military building progression follows each settlement's local castle level");
            }
            else
            {
                Check(false, "Building validation fixture provides two additional owned settlement sites for local castle scope");
            }

            Check(Queue(world, treasury, capital, 6),
                "Barracks can be queued through the canonical campaign command");
            world.AdvanceSettlementConstruction(1);
            Check(capital.barracksLevel == 1,
                "Completed barracks persists on its settlement");
            bool lockedSecondBarracks = !Queue(world, treasury, capital, 6);
            Check(lockedSecondBarracks && capital.barracksLevel == 1,
                "Higher building levels remain locked until the matching lord-castle level exists");
            int woodBeforeLockedRecruit = treasury.wood;
            var cavalryOrder = new PrototypeCampaignCommand {
                actorFactionId="PLAYER", type=PrototypeCampaignCommandType.Recruit,
                unitType="cavalry"
            };
            string reason;
            bool cavalryLocked = !PrototypeCampaignCommandExecutor.TryExecute(
                cavalryOrder, treasury, force, world, world.turn, out _, out reason);
            Check(cavalryLocked && treasury.wood == woodBeforeLockedRecruit && force.cavalry == 0,
                "Cavalry recruitment is rejected without a stable and charges no resources");

            Check(Queue(world, treasury, capital, 10),
                "Lord castle can be queued after the initial barracks");
            world.AdvanceSettlementConstruction(1);
            Check(capital.lordCastleLevel == 1,
                "Completed lord castle persists and unlocks the next building tier");
            Check(Queue(world, treasury, capital, 6),
                "Lord castle unlocks the second barracks level");
            world.AdvanceSettlementConstruction(2);
            Check(capital.barracksLevel == 2,
                "Second barracks level completes after its configured work hours");
            Check(Queue(world, treasury, capital, 7),
                "Cavalry stable construction is available after the lord castle");
            world.AdvanceSettlementConstruction(1);
            Check(capital.cavalryStableLevel == 1,
                "Cavalry stable completion unlocks mounted recruitment");

            var recruitCavalry = new PrototypeCampaignCommand {
                actorFactionId="PLAYER", type=PrototypeCampaignCommandType.Recruit,
                unitType="cavalry"
            };
            bool cavalryRecruited = PrototypeCampaignCommandExecutor.TryExecute(
                recruitCavalry, treasury, force, world, world.turn, out _, out reason);
            Check(cavalryRecruited && force.cavalry > 0,
                "Completed cavalry stable enables cavalry recruitment through shared rules");

            Check(Queue(world, treasury, capital, 8),
                "Workshop construction can be queued");
            world.AdvanceSettlementConstruction(1);
            Check(capital.workshopLevel == 1,
                "Workshop completion unlocks siege-engine recruitment");
            Check(Queue(world, treasury, capital, 9),
                "Smithy construction can be queued");
            world.AdvanceSettlementConstruction(1);
            Check(capital.smithyLevel == 1 && world.GetFactionSmithyLevel("PLAYER") == 1,
                "Smithy equipment level is exposed at realm scope");

            var attackers = new PrototypeForce { spearman=100, archer=50, cavalry=20 };
            var defenders = new PrototypeForce { spearman=90, archer=45, cavalry=20 };
            PrototypeCombatResult unupgraded = PrototypeCombatRules.Resolve(
                "assault", attackers, defenders, 0, 0, 100, "plains");
            PrototypeCombatResult upgraded = PrototypeCombatRules.Resolve(
                "assault", attackers, defenders, 0, 0, 100, "plains",
                false, -1f, 1, 0);
            Check(upgraded.defenderLoss >= unupgraded.defenderLoss &&
                upgraded.attackerLoss <= unupgraded.attackerLoss,
                "Smithy levels improve deterministic attacker combat performance");

            List<PrototypeTerritoryTile> save = world.CreateSaveCopy();
            var restored = new PrototypeTerritoryWorld();
            bool restoreOk = restored.Restore(world.width, world.height, world.seed,
                world.turn, world.factionIds, save);
            PrototypeTerritoryTile restoredCapital = restoreOk
                ? restored.GetTile(capital.x, capital.z) : null;
            Check(restoreOk && restoredCapital != null &&
                restoredCapital.barracksLevel == capital.barracksLevel &&
                restoredCapital.cavalryStableLevel == capital.cavalryStableLevel &&
                restoredCapital.workshopLevel == capital.workshopLevel &&
                restoredCapital.smithyLevel == capital.smithyLevel &&
                restoredCapital.lordCastleLevel == capital.lordCastleLevel,
                "All new building levels survive territory save and restore");
        }

        private static bool Queue(PrototypeTerritoryWorld world,
            PrototypeResourceBundle treasury, PrototypeTerritoryTile tile, int facilityType)
        {
            var command = new PrototypeCampaignCommand {
                actorFactionId="PLAYER",
                type=PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                facilityType=facilityType,
                settlementX=tile.x,
                settlementZ=tile.z,
                constructionWorkHours=PrototypeCampaignFacilityRules.ConstructionWorkHours
            };
            return PrototypeCampaignCommandExecutor.TryExecute(command, treasury, null,
                world, world.turn, out _, out _);
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA BUILDING CHECK PASSED: " + label);
            else Debug.LogError("ELDORIA BUILDING CHECK FAILED: " + label);
        }
    }
}
#endif