using System;
using System.Collections.Generic;
using Eldoria.WorldPrototype;

namespace Eldoria
{
    [Serializable]
    public sealed class PrototypeCompletedSettlementConstruction
    {
        public string factionId;
        public string settlementId;
        public int facilityType;
        public int completedLevel;
    }

    [Serializable]
    public sealed class PrototypeSettlementConstructionOrder
    {
        // 0–5 economy, 6 barracks, 7 cavalry stable, 8 workshop, 9 smithy, 10 lord castle.
        public int facilityType;
        public int targetLevel;
        // Work is measured in campaign hours; the campaign clock consumes it.
        public int remainingWorkHours;
    }

    [Serializable]
    public sealed class PrototypeMarketTransportOrder
    {
        public int destinationX, destinationZ;
        public int remainingHours;
        public int wood, stone, iron, food;
    }

    [Serializable]
    public sealed class PrototypeTerritoryTile
    {
        public int x, z;
        public bool isLand;
        public int terrainClass;
        public string ownerFactionId;
        public bool isCapital;
        public int claimedTurn;
        public int garrisonSpearmen, garrisonArchers, garrisonCavalry, garrisonRams, garrisonCatapults;
        public int wallLevel, buildingLevel;
        public int loyalty = 100;
        public string settlementId;
        // Settlement scale is campaign data, not inferred from its visual marker.
        // Tiers: 1 hamlet, 2 town, 3 city, 4 capital.
        public int settlementTier;
        public int settlementPopulation;
        public int settlementProsperity = 50;
        // 0 agriculture, 1 forestry, 2 mining, 3 trade, 4 pastoral.
        public int settlementSpecialization = -1;
        // Visible and economic development of the settlement's built-up area.
        public int settlementDevelopmentLevel = 1;
        // Persistent specialist facilities; each level adds a local production bonus.
        public int farmLevel, lumberyardLevel, quarryLevel, mineLevel, marketLevel, pastureLevel;
        // Military and realm-development buildings are persistent settlement data.
        public int barracksLevel, cavalryStableLevel, workshopLevel, smithyLevel, lordCastleLevel;
        // Independent village inventory. Gold remains in the realm treasury.
        public int resourceWood, resourceStone, resourceIron, resourceFood;
        public float fractionalWood, fractionalStone, fractionalIron, fractionalFood;
        public List<PrototypeMarketTransportOrder> marketTransportOrders =
            new List<PrototypeMarketTransportOrder>();
        // Null is treated as an empty queue for saves created before construction queues existed.
        public List<PrototypeSettlementConstructionOrder> constructionQueue =
            new List<PrototypeSettlementConstructionOrder>();
        public string familyHeirloomId;
        public string heirloomOwnerFactionId;
        public string imperialHeirloomId;
        public string imperialHeirloomOwnerFactionId;
    }

    [Serializable]
    public sealed class PrototypeRegionFactionControl
    {
        public string factionId;
        public int landTiles;
        public int occupationPercent;
    }

    [Serializable]
    public sealed class PrototypeRegionGarrisonSummary
    {
        public int spearmen;
        public int archers;
        public int cavalry, rams, catapults;
        public int Total => (int)Math.Min(int.MaxValue, (long)Math.Max(0, spearmen) + Math.Max(0, archers) + Math.Max(0, cavalry) + Math.Max(0, rams) + Math.Max(0, catapults));
    }

    [Serializable]
    public sealed class PrototypeRegionFactionOverview
    {
        public string factionId;
        public int regionIndex;
        public int landTiles;
        public int occupationPercent;
        public int settlementCount;
        public int totalPopulation;
        public int hourlyFood, hourlyWood, hourlyStone, hourlyIron, hourlyGold;
        public int spearmen, archers, cavalry, rams, catapults;
        public int constructionQueueCount;
        public int constructionWorkHoursRemaining;
    }

    [Serializable]
    public sealed class PrototypeTerritoryRegionOverview
    {
        public PrototypeTerritoryRegionStatus status;
        public List<PrototypeRegionFactionOverview> factions =
            new List<PrototypeRegionFactionOverview>();
        public List<PrototypeSettlementOverview> settlements =
            new List<PrototypeSettlementOverview>();
    }

    [Serializable]
    public sealed class PrototypeSettlementOverview
    {
        public string factionId;
        public string settlementId;
        public int x, z;
        public int tier;
        public int population;
        public int prosperity;
        public int specialization;
        public int developmentLevel;
        public int farmLevel, lumberyardLevel, quarryLevel, mineLevel, marketLevel, pastureLevel;
        // Military and realm-development buildings are persistent settlement data.
        public int barracksLevel, cavalryStableLevel, workshopLevel, smithyLevel, lordCastleLevel;
        public int garrisonSpearmen, garrisonArchers, garrisonCavalry, garrisonRams, garrisonCatapults;
        public int wallLevel, buildingLevel, loyalty;
        public int constructionQueueCount;
        public int constructionWorkHoursRemaining;
        public int hourlyFood, hourlyWood, hourlyStone, hourlyIron, hourlyGold;
    }

    [Serializable]
    public sealed class PrototypeFactionSettlementSummary
    {
        public string factionId;
        public int regionIndex = -1;
        public int settlementCount;
        public int totalPopulation;
        public int averageProsperity;
        public int averageDevelopmentLevel;
        public int hamletCount;
        public int townCount;
        public int cityCount;
        public int capitalCount;
        public int totalSpecialistFacilityLevels;
    }

    public enum PrototypeRegionControlState
    {
        Unclaimed = 0,
        Partial = 1,
        Contested = 2,
        Governed = 3
    }

    [Serializable]
    public sealed class PrototypeTerritoryRegionStatus
    {
        public int regionIndex;
        public int totalLandTiles;
        public int controlledLandTiles;
        public int settlementCount;
        public int averageLoyalty;
        public string controllerFactionId;
        public bool isContested;
        public int occupationPercent;
        public int totalSettlementPopulation;
        public int averageSettlementProsperity;
        public int hamletCount;
        public int townCount;
        public int cityCount;
        public int capitalCount;
        public int averageSettlementDevelopmentLevel;
        public int totalSpecialistFacilityLevels;
        public int minTileX, minTileZ, maxTileX, maxTileZ;
        public int unownedLandTiles;
        public int distinctOwnerCount;
        public int minimumLoyalty;
        public int maximumLoyalty;
        public PrototypeRegionControlState controlState;
    }

    /// <summary>
    /// Configurable-resolution ownership grid sampled from the actual Unity continent.
    /// It is the authoritative territory layer; visual meshes remain projections.
    /// </summary>
    [Serializable]
    public sealed class PrototypeTerritoryWorld
    {
        public int width, height, seed, turn;
        public List<string> factionIds = new List<string>();
        public List<string> eliminatedFactionIds = new List<string>();
        public List<PrototypeTerritoryTile> tiles = new List<PrototypeTerritoryTile>();
        public string generationFailureReason { get; private set; }

        public bool IsFactionEliminated(string factionId)
        {
            return !string.IsNullOrEmpty(factionId) && eliminatedFactionIds != null &&
                eliminatedFactionIds.Contains(factionId);
        }

        /// <summary>
        /// Records the territorial half of a faction's final elimination.
        /// A faction can only enter this state after every holding and capital is gone.
        /// </summary>
        public bool MarkFactionEliminated(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || tiles == null ||
                CountOwnedTiles(factionId) != 0)
                return false;
            if (IsFactionEliminated(factionId)) return true;
            if (eliminatedFactionIds == null) eliminatedFactionIds = new List<string>();
            eliminatedFactionIds.Add(factionId);
            return true;
        }

        public PrototypeTerritoryTile GetTile(int x, int z)
        {
            if (x < 0 || z < 0 || x >= width || z >= height || tiles == null) return null;
            int index = z * width + x;
            return index >= 0 && index < tiles.Count ? tiles[index] : null;
        }

        public bool Generate(int mapWidth, int mapHeight, int worldSeed, IList<string> ids,
            bool[] landMask, int[] terrainClasses)
        {
            generationFailureReason = string.Empty;
            if (mapWidth < 8 || mapHeight < 8 || mapWidth > int.MaxValue / mapHeight ||
                ids == null || ids.Count < 2 || ids.Count > 100 ||
                landMask == null || terrainClasses == null ||
                landMask.Length != mapWidth * mapHeight || terrainClasses.Length != landMask.Length)
            {
                generationFailureReason = "Invalid generation inputs (map, faction count, or mask dimensions).";
                return false;
            }

            int rawLandCount = 0;
            for (int i = 0; i < landMask.Length; i++) if (landMask[i]) rawLandCount++;
            bool[] connectedLand = (bool[])landMask.Clone();
            KeepLargestLandComponent(mapWidth, mapHeight, connectedLand);
            int landCount = 0;
            for (int i = 0; i < connectedLand.Length; i++) if (connectedLand[i]) landCount++;
            // One capital and one neutral village per faction, plus the fixed relic sites.
            // Starting territory is no longer pre-expanded to four tiles.
            int requiredLandCount = ids.Count * 2 + 26;
            if (landCount < requiredLandCount)
            {
                generationFailureReason = "Largest connected land component has " + landCount +
                    " tiles (raw land " + rawLandCount + "); at least " + requiredLandCount +
                    " are required for " + ids.Count + " factions.";
                return false;
            }
            var uniqueIds = new HashSet<string>();
            for (int i = 0; i < ids.Count; i++)
                if (string.IsNullOrEmpty(ids[i]) || !uniqueIds.Add(ids[i]))
                {
                    generationFailureReason = "Faction IDs contain an empty or duplicate entry at index " + i + ".";
                    return false;
                }

            width = mapWidth; height = mapHeight; seed = worldSeed; turn = 0;
            factionIds = new List<string>(ids);
            eliminatedFactionIds = new List<string>();
            tiles = new List<PrototypeTerritoryTile>(landMask.Length);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                int index = z * width + x;
                tiles.Add(new PrototypeTerritoryTile {
                    x=x, z=z, isLand=connectedLand[index], terrainClass=terrainClasses[index],
                    ownerFactionId=string.Empty, isCapital=false, claimedTurn=0
                });
            }

            var capitals = new List<int>();
            var nearestCapitalDistance = new double[tiles.Count];
            for (int i = 0; i < nearestCapitalDistance.Length; i++)
                nearestCapitalDistance[i] = double.PositiveInfinity;
            var random = new System.Random(worldSeed ^ 0x51ED270B);
            for (int factionIndex = 0; factionIndex < factionIds.Count; factionIndex++)
            {
                int best = -1;
                double bestScore = double.NegativeInfinity;
                for (int index = 0; index < tiles.Count; index++)
                {
                    PrototypeTerritoryTile candidate = tiles[index];
                    if (!candidate.isLand || candidate.terrainClass == 3 ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId)) continue;
                    double nearest = nearestCapitalDistance[index];
                    if (capitals.Count == 0)
                    {
                        // Anchor the first realm near the geographic center of the usable
                        // map instead of biasing it toward one quadrant. Subsequent realms
                        // use farthest-point sampling, distributing starts across the landmass.
                        double centerX = (width - 1) * 0.50;
                        double centerZ = (height - 1) * 0.50;
                        nearest = -((candidate.x - centerX) * (candidate.x - centerX) +
                                    (candidate.z - centerZ) * (candidate.z - centerZ));
                    }

                    // Keep separation as the dominant criterion. Terrain quality only
                    // breaks near-equal choices so the distribution does not collapse onto
                    // one biome or resource class.
                    double terrainBias = candidate.terrainClass == 0 ? 0.45 :
                        candidate.terrainClass == 1 ? 0.25 :
                        candidate.terrainClass == 2 ? 0.10 : 0.0;
                    double tie = random.NextDouble() * 0.001;
                    double score = nearest + terrainBias + tie;
                    if (score > bestScore) { bestScore = score; best = index; }
                }
                if (best < 0)
                {
                    generationFailureReason = "No eligible unclaimed land tile remained for capital " +
                        factionIds[factionIndex] + " (faction index " + factionIndex + ").";
                    return false;
                }
                PrototypeTerritoryTile capital = tiles[best];
                capital.ownerFactionId = factionIds[factionIndex];
                capital.isCapital = true;
                capital.claimedTurn = 0;
                capital.garrisonSpearmen = PrototypeCampaignBalanceSettings.Current.capitalStartingSpearmen;
                capital.garrisonArchers = PrototypeCampaignBalanceSettings.Current.capitalStartingArchers;
                capital.wallLevel = PrototypeCampaignBalanceSettings.Current.capitalMinimumWallLevel;
                capital.buildingLevel = PrototypeCampaignBalanceSettings.Current.capitalMinimumBuildingLevel;
                capital.loyalty = 100;
                capital.settlementId = "CAPITAL_" + factionIds[factionIndex];
                capital.settlementTier = 4;
                capital.settlementPopulation = PrototypeCampaignBalanceSettings.Current.capitalMinimumPopulation;
                capital.settlementProsperity = PrototypeCampaignBalanceSettings.Current.generatedCapitalProsperity;
                capital.settlementSpecialization = -1;
                capital.settlementDevelopmentLevel = PrototypeCampaignBalanceSettings.Current.generatedCapitalDevelopment;
                SetUniformStartingFarm(capital, 2);

