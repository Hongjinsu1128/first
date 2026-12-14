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
            Check(world.CountFamilyHeirloomSites() == 20,
                "Twenty unique neutral family-heirloom villages are seeded across the continent");
            Check(world.CountImperialHeirloomSites() == 6,
                "Six ancient imperial heirloom ruins are seeded for King progression");
            PrototypeResourceBundle startingYield = world.GetHourlyProduction("AI_001");
            Check(startingYield.food >= 4 && startingYield.gold >= 2 &&
                startingYield.wood + startingYield.stone + startingYield.iron > 0,
                "Capital, town, and owned terrain provide recurring food, gold, and material income");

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
            PrototypeTerritoryTile restoredCapital = FindCapital(restored, "AI_001");
            Check(restoredCapital != null && restoredCapital.garrisonSpearmen == 12 &&
                restoredCapital.garrisonArchers == 6 && restoredCapital.wallLevel == 2 &&
                restoredCapital.buildingLevel == 2 && restoredCapital.loyalty == 100,
                "Garrisons, walls, buildings, and loyalty survive territory save and restore");
            Check(restored.CountFamilyHeirloomSites() == 20 && restored.CountImperialHeirloomSites() == 6,
                "Family villages and imperial ruins survive save and restore");

            var successionWorld = new PrototypeTerritoryWorld();
            successionWorld.Generate(width, height, seed + 1, ids, land, terrain);
            PrototypeTerritoryTile capturedCapital = FindCapital(successionWorld, "AI_001");
            bool eliminatedByCapitalLoss;
            bool capitalCaptured = successionWorld.TryCaptureCapital("AI_001", "PLAYER",
                capturedCapital.x, capturedCapital.z, out eliminatedByCapitalLoss);
            PrototypeTerritoryTile successorCapital = FindCapital(successionWorld, "AI_001");
            Check(capitalCaptured && !eliminatedByCapitalLoss && successorCapital != null &&
                successorCapital.garrisonSpearmen >= 12 && successorCapital.garrisonArchers >= 6 &&
                successorCapital.wallLevel >= 2 && successorCapital.buildingLevel >= 2,
                "A realm that loses its capital promotes and fortifies a successor capital");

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
