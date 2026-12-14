using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeCampaignWorldValidation
    {
        [MenuItem("Eldoria/Validation/Run 30x30 Campaign World Checks")]
        public static void Run()
        {
            ValidateSeed(271828, 45);
            ValidateSeed(123456, 50);
            ValidateSeed(98765, 54);
        }

        private static void ValidateSeed(int seed, int factionCount)
        {
            var world = new PrototypeCampaignWorld();
            world.Generate(factionCount, seed);
            Check(world.tiles.Count == 900, "30x30 campaign contains exactly 900 tiles");
            Check(world.factionIds.Count == factionCount, "Campaign roster respects 45-54 faction range");
            Check(world.CountLandTiles() >= factionCount, "Continent has enough land for every sovereign capital");
            Check(world.CountOwnedSettlements("PLAYER") == 1 && world.CountOwnedRegions("PLAYER") == 1,
                "Starting sovereign owns one capital settlement in one region");
            var ownershipTest = world.CreateSaveCopy();
            PrototypeCampaignTile playerCapitalForTest = ownershipTest.tiles.Find(t => t.isCapital && t.ownerFactionId == "PLAYER");
            PrototypeCampaignTile remoteNeutral = ownershipTest.tiles.Find(t => t.IsLand &&
                string.IsNullOrEmpty(t.ownerFactionId) && t.regionIndex != playerCapitalForTest.regionIndex);
            Check(remoteNeutral != null && ownershipTest.SetTileOwner(remoteNeutral.x, remoteNeutral.y, "PLAYER") &&
                ownershipTest.CountOwnedRegions("PLAYER") == 2,
                "Territory capture updates tile owner and derived regional control");
            Check(CountLandComponents(world) == 1, "Playable land is one cardinally connected continent");

            var seenCapitals = new HashSet<string>();
            int capitalCount = 0;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeCampaignTile tile = world.tiles[i];
                Check(tile.regionIndex == (tile.y / 10) * 3 + tile.x / 10, "Each tile belongs to its canonical 10x10 region");
                if (!tile.isCapital) continue;
                capitalCount++;
                Check(tile.IsLand && !string.IsNullOrEmpty(tile.ownerFactionId), "Capital is placed on owned land");
                Check(seenCapitals.Add(tile.ownerFactionId), "Each sovereign has exactly one capital");
            }
            Check(capitalCount == factionCount && seenCapitals.Count == factionCount, "All sovereign factions receive unique capitals");
            Check(world.GetTile(0, 0).regionIndex == 0 && world.GetTile(29, 29).regionIndex == 8,
                "World corners map to regions 1 and 9");

            var copy = world.CreateSaveCopy();
            var restored = new PrototypeCampaignWorld();
            Check(restored.Restore(copy), "Campaign world survives deep-copy save restore");
            Check(restored.tiles.Count == 900 && restored.factionIds.Count == factionCount,
                "Restored campaign dimensions and faction count remain intact");
            Check(restored.CountOwnedTiles("PLAYER") == 1, "Player capital ownership survives save restore");
            PrototypeCampaignTile neutralLand = restored.tiles.Find(t => t.IsLand && !t.isCapital);
            Check(neutralLand != null && !restored.SetTileOwner(neutralLand.x, neutralLand.y, "UNKNOWN"),
                "Tile ownership rejects unknown faction identities");
            PrototypeCampaignTile playerCapital = restored.tiles.Find(t => t.isCapital && t.ownerFactionId == "PLAYER");
            Check(playerCapital != null && !restored.SetTileOwner(playerCapital.x, playerCapital.y, null),
                "Sovereign capital cannot be left ownerless");
            var mismatchedRoster = world.CreateSaveCopy();
            mismatchedRoster.factionIds[1] = "ALIEN_FACTION";
            Check(!new PrototypeCampaignWorld().Restore(mismatchedRoster),
                "Restore rejects faction IDs that no longer own their recorded capitals");
            copy.tiles[0].x = 1;
            Check(!new PrototypeCampaignWorld().Restore(copy), "Restore rejects reordered or malformed tile coordinates");
        }

        private static int CountLandComponents(PrototypeCampaignWorld world)
        {
            var visited = new bool[900];
            int components = 0;
            int[] dx = { 0, -1, 1, 0 };
            int[] dy = { -1, 0, 0, 1 };
            for (int i = 0; i < 900; i++)
            {
                if (visited[i] || !world.tiles[i].IsLand) continue;
                components++;
                var queue = new Queue<int>();
                queue.Enqueue(i); visited[i] = true;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    int x = current % 30, y = current / 30;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + dx[d], ny = y + dy[d];
                        if (nx < 0 || ny < 0 || nx >= 30 || ny >= 30) continue;
                        int next = ny * 30 + nx;
                        if (visited[next] || !world.tiles[next].IsLand) continue;
                        visited[next] = true; queue.Enqueue(next);
                    }
                }
            }
            return components;
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("[ELDORIA CAMPAIGN PASS] " + label);
            else Debug.LogError("[ELDORIA CAMPAIGN FAIL] " + label);
        }
    }
}