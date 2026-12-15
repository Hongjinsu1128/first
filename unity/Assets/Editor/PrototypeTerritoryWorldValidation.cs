using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeTerritoryWorldValidation
    {
        [MenuItem("Eldoria/Validation/Run Territory Expansion Checks")]
        public static void Run()
        {
            const int width = 64, height = 64, seed = 271828;
            var ids = new List<string>();
            ids.Add("PLAYER");
            for (int i = 1; i < 50; i++) ids.Add("AI_" + i.ToString("D3"));
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int z = 1; z < height - 1; z++)
            for (int x = 1; x < width - 1; x++)
            {
                land[z * width + x] = true;
                terrain[z * width + x] = (x + z) % 4;
            }
            land[0] = true; // Detached one-cell island must not become campaign territory.

            var world = new PrototypeTerritoryWorld();
            var duplicate = new PrototypeTerritoryWorld();
            Check(world.Generate(width, height, seed, ids, land, terrain),
                "Territory world generates at configurable dimensions");
            Check(!new PrototypeTerritoryWorld().Generate(int.MaxValue, 2, seed, ids,
                new bool[0], new int[0]),
                "Territory generation rejects dimensions whose cell count would overflow");
            Check(duplicate.Generate(width, height, seed, ids, land, terrain),
                "Same seed produces a second valid world");
            Check(world.tiles.Count == width * height && world.CountLandTiles() == (width - 2) * (height - 2),
                "Only the largest connected continent is retained in the territory layer");

            bool sameCapitals = true;
            for (int i = 0; i < ids.Count; i++)
            {
                int first = -1, second = -1;
                for (int t = 0; t < world.tiles.Count; t++)
                {
                    if (world.tiles[t].ownerFactionId == ids[i] && world.tiles[t].isCapital) first = t;
                    if (duplicate.tiles[t].ownerFactionId == ids[i] && duplicate.tiles[t].isCapital) second = t;
                }
                if (first < 0 || first != second) sameCapitals = false;
                Check(world.CountOwnedTiles(ids[i]) == 4 &&
                    world.CountOwnedSettlements(ids[i]) == 2 &&
                    IsOwnedRealmConnected(world, ids[i]),
                    "Each sovereign begins with a connected four-tile realm and two settlements");
                PrototypeTerritoryTile capitalTile = FindCapital(world, ids[i]);
                PrototypeTerritoryTile townTile = FindSettlement(world, "TOWN_" + ids[i]);
                Check(capitalTile != null && capitalTile.garrisonSpearmen == 12 &&
                    capitalTile.garrisonArchers == 6 && capitalTile.wallLevel == 2 &&
                    capitalTile.buildingLevel == 2 && capitalTile.loyalty == 100 &&
                    townTile != null && townTile.garrisonSpearmen == 6 &&
                    townTile.garrisonArchers == 3 && townTile.wallLevel == 1 &&
                    townTile.buildingLevel == 1 && townTile.loyalty == 100,
                    "Starting capitals and towns receive garrisons, fortifications, and full loyalty");
                int provinceTileTotal = 0;
                for (int province = 0; province < 9; province++)
                    provinceTileTotal += world.CountOwnedTilesInRegion(ids[i], province);
                Check(provinceTileTotal == 4,
                    "Economic province ownership counts reconcile to the realm's actual tiles");
            }
            Check(sameCapitals, "Capital placement is deterministic for a fixed seed");
            Check(world.HasValidTerritoryOwnership(),
                "Every living starting faction has exactly one capital and connected land ownership");
            // Capital-loss probe: the defeated realm must inherit a complete capital,
            // not merely an isCapital flag on an undeveloped tile.
            var captureProbe = new PrototypeTerritoryWorld {
                width=16, height=16, seed=seed, turn=12,
                factionIds=new List<string> { "PLAYER", "AI_001" },
                eliminatedFactionIds=new List<string>(),
                tiles=new List<PrototypeTerritoryTile>(16 * 16)
            };
            for (int z = 0; z < 16; z++)
            for (int x = 0; x < 16; x++)
                captureProbe.tiles.Add(new PrototypeTerritoryTile {
                    x=x, z=z, isLand=true, terrainClass=0,
                    ownerFactionId=string.Empty, loyalty=100
                });
            PrototypeTerritoryTile playerCapitalProbe = captureProbe.GetTile(4, 4);
            playerCapitalProbe.ownerFactionId = "PLAYER";
            playerCapitalProbe.isCapital = true;
            playerCapitalProbe.settlementId = "CAPITAL_PLAYER";
            playerCapitalProbe.settlementTier = 4;
            captureProbe.GetTile(4, 5).ownerFactionId = "PLAYER";
            captureProbe.GetTile(4, 6).ownerFactionId = "PLAYER";
            captureProbe.GetTile(5, 4).ownerFactionId = "PLAYER";
            PrototypeTerritoryTile defeatedCapitalProbe = captureProbe.GetTile(6, 4);
            defeatedCapitalProbe.ownerFactionId = "AI_001";
            defeatedCapitalProbe.isCapital = true;
            defeatedCapitalProbe.settlementId = "CAPITAL_AI_001";
            defeatedCapitalProbe.settlementTier = 4;
            PrototypeTerritoryTile replacementCapitalProbe = captureProbe.GetTile(7, 4);
            replacementCapitalProbe.ownerFactionId = "AI_001";
            replacementCapitalProbe.settlementId = "TOWN_AI_001";
            replacementCapitalProbe.settlementTier = 2;
            replacementCapitalProbe.settlementPopulation = 2800;
            replacementCapitalProbe.settlementProsperity = 58;
            captureProbe.GetTile(7, 5).ownerFactionId = "AI_001";
            captureProbe.GetTile(7, 6).ownerFactionId = "AI_001";
            bool captureProbeEliminated;
            bool replacementCaptureSucceeded = captureProbe.TryCaptureCapital(
                "AI_001", "PLAYER", 6, 4, out captureProbeEliminated);
            Check(replacementCaptureSucceeded && !captureProbeEliminated &&
                replacementCapitalProbe.isCapital && replacementCapitalProbe.settlementTier == 4 &&
                replacementCapitalProbe.settlementPopulation >= 15000 &&
                replacementCapitalProbe.settlementProsperity >= 72 &&
                replacementCapitalProbe.settlementDevelopmentLevel >= 4 &&
                replacementCapitalProbe.garrisonSpearmen >= 12 &&
                replacementCapitalProbe.garrisonArchers >= 6 &&
                replacementCapitalProbe.wallLevel >= 2 && replacementCapitalProbe.buildingLevel >= 2,
                "A realm that loses its capital promotes its replacement into a fully developed capital");
            Check(captureProbe.HasValidTerritoryOwnership(),
                "Capital succession preserves connected ownership and exactly one capital per living realm");
            var restoredCaptureProbe = new PrototypeTerritoryWorld();
            Check(restoredCaptureProbe.Restore(captureProbe.width, captureProbe.height,
                captureProbe.seed, captureProbe.turn, new List<string>(captureProbe.factionIds),
                captureProbe.CreateSaveCopy()),
                "Capital succession world can be restored from its saved territory snapshot");
            PrototypeTerritoryTile restoredReplacementCapital =
                restoredCaptureProbe.GetTile(replacementCapitalProbe.x, replacementCapitalProbe.z);
            Check(restoredReplacementCapital != null && restoredReplacementCapital.isCapital &&
                restoredReplacementCapital.ownerFactionId == "AI_001" &&
                restoredReplacementCapital.settlementTier == 4 &&
                restoredReplacementCapital.settlementPopulation >= 15000 &&
                restoredReplacementCapital.settlementProsperity >= 72 &&
                restoredReplacementCapital.settlementDevelopmentLevel >= 4 &&
                restoredReplacementCapital.garrisonSpearmen >= 12 &&
                restoredReplacementCapital.garrisonArchers >= 6 &&
                restoredReplacementCapital.wallLevel >= 2 &&
                restoredReplacementCapital.buildingLevel >= 2 &&
                restoredCaptureProbe.HasValidTerritoryOwnership(),
                "Replacement capital development and realm integrity survive territory save and restore");
            PrototypeTerritoryTile integrityProbe = null;
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].ownerFactionId == "AI_001" &&
                    !world.tiles[i].isCapital)
                { integrityProbe = world.tiles[i]; break; }
            string integrityOwner = integrityProbe == null ? string.Empty : integrityProbe.ownerFactionId;
            if (integrityProbe != null) integrityProbe.ownerFactionId = "PLAYER";
            Check(integrityProbe != null && !world.HasValidTerritoryOwnership(),
                "Territory integrity validation detects disconnected or invalid faction ownership");
            if (integrityProbe != null) integrityProbe.ownerFactionId = integrityOwner;
            Check(world.HasValidTerritoryOwnership(),
                "Territory integrity validation recovers after the ownership record is restored");
            if (integrityProbe != null)
            {
                integrityProbe.isCapital = true;
                Check(!world.HasValidFactionTerritory("AI_001"),
                    "Territory integrity validation rejects multiple capitals for one faction");
                integrityProbe.isCapital = false;
                bool wasLand = integrityProbe.isLand;
                integrityProbe.isLand = false;
                Check(!world.HasValidFactionTerritory("AI_001"),
                    "Territory integrity validation rejects ownership of non-land tiles");
                integrityProbe.isLand = wasLand;
            }
            Check(world.HasValidTerritoryOwnership(),
                "Territory integrity validation remains valid after probe data is restored");
            Check(world.CountFamilyHeirloomSites() == 20,
                "Twenty unique neutral family-heirloom villages are seeded across the continent");
            Check(world.CountImperialHeirloomSites() == 6,
                "Six ancient imperial heirloom ruins are seeded for King progression");
            PrototypeResourceBundle startingYield = world.GetHourlyProduction("AI_001");
            Check(startingYield.food >= 4 && startingYield.gold >= 2 &&
                startingYield.wood + startingYield.stone + startingYield.iron > 0,
                "Capital, town, and owned terrain provide recurring food, gold, and material income");
            PrototypeTerritoryTile overflowProbe = FindCapital(world, "AI_001");
            int savedSpearmen = overflowProbe.garrisonSpearmen, savedArchers = overflowProbe.garrisonArchers;
            int savedWalls = overflowProbe.wallLevel, savedWorks = overflowProbe.buildingLevel;
            overflowProbe.garrisonSpearmen = int.MaxValue;
            overflowProbe.garrisonArchers = int.MaxValue;
            overflowProbe.wallLevel = int.MaxValue;
            overflowProbe.buildingLevel = int.MaxValue;
            int recruited, foodCost, ironCost, goldCost;
            Check(world.GetFactionGarrisonUpkeep("AI_001") == int.MaxValue &&
                world.GetSettlementGarrisonCount("AI_001", overflowProbe.x, overflowProbe.z) == int.MaxValue &&
                world.GetFactionGarrisonMilitaryStrength("AI_001") == int.MaxValue &&
                world.GetFactionFortificationRating("AI_001") == int.MaxValue,
                "Garrison upkeep, strength, count, and fortification summaries saturate at integer limits");
            Check(!world.TryRecruitSettlementGarrison("AI_001", overflowProbe.x, overflowProbe.z,
                false, int.MaxValue, int.MaxValue, int.MaxValue,
                out recruited, out foodCost, out ironCost, out goldCost) && recruited == 0,
                "Recruitment capacity checks cannot wrap when saved garrison counts are extreme");
            overflowProbe.garrisonSpearmen = savedSpearmen;
            overflowProbe.garrisonArchers = savedArchers;
            overflowProbe.wallLevel = savedWalls;
            overflowProbe.buildingLevel = savedWorks;

            int before = world.CountOwnedTiles("AI_001");
            PrototypeTerritoryTile claimed;
            bool expanded = world.TryClaimAdjacent("AI_001", 1, out claimed);
            Check(expanded && claimed != null && world.CountOwnedTiles("AI_001") == before + 1,
                "AI can claim one adjacent unowned land tile");
            bool adjacent = claimed != null &&
                (world.GetTile(claimed.x - 1, claimed.z) != null && world.GetTile(claimed.x - 1, claimed.z).ownerFactionId == "AI_001" ||
                 world.GetTile(claimed.x + 1, claimed.z) != null && world.GetTile(claimed.x + 1, claimed.z).ownerFactionId == "AI_001" ||
                 world.GetTile(claimed.x, claimed.z - 1) != null && world.GetTile(claimed.x, claimed.z - 1).ownerFactionId == "AI_001" ||
                 world.GetTile(claimed.x, claimed.z + 1) != null && world.GetTile(claimed.x, claimed.z + 1).ownerFactionId == "AI_001");
            Check(adjacent, "Expansion never creates a disconnected territorial claim");
            PrototypeResourceBundle expandedYield = world.GetHourlyProduction("AI_001");
            Check(expandedYield.food + expandedYield.wood + expandedYield.stone + expandedYield.iron +
                expandedYield.gold > startingYield.food + startingYield.wood + startingYield.stone +
                startingYield.iron + startingYield.gold,
                "Claimed terrain increases the faction's hourly resource yield");

            bool nonAdjacentRejected = false;
            for (int z = 0; z < world.height && !nonAdjacentRejected; z++)
            for (int x = 0; x < world.width && !nonAdjacentRejected; x++)
            {
                PrototypeTerritoryTile t = world.GetTile(x, z);
                if (t == null || !t.isLand || !string.IsNullOrEmpty(t.ownerFactionId)) continue;
                bool touchesPlayer =
                    (world.GetTile(x - 1, z) != null && world.GetTile(x - 1, z).ownerFactionId == "PLAYER") ||
                    (world.GetTile(x + 1, z) != null && world.GetTile(x + 1, z).ownerFactionId == "PLAYER") ||
                    (world.GetTile(x, z - 1) != null && world.GetTile(x, z - 1).ownerFactionId == "PLAYER") ||
                    (world.GetTile(x, z + 1) != null && world.GetTile(x, z + 1).ownerFactionId == "PLAYER");
                if (!touchesPlayer)
                    nonAdjacentRejected = !world.TryClaimTile("PLAYER", x, z, 2);
            }
            Check(nonAdjacentRejected, "Player cannot claim disconnected non-adjacent land");

            var savedTiles = world.CreateSaveCopy();
            var restored = new PrototypeTerritoryWorld();
            Check(restored.Restore(world.width, world.height, world.seed, world.turn,
                new List<string>(world.factionIds), savedTiles),
                "Territory ownership survives save and restore");
            Check(restored.CountOwnedTiles("AI_001") == world.CountOwnedTiles("AI_001"),
                "Restored ownership counts match the source world");
            Check(restored.HasValidTerritoryOwnership(),
                "Restored campaign retains one connected capital per living faction");
            PrototypeTerritoryTile restoredCapital = FindCapital(restored, "AI_001");
            Check(restoredCapital != null && restoredCapital.garrisonSpearmen == 12 &&
                restoredCapital.garrisonArchers == 6 && restoredCapital.wallLevel == 2 &&
                restoredCapital.buildingLevel == 2 && restoredCapital.loyalty == 100,
                "Garrisons, walls, buildings, and loyalty survive territory save and restore");
            Check(restored.CountFamilyHeirloomSites() == 20 && restored.CountImperialHeirloomSites() == 6,
                "Family villages and imperial ruins survive save and restore");


            var legacyTiles = world.CreateSaveCopy();
            for (int i = 0; i < legacyTiles.Count; i++)
            {
                if (!legacyTiles[i].isCapital) legacyTiles[i].settlementId = string.Empty;
                legacyTiles[i].familyHeirloomId = string.Empty;
                legacyTiles[i].heirloomOwnerFactionId = string.Empty;
                legacyTiles[i].imperialHeirloomId = string.Empty;
                legacyTiles[i].imperialHeirloomOwnerFactionId = string.Empty;
            }
            var migrated = new PrototypeTerritoryWorld();
            Check(migrated.Restore(world.width, world.height, world.seed, world.turn,
                new List<string>(world.factionIds), legacyTiles) && migrated.CountFamilyHeirloomSites() == 20 &&
                migrated.CountImperialHeirloomSites() == 6,
                "Legacy territory saves receive deterministic family and imperial relic sites");

            var malformed = world.CreateSaveCopy();
            for (int i = 0; i < malformed.Count; i++)
                if (malformed[i].isCapital && malformed[i].ownerFactionId == "PLAYER")
                { malformed[i].isCapital = false; break; }
            var rejected = new PrototypeTerritoryWorld();
            Check(!rejected.Restore(world.width, world.height, world.seed, world.turn,
                new List<string>(world.factionIds), malformed),
                "Restore rejects a missing sovereign capital");
            Check(!new PrototypeTerritoryWorld().Restore(int.MaxValue, 2, seed, 0,
                new List<string>(world.factionIds), new List<PrototypeTerritoryTile>()),
                "Territory restore rejects dimensions whose cell count would overflow");
            // Exercise both supported roster boundaries, not only the 50-faction fixture above.
            for (int rosterSize = 45; rosterSize <= 54; rosterSize += 9)
            {
                var boundaryIds = new List<string> { "PLAYER" };
                for (int i = 1; i < rosterSize; i++) boundaryIds.Add("AI_" + i.ToString("D3"));
                var boundaryLand = new bool[width * height];
                var boundaryTerrain = new int[boundaryLand.Length];
                for (int i = 0; i < boundaryLand.Length; i++)
                {
                    boundaryLand[i] = true;
                    boundaryTerrain[i] = i % 4;
                }
                var boundaryWorld = new PrototypeTerritoryWorld();
                bool generated = boundaryWorld.Generate(width, height, seed + rosterSize,
                    boundaryIds, boundaryLand, boundaryTerrain);
                Check(generated && boundaryWorld.factionIds.Count == rosterSize,
                    "Campaign territory supports the " + rosterSize + "-faction roster boundary");
                bool completeStartingRealms = generated;
                if (generated)
                    for (int i = 0; i < boundaryIds.Count; i++)
                        if (boundaryWorld.CountOwnedTiles(boundaryIds[i]) != 4 ||
                            FindCapital(boundaryWorld, boundaryIds[i]) == null ||
                            !IsOwnedRealmConnected(boundaryWorld, boundaryIds[i]))
                            completeStartingRealms = false;
                Check(completeStartingRealms,
                    "Every faction at roster size " + rosterSize + " receives one connected four-tile realm");
                if (generated)
                {
                    var boundaryRestore = new PrototypeTerritoryWorld();
                    Check(boundaryRestore.Restore(boundaryWorld.width, boundaryWorld.height,
                        boundaryWorld.seed, boundaryWorld.turn, new List<string>(boundaryWorld.factionIds),
                        boundaryWorld.CreateSaveCopy()),
                        "Territory save/restore accepts the " + rosterSize + "-faction roster boundary");
                }
            }
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld world, string factionId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) return world.tiles[i];
            return null;
        }

        private static PrototypeTerritoryTile FindSettlement(PrototypeTerritoryWorld world, string settlementId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].settlementId == settlementId) return world.tiles[i];
            return null;
        }

        private static bool IsOwnedRealmConnected(PrototypeTerritoryWorld world, string factionId)
        {
            if (world == null || world.tiles == null) return false;
            int start = -1, expected = world.CountOwnedTiles(factionId);
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) { start = i; break; }
            if (start < 0 || expected != 4) return false;
            var visited = new HashSet<int>();
            var queue = new Queue<int>();
            visited.Add(start); queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int index = queue.Dequeue();
                int x = index % world.width, z = index / world.width;
                int[] neighbors = { z * world.width + x - 1, z * world.width + x + 1,
                    (z - 1) * world.width + x, (z + 1) * world.width + x };
                for (int n = 0; n < neighbors.Length; n++)
                {
                    int next = neighbors[n];
                    if (next < 0 || next >= world.tiles.Count || visited.Contains(next)) continue;
                    PrototypeTerritoryTile tile = world.tiles[next];
                    if (tile == null || tile.ownerFactionId != factionId) continue;
                    int nx = next % world.width, nz = next / world.width;
                    if (Mathf.Abs(nx - x) + Mathf.Abs(nz - z) != 1) continue;
                    visited.Add(next); queue.Enqueue(next);
                }
            }
            return visited.Count == expected;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA TERRITORY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA TERRITORY CHECK PASSED: " + label);
        }
    }
}
