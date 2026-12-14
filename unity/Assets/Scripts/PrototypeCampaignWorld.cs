using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    public enum PrototypeCampaignTerrain
    {
        Ocean, Coast, Grassland, Forest, Highland, Mountain, Tundra, Desert
    }

    [Serializable]
    public sealed class PrototypeCampaignTile
    {
        public int x;
        public int y;
        public int regionIndex;
        public PrototypeCampaignTerrain terrain;
        public string ownerFactionId;
        public string settlementId;
        public bool isCapital;
        public bool IsLand => terrain != PrototypeCampaignTerrain.Ocean;
    }

    /// <summary>
    /// Canonical campaign layer: 30x30, nine 10x10 regions and 45-54 independent
    /// sovereign identities. The 60x60 Unity scene remains a separate art fixture.
    /// </summary>
    [Serializable]
    public sealed class PrototypeCampaignWorld
    {
        public const int Width = 30;
        public const int Height = 30;
        public const int RegionCount = 9;
        public string seed;
        public List<PrototypeCampaignTile> tiles = new List<PrototypeCampaignTile>();
        public List<string> factionIds = new List<string>();

        public PrototypeCampaignTile GetTile(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
            return tiles[y * Width + x];
        }

        public void Generate(int factionCount, int worldSeed)
        {
            int count = Mathf.Clamp(factionCount, 45, 54);
            seed = worldSeed.ToString();
            tiles.Clear();
            factionIds.Clear();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                bool land = IsContinentalLand(x, y, worldSeed);
                tiles.Add(new PrototypeCampaignTile
                {
                    x = x, y = y, regionIndex = (y / 10) * 3 + x / 10,
                    terrain = land ? ClassifyTerrain(x, y, worldSeed) : PrototypeCampaignTerrain.Ocean,
                    ownerFactionId = string.Empty, settlementId = string.Empty, isCapital = false
                });
            }

            // Retain only the largest cardinal landmass. This explicitly prevents
            // detached decorative islands from becoming playable starting locations.
            KeepLargestLandmass();
            List<Vector2Int> starts = SelectSeparatedLandStarts(count, worldSeed);
            for (int i = 0; i < count; i++)
            {
                string id = i == 0 ? "PLAYER" : "AI_" + i.ToString("D3");
                factionIds.Add(id);
                PrototypeCampaignTile tile = GetTile(starts[i].x, starts[i].y);
                tile.ownerFactionId = id;
                tile.settlementId = "CAPITAL_" + id;
                tile.isCapital = true;
            }
        }

        private static float Hash01(int x, int y, int seed, int salt)
        {
            unchecked
            {
                uint h = (uint)seed ^ (uint)(x * 374761393) ^ (uint)(y * 668265263) ^ (uint)(salt * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777216f;
            }
        }

        private static bool IsContinentalLand(int x, int y, int seed)
        {
            float nx = (x + 0.5f - 14.5f) / 14.7f;
            float ny = (y + 0.5f - 14.5f) / 13.4f;
            float shape = 1f - Mathf.Sqrt(nx * nx + ny * ny);
            float coast = (Hash01(x / 3, y / 3, seed, 11) - 0.5f) * 0.10f
                        + (Hash01(x, y, seed, 17) - 0.5f) * 0.035f;
            return shape + coast > 0.015f;
        }

        private static PrototypeCampaignTerrain ClassifyTerrain(int x, int y, int seed)
        {
            float nx = (x + 0.5f) / Width;
            float ny = (y + 0.5f) / Height;
            float broad = Hash01(x / 5, y / 5, seed, 23) * 0.68f
                        + Hash01(x / 2, y / 2, seed, 29) * 0.32f;
            float ridge = 1f - Mathf.Abs((ny - 0.5f) - (nx - 0.48f) * 0.42f);
            float elevation = Mathf.Max(broad, Mathf.Clamp01(ridge) * 0.72f);
            float moisture = Hash01(x / 4, y / 4, seed, 31);
            float temperature = 1f - Mathf.Abs(ny - 0.5f) * 1.45f;
            if (elevation > 0.82f) return PrototypeCampaignTerrain.Mountain;
            if (elevation > 0.66f) return PrototypeCampaignTerrain.Highland;
            if (temperature < 0.22f) return PrototypeCampaignTerrain.Tundra;
            if (temperature > 0.55f && moisture < 0.22f) return PrototypeCampaignTerrain.Desert;
            if (moisture > 0.54f) return PrototypeCampaignTerrain.Forest;
            return PrototypeCampaignTerrain.Grassland;
        }

        private void KeepLargestLandmass()
        {
            var visited = new bool[tiles.Count];
            var largest = new List<int>();
            int[] dx = { 0, -1, 1, 0 };
            int[] dy = { -1, 0, 0, 1 };
            for (int i = 0; i < tiles.Count; i++)
            {
                if (visited[i] || !tiles[i].IsLand) continue;
                var queue = new Queue<int>();
                var component = new List<int>();
                queue.Enqueue(i); visited[i] = true;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue(); component.Add(current);
                    int cx = current % Width, cy = current / Width;
                    for (int d = 0; d < 4; d++)
                    {
                        int x = cx + dx[d], y = cy + dy[d];
                        if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                        int next = y * Width + x;
                        if (visited[next] || !tiles[next].IsLand) continue;
                        visited[next] = true; queue.Enqueue(next);
                    }
                }
                if (component.Count > largest.Count) largest = component;
            }
            var keep = new HashSet<int>(largest);
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i].IsLand && !keep.Contains(i)) tiles[i].terrain = PrototypeCampaignTerrain.Ocean;
        }

        private List<Vector2Int> SelectSeparatedLandStarts(int count, int worldSeed)
        {
            var candidates = new List<Vector2Int>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i].IsLand) candidates.Add(new Vector2Int(i % Width, i / Width));
            if (candidates.Count < count) throw new InvalidOperationException("Campaign continent has too few land tiles for all sovereign factions.");

            var selected = new List<Vector2Int>(count);
            // Seeded first position, then deterministic farthest-point sampling.
            int first = Mathf.Abs(worldSeed % candidates.Count);
            selected.Add(candidates[first]);
            while (selected.Count < count)
            {
                int bestIndex = -1;
                float bestDistance = -1f;
                for (int i = 0; i < candidates.Count; i++)
                {
                    Vector2Int candidate = candidates[i];
                    bool used = false;
                    float nearest = float.MaxValue;
                    for (int j = 0; j < selected.Count; j++)
                    {
                        if (selected[j] == candidate) { used = true; break; }
                        float distance = (selected[j] - candidate).sqrMagnitude;
                        if (distance < nearest) nearest = distance;
                    }
                    if (used) continue;
                    float tie = Hash01(candidate.x, candidate.y, worldSeed, selected.Count);
                    float score = nearest + tie * 0.001f;
                    if (score > bestDistance) { bestDistance = score; bestIndex = i; }
                }
                if (bestIndex < 0) break;
                selected.Add(candidates[bestIndex]);
            }
            return selected;
        }

        public bool SetTileOwner(int x, int y, string factionId)
        {
            PrototypeCampaignTile tile = GetTile(x, y);
            if (tile == null || !tile.IsLand || (tile.isCapital && string.IsNullOrEmpty(factionId))) return false;
            if (!string.IsNullOrEmpty(factionId) && !factionIds.Contains(factionId)) return false;
            tile.ownerFactionId = factionId ?? string.Empty;
            return true;
        }

        public int CountOwnedTiles(string factionId)
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i].ownerFactionId == factionId) count++;
            return count;
        }

        public int CountLandTiles()
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++) if (tiles[i].IsLand) count++;
            return count;
        }

        public int CountOwnedRegions(string factionId)
        {
            var regions = new HashSet<int>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i].ownerFactionId == factionId) regions.Add(tiles[i].regionIndex);
            return regions.Count;
        }

        public int CountOwnedSettlements(string factionId)
        {
            var settlements = new HashSet<string>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i].ownerFactionId == factionId && !string.IsNullOrEmpty(tiles[i].settlementId))
                    settlements.Add(tiles[i].settlementId);
            return settlements.Count;
        }

        public string GetSummary()
        {
            int capitals = 0;
            for (int i = 0; i < tiles.Count; i++) if (tiles[i].isCapital) capitals++;
            return "CAMPAIGN 30x30 | LAND " + CountLandTiles() + "/900 | REGIONS 9 | SOVEREIGNS " + factionIds.Count + " | CAPITALS " + capitals;
        }

        public PrototypeCampaignWorld CreateSaveCopy()
        {
            var copy = new PrototypeCampaignWorld { seed = seed, factionIds = new List<string>(factionIds) };
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeCampaignTile t = tiles[i];
                copy.tiles.Add(new PrototypeCampaignTile {
                    x=t.x, y=t.y, regionIndex=t.regionIndex, terrain=t.terrain,
                    ownerFactionId=t.ownerFactionId, settlementId=t.settlementId, isCapital=t.isCapital
                });
            }
            return copy;
        }

        public bool Restore(PrototypeCampaignWorld source)
        {
            if (source == null || source.tiles == null || source.tiles.Count != Width * Height ||
                source.factionIds == null || source.factionIds.Count < 45 || source.factionIds.Count > 54)
                return false;
            var ids = new HashSet<string>();
            for (int i = 0; i < source.factionIds.Count; i++)
                if (string.IsNullOrEmpty(source.factionIds[i]) || !ids.Add(source.factionIds[i])) return false;
            if (!ids.Contains("PLAYER")) return false;
            var restored = new List<PrototypeCampaignTile>(Width * Height);
            var capitalOwners = new HashSet<string>();
            for (int i = 0; i < source.tiles.Count; i++)
            {
                PrototypeCampaignTile t = source.tiles[i];
                if (t == null || t.x != i % Width || t.y != i / Width ||
                    t.regionIndex != (t.y / 10) * 3 + t.x / 10) return false;
                if (!string.IsNullOrEmpty(t.ownerFactionId) && !ids.Contains(t.ownerFactionId)) return false;
                if (t.isCapital && (!t.IsLand || string.IsNullOrEmpty(t.ownerFactionId) || !capitalOwners.Add(t.ownerFactionId))) return false;
                restored.Add(new PrototypeCampaignTile {
                    x=t.x, y=t.y, regionIndex=t.regionIndex, terrain=t.terrain,
                    ownerFactionId=t.ownerFactionId, settlementId=t.settlementId, isCapital=t.isCapital
                });
            }
            if (capitalOwners.Count != source.factionIds.Count) return false;
            seed = source.seed; factionIds = new List<string>(source.factionIds); tiles = restored;
            return true;
        }
    }
}