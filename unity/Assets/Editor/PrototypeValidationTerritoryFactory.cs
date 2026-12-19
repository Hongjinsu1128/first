using System.Collections.Generic;

namespace Eldoria.Editor
{
    /// <summary>
    /// Builds deterministic, legal adjacent-realm fixtures for campaign system checks.
    /// One non-capital tile from the attacker's connected starting core becomes the
    /// defender's new capital. Neutral frontier tiles and two diagonal connectors form
    /// a connected realm that remains connected even if the new capital is captured.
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

            PrototypeTerritoryTile chosenCapital = null;
            PrototypeTerritoryTile[] chosenNeighbors = null;
            PrototypeTerritoryTile[] chosenConnectors = null;
            List<PrototypeTerritoryTile> chosenFrontier = null;
            PrototypeTerritoryTile chosenTownRelocation = null;
            PrototypeTerritoryTile fallbackCapital = null;
            PrototypeTerritoryTile[] fallbackNeighbors = null;
            PrototypeTerritoryTile[] fallbackConnectors = null;
            List<PrototypeTerritoryTile> fallbackFrontier = null;
            PrototypeTerritoryTile fallbackTownRelocation = null;

            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile candidate = world.tiles[i];
                if (candidate == null || candidate.ownerFactionId != attackerId || candidate.isCapital ||
                    !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                    !string.IsNullOrEmpty(candidate.imperialHeirloomId) ||
                    !IsConnectedWithoutTile(world, attackerId, candidate))
                    continue;

                PrototypeTerritoryTile[] neighbors = {
                    world.GetTile(candidate.x - 1, candidate.z),
                    world.GetTile(candidate.x + 1, candidate.z),
                    world.GetTile(candidate.x, candidate.z - 1),
                    world.GetTile(candidate.x, candidate.z + 1)
                };
                bool touchesCapital = false;
                int capitalNeighborIndex = -1;
                bool available = true;
                var frontier = new List<PrototypeTerritoryTile>(3);
                for (int n = 0; n < neighbors.Length; n++)
                {
                    PrototypeTerritoryTile neighbor = neighbors[n];
                    if (neighbor == attackerCapital)
                    {
                        touchesCapital = true;
                        capitalNeighborIndex = n;
                        continue;
                    }
                    if (neighbor == null || !neighbor.isLand ||
                        !string.IsNullOrEmpty(neighbor.ownerFactionId) ||
                        !string.IsNullOrEmpty(neighbor.settlementId) ||
                        !string.IsNullOrEmpty(neighbor.familyHeirloomId) ||
                        !string.IsNullOrEmpty(neighbor.imperialHeirloomId))
                    {
                        available = false;
                        break;
                    }
                    if (TouchesFactionExcept(world, neighbor, attackerId, candidate))
                        frontier.Add(neighbor);
                }
                if (!available || !touchesCapital || frontier.Count < 2) continue;
                PrototypeTerritoryTile[] connectors = GetCapitalSuccessorConnectors(
                    world, candidate, capitalNeighborIndex);
                if (connectors == null) continue;

                PrototypeTerritoryTile townRelocation = null;
                if (!string.IsNullOrEmpty(candidate.settlementId))
                {
                    for (int t = 0; t < world.tiles.Count; t++)
                    {
                        PrototypeTerritoryTile possibleTown = world.tiles[t];
                        if (possibleTown != null && possibleTown.ownerFactionId == attackerId &&
                            possibleTown != candidate && !possibleTown.isCapital &&
                            string.IsNullOrEmpty(possibleTown.settlementId))
                        {
                            townRelocation = possibleTown;
                            break;
                        }
                    }
                    if (townRelocation == null) continue;
                }