                capitals.Add(best);
                for (int index = 0; index < tiles.Count; index++)
                {
                    PrototypeTerritoryTile candidate = tiles[index];
                    if (candidate == null || !candidate.isLand || !string.IsNullOrEmpty(candidate.ownerFactionId))
                        continue;
                    double dx = candidate.x - capital.x, dz = candidate.z - capital.z;
                    double distance = dx * dx + dz * dz;
                    if (distance < nearestCapitalDistance[index]) nearestCapitalDistance[index] = distance;
                }
            }
            if (!SeedInitialRealms())
            {
                generationFailureReason = "Initial realm validation failed: a faction has no starting capital.";
                return false;
            }
            if (!PlaceFamilyHeirloomSites())
            {
                generationFailureReason = "Family heirloom placement failed: insufficient eligible unclaimed land for all 20 sites.";
                return false;
            }
            if (!PlaceImperialHeirloomSites())
            {
                generationFailureReason = "Imperial heirloom placement failed: insufficient eligible unclaimed land for all 6 sites.";
                return false;
            }
            if (!PlaceNeutralVillages(factionIds.Count))
            {
                generationFailureReason = "Neutral village placement failed: insufficient separated unclaimed land for the world population.";
                return false;
            }
            return true;
        }

        private bool PlaceNeutralVillages(int targetCount)
        {
            if (targetCount <= 0) return true;
            var settlementSites = new List<PrototypeTerritoryTile>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && !string.IsNullOrEmpty(tiles[i].settlementId))
                    settlementSites.Add(tiles[i]);

            var random = new System.Random(seed ^ 0x4E455554);
            int minimumSpacingSquared = 9;
            for (int village = 1; village <= targetCount; village++)
            {
                int bestIndex = -1;
                double bestScore = double.NegativeInfinity;
                for (int i = 0; i < tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = tiles[i];
                    if (candidate == null || !candidate.isLand || candidate.terrainClass == 3 ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        !string.IsNullOrEmpty(candidate.settlementId) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId))
                        continue;

                    int nearestSquared = int.MaxValue;
                    bool spaced = true;
                    for (int t = 0; t < settlementSites.Count; t++)
                    {
                        PrototypeTerritoryTile existing = settlementSites[t];
                        int dx = candidate.x - existing.x;
                        int dz = candidate.z - existing.z;
                        int distanceSquared = dx * dx + dz * dz;
                        if (distanceSquared < nearestSquared) nearestSquared = distanceSquared;
                        if (distanceSquared < minimumSpacingSquared) { spaced = false; break; }
                    }
                    if (!spaced) continue;
                    double score = nearestSquared + random.NextDouble() * 0.001;
                    if (score > bestScore) { bestScore = score; bestIndex = i; }
                }
                if (bestIndex < 0)
                {
                    // Preserve broad spacing where possible, then relax only if the
                    // generated continent cannot fit the full neutral village population.
                    if (minimumSpacingSquared == 9) { minimumSpacingSquared = 4; village--; continue; }
                    if (minimumSpacingSquared == 4) { minimumSpacingSquared = 1; village--; continue; }
                    return false;
                }

                PrototypeTerritoryTile site = tiles[bestIndex];
                site.settlementId = "NEUTRAL_VILLAGE_" + village.ToString("D3");
                site.settlementTier = 1;
                site.settlementPopulation = PrototypeCampaignBalanceSettings.Current.generatedTownPopulation;
                site.settlementProsperity = PrototypeCampaignBalanceSettings.Current.generatedTownProsperity;
                site.settlementSpecialization = -1;
                site.settlementDevelopmentLevel = 1;
                site.loyalty = 100;
                settlementSites.Add(site);
            }
            return true;
        }

        public int CountNeutralSettlements()
        {
            int count = 0;
            if (tiles == null) return count;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && !string.IsNullOrEmpty(tiles[i].settlementId) &&
                    string.IsNullOrEmpty(tiles[i].ownerFactionId)) count++;
            return count;
        }

        private int CountAvailableLandNeighbors(PrototypeTerritoryTile tile)
        {
            if (tile == null) return 0;
            int count = 0;
            PrototypeTerritoryTile neighbor = GetTile(tile.x - 1, tile.z);
            if (neighbor != null && neighbor.isLand && neighbor.terrainClass != 3 &&
                string.IsNullOrEmpty(neighbor.ownerFactionId)) count++;
            neighbor = GetTile(tile.x + 1, tile.z);
            if (neighbor != null && neighbor.isLand && neighbor.terrainClass != 3 &&
                string.IsNullOrEmpty(neighbor.ownerFactionId)) count++;
            neighbor = GetTile(tile.x, tile.z - 1);
            if (neighbor != null && neighbor.isLand && neighbor.terrainClass != 3 &&
                string.IsNullOrEmpty(neighbor.ownerFactionId)) count++;
            neighbor = GetTile(tile.x, tile.z + 1);
            if (neighbor != null && neighbor.isLand && neighbor.terrainClass != 3 &&
                string.IsNullOrEmpty(neighbor.ownerFactionId)) count++;
            return count;
        }

        private bool IsWithinTwoTilesOfAnyCapital(PrototypeTerritoryTile tile)
        {
            if (tile == null) return false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile capital = tiles[i];
                if (capital == null || !capital.isCapital) continue;
                int distance = PrototypeMathf.Abs(tile.x - capital.x) + PrototypeMathf.Abs(tile.z - capital.z);
                if (distance <= 2) return true;
            }
            return false;
        }

        private bool IsAdjacentToForeignCapital(PrototypeTerritoryTile tile, string factionId)
        {
            if (tile == null) return false;
            PrototypeTerritoryTile neighbor = GetTile(tile.x - 1, tile.z);
            if (neighbor != null && neighbor.isCapital && neighbor.ownerFactionId != factionId) return true;
            neighbor = GetTile(tile.x + 1, tile.z);
            if (neighbor != null && neighbor.isCapital && neighbor.ownerFactionId != factionId) return true;
            neighbor = GetTile(tile.x, tile.z - 1);
            if (neighbor != null && neighbor.isCapital && neighbor.ownerFactionId != factionId) return true;
            neighbor = GetTile(tile.x, tile.z + 1);
            return neighbor != null && neighbor.isCapital && neighbor.ownerFactionId != factionId;
        }

        private bool SeedInitialRealms()
        {
            // Each sovereign begins with exactly one owned tile: its capital.
            // All expansion beyond the capital happens through campaign commands.
            for (int factionIndex = 0; factionIndex < factionIds.Count; factionIndex++)
            {
                string factionId = factionIds[factionIndex];
                bool hasCapital = false;
                for (int i = 0; i < tiles.Count; i++)
                    if (tiles[i] != null && tiles[i].isCapital &&
                        tiles[i].ownerFactionId == factionId) { hasCapital = true; break; }
                if (!hasCapital) return false;
            }
            return true;
        }

        /// <summary>
        /// Advances settlement population and prosperity once per campaign day.
        /// Growth is bounded by settlement scale and supported by adjacent owned land.
        /// </summary>
        public bool AdvanceSettlementGrowth()
        {
            if (tiles == null || tiles.Count != width * height) return false;
            bool changed = false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || string.IsNullOrEmpty(tile.settlementId) ||
                    string.IsNullOrEmpty(tile.ownerFactionId)) continue;
                if (tile.settlementTier <= 0) tile.settlementTier = tile.isCapital ? 4 : 1;
                if (tile.settlementPopulation <= 0)
                    tile.settlementPopulation = tile.isCapital ? PrototypeCampaignBalanceSettings.Current.capitalMinimumPopulation :
                        tile.settlementTier == 2 ? PrototypeCampaignBalanceSettings.Current.tierTwoStartingPopulation :
                        PrototypeCampaignBalanceSettings.Current.hamletStartingPopulation;

                int support = 0;
                PrototypeTerritoryTile neighbor;
                neighbor = GetTile(tile.x - 1, tile.z); if (neighbor != null && neighbor.ownerFactionId == tile.ownerFactionId) support++;
                neighbor = GetTile(tile.x + 1, tile.z); if (neighbor != null && neighbor.ownerFactionId == tile.ownerFactionId) support++;
                neighbor = GetTile(tile.x, tile.z - 1); if (neighbor != null && neighbor.ownerFactionId == tile.ownerFactionId) support++;
                neighbor = GetTile(tile.x, tile.z + 1); if (neighbor != null && neighbor.ownerFactionId == tile.ownerFactionId) support++;

                int terrainBonus = tile.terrainClass == 0 ? PrototypeCampaignBalanceSettings.Current.settlementGrowthPlainsBonus :
                    tile.terrainClass == 1 ? PrototypeCampaignBalanceSettings.Current.settlementGrowthForestBonus :
                    tile.terrainClass == 2 ? PrototypeCampaignBalanceSettings.Current.settlementGrowthHighlandBonus : 0;
                int growth = PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.settlementGrowthMinimum,
                    tile.settlementTier * PrototypeCampaignBalanceSettings.Current.settlementGrowthTierMultiplier +
                    support * PrototypeCampaignBalanceSettings.Current.settlementGrowthNeighborSupportMultiplier + terrainBonus);
                if (tile.settlementProsperity < PrototypeCampaignBalanceSettings.Current.settlementLowProsperityThreshold)
                    growth = PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.settlementGrowthMinimum,
                        growth / Math.Max(1, PrototypeCampaignBalanceSettings.Current.settlementLowProsperityGrowthDivisor));
                int previousPopulation = tile.settlementPopulation;
                int previousProsperity = tile.settlementProsperity;
                tile.settlementPopulation += growth;
                tile.settlementProsperity = PrototypeMathf.Clamp(tile.settlementProsperity +
                    (support >= PrototypeCampaignBalanceSettings.Current.settlementProsperitySupportThreshold ?
                        PrototypeCampaignBalanceSettings.Current.settlementProsperitySupportDelta :
                        support == 0 ? PrototypeCampaignBalanceSettings.Current.settlementProsperityNoSupportDelta : 0),
                    0, PrototypeCampaignBalanceSettings.Current.settlementProsperityMaximum);
                if (tile.settlementPopulation != previousPopulation ||
                    tile.settlementProsperity != previousProsperity)
                    changed = true;

                // Resolve the population-driven settlement tier before development.
                // Otherwise a hamlet crossing the town threshold spends one full day
                // with town population but hamlet development, despite both changes
                // belonging to the same daily growth transition.
                int nextTier = tile.settlementTier;
                if (tile.settlementTier == 1 && tile.settlementPopulation >= PrototypeCampaignBalanceSettings.Current.hamletToTownPopulation)
                    nextTier = 2;
                else if (tile.settlementTier == 2 && tile.settlementPopulation >= PrototypeCampaignBalanceSettings.Current.townToCityPopulation)
                    nextTier = 3;
                else if (tile.isCapital && tile.settlementTier == 3 &&
                    tile.settlementPopulation >= PrototypeCampaignBalanceSettings.Current.capitalToMetropolisPopulation)
                    nextTier = 4;
                if (nextTier != tile.settlementTier)
                {
                    tile.settlementTier = nextTier;
                    changed = true;
                }

                int nextDevelopment = PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.settlementDevelopmentBase + tile.settlementTier +
                    tile.settlementProsperity / Math.Max(1, PrototypeCampaignBalanceSettings.Current.settlementDevelopmentProsperityDivisor),
                    PrototypeCampaignBalanceSettings.Current.settlementDevelopmentMinimum,
                    PrototypeCampaignBalanceSettings.Current.settlementDevelopmentMaximum);
                if (tile.settlementDevelopmentLevel != nextDevelopment)
                {
                    tile.settlementDevelopmentLevel = nextDevelopment;
                    changed = true;
                }
            }
            return changed;
        }

        private bool PlaceImperialHeirloomSites()
        {
            var sites = new List<int>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && !string.IsNullOrEmpty(tiles[i].imperialHeirloomId)) sites.Add(i);
            if (sites.Count == 6) return true;
            if (sites.Count != 0) return false;
            var random = new System.Random(seed ^ 0x5D13A7);
            var placed = new List<int>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && (!string.IsNullOrEmpty(tiles[i].familyHeirloomId) ||
                    tiles[i].isCapital)) placed.Add(i);
            for (int relic = 1; relic <= 6; relic++)
            {
                int best = -1;
                double bestScore = double.NegativeInfinity;
                for (int i = 0; i < tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = tiles[i];
                    if (candidate == null || !candidate.isLand || !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId)) continue;
                    double nearest = double.PositiveInfinity;
                    for (int p = 0; p < placed.Count; p++)
                    {
                        PrototypeTerritoryTile other = tiles[placed[p]];
                        double dx = candidate.x - other.x, dz = candidate.z - other.z;
                        nearest = Math.Min(nearest, dx * dx + dz * dz);
                    }
                    double terrainBias = candidate.terrainClass == 3 ? 2.0 :
                        candidate.terrainClass == 2 ? 1.0 : candidate.terrainClass == 1 ? 0.0 : -1.0;
                    double score = nearest + terrainBias + random.NextDouble() * 0.001;
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) return false;
                tiles[best].imperialHeirloomId = "IMPERIAL_" + relic.ToString("D3");
                placed.Add(best);
            }
            return true;
        }

        private bool PlaceFamilyHeirloomSites()
        {
            var sites = new List<int>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && !string.IsNullOrEmpty(tiles[i].familyHeirloomId)) sites.Add(i);
            if (sites.Count == 20) return true;
            if (sites.Count != 0) return false;
            var random = new System.Random(seed ^ 0x3A17C9);
            var capitals = new List<int>();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].isCapital) capitals.Add(i);
            for (int relic = 1; relic <= 20; relic++)
            {
                int best = -1;
                double bestScore = double.NegativeInfinity;
                for (int i = 0; i < tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = tiles[i];
                    if (candidate == null || !candidate.isLand || !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId)) continue;
                    double nearest = double.PositiveInfinity;
                    for (int c = 0; c < capitals.Count; c++)
                    {
                        PrototypeTerritoryTile placed = tiles[capitals[c]];
                        double dx = candidate.x - placed.x, dz = candidate.z - placed.z;
                        nearest = Math.Min(nearest, dx * dx + dz * dz);
                    }
                    for (int s = 0; s < sites.Count; s++)
                    {
                        PrototypeTerritoryTile placed = tiles[sites[s]];
                        double dx = candidate.x - placed.x, dz = candidate.z - placed.z;
                        nearest = Math.Min(nearest, dx * dx + dz * dz);
                    }
                    double terrainBias = candidate.terrainClass == 0 ? 1.0 :
                        candidate.terrainClass == 1 ? 0.5 : candidate.terrainClass == 2 ? -1.0 : -4.0;
                    double score = nearest + terrainBias + random.NextDouble() * 0.001;
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) return false;
                PrototypeTerritoryTile site = tiles[best];
                site.settlementId = "HEIRLOOM_VILLAGE_" + relic.ToString("D3");
                site.settlementTier = PrototypeCampaignBalanceSettings.Current.neutralSettlementTier;
                site.settlementPopulation = PrototypeCampaignBalanceSettings.Current.neutralSettlementPopulation;
                site.settlementProsperity = PrototypeCampaignBalanceSettings.Current.neutralVillageProsperity;
                site.settlementSpecialization = -1;
                site.settlementDevelopmentLevel = PrototypeCampaignBalanceSettings.Current.neutralSettlementDevelopment;
                site.familyHeirloomId = "FAMILY_" + relic.ToString("D3");
                sites.Add(best);
            }
            return true;
        }

        private static void KeepLargestLandComponent(int mapWidth, int mapHeight, bool[] land)
        {
            var visited = new bool[land.Length];
            var largest = new List<int>();
            var queue = new Queue<int>();
            for (int start = 0; start < land.Length; start++)
            {
                if (!land[start] || visited[start]) continue;
                var component = new List<int>();
                queue.Clear(); queue.Enqueue(start); visited[start] = true;
                while (queue.Count > 0)
                {
                    int index = queue.Dequeue();
                    component.Add(index);
                    int x = index % mapWidth, z = index / mapWidth;
                    EnqueueLand(x - 1, z, mapWidth, mapHeight, land, visited, queue);
                    EnqueueLand(x + 1, z, mapWidth, mapHeight, land, visited, queue);
                    EnqueueLand(x, z - 1, mapWidth, mapHeight, land, visited, queue);
                    EnqueueLand(x, z + 1, mapWidth, mapHeight, land, visited, queue);
                }
                if (component.Count > largest.Count) largest = component;
            }
            var keep = new bool[land.Length];
            for (int i = 0; i < largest.Count; i++) keep[largest[i]] = true;
            for (int i = 0; i < land.Length; i++) land[i] = keep[i];
        }

        private static void EnqueueLand(int x, int z, int mapWidth, int mapHeight,
            bool[] land, bool[] visited, Queue<int> queue)
        {
            if (x < 0 || z < 0 || x >= mapWidth || z >= mapHeight) return;
            int index = z * mapWidth + x;
            if (!land[index] || visited[index]) return;
            visited[index] = true;
            queue.Enqueue(index);
        }

        public bool HasValidFactionTerritory(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || tiles == null) return false;

            int ownedTiles = 0;
            int capitalCount = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                if (!tile.isLand) return false;
                ownedTiles++;
                if (tile.isCapital) capitalCount++;
            }

            if (IsFactionEliminated(factionId))
                return ownedTiles == 0 && capitalCount == 0;
            return ownedTiles > 0 && capitalCount == 1 && HasConnectedOwnership(factionId);
        }

        public bool HasValidTerritoryOwnership()
        {
            if (factionIds == null || tiles == null) return false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || string.IsNullOrEmpty(tile.ownerFactionId)) continue;
                if (!tile.isLand || !factionIds.Contains(tile.ownerFactionId)) return false;
            }
            for (int i = 0; i < factionIds.Count; i++)
                if (!HasValidFactionTerritory(factionIds[i])) return false;
            return true;
        }

        private bool HasConnectedOwnership(string factionId)
        {
            int start = -1, owned = CountOwnedTiles(factionId);
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].ownerFactionId == factionId && tiles[i].isCapital)
                { start = i; break; }
            if (start < 0) return false;
            var visited = new bool[tiles.Count];
            var queue = new Queue<int>();
            queue.Enqueue(start); visited[start] = true;
            int reached = 0;
            while (queue.Count > 0)
            {
                int index = queue.Dequeue(); reached++;
                int x = index % width, z = index / width;
                EnqueueOwned(x - 1, z, factionId, visited, queue);
                EnqueueOwned(x + 1, z, factionId, visited, queue);
                EnqueueOwned(x, z - 1, factionId, visited, queue);
                EnqueueOwned(x, z + 1, factionId, visited, queue);
            }
            return reached == owned;
        }

        private void EnqueueOwned(int x, int z, string factionId, bool[] visited, Queue<int> queue)
        {
            PrototypeTerritoryTile t = GetTile(x, z);
            if (t == null || !t.isLand || t.ownerFactionId != factionId) return;
            int index = z * width + x;
            if (visited[index]) return;
            visited[index] = true;
            queue.Enqueue(index);
        }

        /// <summary>
        /// Re-establishes an eliminated faction only from a connected four-tile neutral
        /// enclave containing a surviving settlement or family heirloom site. The
        /// selected seed becomes a developed capital; no occupied land is transferred.
        /// </summary>
        public bool CanReconstructEliminatedFaction(string factionId)
        {
            int ignoredSeed;
            List<int> ignoredCluster;
            return TryFindReconstructionCluster(factionId, out ignoredSeed, out ignoredCluster);
        }

        private bool TryFindReconstructionCluster(string factionId, out int bestSeed,
            out List<int> bestCluster)
        {
            bestSeed = -1;
            bestCluster = null;
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || !IsFactionEliminated(factionId) ||
                tiles == null || tiles.Count != width * height) return false;

            int bestLegitimacy = int.MinValue;
            for (int seed = 0; seed < tiles.Count; seed++)
            {
                PrototypeTerritoryTile candidate = tiles[seed];
                if (candidate == null || !candidate.isLand ||
                    !string.IsNullOrEmpty(candidate.ownerFactionId)) continue;
                bool hasSettlement = !string.IsNullOrEmpty(candidate.settlementId);
                bool hasHeirloom = !string.IsNullOrEmpty(candidate.familyHeirloomId);
                if (!hasSettlement && !hasHeirloom) continue;

                var cluster = new List<int>();
                var visited = new HashSet<int>();
                var queue = new Queue<int>();
                queue.Enqueue(seed);
                visited.Add(seed);
                while (queue.Count > 0 && cluster.Count < 4)
                {
                    int index = queue.Dequeue();
                    cluster.Add(index);
                    int x = index % width, z = index / width;
                    EnqueueNeutral(x - 1, z, visited, queue);
                    EnqueueNeutral(x + 1, z, visited, queue);
                    EnqueueNeutral(x, z - 1, visited, queue);
                    EnqueueNeutral(x, z + 1, visited, queue);
                }
                if (cluster.Count != 4) continue;
                int legitimacy = (hasSettlement ? 2 : 0) + (hasHeirloom ? 1 : 0);
                if (legitimacy > bestLegitimacy)
                {
                    bestLegitimacy = legitimacy;
                    bestSeed = seed;
                    bestCluster = cluster;
                }
            }
            return bestSeed >= 0 && bestCluster != null;
        }

        public bool TryReconstructEliminatedFaction(string factionId, int claimTurn,
            out List<PrototypeTerritoryTile> reclaimed)
        {
            reclaimed = new List<PrototypeTerritoryTile>();
            int bestSeed;
            List<int> bestCluster;
            if (!TryFindReconstructionCluster(factionId, out bestSeed, out bestCluster))
                return false;

            PrototypeTerritoryTile capital = tiles[bestSeed];
            for (int i = 0; i < bestCluster.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[bestCluster[i]];
                tile.ownerFactionId = factionId;
                tile.claimedTurn = PrototypeMathf.Max(0, claimTurn);
                tile.isCapital = tile == capital;
                tile.garrisonSpearmen = tile == capital ? PrototypeCampaignBalanceSettings.Current.capitalStartingSpearmen :
                    PrototypeCampaignBalanceSettings.Current.ordinaryTileStartingSpearmen;
                tile.garrisonArchers = tile == capital ? PrototypeCampaignBalanceSettings.Current.capitalStartingArchers : 0;
                tile.wallLevel = tile == capital ? PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.capitalMinimumWallLevel, tile.wallLevel) : tile.wallLevel;
                tile.buildingLevel = tile == capital ? PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.capitalMinimumBuildingLevel, tile.buildingLevel) : tile.buildingLevel;
                tile.loyalty = 100;
                if (!string.IsNullOrEmpty(tile.familyHeirloomId)) tile.heirloomOwnerFactionId = factionId;
                if (!string.IsNullOrEmpty(tile.imperialHeirloomId)) tile.imperialHeirloomOwnerFactionId = factionId;
                reclaimed.Add(tile);
            }
            if (string.IsNullOrEmpty(capital.settlementId))
                capital.settlementId = "RECONSTRUCTED_CAPITAL_" + factionId + "_" + capital.x + "_" + capital.z;
            capital.settlementTier = 4;
            capital.settlementPopulation = PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.capitalMinimumPopulation, capital.settlementPopulation);
            capital.settlementProsperity = PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.capitalMinimumProsperity, capital.settlementProsperity);
            capital.settlementDevelopmentLevel = PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.capitalMinimumDevelopment, capital.settlementDevelopmentLevel);
            capital.settlementSpecialization = -1;
            if (eliminatedFactionIds != null) eliminatedFactionIds.Remove(factionId);
            if (!HasValidFactionTerritory(factionId))
            {
                for (int i = 0; i < bestCluster.Count; i++)
                {
                    PrototypeTerritoryTile tile = tiles[bestCluster[i]];
                    tile.ownerFactionId = string.Empty;
                    tile.isCapital = false;
                    tile.garrisonSpearmen = 0;
                    tile.garrisonArchers = 0;
                    if (tile.heirloomOwnerFactionId == factionId) tile.heirloomOwnerFactionId = string.Empty;
                    if (tile.imperialHeirloomOwnerFactionId == factionId) tile.imperialHeirloomOwnerFactionId = string.Empty;
                }
                if (eliminatedFactionIds == null) eliminatedFactionIds = new List<string>();
                eliminatedFactionIds.Add(factionId);
                reclaimed.Clear();
                return false;
            }
            return true;
        }

        private void EnqueueNeutral(int x, int z, HashSet<int> visited, Queue<int> queue)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || !tile.isLand || !string.IsNullOrEmpty(tile.ownerFactionId)) return;
            int index = z * width + x;
            if (visited.Add(index)) queue.Enqueue(index);
        }

        public bool TryClaimAdjacent(string factionId, int claimTurn, out PrototypeTerritoryTile claimed)
        {
            return TryClaimAdjacent(factionId, claimTurn, -1, out claimed);
        }

        public bool TryClaimAdjacent(string factionId, int claimTurn, int preferredRegionIndex,
            out PrototypeTerritoryTile claimed)
        {
            claimed = null;
            if (preferredRegionIndex < -1 || preferredRegionIndex >= StrategicRegionCount) return false;
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) ||
                factionIds == null || !factionIds.Contains(factionId) ||
                tiles == null || tiles.Count != width * height) return false;

            int bestIndex = -1, bestScore = int.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!tile.isLand || !string.IsNullOrEmpty(tile.ownerFactionId) ||
                    (preferredRegionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != preferredRegionIndex)) continue;
                int neighbors = CountOwnedCardinalNeighbors(tile.x, tile.z, factionId);
                if (neighbors == 0) continue;
                int terrainScore = tile.terrainClass == 0 ? PrototypeCampaignBalanceSettings.Current.aiFrontierClaimLowlandTerrainScore :
                    tile.terrainClass == 1 ? PrototypeCampaignBalanceSettings.Current.aiFrontierClaimForestTerrainScore :
                    tile.terrainClass == 2 ? PrototypeCampaignBalanceSettings.Current.aiFrontierClaimHighlandTerrainScore : PrototypeCampaignBalanceSettings.Current.aiFrontierClaimSnowTerrainScore;
                int tie = StableTieBreak(tile.x, tile.z, factionId, claimTurn);
                int settlementBonus = string.IsNullOrEmpty(tile.settlementId) ? 0 : PrototypeCampaignBalanceSettings.Current.aiFrontierClaimSettlementBonus;
                int heirloomBonus = (string.IsNullOrEmpty(tile.familyHeirloomId) &&
                    string.IsNullOrEmpty(tile.imperialHeirloomId)) ? 0 : PrototypeCampaignBalanceSettings.Current.aiFrontierClaimHeirloomBonus;
                int score = neighbors * PrototypeCampaignBalanceSettings.Current.aiFrontierClaimNeighborWeight + settlementBonus + heirloomBonus + terrainScore * PrototypeCampaignBalanceSettings.Current.aiFrontierClaimTerrainWeight + tie;
                if (score > bestScore) { bestScore = score; bestIndex = i; }
            }
            if (bestIndex < 0) return false;
            claimed = tiles[bestIndex];
            claimed.ownerFactionId = factionId;
            claimed.claimedTurn = PrototypeMathf.Max(0, claimTurn);
            claimed.garrisonSpearmen = PrototypeCampaignBalanceSettings.Current.frontierClaimStartingSpearmen;
            claimed.garrisonArchers = PrototypeCampaignBalanceSettings.Current.frontierClaimStartingArchers;
            if (!string.IsNullOrEmpty(claimed.familyHeirloomId)) claimed.heirloomOwnerFactionId = factionId;
            if (!string.IsNullOrEmpty(claimed.imperialHeirloomId)) claimed.imperialHeirloomOwnerFactionId = factionId;
            return true;
        }

        public bool TryClaimTile(string factionId, int x, int z, int claimTurn)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || !tile.isLand || !string.IsNullOrEmpty(tile.ownerFactionId) ||
                IsFactionEliminated(factionId) || factionIds == null || !factionIds.Contains(factionId) ||
                CountOwnedCardinalNeighbors(x, z, factionId) == 0) return false;
            tile.ownerFactionId = factionId;
            tile.claimedTurn = PrototypeMathf.Max(0, claimTurn);
            tile.garrisonSpearmen = 1;
            tile.garrisonArchers = 0;
            if (!string.IsNullOrEmpty(tile.familyHeirloomId)) tile.heirloomOwnerFactionId = factionId;
            if (!string.IsNullOrEmpty(tile.imperialHeirloomId)) tile.imperialHeirloomOwnerFactionId = factionId;
            return true;
        }

        private int CountOwnedCardinalNeighbors(int x, int z, string factionId)
        {
            int count = 0;
            PrototypeTerritoryTile t;
            t = GetTile(x - 1, z); if (t != null && t.ownerFactionId == factionId) count++;
            t = GetTile(x + 1, z); if (t != null && t.ownerFactionId == factionId) count++;
            t = GetTile(x, z - 1); if (t != null && t.ownerFactionId == factionId) count++;
            t = GetTile(x, z + 1); if (t != null && t.ownerFactionId == factionId) count++;
            return count;
        }

        private static int StableTieBreak(int x, int z, string factionId, int turnIndex)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + x;
                hash = hash * 31 + z;
                hash = hash * 31 + turnIndex;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 31 + factionId[i];
                return (hash & 0x7fffffff) % 10;
            }
        }

        private bool IsLandmassConnected()
        {
            int first = -1, landCount = CountLandTiles();
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].isLand) { first = i; break; }
            if (landCount == 0 || first < 0) return false;
            var visited = new bool[tiles.Count];
            var queue = new Queue<int>();
            queue.Enqueue(first); visited[first] = true;
            int reached = 0;
            while (queue.Count > 0)
            {
                int index = queue.Dequeue(); reached++;
                int x = index % width, z = index / width;
                EnqueueLandTile(x - 1, z, visited, queue);
                EnqueueLandTile(x + 1, z, visited, queue);
                EnqueueLandTile(x, z - 1, visited, queue);
                EnqueueLandTile(x, z + 1, visited, queue);
            }
            return reached == landCount;
        }

        private void EnqueueLandTile(int x, int z, bool[] visited, Queue<int> queue)
        {
            PrototypeTerritoryTile t = GetTile(x, z);
            if (t == null || !t.isLand) return;
            int index = z * width + x;
            if (visited[index]) return;
            visited[index] = true;
            queue.Enqueue(index);
        }

        public string GetNearestOwnedFactionId(int tileX, int tileZ, string excludedFactionId)
        {
            string nearestFaction = string.Empty;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || string.IsNullOrEmpty(tile.ownerFactionId) ||
                    tile.ownerFactionId == excludedFactionId) continue;
                int dx = tile.x - tileX, dz = tile.z - tileZ;
                int distance = dx * dx + dz * dz;
                if (distance < bestDistance ||
                    (distance == bestDistance && string.CompareOrdinal(tile.ownerFactionId, nearestFaction) < 0))
                {
                    bestDistance = distance;
                    nearestFaction = tile.ownerFactionId;
                }
            }
            return nearestFaction;
        }

        public bool TryTransferNearestBorderTile(string fromFactionId, string toFactionId,
            int nearX, int nearZ, out PrototypeTerritoryTile transferred)
        {
            transferred = null;
            int bestIndex = -1, bestDistance = int.MaxValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != fromFactionId || tile.isCapital ||
                    CountOwnedCardinalNeighbors(tile.x, tile.z, toFactionId) == 0) continue;
                int dx = tile.x - nearX, dz = tile.z - nearZ;
                int distance = dx * dx + dz * dz;
                if (distance < bestDistance) { bestDistance = distance; bestIndex = i; }
            }
            if (bestIndex < 0) return false;
            PrototypeTerritoryTile candidate = tiles[bestIndex];
            if (!TryTransferBorderTile(fromFactionId, toFactionId, candidate.x, candidate.z)) return false;
            transferred = candidate;
            return true;
        }

        public List<string> GetAdjacentFactionIds(string factionId)
        {
            var adjacent = new SortedSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(factionId)) return new List<string>();
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                PrototypeTerritoryTile tile = GetTile(x, z);
                if (tile == null || tile.ownerFactionId != factionId) continue;
                PrototypeTerritoryTile neighbor;
                neighbor = GetTile(x - 1, z); AddNeighborFaction(neighbor, factionId, adjacent);
                neighbor = GetTile(x + 1, z); AddNeighborFaction(neighbor, factionId, adjacent);
                neighbor = GetTile(x, z - 1); AddNeighborFaction(neighbor, factionId, adjacent);
                neighbor = GetTile(x, z + 1); AddNeighborFaction(neighbor, factionId, adjacent);
            }
            return new List<string>(adjacent);
        }

        private static void AddNeighborFaction(PrototypeTerritoryTile tile, string ownFaction,
            SortedSet<string> adjacent)
        {
            if (tile != null && !string.IsNullOrEmpty(tile.ownerFactionId) && tile.ownerFactionId != ownFaction)
                adjacent.Add(tile.ownerFactionId);
        }

        public bool AreFactionsAdjacent(string factionA, string factionB)
        {
            if (string.IsNullOrEmpty(factionA) || string.IsNullOrEmpty(factionB) || factionA == factionB)
                return false;
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                PrototypeTerritoryTile tile = GetTile(x, z);
                if (tile == null || tile.ownerFactionId != factionA) continue;
                PrototypeTerritoryTile neighbor;
                neighbor = GetTile(x - 1, z); if (neighbor != null && neighbor.ownerFactionId == factionB) return true;
                neighbor = GetTile(x + 1, z); if (neighbor != null && neighbor.ownerFactionId == factionB) return true;
                neighbor = GetTile(x, z - 1); if (neighbor != null && neighbor.ownerFactionId == factionB) return true;
                neighbor = GetTile(x, z + 1); if (neighbor != null && neighbor.ownerFactionId == factionB) return true;
            }
            return false;
        }

        public bool CanTransferBorderTile(string fromFactionId, string toFactionId, int x, int z)
        {
            if (string.IsNullOrEmpty(fromFactionId) || string.IsNullOrEmpty(toFactionId) ||
                fromFactionId == toFactionId || IsFactionEliminated(fromFactionId) ||
                IsFactionEliminated(toFactionId) || factionIds == null ||
                !factionIds.Contains(fromFactionId) || !factionIds.Contains(toFactionId)) return false;
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || !tile.isLand || tile.isCapital || tile.ownerFactionId != fromFactionId)
                return false;
            if (CountOwnedTiles(fromFactionId) <= 1 || CountOwnedTiles(toFactionId) < 1 ||
                CountOwnedCardinalNeighbors(x, z, toFactionId) == 0) return false;

            // Temporarily evaluate the proposed owner change, then restore the tile.
            // No garrison, loyalty, heirloom, or turn data is modified by this query.
            tile.ownerFactionId = toFactionId;
            bool connected = HasConnectedOwnership(fromFactionId) &&
                HasConnectedOwnership(toFactionId);
            tile.ownerFactionId = fromFactionId;
            return connected;
        }

        public bool TryTransferBorderTile(string fromFactionId, string toFactionId, int x, int z)
        {
            if (!CanTransferBorderTile(fromFactionId, toFactionId, x, z)) return false;
            PrototypeTerritoryTile tile = GetTile(x, z);
            tile.ownerFactionId = toFactionId;
            if (!string.IsNullOrEmpty(tile.familyHeirloomId)) tile.heirloomOwnerFactionId = toFactionId;
            if (!string.IsNullOrEmpty(tile.imperialHeirloomId)) tile.imperialHeirloomOwnerFactionId = toFactionId;
            tile.garrisonSpearmen = 0;
            tile.garrisonArchers = 0;
            tile.garrisonCavalry = 0;
            tile.garrisonRams = 0;
            tile.garrisonCatapults = 0;
            tile.loyalty = 100;
            return true;
        }

        public bool TryCaptureCapital(string fromFactionId, string toFactionId, int x, int z,
            out bool eliminated)
        {
            eliminated = false;
            if (string.IsNullOrEmpty(fromFactionId) || string.IsNullOrEmpty(toFactionId) ||
                fromFactionId == toFactionId || IsFactionEliminated(fromFactionId) ||
                IsFactionEliminated(toFactionId) || factionIds == null ||
                !factionIds.Contains(fromFactionId) || !factionIds.Contains(toFactionId) ||
                CountOwnedCardinalNeighbors(x, z, toFactionId) == 0) return false;

            PrototypeTerritoryTile capital = GetTile(x, z);
            if (capital == null || !capital.isLand || !capital.isCapital ||
                capital.ownerFactionId != fromFactionId) return false;

            int remainingTiles = CountOwnedTiles(fromFactionId) - 1;
            PrototypeTerritoryTile replacement = null;
            if (remainingTiles > 0)
            {
                int bestScore = int.MinValue;
                for (int i = 0; i < tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = tiles[i];
                    if (candidate == null || candidate.ownerFactionId != fromFactionId ||
                        candidate == capital) continue;
                    int settlementBonus = string.IsNullOrEmpty(candidate.settlementId) ? 0 : 10000;
                    int distancePenalty = PrototypeMathf.Abs(candidate.x - x) + PrototypeMathf.Abs(candidate.z - z);
                    int score = settlementBonus - distancePenalty;
                    if (score > bestScore) { bestScore = score; replacement = candidate; }
                }
                if (replacement == null) return false;
            }

            string oldSettlementId = capital.settlementId;
            string oldOwner = capital.ownerFactionId;
            bool oldCapital = capital.isCapital;
            string oldFamilyOwner = capital.heirloomOwnerFactionId;
            string oldImperialOwner = capital.imperialHeirloomOwnerFactionId;
            bool oldReplacementCapital = replacement != null && replacement.isCapital;
            string oldReplacementSettlement = replacement == null ? null : replacement.settlementId;

            capital.ownerFactionId = toFactionId;
            capital.isCapital = false;
            capital.settlementId = "CAPTURED_CAPITAL_" + fromFactionId + "_" + x + "_" + z;
            if (!string.IsNullOrEmpty(capital.familyHeirloomId)) capital.heirloomOwnerFactionId = toFactionId;
            if (!string.IsNullOrEmpty(capital.imperialHeirloomId)) capital.imperialHeirloomOwnerFactionId = toFactionId;
            if (replacement != null)
            {
                replacement.isCapital = true;
                if (string.IsNullOrEmpty(replacement.settlementId))
                    replacement.settlementId = "CAPITAL_" + fromFactionId;
            }

            if (!HasConnectedOwnership(toFactionId) ||
                (replacement != null && !HasConnectedOwnership(fromFactionId)))
            {
                capital.ownerFactionId = oldOwner;
                capital.isCapital = oldCapital;
                capital.settlementId = oldSettlementId;
                capital.heirloomOwnerFactionId = oldFamilyOwner;
                capital.imperialHeirloomOwnerFactionId = oldImperialOwner;
                if (replacement != null)
                {
                    replacement.isCapital = oldReplacementCapital;
                    replacement.settlementId = oldReplacementSettlement;
                }
                return false;
            }

            capital.claimedTurn = PrototypeMathf.Max(0, turn);
            capital.garrisonSpearmen = 0;
            capital.garrisonArchers = 0;
            capital.garrisonCavalry = 0;
            capital.garrisonRams = 0;
            capital.garrisonCatapults = 0;
            capital.loyalty = 100;
            if (replacement != null)
            {
                // A captured capital must leave the defeated realm with a fully
                // functional seat of government, even when the replacement was
                // previously only a hamlet or an ordinary claimed tile.
                if (string.IsNullOrEmpty(replacement.settlementId))
                    replacement.settlementId = "CAPITAL_" + fromFactionId;
                replacement.settlementTier = 4;
                replacement.settlementPopulation = PrototypeMathf.Max(replacement.settlementPopulation, PrototypeCampaignBalanceSettings.Current.capitalMinimumPopulation);
                replacement.settlementProsperity = PrototypeMathf.Max(replacement.settlementProsperity, PrototypeCampaignBalanceSettings.Current.successorCapitalMinimumProsperity);
                replacement.settlementDevelopmentLevel = PrototypeMathf.Max(replacement.settlementDevelopmentLevel, PrototypeCampaignBalanceSettings.Current.successorCapitalMinimumDevelopment);
                replacement.settlementSpecialization = -1;
                replacement.garrisonSpearmen = PrototypeMathf.Max(replacement.garrisonSpearmen, PrototypeCampaignBalanceSettings.Current.successorCapitalMinimumSpearmen);
                replacement.garrisonArchers = PrototypeMathf.Max(replacement.garrisonArchers, PrototypeCampaignBalanceSettings.Current.successorCapitalMinimumArchers);
                replacement.wallLevel = PrototypeMathf.Max(replacement.wallLevel, PrototypeCampaignBalanceSettings.Current.capitalMinimumWallLevel);
                replacement.buildingLevel = PrototypeMathf.Max(replacement.buildingLevel, PrototypeCampaignBalanceSettings.Current.capitalMinimumBuildingLevel);
                replacement.loyalty = 100;
            }
            if (replacement == null)
            {
                if (!MarkFactionEliminated(fromFactionId))
                    throw new InvalidOperationException(
                        "Capital capture left a faction with no holdings but could not commit its elimination marker.");
                eliminated = true;
            }
            return true;
        }

        public int CountOwnedTiles(string factionId)
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].ownerFactionId == factionId) count++;
            return count;
        }

        public bool TryEstablishSettlement(string factionId, int buildTurn,
            out PrototypeTerritoryTile established)
        {
            return TryEstablishSettlement(factionId, buildTurn, -1, out established);
        }

        public PrototypeTerritoryTile GetSettlementEstablishmentCandidate(string factionId,
            int preferredRegionIndex = -1, int buildTurn = 0)
        {
            if (preferredRegionIndex < -1 || preferredRegionIndex >= StrategicRegionCount ||
                string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) ||
                factionIds == null || !factionIds.Contains(factionId) ||
                tiles == null || tiles.Count != width * height) return null;

            int bestIndex = -1;
            int bestScore = int.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || tile.ownerFactionId != factionId ||
                    tile.isCapital || !string.IsNullOrEmpty(tile.settlementId) ||
                    (preferredRegionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != preferredRegionIndex))
                    continue;
                int neighbors = CountOwnedCardinalNeighbors(tile.x, tile.z, factionId);
                int terrainScore = tile.terrainClass == 0 ? PrototypeCampaignBalanceSettings.Current.aiSettlementSiteLowlandTerrainScore :
                    tile.terrainClass == 1 ? PrototypeCampaignBalanceSettings.Current.aiSettlementSiteForestTerrainScore :
                    tile.terrainClass == 2 ? PrototypeCampaignBalanceSettings.Current.aiSettlementSiteHighlandTerrainScore : PrototypeCampaignBalanceSettings.Current.aiSettlementSiteSnowTerrainScore;
                int score = neighbors * PrototypeCampaignBalanceSettings.Current.aiSettlementSiteNeighborWeight + terrainScore * PrototypeCampaignBalanceSettings.Current.aiSettlementSiteTerrainWeight +
                    StableTieBreak(tile.x, tile.z, factionId, buildTurn);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }
            return bestIndex < 0 ? null : tiles[bestIndex];
        }

        public bool TryEstablishSettlement(string factionId, int buildTurn,
            int preferredRegionIndex, out PrototypeTerritoryTile established)
        {
            established = null;
            if (preferredRegionIndex < -1 || preferredRegionIndex >= StrategicRegionCount ||
                string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) ||
                factionIds == null || !factionIds.Contains(factionId) ||
                tiles == null || tiles.Count != width * height) return false;

            established = GetSettlementEstablishmentCandidate(factionId,
                preferredRegionIndex, buildTurn);
            if (established == null) return false;
            established.settlementId = "SETTLEMENT_" + factionId + "_" +
                established.x + "_" + established.z;
            established.claimedTurn = PrototypeMathf.Max(0, buildTurn);
            established.garrisonSpearmen = PrototypeMathf.Max(established.garrisonSpearmen, PrototypeCampaignBalanceSettings.Current.settlementStartingSpearmen);
            established.garrisonArchers = PrototypeMathf.Max(established.garrisonArchers, PrototypeCampaignBalanceSettings.Current.settlementStartingArchers);
            established.wallLevel = PrototypeMathf.Max(established.wallLevel, PrototypeCampaignBalanceSettings.Current.newSettlementMinimumWallLevel);
            established.buildingLevel = PrototypeMathf.Max(established.buildingLevel, PrototypeCampaignBalanceSettings.Current.newSettlementMinimumBuildingLevel);
            established.loyalty = 100;
            established.settlementTier = PrototypeCampaignBalanceSettings.Current.startingSettlementTier;
            established.settlementPopulation = PrototypeCampaignBalanceSettings.Current.startingSettlementPopulation;
            established.settlementProsperity = PrototypeCampaignBalanceSettings.Current.startingSettlementProsperity;
            established.settlementSpecialization = -1;
            established.settlementDevelopmentLevel = PrototypeCampaignBalanceSettings.Current.startingSettlementDevelopment;
            SetUniformStartingFarm(established, 1);
            return true;
        }

        // Geographic settlement specialization is retired. Keep the legacy field
        // serialized for save compatibility, but all current settlements use -1.
        public int GetSettlementSpecializationPreview(PrototypeTerritoryTile site)
        {
            if (site == null || !site.isLand || string.IsNullOrEmpty(site.ownerFactionId) ||
                !string.IsNullOrEmpty(site.settlementId)) return -1;
            return -1;
        }

        private static void SetUniformStartingFarm(PrototypeTerritoryTile tile, int level)
        {
            if (tile == null) return;
            int value = PrototypeMathf.Clamp(level, 1, 5);
            tile.farmLevel = PrototypeMathf.Max(tile.farmLevel, value);
        }

        public int GetFactionSmithyLevel(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null) return 0;
            int highestLevel = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                highestLevel = Math.Max(highestLevel, tile.smithyLevel);
            }
            return highestLevel;
        }

        public bool HasFacilityLevel(string factionId, int facilityType, int minimumLevel = 1)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null || facilityType < 0 ||
                facilityType > 10 || minimumLevel < 1) return false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                if (GetFacilityLevel(tile, facilityType) >= minimumLevel) return true;
            }
            return false;
        }

        public bool HasQueuedFacilityConstruction(string factionId, int facilityType)
        {
            if (string.IsNullOrEmpty(factionId) || facilityType < 0 || facilityType > 10 || tiles == null)
                return false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId || tile.constructionQueue == null)
                    continue;
                for (int q = 0; q < tile.constructionQueue.Count; q++)
                {
                    PrototypeSettlementConstructionOrder order = tile.constructionQueue[q];
                    if (order != null && order.facilityType == facilityType) return true;
                }
            }
            return false;
        }

        public bool TryFindFacilityConstructionSite(string factionId, int facilityType,
            out PrototypeTerritoryTile selectedTile)
        {
            selectedTile = null;
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) ||
                facilityType < 0 || facilityType > 10 || tiles == null) return false;
            int bestScore = int.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                int queuedLevel = GetFacilityLevel(tile, facilityType);
                if (tile.constructionQueue != null)
                {
                    for (int q = 0; q < tile.constructionQueue.Count; q++)
                    {
                        PrototypeSettlementConstructionOrder order = tile.constructionQueue[q];
                        if (order != null && order.facilityType == facilityType)
                            queuedLevel = order.targetLevel;
                    }
                }
                if (queuedLevel >= 5 || (tile.constructionQueue != null && tile.constructionQueue.Count >= 32))
                    continue;
                // Facility sites are selected by settlement maturity and queue load only;
                // terrain no longer grants a preferred resource specialization.
                int maturityScore = PrototypeMathf.Clamp(tile.settlementTier, 0, 4) * PrototypeCampaignBalanceSettings.Current.settlementSiteMaturityTierWeight +
                    PrototypeMathf.Clamp(tile.settlementProsperity, 0, 100) +
                    PrototypeMathf.Clamp(tile.settlementDevelopmentLevel, 0, 5) * PrototypeCampaignBalanceSettings.Current.settlementSiteMaturityDevelopmentWeight +
                    PrototypeMathf.Min(PrototypeCampaignBalanceSettings.Current.settlementSitePopulationCap,
                        PrototypeMathf.Max(0, tile.settlementPopulation) / Math.Max(1, PrototypeCampaignBalanceSettings.Current.settlementSitePopulationDivisor));
                int queueLoadPenalty = tile.constructionQueue == null ? 0 :
                    PrototypeMathf.Min(60, tile.constructionQueue.Count * PrototypeCampaignBalanceSettings.Current.settlementSiteQueueOrderPenalty);
                int score = maturityScore - queuedLevel * PrototypeCampaignBalanceSettings.Current.settlementSiteQueuedLevelPenalty - queueLoadPenalty;
                if (score > bestScore) { bestScore = score; selectedTile = tile; }
            }
            return selectedTile != null;
        }

        public bool TryEnqueueFacilityConstruction(string factionId, int x, int z,
            int facilityType, int workHours, out string reason)
        {
            reason = string.Empty;
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) ||
                tile == null || tile.ownerFactionId != factionId ||
                string.IsNullOrEmpty(tile.settlementId))
            {
                reason = "Construction requires an owned settlement.";
                return false;
            }
            if (facilityType < 0 || facilityType > 10 || workHours <= 0)
            {
                reason = "Construction facility or work duration is invalid.";
                return false;
            }
            if (tile.constructionQueue == null)
                tile.constructionQueue = new List<PrototypeSettlementConstructionOrder>();
            if (tile.constructionQueue.Count >= 32)
            {
                reason = "Settlement construction queue is full.";
                return false;
            }
            int currentLevel = GetFacilityLevel(tile, facilityType);
            int effectiveCastleLevel = tile.lordCastleLevel;
            for (int i = 0; i < tile.constructionQueue.Count; i++)
            {
                PrototypeSettlementConstructionOrder queued = tile.constructionQueue[i];
                if (queued == null) continue;
                if (queued.facilityType == facilityType)
                    currentLevel = queued.targetLevel;
                if (queued.facilityType == 10)
                    effectiveCastleLevel = Math.Max(effectiveCastleLevel, queued.targetLevel);
            }
            if (currentLevel >= 5)
            {
                reason = "Facility is already at maximum level or fully queued.";
                return false;
            }
            int targetLevel = currentLevel + 1;
            // Economic facilities are the settlement's basic livelihood and do
            // not depend on the lord castle. Military and smithy buildings retain
            // the per-settlement castle progression gate; another settlement's
            // castle level must never unlock this site's next tier.
            int requiredLocalCastleLevel =
                PrototypeCampaignFacilityRules.GetRequiredLocalLordCastleLevel(
                    facilityType, targetLevel);
            if (PrototypeCampaignFacilityRules.RequiresLocalLordCastle(
                facilityType, targetLevel) &&
                effectiveCastleLevel < requiredLocalCastleLevel)
            {
                reason = "이 정착지의 영주성 레벨 " + requiredLocalCastleLevel +
                    "이 필요합니다. 해당 마을의 영주성을 먼저 발전시키세요.";
                return false;
            }
            int effectiveWorkHours = workHours == PrototypeCampaignFacilityRules.ConstructionWorkHours
                ? PrototypeCampaignFacilityRules.GetConstructionWorkHours(targetLevel) : workHours;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int castleSpeedBonus = Math.Min(
                Math.Max(0, balance.lordCastleConstructionSpeedMaximum),
                Math.Max(0, effectiveCastleLevel) *
                    Math.Max(0, balance.lordCastleConstructionSpeedPerLevel));
            effectiveWorkHours = Math.Max(1, (int)Math.Ceiling(effectiveWorkHours *
                (100 - castleSpeedBonus) / 100f));
            tile.constructionQueue.Add(new PrototypeSettlementConstructionOrder {
                facilityType=facilityType, targetLevel=targetLevel,
                remainingWorkHours=effectiveWorkHours
            });
            return true;
        }

        /// <summary>
        /// Consumes campaign work hours in queue order. Any time left after completing
        /// an order carries into the next order at the same settlement.
        /// </summary>
        public int AdvanceSettlementConstruction(int elapsedHours)
        {
            return AdvanceSettlementConstruction(elapsedHours, null);
        }

        public int AdvanceSettlementConstruction(int elapsedHours,
            List<PrototypeCompletedSettlementConstruction> completedOrders)
        {
            if (elapsedHours <= 0 || tiles == null) return 0;
            int completed = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || string.IsNullOrEmpty(tile.settlementId) ||
                    tile.constructionQueue == null || tile.constructionQueue.Count == 0) continue;

                int remainingHours = elapsedHours;
                while (remainingHours > 0 && tile.constructionQueue.Count > 0)
                {
                    PrototypeSettlementConstructionOrder order = tile.constructionQueue[0];
                    if (order == null || order.remainingWorkHours <= 0 ||
                        order.facilityType < 0 || order.facilityType > 10 ||
                        order.targetLevel != GetFacilityLevel(tile, order.facilityType) + 1)
                        break;

                    int hoursApplied = PrototypeMathf.Min(remainingHours, order.remainingWorkHours);
                    order.remainingWorkHours -= hoursApplied;
                    remainingHours -= hoursApplied;
                    if (order.remainingWorkHours > 0) break;

                    if (completedOrders != null)
                        completedOrders.Add(new PrototypeCompletedSettlementConstruction {
                            factionId=tile.ownerFactionId,
                            settlementId=tile.settlementId,
                            facilityType=order.facilityType,
                            completedLevel=order.targetLevel
                        });
                    SetFacilityLevel(tile, order.facilityType, order.targetLevel);
                    tile.settlementDevelopmentLevel = PrototypeMathf.Clamp(
                        tile.settlementDevelopmentLevel + 1, 1, 5);
                    tile.settlementProsperity = PrototypeMathf.Clamp(tile.settlementProsperity + 1, 0, 100);
                    tile.constructionQueue.RemoveAt(0);
                    completed++;
                }
            }
            return completed;
        }

        // preferredFacility: 0 farm, 1 lumberyard, 2 quarry, 3 mine, 4 market, 5 pasture.
        public bool TryUpgradeSpecialistFacility(string factionId, int preferredFacility,
            out PrototypeTerritoryTile upgraded)
        {
            upgraded = null;
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) ||
                preferredFacility < 0 || preferredFacility > 5 || tiles == null) return false;
            int bestScore = int.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId)) continue;
                int level = GetFacilityLevel(tile, preferredFacility);
                if (level >= 5) continue;
                int score = tile.settlementTier * PrototypeCampaignBalanceSettings.Current.aiFacilitySiteTierWeight + tile.settlementProsperity * PrototypeCampaignBalanceSettings.Current.aiFacilitySiteProsperityWeight - level * PrototypeCampaignBalanceSettings.Current.aiFacilitySiteLevelPenalty;
                if (score > bestScore) { bestScore = score; upgraded = tile; }
            }
            if (upgraded == null) return false;
            SetFacilityLevel(upgraded, preferredFacility, GetFacilityLevel(upgraded, preferredFacility) + 1);
            upgraded.settlementDevelopmentLevel = PrototypeMathf.Clamp(upgraded.settlementDevelopmentLevel + 1, 1, 5);
            upgraded.settlementProsperity = PrototypeMathf.Clamp(upgraded.settlementProsperity + 1, 0, 100);
            return true;
        }

        // AI defense investment is funded by the nation's treasury and modifies the same
        // persistent fortification levels used by campaign combat and settlement visuals.
        public bool TryUpgradeSettlementDefense(string factionId, bool upgradeWalls,
            int availableWood, int availableStone, int availableIron, int availableGold,
            out PrototypeTerritoryTile upgraded, out int woodCost, out int stoneCost,
            out int ironCost, out int goldCost)
        {
            upgraded = null;
            woodCost = stoneCost = ironCost = goldCost = 0;
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) || tiles == null) return false;
            int bestScore = int.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId)) continue;
                int level = upgradeWalls ? tile.wallLevel : tile.buildingLevel;
                if (level >= 10) continue;
                int exposedEdges = CountHostileAdjacentEdges(tile, factionId);
                if (exposedEdges <= 0) continue;
                PrototypeResourceBundle candidateCost;
                if (!PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                    upgradeWalls, level, out candidateCost) ||
                    availableWood < candidateCost.wood || availableStone < candidateCost.stone ||
                    availableIron < candidateCost.iron || availableGold < candidateCost.gold) continue;
                int score = GetSettlementStrategicDefensePriority(tile, factionId, level) +
                    tile.settlementTier * PrototypeCampaignBalanceSettings.Current.aiDefenseSiteTierWeight +
                    tile.settlementProsperity / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiDefenseSiteProsperityDivisor) -
                    level * PrototypeCampaignBalanceSettings.Current.aiDefenseSiteLevelPenalty;
                if (score > bestScore) { bestScore = score; upgraded = tile; }
            }
            if (upgraded == null) return false;
            int current = upgradeWalls ? upgraded.wallLevel : upgraded.buildingLevel;
            PrototypeResourceBundle cost;
            if (!PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(upgradeWalls, current, out cost))
            {
                upgraded = null;
                return false;
            }
            woodCost = cost.wood;
            stoneCost = cost.stone;
            ironCost = cost.iron;
            goldCost = cost.gold;
            if (availableWood < woodCost || availableStone < stoneCost ||
                availableIron < ironCost || availableGold < goldCost)
            {
                upgraded = null;
                return false;
            }
            if (upgradeWalls) upgraded.wallLevel = current + 1;
            else upgraded.buildingLevel = current + 1;
            return true;
        }

        // Returns true only when a genuinely exposed, under-fortified settlement can
        // receive at least one canonical defense tier without borrowing from future income.
        public bool HasAffordableUnderdefendedFrontierSettlement(string factionId,
            int availableWood, int availableStone, int availableIron, int availableGold)
        {
            return HasAffordableUnderdefendedFrontierSettlement(factionId, availableWood,
                availableStone, availableIron, availableGold, true) ||
                HasAffordableUnderdefendedFrontierSettlement(factionId, availableWood,
                    availableStone, availableIron, availableGold, false);
        }

        public bool HasAffordableUnderdefendedFrontierSettlement(string factionId,
            int availableWood, int availableStone, int availableIron, int availableGold,
            bool upgradeWalls)
        {
            return HasAffordableUnderdefendedFrontierSettlement(factionId, availableWood,
                availableStone, availableIron, availableGold, upgradeWalls, 0, 0, 0, 0);
        }

        public bool HasAffordableUnderdefendedFrontierSettlement(string factionId,
            int availableWood, int availableStone, int availableIron, int availableGold,
            bool upgradeWalls, int reserveWood, int reserveStone, int reserveIron, int reserveGold)
        {
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) || tiles == null)
                return false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId) ||
                    CountHostileAdjacentEdges(tile, factionId) <= 0) continue;
                int level = upgradeWalls ? tile.wallLevel : tile.buildingLevel;
                if (level >= 2 || level >= 10) continue;
                PrototypeResourceBundle cost;
                if (!PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                    upgradeWalls, level, out cost)) continue;
                if ((long)availableWood - cost.wood >= Math.Max(0, reserveWood) &&
                    (long)availableStone - cost.stone >= Math.Max(0, reserveStone) &&
                    (long)availableIron - cost.iron >= Math.Max(0, reserveIron) &&
                    (long)availableGold - cost.gold >= Math.Max(0, reserveGold)) return true;
            }
            return false;
        }

        private static int ClampLongToInt(long value)
        {
            if (value > int.MaxValue) return int.MaxValue;
            if (value < int.MinValue) return int.MinValue;
            return (int)value;
        }

        public int GetSettlementGarrisonUpkeep(PrototypeTerritoryTile tile)
        {
            if (tile == null) return 0;
            long upkeep=(long)Math.Max(0,tile.garrisonSpearmen)*Math.Max(0,PrototypeCampaignBalanceSettings.Current.garrisonSpearmenHourlyFoodUpkeep)+
                (long)Math.Max(0,tile.garrisonArchers)*Math.Max(0,PrototypeCampaignBalanceSettings.Current.garrisonArchersHourlyFoodUpkeep)+
                (long)Math.Max(0,tile.garrisonCavalry)*Math.Max(0,PrototypeCampaignBalanceSettings.Current.aiCavalryFoodUpkeep)+
                (long)Math.Max(0,tile.garrisonRams)*Math.Max(0,PrototypeCampaignBalanceSettings.Current.aiRamFoodUpkeep)+
                (long)Math.Max(0,tile.garrisonCatapults)*Math.Max(0,PrototypeCampaignBalanceSettings.Current.aiCatapultFoodUpkeep);
            return ClampLongToInt(upkeep);
        }

        public int GetFactionGarrisonUpkeep(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null) return 0;
            long upkeep = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                upkeep += (long)Math.Max(0, tile.garrisonSpearmen) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonSpearmenHourlyFoodUpkeep) +
                    (long)Math.Max(0, tile.garrisonArchers) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonArchersHourlyFoodUpkeep) +
                    (long)Math.Max(0, tile.garrisonCavalry) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryFoodUpkeep) +
                    (long)Math.Max(0, tile.garrisonRams) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamFoodUpkeep) +
                    (long)Math.Max(0, tile.garrisonCatapults) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultFoodUpkeep);
            }
            return ClampLongToInt(upkeep);
        }

        public int GetSettlementGarrisonCount(string factionId, int x, int z)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId)) return 0;
            return ClampLongToInt((long)Math.Max(0, tile.garrisonSpearmen) + Math.Max(0, tile.garrisonArchers) + Math.Max(0, tile.garrisonCavalry) + Math.Max(0, tile.garrisonRams) + Math.Max(0, tile.garrisonCatapults));
        }

        /// <summary>
        /// Garrison capacity grows with population, prosperity, settlement development,
        /// and military works. Hard caps keep small villages from becoming fortress cities.
        /// </summary>
        public int GetSettlementGarrisonCapacity(PrototypeTerritoryTile tile)
        {
            if (tile == null || string.IsNullOrEmpty(tile.settlementId)) return 0;
            int tier = PrototypeMathf.Clamp(tile.settlementTier, 1, 4);
            int baseCapacity = Math.Max(0, tier == 1 ? PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier1Base : tier == 2 ? PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier2Base : tier == 3 ? PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier3Base : PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier4Base);
            int populationBonus = PrototypeMathf.Clamp(tile.settlementPopulation / Math.Max(1, PrototypeCampaignBalanceSettings.Current.garrisonCapacityPopulationDivisor), 0, tier == 4 ? Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonCapacityCapitalPopulationBonusCap) : Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonCapacityPopulationBonusCap));
            int prosperityBonus = PrototypeMathf.Clamp(tile.settlementProsperity / Math.Max(1, PrototypeCampaignBalanceSettings.Current.garrisonCapacityProsperityDivisor), 0, Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonCapacityProsperityBonusCap));
            int developmentBonus = PrototypeMathf.Clamp(tile.settlementDevelopmentLevel, 0, 5) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonCapacityDevelopmentBonusPerLevel);
            int militaryWorksBonus = PrototypeMathf.Clamp(tile.buildingLevel, 0, Math.Max(0, PrototypeCampaignBalanceSettings.Current.garrisonCapacityMilitaryWorksBonusCap));
            int hardCap = Math.Max(0, tier == 1 ? PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier1HardCap : tier == 2 ? PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier2HardCap : tier == 3 ? PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier3HardCap : PrototypeCampaignBalanceSettings.Current.garrisonCapacityTier4HardCap);
            return PrototypeMathf.Min(hardCap, baseCapacity + populationBonus + prosperityBonus +
                developmentBonus + militaryWorksBonus);
        }

        public PrototypeForce GetFactionGarrisonForceSnapshot(string factionId)
        {
            var force = new PrototypeForce();
            if (string.IsNullOrEmpty(factionId) || tiles == null) return force;
            long spearmen = 0;
            long archers = 0, cavalry = 0, rams = 0, catapults = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                spearmen += Math.Max(0, tile.garrisonSpearmen);
                archers += Math.Max(0, tile.garrisonArchers);
                cavalry += Math.Max(0, tile.garrisonCavalry);
                rams += Math.Max(0, tile.garrisonRams);
                catapults += Math.Max(0, tile.garrisonCatapults);
            }
            force.spearman = ClampLongToInt(spearmen);
            force.archer = ClampLongToInt(archers);
            force.cavalry = ClampLongToInt(cavalry);
            force.ram = ClampLongToInt(rams);
            force.catapult = ClampLongToInt(catapults);
            return force;
        }

        public PrototypeForce GetSettlementGarrisonForceSnapshot(string factionId, int x, int z)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId))
                return new PrototypeForce();
            return new PrototypeForce {
                spearman = Math.Max(0, tile.garrisonSpearmen),
                archer = Math.Max(0, tile.garrisonArchers),
                cavalry = Math.Max(0, tile.garrisonCavalry),
                ram = Math.Max(0, tile.garrisonRams),
                catapult = Math.Max(0, tile.garrisonCatapults)
            };
        }

        /// <summary>
        /// Canonical village recruitment: the source settlement owns the resulting
        /// force and must contain the facility required by the unit type.
        /// Treasury and garrison are committed together only after all checks pass.
        /// </summary>
        public bool TryRecruitSettlementUnit(string factionId, int x, int z,
            string unitType, PrototypeResourceBundle treasury, out int recruited,
            out string reason)
        {
            recruited = 0;
            reason = string.Empty;
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId ||
                string.IsNullOrEmpty(tile.settlementId) || treasury == null)
            {
                reason = "Recruitment requires an owned settlement and a valid treasury.";
                return false;
            }

            int requiredFacility = PrototypeRecruitmentRules.GetRequiredBuilding(unitType);
            if (requiredFacility < 0 || GetFacilityLevel(tile, requiredFacility) < 1)
            {
                reason = "This settlement has not completed the required recruitment building.";
                return false;
            }

            PrototypeResourceBundle nextTreasury = new PrototypeResourceBundle {
                wood=treasury.wood, stone=treasury.stone, iron=treasury.iron,
                food=treasury.food, gold=treasury.gold
            };
            var recruitedForce = new PrototypeForce();
            if (!PrototypeRecruitmentRules.TryRecruit(nextTreasury, recruitedForce, unitType, out reason))
                return false;

            long currentCount = (long)Math.Max(0, tile.garrisonSpearmen) +
                Math.Max(0, tile.garrisonArchers) + Math.Max(0, tile.garrisonCavalry) +
                Math.Max(0, tile.garrisonRams) + Math.Max(0, tile.garrisonCatapults);
            if (currentCount + recruitedForce.Total > GetSettlementGarrisonCapacity(tile))
            {
                reason = "The settlement garrison has insufficient capacity.";
                return false;
            }

            tile.garrisonSpearmen += recruitedForce.spearman;
            tile.garrisonArchers += recruitedForce.archer;
            tile.garrisonCavalry += recruitedForce.cavalry;
            tile.garrisonRams += recruitedForce.ram;
            tile.garrisonCatapults += recruitedForce.catapult;
            treasury.wood = nextTreasury.wood;
            treasury.stone = nextTreasury.stone;
            treasury.iron = nextTreasury.iron;
            treasury.food = nextTreasury.food;
            treasury.gold = nextTreasury.gold;
            recruited = recruitedForce.Total;
            return true;
        }

        public int GetFactionGarrisonMilitaryStrength(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null) return 0;
            double strength = 0d;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                strength += Math.Max(0, tile.garrisonSpearmen);
                strength += Math.Max(0, tile.garrisonArchers) * Math.Max(0f, PrototypeCampaignBalanceSettings.Current.garrisonArcherMilitaryStrengthWeight);
                strength += Math.Max(0, tile.garrisonCavalry) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryStrengthWeight);
                strength += Math.Max(0, tile.garrisonRams) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamStrengthWeight);
                strength += Math.Max(0, tile.garrisonCatapults) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultStrengthWeight);
            }
            return ClampLongToInt((long)Math.Round(Math.Min(int.MaxValue, strength)));
        }

        public int GetFactionFortificationRating(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null) return 0;
            long rating = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId)) continue;
                rating += (long)Math.Max(0, tile.wallLevel) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.fortificationWallRatingPerLevel) + (long)Math.Max(0, tile.buildingLevel) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.fortificationBuildingRatingPerLevel);
            }
            return ClampLongToInt(rating);
        }

        public bool TryRecruitSettlementGarrison(string factionId, int x, int z, bool archers,
            int availableFood, int availableIron, int availableGold,
            out int recruited, out int foodCost, out int ironCost, out int goldCost)
        {
            recruited = foodCost = ironCost = goldCost = 0;
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId ||
                string.IsNullOrEmpty(tile.settlementId) || tile.barracksLevel < 1) return false;
            long total = (long)Math.Max(0, tile.garrisonSpearmen) + Math.Max(0, tile.garrisonArchers) + Math.Max(0, tile.garrisonCavalry) + Math.Max(0, tile.garrisonRams) + Math.Max(0, tile.garrisonCatapults);
            int capacity = GetSettlementGarrisonCapacity(tile);
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int company = Math.Max(1, archers ? balance.garrisonArchersAmount : balance.garrisonSpearmenAmount);
            if (total + company > capacity) return false;
            foodCost = Math.Max(0, archers ? balance.garrisonArchersFood : balance.garrisonSpearmenFood);
            ironCost = Math.Max(0, archers ? balance.garrisonArchersIron : balance.garrisonSpearmenIron);
            goldCost = Math.Max(0, archers ? balance.garrisonArchersGold : balance.garrisonSpearmenGold);
            if (availableFood < foodCost || availableIron < ironCost || availableGold < goldCost) return false;
            if (archers) tile.garrisonArchers += company;
            else tile.garrisonSpearmen += company;
            recruited = company;
            return true;
        }

        public bool TryRecruitFactionGarrison(string factionId, bool archers,
            int availableFood, int availableIron, int availableGold,
            out PrototypeTerritoryTile recruitedAt, out int recruited,
            out int foodCost, out int ironCost, out int goldCost)
        {
            recruitedAt = null;
            recruited = foodCost = ironCost = goldCost = 0;
            if (string.IsNullOrEmpty(factionId) || tiles == null || IsFactionEliminated(factionId)) return false;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int company = Math.Max(1, archers ? balance.garrisonArchersAmount : balance.garrisonSpearmenAmount);
            long bestPriority = long.MinValue;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId)) continue;
                int capacity = GetSettlementGarrisonCapacity(tile);
                long total = (long)Math.Max(0, tile.garrisonSpearmen) + Math.Max(0, tile.garrisonArchers) +
                    Math.Max(0, tile.garrisonCavalry) + Math.Max(0, tile.garrisonRams) + Math.Max(0, tile.garrisonCatapults);
                if (total + company > capacity) continue;
                long priority = (long)GetSettlementStrategicDefensePriority(tile, factionId,
                    PrototypeMathf.Min(tile.wallLevel, tile.buildingLevel)) - total * PrototypeCampaignBalanceSettings.Current.aiGarrisonPlacementUnitPenalty + PrototypeMathf.Clamp(tile.settlementTier, 1, 4) * PrototypeCampaignBalanceSettings.Current.aiGarrisonPlacementTierBonusWeight;
                if (priority <= bestPriority) continue;
                recruitedAt = tile;
                bestPriority = priority;
            }
            if (recruitedAt == null) return false;
            foodCost = Math.Max(0, archers ? balance.garrisonArchersFood : balance.garrisonSpearmenFood);
            ironCost = Math.Max(0, archers ? balance.garrisonArchersIron : balance.garrisonSpearmenIron);
            goldCost = Math.Max(0, archers ? balance.garrisonArchersGold : balance.garrisonSpearmenGold);
            if (availableFood < foodCost || availableIron < ironCost || availableGold < goldCost)
            {
                recruitedAt = null;
                return false;
            }
            if (archers) recruitedAt.garrisonArchers += company;
            else recruitedAt.garrisonSpearmen += company;
            recruited = company;
            return true;
        }

        // Shared strategic weighting keeps garrison placement and permanent fortification
        // focused on the same capitals, exposed borders, and narrow defensive approaches.
        private int GetSettlementStrategicDefensePriority(PrototypeTerritoryTile tile, string factionId, int currentLevel)
        {
            if (tile == null) return int.MinValue;
            int hostileEdges = CountHostileAdjacentEdges(tile, factionId);
            int friendlyEdges = CountFriendlyAdjacentEdges(tile, factionId);
            int hostileFactions = CountHostileAdjacentFactions(tile, factionId);
            int fortificationGap = PrototypeMathf.Max(0, 10 - currentLevel);
            int score = hostileEdges * PrototypeCampaignBalanceSettings.Current.aiDefensePriorityHostileEdgeWeight +
                hostileFactions * PrototypeCampaignBalanceSettings.Current.aiDefensePriorityHostileFactionWeight +
                (tile.isCapital ? PrototypeCampaignBalanceSettings.Current.aiDefensePriorityCapitalBase + fortificationGap * PrototypeCampaignBalanceSettings.Current.aiDefensePriorityCapitalGapWeight : 0) +
                (hostileEdges >= 2 && friendlyEdges <= 1 ? PrototypeCampaignBalanceSettings.Current.aiDefensePriorityChokeBonus : 0) +
                PrototypeMathf.Clamp(tile.settlementTier, 1, 4) * PrototypeCampaignBalanceSettings.Current.aiDefensePrioritySettlementTierWeight;
            return score;
        }

        private int CountFriendlyAdjacentEdges(PrototypeTerritoryTile tile, string factionId)
        {
            if (tile == null) return 0;
            int count = 0;
            PrototypeTerritoryTile neighbor = GetTile(tile.x - 1, tile.z);
            if (neighbor != null && neighbor.isLand && neighbor.ownerFactionId == factionId) count++;
            neighbor = GetTile(tile.x + 1, tile.z);
            if (neighbor != null && neighbor.isLand && neighbor.ownerFactionId == factionId) count++;
            neighbor = GetTile(tile.x, tile.z - 1);
            if (neighbor != null && neighbor.isLand && neighbor.ownerFactionId == factionId) count++;
            neighbor = GetTile(tile.x, tile.z + 1);
            if (neighbor != null && neighbor.isLand && neighbor.ownerFactionId == factionId) count++;
            return count;
        }

        private int CountHostileAdjacentFactions(PrototypeTerritoryTile tile, string factionId)
        {
            if (tile == null) return 0;
            var adjacent = new HashSet<string>();
            PrototypeTerritoryTile neighbor = GetTile(tile.x - 1, tile.z);
            if (IsForeignHolding(neighbor, factionId)) adjacent.Add(neighbor.ownerFactionId);
            neighbor = GetTile(tile.x + 1, tile.z);
            if (IsForeignHolding(neighbor, factionId)) adjacent.Add(neighbor.ownerFactionId);
            neighbor = GetTile(tile.x, tile.z - 1);
            if (IsForeignHolding(neighbor, factionId)) adjacent.Add(neighbor.ownerFactionId);
            neighbor = GetTile(tile.x, tile.z + 1);
            if (IsForeignHolding(neighbor, factionId)) adjacent.Add(neighbor.ownerFactionId);
            return adjacent.Count;
        }

        private int CountHostileAdjacentEdges(PrototypeTerritoryTile tile, string factionId)
        {
            if (tile == null) return 0;
            int count = 0;
            PrototypeTerritoryTile neighbor = GetTile(tile.x - 1, tile.z);
            if (IsForeignHolding(neighbor, factionId)) count++;
            neighbor = GetTile(tile.x + 1, tile.z);
            if (IsForeignHolding(neighbor, factionId)) count++;
            neighbor = GetTile(tile.x, tile.z - 1);
            if (IsForeignHolding(neighbor, factionId)) count++;
            neighbor = GetTile(tile.x, tile.z + 1);
            if (IsForeignHolding(neighbor, factionId)) count++;
            return count;
        }

        private static bool IsForeignHolding(PrototypeTerritoryTile tile, string factionId)
        {
            return tile != null && !string.IsNullOrEmpty(tile.ownerFactionId) &&
                tile.ownerFactionId != factionId;
        }

        public bool TryUpgradeSettlementFacility(string factionId, int x, int z, int facility)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId || string.IsNullOrEmpty(tile.settlementId) ||
                facility < 0 || facility > 10) return false;
            int level = GetFacilityLevel(tile, facility);
            if (level >= 5) return false;
            SetFacilityLevel(tile, facility, level + 1);
            tile.settlementDevelopmentLevel = PrototypeMathf.Clamp(tile.settlementDevelopmentLevel + 1, 1, 5);
            tile.settlementProsperity = PrototypeMathf.Clamp(tile.settlementProsperity + 1, 0, 100);
            return true;
        }

        private static int GetFacilityLevel(PrototypeTerritoryTile tile, int facility)
        {
            switch (facility)
            {
                case 0: return tile.farmLevel;
                case 1: return tile.lumberyardLevel;
                case 2: return tile.quarryLevel;
                case 3: return tile.mineLevel;
                case 4: return tile.marketLevel;
                case 5: return tile.pastureLevel;
                case 6: return tile.barracksLevel;
                case 7: return tile.cavalryStableLevel;
                case 8: return tile.workshopLevel;
                case 9: return tile.smithyLevel;
                default: return tile.lordCastleLevel;
            }
        }

        private static void SetFacilityLevel(PrototypeTerritoryTile tile, int facility, int level)
        {
            int value = PrototypeMathf.Clamp(level, 0, 5);
            switch (facility)
            {
                case 0: tile.farmLevel = value; break;
                case 1: tile.lumberyardLevel = value; break;
                case 2: tile.quarryLevel = value; break;
                case 3: tile.mineLevel = value; break;
                case 4: tile.marketLevel = value; break;
                case 5: tile.pastureLevel = value; break;
                case 6: tile.barracksLevel = value; break;
                case 7: tile.cavalryStableLevel = value; break;
                case 8: tile.workshopLevel = value; break;
                case 9: tile.smithyLevel = value; break;
                default: tile.lordCastleLevel = value; break;
            }
        }

        public PrototypeResourceBundle GetHourlyProduction(string factionId)
        {
            return GetHourlyProduction(factionId, -1);
        }

        public PrototypeResourceBundle GetRegionHourlyProduction(string factionId, int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount) return new PrototypeResourceBundle();
            return GetHourlyProduction(factionId, regionIndex);
        }

        public static int GetSettlementStorageCapacity(PrototypeTerritoryTile tile, bool granary)
        {
            if (tile == null) return 0;
            int level = granary ? tile.farmLevel : tile.lumberyardLevel + tile.quarryLevel + tile.mineLevel;
            // The capital's canonical starting kit must fit before its first
            // production tick. A tiny empty-village baseline used to clamp the
            // starting treasury down before AI/player decisions could spend it.
            long capacity = 5000L + Math.Max(0, level) * 1000L +
                Math.Max(0, tile.settlementTier - 1) * 800L;
            return capacity > int.MaxValue ? int.MaxValue : (int)capacity;
        }

        public PrototypeResourceBundle GetSettlementResourceStock(string factionId, int x, int z)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (!IsValidOwnedSettlement(tile, factionId)) return new PrototypeResourceBundle();
            return new PrototypeResourceBundle {
                wood=tile.resourceWood, stone=tile.resourceStone, iron=tile.resourceIron,
                food=tile.resourceFood
            };
        }

        public bool TrySpendSettlementResources(string factionId, int x, int z,
            PrototypeResourceBundle cost, out string reason)
        {
            reason = string.Empty;
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (!IsValidOwnedSettlement(tile, factionId) || cost == null ||
                cost.wood < 0 || cost.stone < 0 || cost.iron < 0 || cost.food < 0 ||
                tile.resourceWood < cost.wood || tile.resourceStone < cost.stone ||
                tile.resourceIron < cost.iron || tile.resourceFood < cost.food)
            {
                reason = "선택한 마을 창고에 자원이 부족합니다.";
                return false;
            }
            tile.resourceWood -= cost.wood;
            tile.resourceStone -= cost.stone;
            tile.resourceIron -= cost.iron;
            tile.resourceFood -= cost.food;
            return true;
        }

        public void InitializeSettlementInventories(string factionId, PrototypeResourceBundle legacyTreasury)
        {
            if (string.IsNullOrEmpty(factionId) || legacyTreasury == null || tiles == null) return;
            PrototypeTerritoryTile capital = null;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId)) continue;
                if (capital == null || tile.isCapital) capital = tile;
                tile.resourceWood = Math.Max(0, tile.resourceWood);
                tile.resourceStone = Math.Max(0, tile.resourceStone);
                tile.resourceIron = Math.Max(0, tile.resourceIron);
                tile.resourceFood = Math.Max(0, tile.resourceFood);
            }
            if (capital == null) return;
            bool hasAnyInventory = false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId)) continue;
                if (tile.resourceWood + (long)tile.resourceStone + tile.resourceIron + tile.resourceFood > 0)
                { hasAnyInventory = true; break; }
            }
            if (!hasAnyInventory)
            {
                capital.resourceWood = Math.Max(0, legacyTreasury.wood);
                capital.resourceStone = Math.Max(0, legacyTreasury.stone);
                capital.resourceIron = Math.Max(0, legacyTreasury.iron);
                capital.resourceFood = Math.Max(0, legacyTreasury.food);
            }
        }

        public PrototypeTerritoryTile GetFactionCapitalSettlement(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null) return null;
            for (int i=0;i<tiles.Count;i++)
            {
                PrototypeTerritoryTile tile=tiles[i];
                if (IsValidOwnedSettlement(tile,factionId) && tile.isCapital) return tile;
            }
            for (int i=0;i<tiles.Count;i++)
            {
                PrototypeTerritoryTile tile=tiles[i];
                if (IsValidOwnedSettlement(tile,factionId)) return tile;
            }
            return null;
        }

        public PrototypeResourceBundle GetFactionLocalResourceTotal(string factionId)
        {
            var total = new PrototypeResourceBundle();
            if (string.IsNullOrEmpty(factionId) || tiles == null) return total;
            long wood=0, stone=0, iron=0, food=0;
            for (int i=0;i<tiles.Count;i++)
            {
                PrototypeTerritoryTile tile=tiles[i];
                if (!IsValidOwnedSettlement(tile,factionId)) continue;
                wood += Math.Max(0,tile.resourceWood); stone += Math.Max(0,tile.resourceStone);
                iron += Math.Max(0,tile.resourceIron); food += Math.Max(0,tile.resourceFood);
            }
            total.wood=wood>int.MaxValue?int.MaxValue:(int)wood;
            total.stone=stone>int.MaxValue?int.MaxValue:(int)stone;
            total.iron=iron>int.MaxValue?int.MaxValue:(int)iron;
            total.food=food>int.MaxValue?int.MaxValue:(int)food;
            return total;
        }

        public PrototypeResourceBundle SetFactionLocalResourceTotal(string factionId,
            PrototypeResourceBundle requested)
        {
            if (requested == null || string.IsNullOrEmpty(factionId) || tiles == null)
                return GetFactionLocalResourceTotal(factionId);
            int[] targets = { Math.Max(0, requested.wood), Math.Max(0, requested.stone),
                Math.Max(0, requested.iron), Math.Max(0, requested.food) };
            for (int resource=0;resource<4;resource++)
            {
                long current=0;
                for(int i=0;i<tiles.Count;i++)
                {
                    PrototypeTerritoryTile tile=tiles[i];
                    if(!IsValidOwnedSettlement(tile,factionId)) continue;
                    current += resource==0?tile.resourceWood:resource==1?tile.resourceStone:
                        resource==2?tile.resourceIron:tile.resourceFood;
                }
                long difference=(long)targets[resource]-current;
                // Preserve village-level balances when reducing a pooled AI budget;
                // only draw from stores that actually contain the requested resource.
                if(difference<0)
                {
                    for(int i=tiles.Count-1;i>=0 && difference<0;i--)
                    {
                        PrototypeTerritoryTile tile=tiles[i];
                        if(!IsValidOwnedSettlement(tile,factionId)) continue;
                        int stock=resource==0?tile.resourceWood:resource==1?tile.resourceStone:
                            resource==2?tile.resourceIron:tile.resourceFood;
                        int take=(int)Math.Min(stock,-difference);
                        if(resource==0)tile.resourceWood-=take;
                        else if(resource==1)tile.resourceStone-=take;
                        else if(resource==2)tile.resourceIron-=take;
                        else tile.resourceFood-=take;
                        difference+=take;
                    }
                }
                else if(difference>0)
                {
                    for(int i=0;i<tiles.Count && difference>0;i++)
                    {
                        PrototypeTerritoryTile tile=tiles[i];
                        if(!IsValidOwnedSettlement(tile,factionId)) continue;
                        int capacity=GetSettlementStorageCapacity(tile,resource==3);
                        int stock=resource==0?tile.resourceWood:resource==1?tile.resourceStone:
                            resource==2?tile.resourceIron:tile.resourceFood;
                        int add=(int)Math.Min(Math.Max(0,capacity-stock),difference);
                        if(resource==0)tile.resourceWood+=add;
                        else if(resource==1)tile.resourceStone+=add;
                        else if(resource==2)tile.resourceIron+=add;
                        else tile.resourceFood+=add;
                        difference-=add;
                    }
                }
            }
            return GetFactionLocalResourceTotal(factionId);
        }

        // Called once per campaign hour for every faction, using the same production,
        // storage and garrison-upkeep rules for player and AI settlements.
        public void AdvanceSettlementEconomyHour()
        {
            if(factionIds==null) return;
            for(int i=0;i<factionIds.Count;i++) AdvanceSettlementEconomyHour(factionIds[i]);
        }

        public void AdvanceSettlementEconomyHour(string factionId)
        {
            if (tiles == null || string.IsNullOrEmpty(factionId)) return;
            for(int i=0;i<tiles.Count;i++)
            {
                PrototypeTerritoryTile tile=tiles[i];
                if(tile==null || tile.ownerFactionId!=factionId ||
                    !IsValidOwnedSettlement(tile,factionId)) continue;
                PrototypeResourceBundle production=GetSettlementHourlyProduction(
                    factionId,tile.x,tile.z);
                int resourceCap=GetSettlementStorageCapacity(tile,false);
                int foodCap=GetSettlementStorageCapacity(tile,true);
                tile.fractionalWood+=production.wood; tile.fractionalStone+=production.stone;
                tile.fractionalIron+=production.iron; tile.fractionalFood+=production.food;
                int woodGain=(int)Math.Min(int.MaxValue,Math.Floor(tile.fractionalWood));
                int stoneGain=(int)Math.Min(int.MaxValue,Math.Floor(tile.fractionalStone));
                int ironGain=(int)Math.Min(int.MaxValue,Math.Floor(tile.fractionalIron));
                int foodGain=(int)Math.Min(int.MaxValue,Math.Floor(tile.fractionalFood));
                tile.fractionalWood-=woodGain; tile.fractionalStone-=stoneGain;
                tile.fractionalIron-=ironGain; tile.fractionalFood-=foodGain;
                tile.resourceWood=(int)Math.Min(resourceCap,(long)tile.resourceWood+woodGain);
                tile.resourceStone=(int)Math.Min(resourceCap,(long)tile.resourceStone+stoneGain);
                tile.resourceIron=(int)Math.Min(resourceCap,(long)tile.resourceIron+ironGain);
                tile.resourceFood=(int)Math.Min(foodCap,(long)tile.resourceFood+foodGain);
                int upkeep=GetSettlementGarrisonUpkeep(tile);
                tile.resourceFood=(int)Math.Max(0L,(long)tile.resourceFood-upkeep);
            }
            AdvanceMarketTransportOrders(factionId);
        }

        public bool TryDispatchMarketTransport(string factionId, int originX, int originZ,
            int destinationX, int destinationZ, PrototypeResourceBundle cargo, out string reason)
        {
            reason=string.Empty;
            PrototypeTerritoryTile origin=GetTile(originX,originZ);
            PrototypeTerritoryTile destination=GetTile(destinationX,destinationZ);
            if (cargo==null || !IsValidOwnedSettlement(origin,factionId) ||
                !IsValidOwnedSettlement(destination,factionId) || origin==destination)
            { reason="같은 세력의 출발지와 도착 마을을 선택해야 합니다."; return false; }
            if (origin.marketLevel<1) { reason="출발 마을에 완공된 시장이 필요합니다."; return false; }
            if (origin.marketTransportOrders != null &&
                origin.marketTransportOrders.Count >= origin.marketLevel)
            { reason="시장 상인이 모두 운송 중입니다."; return false; }
            if (cargo.wood<0 || cargo.stone<0 || cargo.iron<0 || cargo.food<0 ||
                cargo.wood+cargo.stone+cargo.iron+cargo.food<=0)
            { reason="수송할 자원을 입력하세요."; return false; }
            long amount=(long)cargo.wood+cargo.stone+cargo.iron+cargo.food;
            long capacity=(long)origin.marketLevel*1000L;
            if (amount>capacity) { reason="시장 상인 수송량을 초과했습니다."; return false; }
            if (origin.resourceWood<cargo.wood || origin.resourceStone<cargo.stone ||
                origin.resourceIron<cargo.iron || origin.resourceFood<cargo.food)
            { reason="출발 마을 창고에 자원이 부족합니다."; return false; }
            origin.resourceWood-=cargo.wood; origin.resourceStone-=cargo.stone;
            origin.resourceIron-=cargo.iron; origin.resourceFood-=cargo.food;
            if (origin.marketTransportOrders==null) origin.marketTransportOrders=new List<PrototypeMarketTransportOrder>();
            int distance=Math.Abs(destinationX-originX)+Math.Abs(destinationZ-originZ);
            origin.marketTransportOrders.Add(new PrototypeMarketTransportOrder {
                destinationX=destinationX,destinationZ=destinationZ,
                remainingHours=Math.Max(1,(distance+1)/2),
                wood=cargo.wood,stone=cargo.stone,iron=cargo.iron,food=cargo.food
            });
            return true;
        }

        private void AdvanceMarketTransportOrders(string factionId)
        {
            if (tiles==null) return;
            for(int i=0;i<tiles.Count;i++)
            {
                PrototypeTerritoryTile origin=tiles[i];
                if(origin==null || origin.ownerFactionId!=factionId || origin.marketTransportOrders==null) continue;
                for(int j=origin.marketTransportOrders.Count-1;j>=0;j--)
                {
                    PrototypeMarketTransportOrder order=origin.marketTransportOrders[j];
                    if(order==null) { origin.marketTransportOrders.RemoveAt(j); continue; }
                    order.remainingHours=Math.Max(0,order.remainingHours-1);
                    if(order.remainingHours>0) continue;
                    PrototypeTerritoryTile destination=GetTile(order.destinationX,order.destinationZ);
                    if(destination==null || !destination.isLand || destination.ownerFactionId!=origin.ownerFactionId)
                    { origin.marketTransportOrders.RemoveAt(j); continue; }
                    int woodCap=GetSettlementStorageCapacity(destination,false);
                    int foodCap=GetSettlementStorageCapacity(destination,true);
                    if((long)destination.resourceWood+order.wood>woodCap ||
                       (long)destination.resourceStone+order.stone>woodCap ||
                       (long)destination.resourceIron+order.iron>woodCap ||
                       (long)destination.resourceFood+order.food>foodCap) continue;
                    destination.resourceWood+=order.wood; destination.resourceStone+=order.stone;
                    destination.resourceIron+=order.iron; destination.resourceFood+=order.food;
                    origin.marketTransportOrders.RemoveAt(j);
                }
            }
        }

        public PrototypeResourceBundle GetSettlementHourlyProduction(string factionId, int x, int z)
        {
            var production = new PrototypeResourceBundle();
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (IsFactionEliminated(factionId) || !IsValidOwnedSettlement(tile, factionId)) return production;
            AddTileHourlyProduction(tile, production);
            AddSingleSettlementGoldIncome(tile, production);
            return production;
        }

        public PrototypeResourceBundle GetSettlementFacilityHourlyProduction(string factionId, int x, int z)
        {
            var production = new PrototypeResourceBundle();
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (IsFactionEliminated(factionId) || !IsValidOwnedSettlement(tile, factionId)) return production;
            production.food = tile.farmLevel * Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityFarmHourlyYield) + tile.pastureLevel * Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityPastureHourlyYield);
            production.wood = tile.lumberyardLevel * Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityLumberyardHourlyYield);
            production.stone = tile.quarryLevel * Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityQuarryHourlyYield);
            production.iron = tile.mineLevel * Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityMineHourlyYield);
            return production;
        }

        public PrototypeResourceBundle GetFactionSettlementHourlyProduction(string factionId)
        {
            return GetSettlementOnlyHourlyProduction(factionId, -1);
        }

        public PrototypeResourceBundle GetRegionSettlementHourlyProduction(string factionId, int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount)
                return new PrototypeResourceBundle();
            return GetSettlementOnlyHourlyProduction(factionId, regionIndex);
        }

        public int GetSettlementConstructionQueueCount(string factionId, int x, int z)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (IsFactionEliminated(factionId) || !IsValidOwnedSettlement(tile, factionId) ||
                tile.constructionQueue == null) return 0;
            int count = 0;
            for (int i = 0; i < tile.constructionQueue.Count; i++)
                if (tile.constructionQueue[i] != null) count++;
            return count;
        }

        public int GetSettlementConstructionWorkHoursRemaining(string factionId, int x, int z)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            if (IsFactionEliminated(factionId) || !IsValidOwnedSettlement(tile, factionId) ||
                tile.constructionQueue == null) return 0;
            long remaining = 0;
            for (int i = 0; i < tile.constructionQueue.Count; i++)
                if (tile.constructionQueue[i] != null)
                    remaining += Math.Max(0, tile.constructionQueue[i].remainingWorkHours);
            return ClampLongToInt(remaining);
        }

        public int GetFactionConstructionWorkHoursRemaining(string factionId)
        {
            return GetConstructionWorkHoursRemaining(factionId, -1);
        }

        public int GetRegionConstructionWorkHoursRemaining(string factionId, int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount) return 0;
            return GetConstructionWorkHoursRemaining(factionId, regionIndex);
        }

        public int GetFactionConstructionQueueCount(string factionId)
        {
            return GetConstructionQueueCount(factionId, -1);
        }

        public int GetRegionConstructionQueueCount(string factionId, int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount) return 0;
            return GetConstructionQueueCount(factionId, regionIndex);
        }

        private int GetConstructionQueueCount(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) || tiles == null) return 0;
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex) ||
                    tile.constructionQueue == null) continue;
                for (int q = 0; q < tile.constructionQueue.Count; q++)
                    if (tile.constructionQueue[q] != null && count < int.MaxValue) count++;
            }
            return count;
        }

        private int GetConstructionWorkHoursRemaining(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) || tiles == null) return 0;
            long remaining = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex) ||
                    tile.constructionQueue == null) continue;
                for (int q = 0; q < tile.constructionQueue.Count; q++)
                    if (tile.constructionQueue[q] != null)
                        remaining += Math.Max(0, tile.constructionQueue[q].remainingWorkHours);
            }
            return ClampLongToInt(remaining);
        }

        private static bool IsValidOwnedSettlement(PrototypeTerritoryTile tile, string factionId)
        {
            return !string.IsNullOrEmpty(factionId) && tile != null &&
                tile.ownerFactionId == factionId && !string.IsNullOrEmpty(tile.settlementId);
        }

        private PrototypeResourceBundle GetSettlementOnlyHourlyProduction(string factionId, int regionIndex)
        {
            var production = new PrototypeResourceBundle();
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) || tiles == null)
                return production;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex)) continue;
                AddSettlementHourlyProduction(tile, production);
            }
            AddFactionGoldIncome(factionId, regionIndex, production);
            return production;
        }

        private PrototypeResourceBundle GetHourlyProduction(string factionId, int regionIndex)
        {
            var production = new PrototypeResourceBundle();
            if (string.IsNullOrEmpty(factionId) || IsFactionEliminated(factionId) || tiles == null)
                return production;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex)) continue;
                AddTileHourlyProduction(tile, production);
            }
            AddFactionGoldIncome(factionId, regionIndex, production);
            return production;
        }

        private void AddTileHourlyProduction(PrototypeTerritoryTile tile, PrototypeResourceBundle production)
        {
            if (tile == null || production == null) return;
            switch (tile.terrainClass)
            {
                case 0: production.food += 1; break;
                case 1: production.wood += 2; production.food += 1; break;
                case 2: production.stone += 2; production.iron += 1; break;
                default: production.stone += 1; production.iron += 2; break;
            }
            if (!string.IsNullOrEmpty(tile.settlementId))
                AddSettlementHourlyProduction(tile, production);
        }

        private void AddSettlementHourlyProduction(PrototypeTerritoryTile tile, PrototypeResourceBundle production)
        {
            if (tile == null || production == null || string.IsNullOrEmpty(tile.settlementId)) return;
            production.food += 2;
            // Settlements no longer receive terrain-classified passive production.
            // Resource output comes from the actual tile terrain and completed facilities.
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            production.food += tile.farmLevel * Math.Max(0, balance.facilityFarmHourlyYield) +
                tile.pastureLevel * Math.Max(0, balance.facilityPastureHourlyYield);
            production.wood += tile.lumberyardLevel * Math.Max(0, balance.facilityLumberyardHourlyYield);
            production.stone += tile.quarryLevel * Math.Max(0, balance.facilityQuarryHourlyYield);
            production.iron += tile.mineLevel * Math.Max(0, balance.facilityMineHourlyYield);
        }

        private static void AddSingleSettlementGoldIncome(PrototypeTerritoryTile tile, PrototypeResourceBundle production)
        {
            if (tile == null || production == null || string.IsNullOrEmpty(tile.settlementId)) return;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            long populationIncome = Math.Max(0, tile.settlementPopulation) / Math.Max(1, balance.goldIncomePopulationPerUnit);
            long castleIncome = (long)Math.Max(0, tile.lordCastleLevel) * Math.Max(0, balance.goldIncomePerLordCastleLevel);
            long total = populationIncome + castleIncome;
            production.gold = total >= int.MaxValue - (long)Math.Max(0, production.gold) ? int.MaxValue : production.gold + (int)total;
        }

        private void AddFactionGoldIncome(string factionId, int regionIndex, PrototypeResourceBundle production)
        {
            if (string.IsNullOrEmpty(factionId) || production == null || tiles == null || IsFactionEliminated(factionId)) return;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            long population = 0, castleLevels = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex)) continue;
                population += Math.Max(0, tile.settlementPopulation);
                castleLevels += Math.Max(0, tile.lordCastleLevel);
            }
            long income = population / Math.Max(1, balance.goldIncomePopulationPerUnit) +
                castleLevels * Math.Max(0, balance.goldIncomePerLordCastleLevel);
            production.gold = income >= int.MaxValue - (long)Math.Max(0, production.gold)
                ? int.MaxValue : production.gold + (int)income;
        }

        public PrototypeRegionGarrisonSummary GetRegionGarrisonStrength(string factionId, int regionIndex)
        {
            var strength = new PrototypeRegionGarrisonSummary();
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 ||
                regionIndex >= StrategicRegionCount || tiles == null || IsFactionEliminated(factionId))
                return strength;
            long spearmen = 0, archers = 0, cavalry = 0, rams = 0, catapults = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    GetRegionIndex(tile.x, tile.z) != regionIndex) continue;
                spearmen += PrototypeMathf.Max(0, tile.garrisonSpearmen);
                archers += PrototypeMathf.Max(0, tile.garrisonArchers);
                cavalry += PrototypeMathf.Max(0, tile.garrisonCavalry);
                rams += PrototypeMathf.Max(0, tile.garrisonRams);
                catapults += PrototypeMathf.Max(0, tile.garrisonCatapults);
            }
            strength.spearmen = spearmen > int.MaxValue ? int.MaxValue : (int)spearmen;
            strength.archers = archers > int.MaxValue ? int.MaxValue : (int)archers;
            strength.cavalry = cavalry > int.MaxValue ? int.MaxValue : (int)cavalry;
            strength.rams = rams > int.MaxValue ? int.MaxValue : (int)rams;
            strength.catapults = catapults > int.MaxValue ? int.MaxValue : (int)catapults;
            return strength;
        }

        public int CountOwnedSettlements(string factionId)
        {
            var settlements = new HashSet<string>();
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile != null && tile.ownerFactionId == factionId &&
                    !string.IsNullOrEmpty(tile.settlementId)) settlements.Add(tile.settlementId);
            }
            return settlements.Count;
        }

        public int CountCoalitionSettledClimateZones(IList<string> coalitionFactionIds)
        {
            if (coalitionFactionIds == null || coalitionFactionIds.Count == 0) return 0;
            var coalition = new HashSet<string>(coalitionFactionIds);
            bool north = false, south = false, west = false, east = false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || !coalition.Contains(tile.ownerFactionId) ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                if (tile.z < height / 3) north = true;
                if (tile.z >= height * 2 / 3) south = true;
                if (tile.x < width / 3) west = true;
                if (tile.x >= width * 2 / 3) east = true;
            }
            return (north ? 1 : 0) + (south ? 1 : 0) +
                (west ? 1 : 0) + (east ? 1 : 0);
        }

        public string GetCoalitionClimateCoverage(IList<string> coalitionFactionIds)
        {
            if (coalitionFactionIds == null) return "CLIMATE: unavailable";
            var coalition = new HashSet<string>(coalitionFactionIds);
            bool north = false, south = false, west = false, east = false;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || !coalition.Contains(tile.ownerFactionId) ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                if (tile.z < height / 3) north = true;
                if (tile.z >= height * 2 / 3) south = true;
                if (tile.x < width / 3) west = true;
                if (tile.x >= width * 2 / 3) east = true;
            }
            return "기후 구역 정착지  북부:" + (north ? "확보" : "미확보") +
                "  남부:" + (south ? "확보" : "미확보") +
                "  서부:" + (west ? "확보" : "미확보") +
                "  동부:" + (east ? "확보" : "미확보");
        }

        public bool IsTileBorderingFaction(string ownerFactionId, string adjacentFactionId, int x, int z)
        {
            PrototypeTerritoryTile tile = GetTile(x, z);
            return tile != null && tile.isLand && tile.ownerFactionId == ownerFactionId &&
                !string.IsNullOrEmpty(adjacentFactionId) &&
                CountOwnedCardinalNeighbors(x, z, adjacentFactionId) > 0;
        }

        public const int StrategicRegionCount = 9;

        public int GetRegionIndex(int x, int z)
        {
            if (x < 0 || z < 0 || x >= width || z >= height || width <= 0 || height <= 0) return -1;
            int regionX = PrototypeMathf.Min(2, x * 3 / width);
            int regionZ = PrototypeMathf.Min(2, z * 3 / height);
            return regionZ * 3 + regionX;
        }

        /// <summary>
        /// Returns region IDs containing unowned land that can be claimed immediately
        /// from the faction's current cardinal territory frontier.
        /// </summary>
        public List<int> GetFactionUnclaimedFrontierRegions(string factionId)
        {
            var frontierRegions = new List<int>();
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || IsFactionEliminated(factionId) ||
                tiles == null || width <= 0 || height <= 0) return frontierRegions;

            var reachableRegions = new bool[StrategicRegionCount];
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile ownedTile = tiles[i];
                if (ownedTile == null || !ownedTile.isLand ||
                    ownedTile.ownerFactionId != factionId) continue;

                int x = ownedTile.x, z = ownedTile.z;
                MarkUnclaimedFrontierRegion(factionId, x - 1, z, reachableRegions);
                MarkUnclaimedFrontierRegion(factionId, x + 1, z, reachableRegions);
                MarkUnclaimedFrontierRegion(factionId, x, z - 1, reachableRegions);
                MarkUnclaimedFrontierRegion(factionId, x, z + 1, reachableRegions);
            }

            for (int regionIndex = 0; regionIndex < StrategicRegionCount; regionIndex++)
                if (reachableRegions[regionIndex]) frontierRegions.Add(regionIndex);
            return frontierRegions;
        }

        /// <summary>
        /// Selects the reachable frontier region with the greatest immediate economic
        /// value for this faction. Resource weights rise when the faction's current
        /// hourly output is comparatively weak; all candidates remain legally adjacent.
        /// </summary>
        public int GetFactionBestEconomicFrontierRegion(string factionId)
        {
            List<int> frontierRegions = GetFactionUnclaimedFrontierRegions(factionId);
            if (frontierRegions.Count == 0) return -1;
            PrototypeResourceBundle production = GetHourlyProduction(factionId);
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int foodWeight = production.food < balance.aiFrontierFoodLowOutputThreshold ? balance.aiFrontierLowOutputWeight : production.food < balance.aiFrontierFoodHighOutputThreshold ? balance.aiFrontierMediumOutputWeight : balance.aiFrontierNormalOutputWeight;
            int woodWeight = production.wood < balance.aiFrontierWoodLowOutputThreshold ? balance.aiFrontierLowOutputWeight : production.wood < balance.aiFrontierWoodHighOutputThreshold ? balance.aiFrontierMediumOutputWeight : balance.aiFrontierNormalOutputWeight;
            int stoneWeight = production.stone < balance.aiFrontierStoneLowOutputThreshold ? balance.aiFrontierLowOutputWeight : production.stone < balance.aiFrontierStoneHighOutputThreshold ? balance.aiFrontierMediumOutputWeight : balance.aiFrontierNormalOutputWeight;
            int ironWeight = production.iron < balance.aiFrontierIronLowOutputThreshold ? balance.aiFrontierLowOutputWeight : production.iron < balance.aiFrontierIronHighOutputThreshold ? balance.aiFrontierMediumOutputWeight : balance.aiFrontierNormalOutputWeight;
            int goldWeight = production.gold < balance.aiFrontierGoldLowOutputThreshold ? balance.aiFrontierLowOutputWeight : production.gold < balance.aiFrontierGoldHighOutputThreshold ? balance.aiFrontierMediumOutputWeight : balance.aiFrontierNormalOutputWeight;
            int bestRegion = -1;
            long bestScore = long.MinValue;
            for (int regionListIndex = 0; regionListIndex < frontierRegions.Count; regionListIndex++)
            {
                int regionIndex = frontierRegions[regionListIndex];
                long regionScore = 0;
                for (int tileIndex = 0; tileIndex < tiles.Count; tileIndex++)
                {
                    PrototypeTerritoryTile tile = tiles[tileIndex];
                    if (tile == null || !tile.isLand || !string.IsNullOrEmpty(tile.ownerFactionId) ||
                        GetRegionIndex(tile.x, tile.z) != regionIndex) continue;
                    int neighbors = CountOwnedCardinalNeighbors(tile.x, tile.z, factionId);
                    if (neighbors == 0) continue;
                    int food = tile.terrainClass == 0 || tile.terrainClass == 1 ? balance.aiFrontierFoodYieldLowland : 0;
                    int wood = tile.terrainClass == 1 ? balance.aiFrontierWoodYieldForest : 0;
                    int stone = tile.terrainClass == 2 ? balance.aiFrontierStoneYieldHighland : tile.terrainClass == 3 ? balance.aiFrontierStoneYieldSnow : 0;
                    int iron = tile.terrainClass == 2 ? balance.aiFrontierIronYieldHighland : tile.terrainClass == 3 ? balance.aiFrontierIronYieldSnow : 0;
                    long tileScore = (long)food * foodWeight + (long)wood * woodWeight +
                        (long)stone * stoneWeight + (long)iron * ironWeight + neighbors * balance.aiFrontierNeighborBonus;
                    if (!string.IsNullOrEmpty(tile.settlementId))
                        tileScore += balance.aiFrontierSettlementBonus + goldWeight * balance.aiFrontierSettlementGoldWeight;
                    if (!string.IsNullOrEmpty(tile.familyHeirloomId) ||
                        !string.IsNullOrEmpty(tile.imperialHeirloomId)) tileScore += balance.aiFrontierHeirloomBonus;
                    regionScore += tileScore;
                }
                if (regionScore > bestScore)
                {
                    bestScore = regionScore;
                    bestRegion = regionIndex;
                }
            }
            return bestRegion;
        }

        /// <summary>
        /// Chooses an affordable facility that best addresses the faction's current
        /// hourly production shortfall and treasury reserve deficit. Site selection
        /// uses settlement maturity and excludes queued facility work.
        /// </summary>
        public int GetFactionBestEconomicFacilityType(string factionId,
            PrototypeResourceBundle treasury, int foodUpkeep)
        {
            if (string.IsNullOrEmpty(factionId) || treasury == null ||
                IsFactionEliminated(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || tiles == null) return -1;

            PrototypeResourceBundle production = GetHourlyProduction(factionId);
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            long foodNeed = Math.Max(0L, (long)balance.aiFoodProductionTarget + Math.Max(0L, (long)foodUpkeep) - production.food) * balance.aiEconomicNeedProductionWeight +
                Math.Max(0L, (long)balance.aiFoodEconomicReserve - treasury.food) / Math.Max(1, balance.aiEconomicNeedReserveDivisor);
            long woodNeed = Math.Max(0L, (long)balance.aiWoodProductionTarget - production.wood) * balance.aiEconomicNeedProductionWeight +
                Math.Max(0L, (long)balance.aiWoodEconomicReserve - treasury.wood) / Math.Max(1, balance.aiEconomicNeedReserveDivisor);
            long stoneNeed = Math.Max(0L, (long)balance.aiStoneProductionTarget - production.stone) * balance.aiEconomicNeedProductionWeight +
                Math.Max(0L, (long)balance.aiStoneEconomicReserve - treasury.stone) / Math.Max(1, balance.aiEconomicNeedReserveDivisor);
            long ironNeed = Math.Max(0L, (long)balance.aiIronProductionTarget - production.iron) * balance.aiEconomicNeedProductionWeight +
                Math.Max(0L, (long)balance.aiIronEconomicReserve - treasury.iron) / Math.Max(1, balance.aiEconomicNeedReserveDivisor);
            long goldNeed = Math.Max(0L, (long)balance.aiGoldProductionTarget - production.gold) * balance.aiEconomicNeedProductionWeight +
                Math.Max(0L, (long)balance.aiGoldEconomicReserve - treasury.gold) / Math.Max(1, balance.aiEconomicNeedReserveDivisor);

            int bestFacility = -1;
            long bestScore = 0;
            for (int facilityType = 0; facilityType <= 5; facilityType++)
            {
                if (HasQueuedFacilityConstruction(factionId, facilityType)) continue;
                PrototypeResourceBundle cost;
                if (!PrototypeCampaignFacilityRules.TryGetTerms(facilityType, out cost, out _))
                    continue;
                if (treasury.wood < cost.wood || treasury.stone < cost.stone ||
                    treasury.iron < cost.iron || treasury.food < cost.food ||
                    treasury.gold < cost.gold) continue;
                PrototypeTerritoryTile site;
                if (!TryFindFacilityConstructionSite(factionId, facilityType, out site)) continue;

                long score;
                switch (facilityType)
                {
                    case 0: score = (long)foodNeed * balance.aiFacilityFoodPriorityWeight; break;
                    case 1: score = (long)woodNeed * balance.aiFacilityWoodPriorityWeight; break;
                    case 2: score = (long)stoneNeed * balance.aiFacilityStonePriorityWeight; break;
                    case 3: score = (long)ironNeed * balance.aiFacilityIronPriorityWeight; break;
                    case 4: score = (long)goldNeed * balance.aiFacilityGoldPriorityWeight; break;
                    case 5: score = (long)foodNeed * balance.aiFacilityPasturePriorityWeight; break;
                    default: score = 0; break;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    bestFacility = facilityType;
                }
            }
            return bestFacility;
        }

        private void MarkUnclaimedFrontierRegion(string factionId, int x, int z,
            bool[] reachableRegions)
        {
            PrototypeTerritoryTile neighbor = GetTile(x, z);
            if (neighbor == null || !neighbor.isLand ||
                !string.IsNullOrEmpty(neighbor.ownerFactionId)) return;
            int regionIndex = GetRegionIndex(neighbor.x, neighbor.z);
            if (regionIndex >= 0 && regionIndex < StrategicRegionCount)
                reachableRegions[regionIndex] = true;
        }

        private static readonly string[] StrategicRegionNames = {
            "Region 1", "Region 2", "Region 3", "Region 4", "Region 5",
            "Region 6", "Region 7", "Region 8", "Region 9"
        };

        public string GetRegionName(int regionIndex)
        {
            return regionIndex < 0 || regionIndex >= StrategicRegionCount
                ? string.Empty : StrategicRegionNames[regionIndex];
        }

        public bool TryGetRegionBounds(int regionIndex, out int minX, out int minZ,
            out int maxX, out int maxZ)
        {
            minX = minZ = maxX = maxZ = -1;
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount || width <= 0 || height <= 0)
                return false;
            int regionX = regionIndex % 3, regionZ = regionIndex / 3;
            minX = regionX * width / 3;
            minZ = regionZ * height / 3;
            maxX = ((regionX + 1) * width / 3) - 1;
            maxZ = ((regionZ + 1) * height / 3) - 1;
            return maxX >= minX && maxZ >= minZ;
        }

        public int CountFactionSettlementsInRegion(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 ||
                regionIndex >= StrategicRegionCount || tiles == null) return 0;
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile != null && tile.ownerFactionId == factionId &&
                    !string.IsNullOrEmpty(tile.settlementId) && GetRegionIndex(tile.x, tile.z) == regionIndex)
                    count++;
            }
            return count;
        }

        public int GetFactionRegionPopulation(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 ||
                regionIndex >= StrategicRegionCount || tiles == null) return 0;
            long population = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId) || GetRegionIndex(tile.x, tile.z) != regionIndex) continue;
                population += PrototypeMathf.Max(0, tile.settlementPopulation);
            }
            return population > int.MaxValue ? int.MaxValue : (int)population;
        }

        /// <summary>
        /// Selects a region for the next AI town by balancing unused owned land with
        /// the population, prosperity, and development of its existing settlements.
        /// The realm-wide settlement-to-land threshold is enforced by the AI planner;
        /// region selection must not impose a second, narrower regional threshold.
        /// </summary>
        public int GetFactionBestSettlementDevelopmentRegion(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || IsFactionEliminated(factionId) || tiles == null)
                return -1;

            int bestRegion = -1;
            long bestScore = long.MinValue;
            for (int regionIndex = 0; regionIndex < StrategicRegionCount; regionIndex++)
            {
                int ownedTiles = CountFactionOwnedLandTilesInRegion(factionId, regionIndex);
                PrototypeFactionSettlementSummary summary =
                    GetFactionSettlementSummary(factionId, regionIndex);
                if (ownedTiles <= 0) continue;

                int availableSites = 0;
                for (int tileIndex = 0; tileIndex < tiles.Count; tileIndex++)
                {
                    PrototypeTerritoryTile tile = tiles[tileIndex];
                    if (tile != null && tile.isLand && tile.ownerFactionId == factionId &&
                        string.IsNullOrEmpty(tile.settlementId) &&
                        GetRegionIndex(tile.x, tile.z) == regionIndex)
                        availableSites++;
                }
                if (availableSites == 0) continue;

                long populationMaturity = Math.Min(30000L, Math.Max(0, summary.totalPopulation)) / 100L;
                long prosperityMaturity = (long)PrototypeMathf.Clamp(summary.averageProsperity, 0, 100) * 2L;
                long developmentMaturity = (long)PrototypeMathf.Clamp(summary.averageDevelopmentLevel, 0, 5) * 30L;
                long regionalCoverage = summary.settlementCount == 0 ? 500L : 0L;
                long score = (long)ownedTiles * 40L + (long)availableSites * 20L +
                    populationMaturity + prosperityMaturity + developmentMaturity +
                    regionalCoverage - (long)summary.settlementCount * 150L;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestRegion = regionIndex;
                }
            }
            return bestRegion;
        }

        private PrototypeSettlementOverview CreateSettlementOverview(string factionId,
            PrototypeTerritoryTile tile)
        {
            if (tile == null) return null;
            PrototypeResourceBundle production = GetSettlementHourlyProduction(factionId, tile.x, tile.z);
            return new PrototypeSettlementOverview {
                factionId = factionId,
                settlementId = tile.settlementId,
                x = tile.x,
                z = tile.z,
                tier = tile.settlementTier,
                population = PrototypeMathf.Max(0, tile.settlementPopulation),
                prosperity = PrototypeMathf.Clamp(tile.settlementProsperity, 0, 100),
                specialization = tile.settlementSpecialization,
                developmentLevel = PrototypeMathf.Max(0, tile.settlementDevelopmentLevel),
                farmLevel = PrototypeMathf.Max(0, tile.farmLevel),
                lumberyardLevel = PrototypeMathf.Max(0, tile.lumberyardLevel),
                quarryLevel = PrototypeMathf.Max(0, tile.quarryLevel),
                mineLevel = PrototypeMathf.Max(0, tile.mineLevel),
                marketLevel = PrototypeMathf.Max(0, tile.marketLevel),
                pastureLevel = PrototypeMathf.Max(0, tile.pastureLevel),
                garrisonSpearmen = PrototypeMathf.Max(0, tile.garrisonSpearmen),
                garrisonArchers = PrototypeMathf.Max(0, tile.garrisonArchers),
                garrisonCavalry = PrototypeMathf.Max(0, tile.garrisonCavalry),
                garrisonRams = PrototypeMathf.Max(0, tile.garrisonRams),
                garrisonCatapults = PrototypeMathf.Max(0, tile.garrisonCatapults),
                wallLevel = PrototypeMathf.Max(0, tile.wallLevel),
                buildingLevel = PrototypeMathf.Max(0, tile.buildingLevel),
                loyalty = PrototypeMathf.Clamp(tile.loyalty, 0, 100),
                constructionQueueCount = GetSettlementConstructionQueueCount(factionId, tile.x, tile.z),
                constructionWorkHoursRemaining =
                    GetSettlementConstructionWorkHoursRemaining(factionId, tile.x, tile.z),
                hourlyFood = production.food,
                hourlyWood = production.wood,
                hourlyStone = production.stone,
                hourlyIron = production.iron,
                hourlyGold = production.gold
            };
        }

        public List<PrototypeSettlementOverview> GetFactionSettlementOverviews(string factionId,
            int regionIndex = -1)
        {
            var overviews = new List<PrototypeSettlementOverview>();
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || IsFactionEliminated(factionId) ||
                tiles == null || regionIndex < -1 || regionIndex >= StrategicRegionCount)
                return overviews;

            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex))
                    continue;
                overviews.Add(CreateSettlementOverview(factionId, tile));
            }
            overviews.Sort((a, b) => {
                int byId = string.CompareOrdinal(a.settlementId, b.settlementId);
                if (byId != 0) return byId;
                int byZ = a.z.CompareTo(b.z);
                return byZ != 0 ? byZ : a.x.CompareTo(b.x);
            });
            return overviews;
        }

        /// <summary>
        /// Returns one owned settlement snapshot by its stable settlement ID.
        /// Ambiguous duplicate IDs are rejected rather than selecting an arbitrary tile.
        /// </summary>
        public PrototypeSettlementOverview GetFactionSettlementOverview(string factionId,
            string settlementId)
        {
            if (string.IsNullOrEmpty(factionId) || string.IsNullOrEmpty(settlementId))
                return null;
            if (factionIds == null || !factionIds.Contains(factionId) ||
                IsFactionEliminated(factionId) || tiles == null) return null;
            PrototypeTerritoryTile match = null;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    !string.Equals(tile.settlementId, settlementId, StringComparison.Ordinal)) continue;
                if (match != null) return null;
                match = tile;
            }
            return match == null ? null : CreateSettlementOverview(factionId, match);
        }

        public int GetFactionMarketLevel(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) || tiles == null || IsFactionEliminated(factionId)) return 0;
            int total = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId)) continue;
                total = total > int.MaxValue - Math.Max(0, tile.marketLevel)
                    ? int.MaxValue : total + Math.Max(0, tile.marketLevel);
            }
            return total;
        }

        public bool TryExchangeAtFactionMarket(string factionId, PrototypeResourceBundle treasury,
            string resourceType, int lots, out int received, out string reason)
        {
            received = 0;
            reason = string.Empty;
            if (string.IsNullOrEmpty(factionId) || treasury == null || tiles == null || IsFactionEliminated(factionId))
            {
                reason = "세력 또는 자금 정보가 유효하지 않습니다.";
                return false;
            }
            int totalMarketLevel = GetFactionMarketLevel(factionId);
            if (totalMarketLevel < 1)
            {
                reason = "완공된 시장이 필요합니다.";
                return false;
            }
            return PrototypeMarketExchangeRules.TryExchange(treasury, totalMarketLevel,
                resourceType, lots, out received, out reason);
        }

        public PrototypeFactionSettlementSummary GetFactionSettlementSummary(string factionId,
            int regionIndex = -1)
        {
            var summary = new PrototypeFactionSettlementSummary {
                factionId = factionId, regionIndex = regionIndex
            };
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || IsFactionEliminated(factionId) ||
                tiles == null || (regionIndex < -1 || regionIndex >= StrategicRegionCount))
                return summary;
            long populationTotal = 0;
            long prosperityTotal = 0;
            long developmentTotal = 0;
            long facilityLevelsTotal = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (!IsValidOwnedSettlement(tile, factionId) ||
                    (regionIndex >= 0 && GetRegionIndex(tile.x, tile.z) != regionIndex)) continue;
                summary.settlementCount++;
                populationTotal += PrototypeMathf.Max(0, tile.settlementPopulation);
                prosperityTotal += PrototypeMathf.Clamp(tile.settlementProsperity, 0, 100);
                developmentTotal += PrototypeMathf.Max(0, tile.settlementDevelopmentLevel);
                switch (tile.settlementTier)
                {
                    case 1: summary.hamletCount++; break;
                    case 2: summary.townCount++; break;
                    case 3: summary.cityCount++; break;
                    case 4: summary.capitalCount++; break;
                }
                facilityLevelsTotal += (long)PrototypeMathf.Max(0, tile.farmLevel) +
                    PrototypeMathf.Max(0, tile.lumberyardLevel) +
                    PrototypeMathf.Max(0, tile.quarryLevel) +
                    PrototypeMathf.Max(0, tile.mineLevel) +
                    PrototypeMathf.Max(0, tile.marketLevel) +
                    PrototypeMathf.Max(0, tile.pastureLevel);
            }
            summary.totalPopulation = populationTotal > int.MaxValue ? int.MaxValue : (int)populationTotal;
            summary.averageProsperity = summary.settlementCount == 0 ? 0 :
                (int)(prosperityTotal / summary.settlementCount);
            summary.averageDevelopmentLevel = summary.settlementCount == 0 ? 0 :
                (int)(developmentTotal / summary.settlementCount);
            summary.totalSpecialistFacilityLevels = facilityLevelsTotal > int.MaxValue
                ? int.MaxValue : (int)facilityLevelsTotal;
            return summary;
        }

        public PrototypeTerritoryRegionStatus GetRegionStatus(int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount || tiles == null) return null;
            var status = new PrototypeTerritoryRegionStatus { regionIndex = regionIndex };
            var ownerCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int loyaltyTotal = 0;
            long settlementProsperityTotal = 0;
            long settlementDevelopmentTotal = 0;
            long specialistFacilityLevelTotal = 0;
            int minimumLoyalty = 100, maximumLoyalty = 0;
            int settlementProsperityCount = 0;
            status.minTileX = width; status.minTileZ = height;
            status.maxTileX = status.maxTileZ = -1;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || GetRegionIndex(tile.x, tile.z) != regionIndex) continue;
                status.totalLandTiles++;
                status.minTileX = PrototypeMathf.Min(status.minTileX, tile.x);
                status.minTileZ = PrototypeMathf.Min(status.minTileZ, tile.z);
                status.maxTileX = PrototypeMathf.Max(status.maxTileX, tile.x);
                status.maxTileZ = PrototypeMathf.Max(status.maxTileZ, tile.z);
                if (!string.IsNullOrEmpty(tile.settlementId))
                {
                    status.settlementCount++;
                    long populationTotal = (long)status.totalSettlementPopulation +
                        PrototypeMathf.Max(0, tile.settlementPopulation);
                    status.totalSettlementPopulation = populationTotal > int.MaxValue
                        ? int.MaxValue : (int)populationTotal;
                    settlementProsperityTotal += PrototypeMathf.Clamp(tile.settlementProsperity, 0, 100);
                    settlementDevelopmentTotal += PrototypeMathf.Max(0, tile.settlementDevelopmentLevel);
                    switch (tile.settlementTier)
                    {
                        case 1: status.hamletCount++; break;
                        case 2: status.townCount++; break;
                        case 3: status.cityCount++; break;
                        case 4: status.capitalCount++; break;
                    }
                    specialistFacilityLevelTotal += (long)PrototypeMathf.Max(0, tile.farmLevel) +
                        PrototypeMathf.Max(0, tile.lumberyardLevel) +
                        PrototypeMathf.Max(0, tile.quarryLevel) +
                        PrototypeMathf.Max(0, tile.mineLevel) +
                        PrototypeMathf.Max(0, tile.marketLevel) +
                        PrototypeMathf.Max(0, tile.pastureLevel);
                    settlementProsperityCount++;
                }
                int tileLoyalty = PrototypeMathf.Clamp(tile.loyalty, 0, 100);
                loyaltyTotal += tileLoyalty;
                minimumLoyalty = PrototypeMathf.Min(minimumLoyalty, tileLoyalty);
                maximumLoyalty = PrototypeMathf.Max(maximumLoyalty, tileLoyalty);
                if (string.IsNullOrEmpty(tile.ownerFactionId))
                {
                    status.unownedLandTiles++;
                    continue;
                }
                int count;
                ownerCounts.TryGetValue(tile.ownerFactionId, out count);
                ownerCounts[tile.ownerFactionId] = count + 1;
            }
            status.averageLoyalty = status.totalLandTiles == 0 ? 0 : loyaltyTotal / status.totalLandTiles;
            status.minimumLoyalty = status.totalLandTiles == 0 ? 0 : minimumLoyalty;
            status.maximumLoyalty = status.totalLandTiles == 0 ? 0 : maximumLoyalty;
            status.distinctOwnerCount = ownerCounts.Count;
            status.averageSettlementProsperity = settlementProsperityCount == 0 ? 0 :
                (int)(settlementProsperityTotal / settlementProsperityCount);
            status.averageSettlementDevelopmentLevel = settlementProsperityCount == 0 ? 0 :
                (int)(settlementDevelopmentTotal / settlementProsperityCount);
            status.totalSpecialistFacilityLevels = specialistFacilityLevelTotal > int.MaxValue
                ? int.MaxValue : (int)specialistFacilityLevelTotal;
            if (status.totalLandTiles == 0) status.minTileX = status.minTileZ = -1;
            status.isContested = ownerCounts.Count > 1;
            status.controlState = ownerCounts.Count == 0 ? PrototypeRegionControlState.Unclaimed :
                ownerCounts.Count > 1 ? PrototypeRegionControlState.Contested :
                status.unownedLandTiles > 0 ? PrototypeRegionControlState.Partial :
                PrototypeRegionControlState.Governed;
            if (ownerCounts.Count == 1)
            {
                foreach (KeyValuePair<string, int> pair in ownerCounts)
                {
                    status.controlledLandTiles = pair.Value;
                    if (pair.Value == status.totalLandTiles) status.controllerFactionId = pair.Key;
                    break;
                }
            }
            else if (ownerCounts.Count > 1)
            {
                foreach (KeyValuePair<string, int> pair in ownerCounts)
                    status.controlledLandTiles += pair.Value;
            }
            status.occupationPercent = status.totalLandTiles == 0 ? 0 :
                (int)((long)status.controlledLandTiles * 100L / status.totalLandTiles);
            return status;
        }

        public int CountFactionOwnedLandTilesInRegion(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 ||
                regionIndex >= StrategicRegionCount || tiles == null) return 0;
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile != null && tile.isLand && tile.ownerFactionId == factionId &&
                    GetRegionIndex(tile.x, tile.z) == regionIndex) count++;
            }
            return count;
        }

        public int GetFactionRegionOccupationPercent(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 ||
                regionIndex >= StrategicRegionCount || tiles == null) return 0;
            int total = 0, controlled = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || GetRegionIndex(tile.x, tile.z) != regionIndex) continue;
                total++;
                if (tile.ownerFactionId == factionId) controlled++;
            }
            return total == 0 ? 0 : (int)((long)controlled * 100L / total);
        }

        public bool IsRegionGovernedBy(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId)) return false;
            PrototypeTerritoryRegionStatus status = GetRegionStatus(regionIndex);
            return status != null && status.totalLandTiles > 0 &&
                status.controllerFactionId == factionId && status.occupationPercent == 100;
        }

        public List<PrototypeTerritoryRegionStatus> GetAllRegionStatuses()
        {
            var statuses = new List<PrototypeTerritoryRegionStatus>(StrategicRegionCount);
            for (int regionIndex = 0; regionIndex < StrategicRegionCount; regionIndex++)
                statuses.Add(GetRegionStatus(regionIndex));
            return statuses;
        }

        /// <summary>
        /// Builds a detached strategic overview for one region, including every current
        /// land owner and the settlements currently located inside the region.
        /// </summary>
        public PrototypeTerritoryRegionOverview GetRegionOverview(int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount || tiles == null)
                return null;

            var overview = new PrototypeTerritoryRegionOverview {
                status = GetRegionStatus(regionIndex)
            };
            List<PrototypeRegionFactionControl> controls = GetRegionFactionControls(regionIndex);
            for (int i = 0; i < controls.Count; i++)
            {
                PrototypeRegionFactionControl control = controls[i];
                if (control == null || string.IsNullOrEmpty(control.factionId)) continue;
                string factionId = control.factionId;
                PrototypeFactionSettlementSummary settlements =
                    GetFactionSettlementSummary(factionId, regionIndex);
                PrototypeResourceBundle production =
                    GetRegionHourlyProduction(factionId, regionIndex);
                PrototypeRegionGarrisonSummary garrison =
                    GetRegionGarrisonStrength(factionId, regionIndex);
                overview.factions.Add(new PrototypeRegionFactionOverview {
                    factionId = factionId,
                    regionIndex = regionIndex,
                    landTiles = control.landTiles,
                    occupationPercent = control.occupationPercent,
                    settlementCount = settlements.settlementCount,
                    totalPopulation = settlements.totalPopulation,
                    hourlyFood = production.food,
                    hourlyWood = production.wood,
                    hourlyStone = production.stone,
                    hourlyIron = production.iron,
                    hourlyGold = production.gold,
                    spearmen = garrison.spearmen,
                    archers = garrison.archers,
                    cavalry = garrison.cavalry,
                    rams = garrison.rams,
                    catapults = garrison.catapults,
                    constructionQueueCount = GetRegionConstructionQueueCount(factionId, regionIndex),
                    constructionWorkHoursRemaining =
                        GetRegionConstructionWorkHoursRemaining(factionId, regionIndex)
                });
            }

            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || GetRegionIndex(tile.x, tile.z) != regionIndex ||
                    !IsValidOwnedSettlement(tile, tile.ownerFactionId)) continue;
                PrototypeSettlementOverview settlement =
                    CreateSettlementOverview(tile.ownerFactionId, tile);
                if (settlement != null) overview.settlements.Add(settlement);
            }
            overview.settlements.Sort((a, b) => {
                int byFaction = string.CompareOrdinal(a.factionId, b.factionId);
                if (byFaction != 0) return byFaction;
                int byId = string.CompareOrdinal(a.settlementId, b.settlementId);
                if (byId != 0) return byId;
                int byZ = a.z.CompareTo(b.z);
                return byZ != 0 ? byZ : a.x.CompareTo(b.x);
            });
            return overview;
        }

        /// <summary>
        /// Returns one faction's regional management rows in stable strategic-region order.
        /// Empty or eliminated factions receive an empty list.
        /// </summary>
        public List<PrototypeRegionFactionOverview> GetFactionRegionOverviews(string factionId)
        {
            var overviews = new List<PrototypeRegionFactionOverview>();
            if (string.IsNullOrEmpty(factionId) || factionIds == null ||
                !factionIds.Contains(factionId) || IsFactionEliminated(factionId) || tiles == null)
                return overviews;

            for (int regionIndex = 0; regionIndex < StrategicRegionCount; regionIndex++)
            {
                PrototypeFactionSettlementSummary settlements =
                    GetFactionSettlementSummary(factionId, regionIndex);
                PrototypeResourceBundle production =
                    GetRegionHourlyProduction(factionId, regionIndex);
                PrototypeRegionGarrisonSummary garrison =
                    GetRegionGarrisonStrength(factionId, regionIndex);
                int landTiles = CountFactionOwnedLandTilesInRegion(factionId, regionIndex);
                PrototypeTerritoryRegionStatus status = GetRegionStatus(regionIndex);
                int occupationPercent = status == null || status.totalLandTiles <= 0 ? 0 :
                    (int)((long)landTiles * 100L / status.totalLandTiles);
                overviews.Add(new PrototypeRegionFactionOverview {
                    factionId = factionId,
                    regionIndex = regionIndex,
                    landTiles = landTiles,
                    occupationPercent = occupationPercent,
                    settlementCount = settlements.settlementCount,
                    totalPopulation = settlements.totalPopulation,
                    hourlyFood = production.food,
                    hourlyWood = production.wood,
                    hourlyStone = production.stone,
                    hourlyIron = production.iron,
                    hourlyGold = production.gold,
                    spearmen = garrison.spearmen,
                    archers = garrison.archers,
                    cavalry = garrison.cavalry,
                    rams = garrison.rams,
                    catapults = garrison.catapults,
                    constructionQueueCount = GetRegionConstructionQueueCount(factionId, regionIndex),
                    constructionWorkHoursRemaining =
                        GetRegionConstructionWorkHoursRemaining(factionId, regionIndex)
                });
            }
            return overviews;
        }

        public Dictionary<string, int> GetRegionFactionLandCounts(int regionIndex)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (regionIndex < 0 || regionIndex >= StrategicRegionCount || tiles == null) return counts;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || !tile.isLand || string.IsNullOrEmpty(tile.ownerFactionId) ||
                    GetRegionIndex(tile.x, tile.z) != regionIndex) continue;
                int count;
                counts.TryGetValue(tile.ownerFactionId, out count);
                counts[tile.ownerFactionId] = count + 1;
            }
            return counts;
        }

        public List<PrototypeRegionFactionControl> GetRegionFactionControls(int regionIndex)
        {
            var controls = new List<PrototypeRegionFactionControl>();
            Dictionary<string, int> counts = GetRegionFactionLandCounts(regionIndex);
            PrototypeTerritoryRegionStatus status = GetRegionStatus(regionIndex);
            if (status == null || status.totalLandTiles <= 0) return controls;
            foreach (KeyValuePair<string, int> pair in counts)
            {
                controls.Add(new PrototypeRegionFactionControl {
                    factionId = pair.Key,
                    landTiles = pair.Value,
                    occupationPercent = (int)((long)pair.Value * 100L / status.totalLandTiles)
                });
            }
            controls.Sort((a, b) => {
                int byLand = b.landTiles.CompareTo(a.landTiles);
                return byLand != 0 ? byLand : string.CompareOrdinal(a.factionId, b.factionId);
            });
            return controls;
        }

        public List<string> GetFactionSettlementIdsInRegion(string factionId, int regionIndex)
        {
            var ids = new List<string>();
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 ||
                regionIndex >= StrategicRegionCount || tiles == null) return ids;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId ||
                    string.IsNullOrEmpty(tile.settlementId) || GetRegionIndex(tile.x, tile.z) != regionIndex ||
                    !seen.Add(tile.settlementId)) continue;
                ids.Add(tile.settlementId);
            }
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        public int CountGovernedRegions(string factionId)
        {
            if (string.IsNullOrEmpty(factionId)) return 0;
            int count = 0;
            for (int region = 0; region < StrategicRegionCount; region++)
                if (IsRegionGovernedBy(factionId, region)) count++;
            return count;
        }

        public int CountContestedRegions()
        {
            int count = 0;
            for (int region = 0; region < StrategicRegionCount; region++)
            {
                PrototypeTerritoryRegionStatus status = GetRegionStatus(region);
                if (status != null && status.isContested) count++;
            }
            return count;
        }

        public int CountOwnedTilesInRegion(string factionId, int regionIndex)
        {
            if (string.IsNullOrEmpty(factionId) || regionIndex < 0 || regionIndex >= 9) return 0;
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                int regionX = PrototypeMathf.Min(2, tile.x * 3 / PrototypeMathf.Max(1, width));
                int regionZ = PrototypeMathf.Min(2, tile.z * 3 / PrototypeMathf.Max(1, height));
                if (regionZ * 3 + regionX == regionIndex) count++;
            }
            return count;
        }

        public int CountOwnedRegions(string factionId)
        {
            var regions = new HashSet<int>();
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                int regionX = PrototypeMathf.Min(2, tile.x * 3 / PrototypeMathf.Max(1, width));
                int regionZ = PrototypeMathf.Min(2, tile.z * 3 / PrototypeMathf.Max(1, height));
                regions.Add(regionZ * 3 + regionX);
            }
            return regions.Count;
        }

        public int CountFamilyHeirloomSites()
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && !string.IsNullOrEmpty(tiles[i].familyHeirloomId)) count++;
            return count;
        }

        public int CountOwnedFamilyHeirlooms(string factionId)
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].heirloomOwnerFactionId == factionId) count++;
            return count;
        }

        public List<string> GetOwnedFamilyHeirloomIds(string factionId)
        {
            var result = new List<string>();
            if (tiles == null || string.IsNullOrEmpty(factionId)) return result;
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = tiles[i];
                if (tile == null || string.IsNullOrEmpty(tile.familyHeirloomId) ||
                    tile.heirloomOwnerFactionId != factionId) continue;
                if (!result.Contains(tile.familyHeirloomId))
                    result.Add(tile.familyHeirloomId);
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        public int CountImperialHeirloomSites()
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && !string.IsNullOrEmpty(tiles[i].imperialHeirloomId)) count++;
            return count;
        }

        public int CountOwnedImperialHeirlooms(string factionId)
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].imperialHeirloomOwnerFactionId == factionId) count++;
            return count;
        }

        public int CountLandTiles()
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++) if (tiles[i] != null && tiles[i].isLand) count++;
            return count;
        }

        public int CountUnclaimedLand()
        {
            int count = 0;
            for (int i = 0; i < tiles.Count; i++)
                if (tiles[i] != null && tiles[i].isLand && string.IsNullOrEmpty(tiles[i].ownerFactionId)) count++;
            return count;
        }

        private static List<PrototypeMarketTransportOrder> CopyMarketTransportOrders(List<PrototypeMarketTransportOrder> source)
        {
            var copy=new List<PrototypeMarketTransportOrder>();
            if(source==null) return copy;
            for(int i=0;i<source.Count;i++)
            {
                PrototypeMarketTransportOrder order=source[i];
                copy.Add(order==null?null:new PrototypeMarketTransportOrder {
                    destinationX=order.destinationX,destinationZ=order.destinationZ,
                    remainingHours=order.remainingHours,wood=order.wood,stone=order.stone,
                    iron=order.iron,food=order.food
                });
            }
            return copy;
        }

        private static bool IsValidMarketTransportOrders(List<PrototypeMarketTransportOrder> orders)
        {
            if(orders==null) return true;
            if(orders.Count>128) return false;
            for(int i=0;i<orders.Count;i++)
            {
                PrototypeMarketTransportOrder order=orders[i];
                if(order==null || order.destinationX<0 || order.destinationZ<0 ||
                    order.remainingHours<0 || order.wood<0 || order.stone<0 ||
                    order.iron<0 || order.food<0 ||
                    (long)order.wood+order.stone+order.iron+order.food<=0) return false;
            }
            return true;
        }

        private static List<PrototypeSettlementConstructionOrder> CopyConstructionQueue(
            List<PrototypeSettlementConstructionOrder> source)
        {
            var copy = new List<PrototypeSettlementConstructionOrder>();
            if (source == null) return copy;
            for (int i = 0; i < source.Count; i++)
            {
                PrototypeSettlementConstructionOrder order = source[i];
                copy.Add(order == null ? null : new PrototypeSettlementConstructionOrder {
                    facilityType=order.facilityType, targetLevel=order.targetLevel,
                    // Legacy saves encoded the removed first-upgrade exception as negative seconds.
                    // Migrate those orders to the current standard campaign construction duration.
                    remainingWorkHours=order.remainingWorkHours < 0
                        ? PrototypeCampaignFacilityRules.GetConstructionWorkHours(order.targetLevel)
                        : order.remainingWorkHours
                });
            }
            return copy;
        }

        private static bool IsValidConstructionQueue(PrototypeTerritoryTile tile)
        {
            if (tile == null) return false;
            if (tile.constructionQueue == null) return true;
            if (tile.constructionQueue.Count > 32) return false;
            int[] lastTargetByFacility = {
                tile.farmLevel, tile.lumberyardLevel, tile.quarryLevel,
                tile.mineLevel, tile.marketLevel, tile.pastureLevel,
                tile.barracksLevel, tile.cavalryStableLevel, tile.workshopLevel,
                tile.smithyLevel, tile.lordCastleLevel
            };
            for (int i = 0; i < tile.constructionQueue.Count; i++)
            {
                PrototypeSettlementConstructionOrder order = tile.constructionQueue[i];
                if (order == null || string.IsNullOrEmpty(tile.settlementId) ||
                    order.facilityType < 0 || order.facilityType > 10 ||
                    order.targetLevel < 1 || order.targetLevel > 5 ||
                    (order.remainingWorkHours == 0 || order.remainingWorkHours < -30) ||
                    (order.remainingWorkHours < 0 && order.targetLevel != 1) ||
                    order.targetLevel != lastTargetByFacility[order.facilityType] + 1)
                    return false;
                lastTargetByFacility[order.facilityType] = order.targetLevel;
            }
            return true;
        }

        public List<PrototypeTerritoryTile> CreateSaveCopy()
        {
            var copy = new List<PrototypeTerritoryTile>(tiles.Count);
            for (int i = 0; i < tiles.Count; i++)
            {
                PrototypeTerritoryTile t = tiles[i];
                copy.Add(t == null ? null : new PrototypeTerritoryTile {
                    x=t.x, z=t.z, isLand=t.isLand, terrainClass=t.terrainClass,
                    ownerFactionId=t.ownerFactionId, isCapital=t.isCapital, claimedTurn=t.claimedTurn,
                    garrisonSpearmen=t.garrisonSpearmen, garrisonArchers=t.garrisonArchers,
                    garrisonCavalry=t.garrisonCavalry, garrisonRams=t.garrisonRams,
                    garrisonCatapults=t.garrisonCatapults,
                    wallLevel=t.wallLevel, buildingLevel=t.buildingLevel, loyalty=t.loyalty,
                    settlementId=t.settlementId, settlementTier=t.settlementTier,
                    settlementPopulation=t.settlementPopulation, settlementProsperity=t.settlementProsperity,
                    settlementSpecialization=t.settlementSpecialization,
                    settlementDevelopmentLevel=t.settlementDevelopmentLevel,
                    farmLevel=t.farmLevel, lumberyardLevel=t.lumberyardLevel, quarryLevel=t.quarryLevel,
                    barracksLevel=t.barracksLevel, cavalryStableLevel=t.cavalryStableLevel,
                    workshopLevel=t.workshopLevel, smithyLevel=t.smithyLevel, lordCastleLevel=t.lordCastleLevel,
                    mineLevel=t.mineLevel, marketLevel=t.marketLevel, pastureLevel=t.pastureLevel,
                    constructionQueue=CopyConstructionQueue(t.constructionQueue),
                    resourceWood=t.resourceWood, resourceStone=t.resourceStone, resourceIron=t.resourceIron, resourceFood=t.resourceFood,
                    fractionalWood=t.fractionalWood, fractionalStone=t.fractionalStone, fractionalIron=t.fractionalIron, fractionalFood=t.fractionalFood,
                    marketTransportOrders=CopyMarketTransportOrders(t.marketTransportOrders),
                    familyHeirloomId=t.familyHeirloomId,
                    heirloomOwnerFactionId=t.heirloomOwnerFactionId, imperialHeirloomId=t.imperialHeirloomId,
                    imperialHeirloomOwnerFactionId=t.imperialHeirloomOwnerFactionId
                });
            }
            return copy;
        }

        public List<string> CreateEliminatedFactionSaveCopy()
        {
            return eliminatedFactionIds == null
                ? new List<string>() : new List<string>(eliminatedFactionIds);
        }

        public bool Restore(int savedWidth, int savedHeight, int savedSeed, int savedTurn,
            List<string> savedFactionIds, List<PrototypeTerritoryTile> savedTiles)
        {
            return Restore(savedWidth, savedHeight, savedSeed, savedTurn,
                savedFactionIds, savedTiles, null);
        }

        public bool Restore(int savedWidth, int savedHeight, int savedSeed, int savedTurn,
            List<string> savedFactionIds, List<PrototypeTerritoryTile> savedTiles,
            List<string> savedEliminatedFactionIds)
        {
            if (savedWidth < 16 || savedHeight < 16 || savedWidth > int.MaxValue / savedHeight ||
                savedFactionIds == null || savedFactionIds.Count < 2 || savedFactionIds.Count > 100 ||
                savedTiles == null || savedTiles.Count != savedWidth * savedHeight) return false;
            var ids = new HashSet<string>();
            for (int i = 0; i < savedFactionIds.Count; i++)
                if (string.IsNullOrEmpty(savedFactionIds[i]) || !ids.Add(savedFactionIds[i])) return false;
            var eliminated = new HashSet<string>();
            if (savedEliminatedFactionIds != null)
                for (int i = 0; i < savedEliminatedFactionIds.Count; i++)
                    if (string.IsNullOrEmpty(savedEliminatedFactionIds[i]) ||
                        !ids.Contains(savedEliminatedFactionIds[i]) ||
                        !eliminated.Add(savedEliminatedFactionIds[i])) return false;
            var capitals = new HashSet<string>();
            var heirlooms = new HashSet<string>();
            var imperialHeirlooms = new HashSet<string>();
            var copy = new List<PrototypeTerritoryTile>(savedTiles.Count);
            for (int i = 0; i < savedTiles.Count; i++)
            {
                PrototypeTerritoryTile t = savedTiles[i];
                int x = i % savedWidth, z = i / savedWidth;
                if (t == null || t.x != x || t.z != z || t.terrainClass < 0 || t.terrainClass > 3 || t.claimedTurn < 0 ||
                    t.garrisonSpearmen < 0 || t.garrisonArchers < 0 || t.garrisonCavalry < 0 ||
                    t.garrisonRams < 0 || t.garrisonCatapults < 0 ||
                    t.wallLevel < 0 || t.buildingLevel < 0 || t.wallLevel > 20 ||
                    t.buildingLevel > 20 || t.loyalty < 0 || t.loyalty > 100 ||
                    t.settlementTier < 0 || t.settlementTier > 4 || t.settlementPopulation < 0 ||
                    t.settlementProsperity < 0 || t.settlementProsperity > 100 ||
                    t.settlementSpecialization < -1 || t.settlementSpecialization > 4 ||
                    t.settlementDevelopmentLevel < 0 || t.settlementDevelopmentLevel > 5 ||
                    t.farmLevel < 0 || t.farmLevel > 5 || t.lumberyardLevel < 0 || t.lumberyardLevel > 5 ||
                    t.quarryLevel < 0 || t.quarryLevel > 5 || t.mineLevel < 0 || t.mineLevel > 5 ||
                    t.marketLevel < 0 || t.marketLevel > 5 || t.pastureLevel < 0 || t.pastureLevel > 5 ||
                    t.barracksLevel < 0 || t.barracksLevel > 5 || t.cavalryStableLevel < 0 || t.cavalryStableLevel > 5 ||
                    t.workshopLevel < 0 || t.workshopLevel > 5 || t.smithyLevel < 0 || t.smithyLevel > 5 ||
                    t.lordCastleLevel < 0 || t.lordCastleLevel > 5 ||
                    !IsValidConstructionQueue(t) ||
                    t.resourceWood < 0 || t.resourceStone < 0 || t.resourceIron < 0 || t.resourceFood < 0 ||
                    t.fractionalWood < 0f || t.fractionalStone < 0f || t.fractionalIron < 0f || t.fractionalFood < 0f ||
                    t.fractionalWood >= 1f || t.fractionalStone >= 1f || t.fractionalIron >= 1f || t.fractionalFood >= 1f ||
                    !IsValidMarketTransportOrders(t.marketTransportOrders) ||
                    (!string.IsNullOrEmpty(t.ownerFactionId) && !ids.Contains(t.ownerFactionId)) ||
                    (t.isCapital && (!t.isLand || string.IsNullOrEmpty(t.ownerFactionId) ||
                     !capitals.Add(t.ownerFactionId))) || (!t.isLand && !string.IsNullOrEmpty(t.ownerFactionId)) ||
                    (!string.IsNullOrEmpty(t.familyHeirloomId) && !heirlooms.Add(t.familyHeirloomId)) ||
                    (string.IsNullOrEmpty(t.familyHeirloomId) && !string.IsNullOrEmpty(t.heirloomOwnerFactionId)) ||
                    (!string.IsNullOrEmpty(t.heirloomOwnerFactionId) && t.heirloomOwnerFactionId != t.ownerFactionId) ||
                    (!string.IsNullOrEmpty(t.imperialHeirloomId) && !imperialHeirlooms.Add(t.imperialHeirloomId)) ||
                    (string.IsNullOrEmpty(t.imperialHeirloomId) && !string.IsNullOrEmpty(t.imperialHeirloomOwnerFactionId)) ||
                    (!string.IsNullOrEmpty(t.imperialHeirloomOwnerFactionId) &&
                     t.imperialHeirloomOwnerFactionId != t.ownerFactionId))
                    return false;
                copy.Add(new PrototypeTerritoryTile {
                    x=t.x, z=t.z, isLand=t.isLand, terrainClass=t.terrainClass,
                    ownerFactionId=t.ownerFactionId, isCapital=t.isCapital, claimedTurn=t.claimedTurn,
                    garrisonSpearmen=t.garrisonSpearmen, garrisonArchers=t.garrisonArchers,
                    garrisonCavalry=t.garrisonCavalry, garrisonRams=t.garrisonRams,
                    garrisonCatapults=t.garrisonCatapults,
                    wallLevel=t.wallLevel, buildingLevel=t.buildingLevel, loyalty=t.loyalty,
                    settlementId=t.settlementId, settlementTier=t.settlementTier,
                    settlementPopulation=t.settlementPopulation, settlementProsperity=t.settlementProsperity,
                    settlementSpecialization=t.settlementSpecialization,
                    settlementDevelopmentLevel=t.settlementDevelopmentLevel,
                    farmLevel=t.farmLevel, lumberyardLevel=t.lumberyardLevel, quarryLevel=t.quarryLevel,
                    barracksLevel=t.barracksLevel, cavalryStableLevel=t.cavalryStableLevel,
                    workshopLevel=t.workshopLevel, smithyLevel=t.smithyLevel, lordCastleLevel=t.lordCastleLevel,
                    mineLevel=t.mineLevel, marketLevel=t.marketLevel, pastureLevel=t.pastureLevel,
                    constructionQueue=CopyConstructionQueue(t.constructionQueue),
                    resourceWood=t.resourceWood, resourceStone=t.resourceStone, resourceIron=t.resourceIron, resourceFood=t.resourceFood,
                    fractionalWood=t.fractionalWood, fractionalStone=t.fractionalStone, fractionalIron=t.fractionalIron, fractionalFood=t.fractionalFood,
                    marketTransportOrders=CopyMarketTransportOrders(t.marketTransportOrders),
                    familyHeirloomId=t.familyHeirloomId,
                    heirloomOwnerFactionId=t.heirloomOwnerFactionId, imperialHeirloomId=t.imperialHeirloomId,
                    imperialHeirloomOwnerFactionId=t.imperialHeirloomOwnerFactionId
                });
            }
            if (capitals.Count != ids.Count - eliminated.Count ||
                (heirlooms.Count != 0 && heirlooms.Count != 20) ||
                (imperialHeirlooms.Count != 0 && imperialHeirlooms.Count != 6)) return false;
            var candidateWorld = new PrototypeTerritoryWorld {
                width=savedWidth, height=savedHeight, seed=savedSeed, turn=PrototypeMathf.Max(0, savedTurn),
                factionIds=new List<string>(savedFactionIds),
                eliminatedFactionIds=new List<string>(eliminated), tiles=copy
            };
            if (heirlooms.Count == 0 && !candidateWorld.PlaceFamilyHeirloomSites()) return false;
            if (imperialHeirlooms.Count == 0 && !candidateWorld.PlaceImperialHeirloomSites()) return false;
            if (!candidateWorld.IsLandmassConnected()) return false;
            for (int i = 0; i < candidateWorld.factionIds.Count; i++)
            {
                string factionId = candidateWorld.factionIds[i];
                if (candidateWorld.IsFactionEliminated(factionId))
                {
                    if (candidateWorld.CountOwnedTiles(factionId) != 0 || capitals.Contains(factionId)) return false;
                }
                else if (!candidateWorld.HasConnectedOwnership(factionId)) return false;
            }
            width=candidateWorld.width; height=candidateWorld.height; seed=candidateWorld.seed; turn=candidateWorld.turn;
            factionIds=candidateWorld.factionIds;
            eliminatedFactionIds=candidateWorld.eliminatedFactionIds;
            tiles=candidateWorld.tiles;
            return true;
        }

        public string GetSummary()
        {
            int claimedHeirlooms = 0, claimedImperial = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i] == null) continue;
                if (!string.IsNullOrEmpty(tiles[i].heirloomOwnerFactionId)) claimedHeirlooms++;
                if (!string.IsNullOrEmpty(tiles[i].imperialHeirloomOwnerFactionId)) claimedImperial++;
            }
            return width + "x" + height + " TERRITORY  |  LAND " + CountLandTiles() +
                "  |  UNCLAIMED " + CountUnclaimedLand() + "  |  FAMILY " + claimedHeirlooms + "/20" +
                "  |  IMPERIAL " + claimedImperial + "/6  |  FACTIONS " + factionIds.Count;
        }
    }
}
