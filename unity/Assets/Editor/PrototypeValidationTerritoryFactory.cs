using System.Collections.Generic;

namespace Eldoria.Editor
{
    /// <summary>
    /// Builds deterministic, legal adjacent-realm fixtures for campaign system checks.
    /// The helper relocates only the defender's four-tile starting realm into a neutral
    /// 2x2 block, preserving every other faction and both realms' connected ownership.
    /// </summary>
    public static class PrototypeValidationTerritoryFactory
    {
        public static bool PrepareAdjacentRealm(PrototypeTerritoryWorld world,
            string attackerId, string defenderId)
        {
            if (world == null || string.IsNullOrEmpty(attackerId) ||
                string.IsNullOrEmpty(defenderId) || attackerId == defenderId ||
                world.tiles == null || world.factionIds == null ||
                !world.factionIds.Contains(attackerId) || !world.factionIds.Contains(defenderId) ||
                !world.HasValidTerritoryOwnership())
                return false;

            PrototypeTerritoryTile attackerCapital = FindCapital(world, attackerId);
            if (attackerCapital == null) return false;

            int blockX = -1, blockZ = -1, capitalIndex = -1, borderIndex = -1;
            for (int z = 1; z < world.height - 2 && blockX < 0; z++)
            for (int x = 1; x < world.width - 2 && blockX < 0; x++)
            {
                PrototypeTerritoryTile[] block = {
                    world.GetTile(x, z), world.GetTile(x + 1, z),
                    world.GetTile(x, z + 1), world.GetTile(x + 1, z + 1)
                };
                bool available = true;
                var frontier = new List<int>(4);
                int capitalFrontierIndex = -1;
                for (int i = 0; i < block.Length; i++)
                {
                    PrototypeTerritoryTile tile = block[i];
                    if (tile == null || !tile.isLand || !string.IsNullOrEmpty(tile.ownerFactionId) ||
                        !string.IsNullOrEmpty(tile.settlementId) ||
                        !string.IsNullOrEmpty(tile.familyHeirloomId) ||
                        !string.IsNullOrEmpty(tile.imperialHeirloomId))
                    {
                        available = false;
                        break;
                    }
                    if (TouchesFaction(world, tile, attackerId))
                    {
                        frontier.Add(i);
                        if (TouchesTile(tile, attackerCapital) && capitalFrontierIndex < 0)
                            capitalFrontierIndex = i;
                    }
                }
                if (!available || capitalFrontierIndex < 0 || frontier.Count < 2) continue;
                blockX = x;
                blockZ = z;
                capitalIndex = capitalFrontierIndex;
                for (int i = 0; i < frontier.Count; i++)
                    if (frontier[i] != capitalIndex) { borderIndex = frontier[i]; break; }
            }
            if (blockX < 0) return false;

            // Remove the defender's old core without touching any other sovereign.
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile.ownerFactionId != defenderId) continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
                tile.claimedTurn = 0;
                tile.garrisonSpearmen = tile.garrisonArchers = 0;
                tile.wallLevel = tile.buildingLevel = 0;
                tile.loyalty = 100;
                tile.settlementId = string.Empty;
                tile.settlementTier = tile.settlementPopulation = 0;
                tile.settlementProsperity = 50;
                tile.settlementSpecialization = -1;
                tile.settlementDevelopmentLevel = 1;
                tile.farmLevel = tile.lumberyardLevel = tile.quarryLevel = 0;
                tile.mineLevel = tile.marketLevel = tile.pastureLevel = 0;
                tile.heirloomOwnerFactionId = string.Empty;
                tile.imperialHeirloomOwnerFactionId = string.Empty;
            }

            PrototypeTerritoryTile[] newCore = {
                world.GetTile(blockX, blockZ), world.GetTile(blockX + 1, blockZ),
                world.GetTile(blockX, blockZ + 1), world.GetTile(blockX + 1, blockZ + 1)
            };
            for (int i = 0; i < newCore.Length; i++)
            {
                newCore[i].ownerFactionId = defenderId;
                newCore[i].claimedTurn = world.turn;
                newCore[i].loyalty = 100;
            }

            PrototypeTerritoryTile capital = newCore[capitalIndex];
            capital.isCapital = true;
            capital.settlementId = "CAPITAL_" + defenderId;
            capital.settlementTier = 4;
            capital.settlementPopulation = 15000;
            capital.settlementProsperity = 72;
            capital.settlementSpecialization = 0;
            capital.settlementDevelopmentLevel = 4;
            capital.garrisonSpearmen = 12;
            capital.garrisonArchers = 6;
            capital.wallLevel = 2;
            capital.buildingLevel = 2;

            int townIndex = 0;
            while (townIndex == capitalIndex || townIndex == borderIndex) townIndex++;
            PrototypeTerritoryTile town = newCore[townIndex];
            town.settlementId = "TOWN_" + defenderId;
            town.settlementTier = 2;
            town.settlementPopulation = 2800;
            town.settlementProsperity = 58;
            town.settlementSpecialization = 0;
            town.settlementDevelopmentLevel = 2;
            town.garrisonSpearmen = 6;
            town.garrisonArchers = 3;
            town.wallLevel = 1;
            town.buildingLevel = 1;

            return world.AreFactionsAdjacent(attackerId, defenderId) &&
                world.HasValidTerritoryOwnership();
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld world, string factionId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) return world.tiles[i];
            return null;
        }

        private static bool TouchesTile(PrototypeTerritoryTile tile, PrototypeTerritoryTile target)
        {
            return tile != null && target != null &&
                System.Math.Abs(tile.x - target.x) + System.Math.Abs(tile.z - target.z) == 1;
        }

        private static bool TouchesFaction(PrototypeTerritoryWorld world,
            PrototypeTerritoryTile tile, string factionId)
        {
            PrototypeTerritoryTile neighbor;
            neighbor = world.GetTile(tile.x - 1, tile.z);
            if (neighbor != null && neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x + 1, tile.z);
            if (neighbor != null && neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x, tile.z - 1);
            if (neighbor != null && neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x, tile.z + 1);
            return neighbor != null && neighbor.ownerFactionId == factionId;
        }
    }
}