                if (string.IsNullOrEmpty(candidate.settlementId))
                {
                    chosenCapital = candidate;
                    chosenNeighbors = neighbors;
                    chosenConnectors = connectors;
                    chosenFrontier = frontier;
                    break;
                }
                if (fallbackCapital == null)
                {
                    fallbackCapital = candidate;
                    fallbackNeighbors = neighbors;
                    fallbackConnectors = connectors;
                    fallbackFrontier = frontier;
                    fallbackTownRelocation = townRelocation;
                }
            }

            if (chosenCapital == null)
            {
                chosenCapital = fallbackCapital;
                chosenNeighbors = fallbackNeighbors;
                chosenConnectors = fallbackConnectors;
                chosenFrontier = fallbackFrontier;
                chosenTownRelocation = fallbackTownRelocation;
            }
            if (chosenCapital == null || chosenNeighbors == null || chosenConnectors == null ||
                chosenFrontier == null || chosenFrontier.Count < 2)
                return false;

            // Preserve the attacker's second settlement if its tile becomes the new capital.
            if (!string.IsNullOrEmpty(chosenCapital.settlementId))
                CopySettlement(chosenCapital, chosenTownRelocation);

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
                tile.barracksLevel = tile.cavalryStableLevel = tile.workshopLevel = 0;
                tile.smithyLevel = tile.lordCastleLevel = 0;
                tile.heirloomOwnerFactionId = string.Empty;
                tile.imperialHeirloomOwnerFactionId = string.Empty;
            }

            // Transfer the attacker's former core tile to the defender as its capital.
            chosenCapital.ownerFactionId = defenderId;
            chosenCapital.isCapital = true;
            chosenCapital.claimedTurn = world.turn;
            chosenCapital.settlementId = "CAPITAL_" + defenderId;
            chosenCapital.settlementTier = 4;
            chosenCapital.settlementPopulation = 15000;
            chosenCapital.settlementProsperity = 72;
            chosenCapital.settlementSpecialization = 0;
            chosenCapital.settlementDevelopmentLevel = 4;
            chosenCapital.garrisonSpearmen = 12;
            chosenCapital.garrisonArchers = 6;
            chosenCapital.wallLevel = 2;
            chosenCapital.buildingLevel = 2;
            chosenCapital.loyalty = 100;
            chosenCapital.farmLevel = 2;
            chosenCapital.lumberyardLevel = 1;
            chosenCapital.quarryLevel = 1;
            chosenCapital.mineLevel = 1;
            chosenCapital.marketLevel = 1;
            chosenCapital.pastureLevel = 1;
            chosenCapital.heirloomOwnerFactionId = string.Empty;
            chosenCapital.imperialHeirloomOwnerFactionId = string.Empty;

            for (int n = 0; n < chosenNeighbors.Length; n++)
            {
                PrototypeTerritoryTile tile = chosenNeighbors[n];
                if (tile == null || tile == attackerCapital) continue;
                tile.ownerFactionId = defenderId;
                tile.claimedTurn = world.turn;
                tile.loyalty = 100;
                tile.garrisonSpearmen = 2;
                tile.garrisonArchers = 1;
            }

            // The two diagonal links keep the defender's remaining land connected
            // after its capital tile is transferred. The capital is therefore not
            // an articulation point in the realm's ownership graph.
            for (int i = 0; i < chosenConnectors.Length; i++)
            {
                PrototypeTerritoryTile connector = chosenConnectors[i];
                connector.ownerFactionId = defenderId;
                connector.claimedTurn = world.turn;
                connector.loyalty = 100;
                connector.garrisonSpearmen = 2;
                connector.garrisonArchers = 1;
            }

            // Put the second settlement on a genuine shared-border tile so both
            // capital succession and non-capital peace transfers have legal targets.
            PrototypeTerritoryTile town = chosenFrontier[0];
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
            town.farmLevel = 1;

            return world.AreFactionsAdjacent(attackerId, defenderId) &&
                world.HasValidTerritoryOwnership();
        }

        private static bool IsConnectedWithoutTile(PrototypeTerritoryWorld world,
            string factionId, PrototypeTerritoryTile excluded)
        {
            int expected = 0;
            int start = -1;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile == excluded || tile.ownerFactionId != factionId) continue;
                expected++;
                if (start < 0) start = i;
            }
            if (expected <= 1) return true;

            var visited = new bool[world.tiles.Count];
            var queue = new Queue<int>();
            visited[start] = true;
            queue.Enqueue(start);
            int reached = 0;
            while (queue.Count > 0)
            {
                int index = queue.Dequeue();
                reached++;
                PrototypeTerritoryTile current = world.tiles[index];
                EnqueueOwnedNeighbor(world, factionId, excluded, current.x - 1, current.z, visited, queue);
                EnqueueOwnedNeighbor(world, factionId, excluded, current.x + 1, current.z, visited, queue);
                EnqueueOwnedNeighbor(world, factionId, excluded, current.x, current.z - 1, visited, queue);
                EnqueueOwnedNeighbor(world, factionId, excluded, current.x, current.z + 1, visited, queue);
            }
            return reached == expected;
        }

        private static void EnqueueOwnedNeighbor(PrototypeTerritoryWorld world, string factionId,
            PrototypeTerritoryTile excluded, int x, int z, bool[] visited, Queue<int> queue)
        {
            PrototypeTerritoryTile neighbor = world.GetTile(x, z);
            if (neighbor == null || neighbor == excluded || neighbor.ownerFactionId != factionId) return;
            int index = neighbor.z * world.width + neighbor.x;
            if (index < 0 || index >= visited.Length || visited[index]) return;
            visited[index] = true;
            queue.Enqueue(index);
        }

        private static PrototypeTerritoryTile[] GetCapitalSuccessorConnectors(
            PrototypeTerritoryWorld world, PrototypeTerritoryTile capital, int attackerDirection)
        {
            int firstX = 0, firstZ = 0, secondX = 0, secondZ = 0;
            switch (attackerDirection)
            {
                case 0: firstX = 1; firstZ = -1; secondX = 1; secondZ = 1; break; // Attacker west.
                case 1: firstX = -1; firstZ = -1; secondX = -1; secondZ = 1; break; // Attacker east.
                case 2: firstX = 1; firstZ = 1; secondX = -1; secondZ = 1; break; // Attacker north.
                case 3: firstX = 1; firstZ = -1; secondX = -1; secondZ = -1; break; // Attacker south.
                default: return null;
            }

            PrototypeTerritoryTile first = world.GetTile(capital.x + firstX, capital.z + firstZ);
            PrototypeTerritoryTile second = world.GetTile(capital.x + secondX, capital.z + secondZ);
            if (!IsAvailableConnector(first) || !IsAvailableConnector(second)) return null;
            return new[] { first, second };
        }

        private static bool IsAvailableConnector(PrototypeTerritoryTile tile)
        {
            return tile != null && tile.isLand && string.IsNullOrEmpty(tile.ownerFactionId) &&
                string.IsNullOrEmpty(tile.settlementId) &&
                string.IsNullOrEmpty(tile.familyHeirloomId) &&
                string.IsNullOrEmpty(tile.imperialHeirloomId);
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld world, string factionId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) return world.tiles[i];
            return null;
        }

        private static bool TouchesFactionExcept(PrototypeTerritoryWorld world,
            PrototypeTerritoryTile tile, string factionId, PrototypeTerritoryTile excluded)
        {
            PrototypeTerritoryTile neighbor;
            neighbor = world.GetTile(tile.x - 1, tile.z);
            if (neighbor != null && neighbor != excluded && neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x + 1, tile.z);
            if (neighbor != null && neighbor != excluded && neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x, tile.z - 1);
            if (neighbor != null && neighbor != excluded && neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x, tile.z + 1);
            return neighbor != null && neighbor != excluded && neighbor.ownerFactionId == factionId;
        }

        private static void CopySettlement(PrototypeTerritoryTile source, PrototypeTerritoryTile target)
        {
            if (source == null || target == null) return;
            target.settlementId = source.settlementId;
            target.settlementTier = source.settlementTier;
            target.settlementPopulation = source.settlementPopulation;
            target.settlementProsperity = source.settlementProsperity;
            target.settlementSpecialization = source.settlementSpecialization;
            target.settlementDevelopmentLevel = source.settlementDevelopmentLevel;
            target.farmLevel = source.farmLevel;
            target.lumberyardLevel = source.lumberyardLevel;
            target.quarryLevel = source.quarryLevel;
            target.mineLevel = source.mineLevel;
            target.marketLevel = source.marketLevel;
            target.pastureLevel = source.pastureLevel;
            target.barracksLevel = source.barracksLevel;
            target.cavalryStableLevel = source.cavalryStableLevel;
            target.workshopLevel = source.workshopLevel;
            target.smithyLevel = source.smithyLevel;
            target.lordCastleLevel = source.lordCastleLevel;
            target.garrisonSpearmen = source.garrisonSpearmen;
            target.garrisonArchers = source.garrisonArchers;
            target.wallLevel = source.wallLevel;
            target.buildingLevel = source.buildingLevel;
            target.loyalty = source.loyalty;
        }
    }
}