using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Eldoria.WorldPrototype;

namespace Eldoria.Editor
{
    public static class PrototypeTerritoryWorldValidation
    {
        [MenuItem("Eldoria/Validation/Run Territory Expansion Checks")]
        public static void Run()
        {
            const int width = 64, height = 64, seed = 271828;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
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
                Check(world.CountOwnedTiles(ids[i]) == 1 &&
                    world.CountOwnedSettlements(ids[i]) == 1 &&
                    IsOwnedRealmConnected(world, ids[i]),
                    "Each sovereign begins with exactly one capital tile; expansion is earned through campaign commands");
                PrototypeTerritoryTile capitalTile = FindCapital(world, ids[i]);
                Check(capitalTile != null && capitalTile.terrainClass != 3 &&
                    balance.capitalStartingSpearmen == 5 && balance.capitalStartingArchers == 0 &&
                    capitalTile.garrisonSpearmen == balance.capitalStartingSpearmen &&
                    capitalTile.garrisonArchers == balance.capitalStartingArchers &&
                    capitalTile.garrisonCavalry == 0 && capitalTile.garrisonRams == 0 &&
                    capitalTile.garrisonCatapults == 0 &&
                    world.GetFactionGarrisonForceSnapshot(ids[i]).Total == balance.capitalStartingSpearmen &&
                    capitalTile.farmLevel == 2 && capitalTile.lumberyardLevel == 0 &&
                 capitalTile.quarryLevel == 0 && capitalTile.mineLevel == 0 &&
                 capitalTile.marketLevel == 0 && capitalTile.pastureLevel == 0 &&
                 capitalTile.settlementSpecialization == -1 &&
                 capitalTile.wallLevel == balance.capitalMinimumWallLevel &&
                    capitalTile.buildingLevel == balance.capitalMinimumBuildingLevel && capitalTile.loyalty == 100 &&
                    FindSettlement(world, "TOWN_" + ids[i]) == null,
                    "Starting realms have one capital and no automatically generated second town");
                int provinceTileTotal = 0;
                for (int province = 0; province < 9; province++)
                    provinceTileTotal += world.CountOwnedTilesInRegion(ids[i], province);
                Check(provinceTileTotal == 1,
                    "Economic province ownership counts reconcile to the realm's actual tiles");
            }
            Check(sameCapitals, "Capital placement is deterministic for a fixed seed");

            int neutralCount = world.CountNeutralSettlements();
            var settlementIds = new HashSet<string>();
            bool uniqueSettlementIds = true;
            for (int settlementIndex = 0; settlementIndex < world.tiles.Count; settlementIndex++)
            {
                PrototypeTerritoryTile settlementTile = world.tiles[settlementIndex];
                if (settlementTile == null || string.IsNullOrEmpty(settlementTile.settlementId)) continue;
                if (!settlementIds.Add(settlementTile.settlementId)) uniqueSettlementIds = false;
            }
            bool neutralSitesDeterministic = uniqueSettlementIds &&
                neutralCount == ids.Count + 20 &&
                duplicate.CountNeutralSettlements() == neutralCount;
            int neutralMinX = width, neutralMinZ = height, neutralMaxX = -1, neutralMaxZ = -1;
            PrototypeTerritoryTile neutralProbe = null;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || string.IsNullOrEmpty(tile.settlementId) ||
                    tile.settlementId.IndexOf("NEUTRAL_VILLAGE_", StringComparison.Ordinal) != 0)
                    continue;
                PrototypeTerritoryTile duplicateTile = duplicate.GetTile(tile.x, tile.z);
                if (duplicateTile == null || duplicateTile.settlementId != tile.settlementId ||
                    !string.IsNullOrEmpty(tile.ownerFactionId) || tile.settlementTier != 1 ||
                    tile.terrainClass == 3 || tile.settlementSpecialization != -1)
                    neutralSitesDeterministic = false;
                neutralMinX = Math.Min(neutralMinX, tile.x);
                neutralMinZ = Math.Min(neutralMinZ, tile.z);
                neutralMaxX = Math.Max(neutralMaxX, tile.x);
                neutralMaxZ = Math.Max(neutralMaxZ, tile.z);
                if (neutralProbe == null) neutralProbe = tile;
            }
            Check(neutralSitesDeterministic &&
                neutralMaxX - neutralMinX >= width / 2 &&
                neutralMaxZ - neutralMinZ >= height / 2,
                "Neutral villages are unowned, spread across the map, and deterministic for a fixed seed");

            bool neutralVillageCanBeClaimed = false;
            if (neutralProbe != null)
            {
                PrototypeTerritoryTile duplicateProbe = duplicate.GetTile(neutralProbe.x, neutralProbe.z);
                bool connectedFrontierPrepared = PrepareConnectedPathToSettlement(
                    duplicate, "PLAYER", duplicateProbe);
                neutralVillageCanBeClaimed = connectedFrontierPrepared &&
                    duplicate.TryClaimTile("PLAYER", neutralProbe.x, neutralProbe.z, duplicate.turn) &&
                    duplicateProbe.ownerFactionId == "PLAYER" &&
                    !string.IsNullOrEmpty(duplicateProbe.settlementId);
            }
            Check(neutralVillageCanBeClaimed,
                "Claiming a neutral village transfers ownership without deleting its settlement");

            Check(world.HasValidTerritoryOwnership(),
                "Every living starting faction has exactly one capital and connected land ownership");

            var smallScenarioIds = new List<string> { "PLAYER", "AI_001" };
            var smallScenario = new PrototypeTerritoryWorld();
            Check(smallScenario.Generate(width, height, seed, smallScenarioIds, land, terrain) &&
                smallScenario.CountOwnedTiles("PLAYER") == 1 &&
                smallScenario.CountOwnedTiles("AI_001") == 1 &&
                smallScenario.CountNeutralSettlements() == 22,
                "Two-faction scenario generates capitals, equal starting realms and neutral villages");

            PrototypeCampaignBalanceSettings originalTerritoryBalance = PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings territoryBalanceProbe = PrototypeCampaignBalanceSettings.CreateDefaults();
            territoryBalanceProbe.garrisonCapacityTier1Base = 20;
            territoryBalanceProbe.garrisonCapacityTier1HardCap = 20;
            territoryBalanceProbe.garrisonCapacityPopulationBonusCap = 0;
            territoryBalanceProbe.garrisonCapacityProsperityBonusCap = 0;
            territoryBalanceProbe.garrisonCapacityDevelopmentBonusPerLevel = 0;
            territoryBalanceProbe.garrisonCapacityMilitaryWorksBonusCap = 0;
            territoryBalanceProbe.facilityFarmHourlyYield = 7;
            PrototypeCampaignBalanceSettings.Current = territoryBalanceProbe;
            var capacityProbeTile = new PrototypeTerritoryTile {
                settlementId="BALANCE_PROBE", settlementTier=1, settlementPopulation=0,
                settlementProsperity=0, settlementDevelopmentLevel=0, buildingLevel=0
            };
            bool capacityUsesBalance = world.GetSettlementGarrisonCapacity(capacityProbeTile) == 20;
            PrototypeTerritoryTile yieldProbeTile = FindCapital(world, "PLAYER");
            int savedFarm = yieldProbeTile == null ? 0 : yieldProbeTile.farmLevel;
            int savedPasture = yieldProbeTile == null ? 0 : yieldProbeTile.pastureLevel;
            if (yieldProbeTile != null) { yieldProbeTile.farmLevel = 1; yieldProbeTile.pastureLevel = 0; }
            PrototypeResourceBundle tunedFacilityYield = yieldProbeTile == null
                ? new PrototypeResourceBundle()
                : world.GetSettlementFacilityHourlyProduction("PLAYER", yieldProbeTile.x, yieldProbeTile.z);
            bool facilityYieldUsesBalance = yieldProbeTile != null && tunedFacilityYield.food == 7;
            if (yieldProbeTile != null) { yieldProbeTile.farmLevel = savedFarm; yieldProbeTile.pastureLevel = savedPasture; }
            PrototypeCampaignBalanceSettings.Current = originalTerritoryBalance;
            Check(capacityUsesBalance && facilityYieldUsesBalance,
                "Settlement garrison capacity and facility production both read editable balance settings");

            var foundingPreviewWorld = new PrototypeTerritoryWorld();
            bool foundingPreviewGenerated = foundingPreviewWorld.Generate(
                width, height, seed, ids, land, terrain);
            // Settlement founding is a later expansion action, not a free starting
            // entitlement. Supply one owned non-capital site for this focused preview test.
            PrototypeTerritoryTile foundingCapital = foundingPreviewGenerated
                ? FindCapital(foundingPreviewWorld, "PLAYER") : null;
            if (foundingCapital != null)
            {
                PrototypeTerritoryTile[] adjacentSites = {
                    foundingPreviewWorld.GetTile(foundingCapital.x - 1, foundingCapital.z),
                    foundingPreviewWorld.GetTile(foundingCapital.x + 1, foundingCapital.z),
                    foundingPreviewWorld.GetTile(foundingCapital.x, foundingCapital.z - 1),
                    foundingPreviewWorld.GetTile(foundingCapital.x, foundingCapital.z + 1)
                };
                for (int i = 0; i < adjacentSites.Length; i++)
                {
                    PrototypeTerritoryTile site = adjacentSites[i];
                    if (site == null || !site.isLand ||
                        !string.IsNullOrEmpty(site.ownerFactionId) ||
                        !string.IsNullOrEmpty(site.settlementId) ||
                        !string.IsNullOrEmpty(site.familyHeirloomId) ||
                        !string.IsNullOrEmpty(site.imperialHeirloomId)) continue;
                    site.ownerFactionId = "PLAYER";
                    site.claimedTurn = foundingPreviewWorld.turn;
                    break;
                }
            }
            PrototypeTerritoryTile foundingPreview = foundingPreviewGenerated
                ? foundingPreviewWorld.GetSettlementEstablishmentCandidate("PLAYER", -1,
                    foundingPreviewWorld.turn) : null;
            int predictedSpecialization = foundingPreviewWorld.GetSettlementSpecializationPreview(
                foundingPreview);
            PrototypeTerritoryTile foundedPreview = null;
            bool foundingPreviewMatches = foundingPreview != null &&
                foundingPreviewWorld.TryEstablishSettlement("PLAYER", foundingPreviewWorld.turn,
                    out foundedPreview) && ReferenceEquals(foundingPreview, foundedPreview) &&
                predictedSpecialization == -1 &&
                foundedPreview.settlementTier == balance.startingSettlementTier &&
                foundedPreview.settlementPopulation == balance.startingSettlementPopulation &&
                foundedPreview.settlementSpecialization == -1 && foundedPreview.farmLevel == 1 &&
                foundedPreview.lumberyardLevel == 0 && foundedPreview.quarryLevel == 0 &&
                foundedPreview.mineLevel == 0 && foundedPreview.marketLevel == 0 &&
                foundedPreview.pastureLevel == 0;
            Check(foundingPreviewMatches,
                "Player settlement preview identifies the exact deterministic tile used by the founding command");
            Check(foundingPreviewWorld.GetSettlementEstablishmentCandidate("UNKNOWN") == null &&
                foundingPreviewWorld.GetSettlementEstablishmentCandidate("PLAYER", -2) == null,
                "Settlement founding preview rejects unknown factions and invalid region filters");

            List<int> playerFrontierRegions = world.GetFactionUnclaimedFrontierRegions("PLAYER");
            var expectedFrontierRegions = new bool[PrototypeTerritoryWorld.StrategicRegionCount];
            int[] frontierOffsetX = { -1, 1, 0, 0 };
            int[] frontierOffsetZ = { 0, 0, -1, 1 };
            for (int tileIndex = 0; tileIndex < world.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile ownedTile = world.tiles[tileIndex];
                if (ownedTile == null || !ownedTile.isLand || ownedTile.ownerFactionId != "PLAYER")
                    continue;
                for (int direction = 0; direction < frontierOffsetX.Length; direction++)
                {
                    PrototypeTerritoryTile neighbor = world.GetTile(
                        ownedTile.x + frontierOffsetX[direction],
                        ownedTile.z + frontierOffsetZ[direction]);
                    if (neighbor == null || !neighbor.isLand ||
                        !string.IsNullOrEmpty(neighbor.ownerFactionId)) continue;
                    int adjacentRegion = world.GetRegionIndex(neighbor.x, neighbor.z);
                    if (adjacentRegion >= 0 &&
                        adjacentRegion < PrototypeTerritoryWorld.StrategicRegionCount)
                        expectedFrontierRegions[adjacentRegion] = true;
                }
            }
            bool frontierRegionsMatch = playerFrontierRegions != null;
            int expectedFrontierRegionCount = 0;
            for (int regionIndex = 0;
                regionIndex < PrototypeTerritoryWorld.StrategicRegionCount; regionIndex++)
            {
                if (expectedFrontierRegions[regionIndex]) expectedFrontierRegionCount++;
                bool listed = playerFrontierRegions != null &&
                    playerFrontierRegions.Contains(regionIndex);
                if (listed != expectedFrontierRegions[regionIndex]) frontierRegionsMatch = false;
            }
            bool frontierOrderingStable = true;
            for (int frontierIndex = 1;
                playerFrontierRegions != null && frontierIndex < playerFrontierRegions.Count;
                frontierIndex++)
                if (playerFrontierRegions[frontierIndex - 1] >=
                    playerFrontierRegions[frontierIndex]) frontierOrderingStable = false;
            Check(frontierRegionsMatch && frontierOrderingStable &&
                playerFrontierRegions.Count == expectedFrontierRegionCount &&
                world.GetFactionUnclaimedFrontierRegions("UNKNOWN").Count == 0 &&
                world.GetFactionUnclaimedFrontierRegions(string.Empty).Count == 0,
                "Faction frontier region queries match adjacent unowned land and return unique ordered regions");
            var economicFacilityTreasury = new PrototypeResourceBundle {
                wood=100, stone=100, iron=100, food=500, gold=100
            };
            int economicFacilityChoice = world.GetFactionBestEconomicFacilityType(
                "PLAYER", economicFacilityTreasury, 0);
            Check(economicFacilityChoice >= 0 && economicFacilityChoice <= 5 &&
                world.TryFindFacilityConstructionSite("PLAYER", economicFacilityChoice, out _) &&
                world.GetFactionBestEconomicFacilityType("UNKNOWN", economicFacilityTreasury, 0) == -1 &&
                world.GetFactionBestEconomicFacilityType("PLAYER", null, 0) == -1,
                "Economic facility planning selects an affordable owned settlement site and rejects invalid inputs");
            var specialistPlanningWorld = new PrototypeTerritoryWorld();
            bool specialistPlanningGenerated = specialistPlanningWorld.Generate(
                width, height, seed, ids, land, terrain);
            PrototypeTerritoryTile specialistCapital = specialistPlanningGenerated
                ? FindCapital(specialistPlanningWorld, "PLAYER") : null;
            PrototypeTerritoryTile specialistTown = null;
            if (specialistPlanningGenerated && specialistCapital != null)
            {
                // The generator no longer grants a free second holding. This fixture
                // explicitly supplies the additional owned settlement used by the test.
                PrototypeTerritoryTile[] adjacentSites = {
                    specialistPlanningWorld.GetTile(specialistCapital.x - 1, specialistCapital.z),
                    specialistPlanningWorld.GetTile(specialistCapital.x + 1, specialistCapital.z),
                    specialistPlanningWorld.GetTile(specialistCapital.x, specialistCapital.z - 1),
                    specialistPlanningWorld.GetTile(specialistCapital.x, specialistCapital.z + 1)
                };
                for (int i = 0; i < adjacentSites.Length; i++)
                {
                    PrototypeTerritoryTile candidate = adjacentSites[i];
                    if (candidate == null || !candidate.isLand ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        !string.IsNullOrEmpty(candidate.settlementId) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId)) continue;
                    specialistTown = candidate;
                    specialistTown.ownerFactionId = "PLAYER";
                    specialistTown.claimedTurn = specialistPlanningWorld.turn;
                    specialistTown.settlementId = "TEST_PLAYER_FARM_TOWN";
                    specialistTown.settlementTier = 2;
                    specialistTown.settlementPopulation = 2500;
                    specialistTown.settlementProsperity = 65;
                    specialistTown.settlementDevelopmentLevel = 3;
                    break;
                }
            }
            if (specialistCapital != null && specialistTown != null)
            {
                specialistCapital.settlementSpecialization = 1;
                specialistCapital.farmLevel = 1;
                specialistCapital.settlementTier = 4;
                specialistCapital.settlementPopulation = 15000;
                specialistCapital.settlementProsperity = 95;
                specialistCapital.settlementDevelopmentLevel = 5;
                specialistTown.settlementSpecialization = 0;
                specialistTown.farmLevel = 1;
                specialistTown.settlementTier = 2;
                specialistTown.settlementPopulation = 2500;
                specialistTown.settlementProsperity = 65;
                specialistTown.settlementDevelopmentLevel = 3;
            }
            PrototypeTerritoryTile matureFarmSite;
            bool maturityWins = specialistPlanningGenerated &&
                specialistPlanningWorld.TryFindFacilityConstructionSite(
                    "PLAYER", 0, out matureFarmSite) &&
                matureFarmSite == specialistCapital;
            Check(maturityWins,
                "Facility site planning ignores legacy terrain specialization and prioritizes settlement maturity, prosperity, and development");
            PrototypeTerritoryTile queuedEconomicSite;
            bool economicSiteAvailable = world.TryFindFacilityConstructionSite(
                "PLAYER", economicFacilityChoice, out queuedEconomicSite);
            bool economicOrderQueued = economicSiteAvailable && world.TryEnqueueFacilityConstruction(
                "PLAYER", queuedEconomicSite.x, queuedEconomicSite.z, economicFacilityChoice,
                PrototypeCampaignFacilityRules.ConstructionWorkHours, out _);
            Check(economicOrderQueued &&
                world.GetFactionBestEconomicFacilityType("PLAYER", economicFacilityTreasury, 0) !=
                    economicFacilityChoice,
                "Economic facility planning avoids duplicating an investment already in the settlement queue");
            int preferredEconomicRegion = world.GetFactionBestEconomicFrontierRegion("PLAYER");
            Check(preferredEconomicRegion >= 0 && playerFrontierRegions.Contains(preferredEconomicRegion) &&
                world.GetFactionBestEconomicFrontierRegion("UNKNOWN") == -1 &&
                world.GetFactionBestEconomicFrontierRegion(string.Empty) == -1,
                "Economic frontier planning chooses only a reachable unclaimed region and rejects invalid factions");
            // Capital-loss probe: the defeated realm must inherit a complete capital,
            // not merely an isCapital flag on an undeveloped tile.
            var captureProbe = new PrototypeTerritoryWorld();
            bool captureWorldGenerated = captureProbe.Generate(width, height, seed, ids, land, terrain);
            Check(captureWorldGenerated,
                "Capital succession uses a canonical 45-faction territory world");
            if (!captureWorldGenerated) return;
            bool captureFrontPrepared = PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(
                captureProbe, "PLAYER", "AI_001");
            Check(captureFrontPrepared,
                "Capital succession fixture preserves connected realms and a legal shared frontier");
            if (!captureFrontPrepared) return;
            PrototypeTerritoryTile defeatedCapitalProbe = FindCapital(captureProbe, "AI_001");
            PrototypeTerritoryTile replacementCapitalProbe = null;
            if (defeatedCapitalProbe != null)
            {
                // Mirror the production succession selector: settlements are preferred,
                // then the nearest eligible holding wins. The old fixture simply chose
                // the first tile in storage order, which was not necessarily promoted.
                int bestReplacementScore = int.MinValue;
                for (int i = 0; i < captureProbe.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = captureProbe.tiles[i];
                    if (candidate == null || candidate.ownerFactionId != "AI_001" ||
                        candidate == defeatedCapitalProbe) continue;
                    int settlementBonus = string.IsNullOrEmpty(candidate.settlementId) ? 0 : 10000;
                    int distancePenalty = PrototypeMathf.Abs(candidate.x - defeatedCapitalProbe.x) +
                        PrototypeMathf.Abs(candidate.z - defeatedCapitalProbe.z);
                    int score = settlementBonus - distancePenalty;
                    if (score > bestReplacementScore)
                    {
                        bestReplacementScore = score;
                        replacementCapitalProbe = candidate;
                    }
                }
                if (replacementCapitalProbe != null)
                {
                    replacementCapitalProbe.settlementId = "TEST_SUCCESSOR_AI_001";
                    replacementCapitalProbe.settlementTier = 2;
                    replacementCapitalProbe.settlementPopulation = 2500;
                    replacementCapitalProbe.settlementProsperity = 65;
                    replacementCapitalProbe.settlementDevelopmentLevel = 2;
                }
            }
            bool captureProbeEliminated = false;
            bool replacementCaptureSucceeded = defeatedCapitalProbe != null &&
                captureProbe.TryCaptureCapital("AI_001", "PLAYER",
                    defeatedCapitalProbe.x, defeatedCapitalProbe.z, out captureProbeEliminated);
            Check(replacementCaptureSucceeded && !captureProbeEliminated &&
                replacementCapitalProbe != null && replacementCapitalProbe.isCapital &&
                replacementCapitalProbe.settlementTier == 4 &&
                replacementCapitalProbe.settlementPopulation >= balance.capitalMinimumPopulation &&
                replacementCapitalProbe.settlementProsperity >= balance.successorCapitalMinimumProsperity &&
                replacementCapitalProbe.settlementDevelopmentLevel >= balance.successorCapitalMinimumDevelopment &&
                replacementCapitalProbe.garrisonSpearmen >= balance.successorCapitalMinimumSpearmen &&
                replacementCapitalProbe.garrisonArchers >= balance.successorCapitalMinimumArchers &&
                replacementCapitalProbe.wallLevel >= balance.capitalMinimumWallLevel &&
                replacementCapitalProbe.buildingLevel >= balance.capitalMinimumBuildingLevel,
                "A realm that loses its capital promotes its replacement into a fully developed capital");
            Check(captureProbe.HasValidTerritoryOwnership(),
                "Capital succession preserves connected ownership and exactly one capital per living realm");
            var restoredCaptureProbe = new PrototypeTerritoryWorld();
            bool restoredCapture = restoredCaptureProbe.Restore(captureProbe.width, captureProbe.height,
                captureProbe.seed, captureProbe.turn, new List<string>(captureProbe.factionIds),
                captureProbe.CreateSaveCopy());
            Check(restoredCapture,
                "Capital succession world can be restored from its saved territory snapshot");
            PrototypeTerritoryTile restoredReplacementCapital = restoredCapture && replacementCapitalProbe != null
                ? restoredCaptureProbe.GetTile(replacementCapitalProbe.x, replacementCapitalProbe.z) : null;
            Check(restoredReplacementCapital != null && restoredReplacementCapital.isCapital &&
                restoredReplacementCapital.ownerFactionId == "AI_001" &&
                restoredReplacementCapital.settlementTier == 4 &&
                restoredReplacementCapital.settlementPopulation >= balance.capitalMinimumPopulation &&
                restoredReplacementCapital.settlementProsperity >= balance.successorCapitalMinimumProsperity &&
                restoredReplacementCapital.settlementDevelopmentLevel >= balance.successorCapitalMinimumDevelopment &&
                restoredReplacementCapital.garrisonSpearmen >= balance.successorCapitalMinimumSpearmen &&
                restoredReplacementCapital.garrisonArchers >= balance.successorCapitalMinimumArchers &&
                restoredReplacementCapital.wallLevel >= 2 &&
                restoredReplacementCapital.buildingLevel >= 2 &&
                restoredCaptureProbe.HasValidTerritoryOwnership(),
                "Replacement capital development and realm integrity survive territory save and restore");
            // The current world-generation contract deliberately gives every
            // sovereign only its capital. Build a two-tile AI chain in an isolated
            // copy before probing disconnected ownership; never assume free holdings.
            var integrityWorld = new PrototypeTerritoryWorld();
            bool integrityWorldRestored = integrityWorld.Restore(world.width, world.height,
                world.seed, world.turn, new List<string>(world.factionIds),
                world.CreateSaveCopy(), world.CreateEliminatedFactionSaveCopy());
            PrototypeTerritoryTile integrityCapital = integrityWorldRestored
                ? FindCapital(integrityWorld, "AI_001") : null;
            PrototypeTerritoryTile integrityBridge = null;
            PrototypeTerritoryTile integrityTail = null;
            if (integrityCapital != null)
            {
                PrototypeTerritoryTile[] integrityNeighbors = {
                    integrityWorld.GetTile(integrityCapital.x - 1, integrityCapital.z),
                    integrityWorld.GetTile(integrityCapital.x + 1, integrityCapital.z),
                    integrityWorld.GetTile(integrityCapital.x, integrityCapital.z - 1),
                    integrityWorld.GetTile(integrityCapital.x, integrityCapital.z + 1)
                };
                for (int n = 0; n < integrityNeighbors.Length && integrityBridge == null; n++)
                {
                    PrototypeTerritoryTile candidate = integrityNeighbors[n];
                    if (candidate == null || !candidate.isLand || !string.IsNullOrEmpty(candidate.ownerFactionId))
                        continue;
                    PrototypeTerritoryTile[] next = {
                        integrityWorld.GetTile(candidate.x - 1, candidate.z),
                        integrityWorld.GetTile(candidate.x + 1, candidate.z),
                        integrityWorld.GetTile(candidate.x, candidate.z - 1),
                        integrityWorld.GetTile(candidate.x, candidate.z + 1)
                    };
                    for (int k = 0; k < next.Length; k++)
                        if (next[k] != null && next[k].isLand && next[k] != integrityCapital &&
                            PrototypeMathf.Abs(next[k].x - integrityCapital.x) +
                                PrototypeMathf.Abs(next[k].z - integrityCapital.z) > 1 &&
                            string.IsNullOrEmpty(next[k].ownerFactionId))
                        { integrityBridge = candidate; integrityTail = next[k]; break; }
                }
            }
            bool integrityChainBuilt = integrityBridge != null && integrityTail != null &&
                integrityWorld.TryClaimTile("AI_001", integrityBridge.x, integrityBridge.z, integrityWorld.turn) &&
                integrityWorld.TryClaimTile("AI_001", integrityTail.x, integrityTail.z, integrityWorld.turn);
            if (integrityChainBuilt) integrityBridge.ownerFactionId = "PLAYER";
            Check(integrityChainBuilt && !integrityWorld.HasValidTerritoryOwnership(),
                "Territory integrity validation detects disconnected or invalid faction ownership");
            if (integrityChainBuilt) integrityBridge.ownerFactionId = "AI_001";
            Check(integrityChainBuilt && integrityWorld.HasValidTerritoryOwnership(),
                "Territory integrity validation recovers after the ownership record is restored");
            if (integrityChainBuilt && integrityTail != null)
            {
                integrityTail.isCapital = true;
                Check(!integrityWorld.HasValidFactionTerritory("AI_001"),
                    "Territory integrity validation rejects multiple capitals for one faction");
                integrityTail.isCapital = false;
                bool wasLand = integrityTail.isLand;
                integrityTail.isLand = false;
                Check(!integrityWorld.HasValidFactionTerritory("AI_001"),
                    "Territory integrity validation rejects ownership of non-land tiles");
                integrityTail.isLand = wasLand;
            }
            Check(integrityChainBuilt && integrityWorld.HasValidTerritoryOwnership() &&
                world.HasValidTerritoryOwnership(),
                "Territory integrity validation remains valid after probe data is restored");
            Check(world.CountFamilyHeirloomSites() == 20,
                "Twenty unique neutral family-heirloom villages are seeded across the continent");
            Check(world.CountImperialHeirloomSites() == 6,
                "Six ancient imperial heirloom ruins are seeded for King progression");
            PrototypeResourceBundle startingYield = world.GetHourlyProduction("AI_001");
            Check(startingYield.food >= 2 && startingYield.gold >= 1 &&
                startingYield.wood + startingYield.stone + startingYield.iron > 0,
                "The single starting capital and its owned terrain provide recurring food, gold, and material income");
            PrototypeTerritoryTile productionProbe = FindCapital(world, "AI_001");
            PrototypeResourceBundle yieldWithLegacyField = world.GetHourlyProduction("AI_001");
            int savedProductionSpecialization = productionProbe == null ? -1 : productionProbe.settlementSpecialization;
            if (productionProbe != null) productionProbe.settlementSpecialization = 2;
            PrototypeResourceBundle yieldWithOldSpecialization = world.GetHourlyProduction("AI_001");
            Check(productionProbe != null && yieldWithLegacyField != null && yieldWithOldSpecialization != null &&
                yieldWithLegacyField.food == yieldWithOldSpecialization.food &&
                yieldWithLegacyField.wood == yieldWithOldSpecialization.wood &&
                yieldWithLegacyField.stone == yieldWithOldSpecialization.stone &&
                yieldWithLegacyField.iron == yieldWithOldSpecialization.iron &&
                yieldWithLegacyField.gold == yieldWithOldSpecialization.gold,
                "Legacy settlement specialization values no longer affect any hourly production");
            if (productionProbe != null) productionProbe.settlementSpecialization = savedProductionSpecialization;

            // Isolate the growth regression from unrelated balance tuning: one daily
            // growth step must cross both the hamlet-to-town and population-gold
            // thresholds so this assertion can verify both effects deterministically.
            PrototypeCampaignBalanceSettings growthOriginalBalance = PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings growthBalance = PrototypeCampaignBalanceSettings.CreateDefaults();
            growthBalance.hamletToTownPopulation = 1000;
            growthBalance.goldIncomePopulationPerUnit = 1000;
            PrototypeCampaignBalanceSettings.Current = growthBalance;
            string[] growthActors = { "PLAYER", "AI_001" };
            for (int growthActorIndex = 0; growthActorIndex < growthActors.Length; growthActorIndex++)
            {
                string growthActor = growthActors[growthActorIndex];
                var growthProbe = new PrototypeTerritoryWorld();
                bool growthWorldRestored = growthProbe.Restore(world.width, world.height,
                    world.seed, world.turn, new List<string>(world.factionIds),
                    world.CreateSaveCopy(), world.CreateEliminatedFactionSaveCopy());
                PrototypeTerritoryTile growthCapital = growthWorldRestored
                    ? FindCapital(growthProbe, growthActor) : null;
                if (growthCapital != null)
                {
                    growthCapital.settlementTier = 1;
                    growthCapital.settlementPopulation = 999;
                    growthCapital.settlementProsperity = 80;
                    growthCapital.settlementDevelopmentLevel = 1;
                    growthCapital.settlementSpecialization = -1;
                }
                PrototypeResourceBundle yieldBeforeGrowth = growthCapital == null
                    ? new PrototypeResourceBundle()
                    : growthProbe.GetSettlementHourlyProduction(growthActor,
                        growthCapital.x, growthCapital.z);
                bool growthAdvanced = growthCapital != null && growthProbe.AdvanceSettlementGrowth();
                PrototypeResourceBundle yieldAfterGrowth = growthCapital == null
                    ? new PrototypeResourceBundle()
                    : growthProbe.GetSettlementHourlyProduction(growthActor,
                        growthCapital.x, growthCapital.z);
                bool settlementGrowthIncreasedEconomy = growthCapital != null &&
                    growthCapital.settlementPopulation > 999 &&
                    growthCapital.settlementTier == 2 &&
                    growthCapital.settlementDevelopmentLevel >= 4 &&
                    yieldAfterGrowth.gold > yieldBeforeGrowth.gold;
                var growthRoundTrip = new PrototypeTerritoryWorld();
                bool growthRoundTripRestored = growthAdvanced && growthRoundTrip.Restore(
                    growthProbe.width, growthProbe.height, growthProbe.seed, growthProbe.turn,
                    new List<string>(growthProbe.factionIds), growthProbe.CreateSaveCopy(),
                    growthProbe.CreateEliminatedFactionSaveCopy());
                PrototypeTerritoryTile restoredGrowthCapital = growthRoundTripRestored
                    ? growthRoundTrip.GetTile(growthCapital.x, growthCapital.z) : null;
                PrototypeResourceBundle restoredGrowthYield = restoredGrowthCapital == null
                    ? new PrototypeResourceBundle()
                    : growthRoundTrip.GetSettlementHourlyProduction(growthActor,
                        restoredGrowthCapital.x, restoredGrowthCapital.z);
                Check(growthWorldRestored && growthAdvanced && settlementGrowthIncreasedEconomy &&
                    growthRoundTripRestored && restoredGrowthCapital != null &&
                    restoredGrowthCapital.settlementTier == growthCapital.settlementTier &&
                    restoredGrowthCapital.settlementDevelopmentLevel == growthCapital.settlementDevelopmentLevel &&
                    restoredGrowthCapital.settlementPopulation == growthCapital.settlementPopulation &&
                    restoredGrowthYield.food == yieldAfterGrowth.food &&
                    restoredGrowthYield.wood == yieldAfterGrowth.wood &&
                    restoredGrowthYield.stone == yieldAfterGrowth.stone &&
                    restoredGrowthYield.iron == yieldAfterGrowth.iron &&
                    restoredGrowthYield.gold == yieldAfterGrowth.gold,
                    "Daily settlement growth raises " + growthActor +
                    " population, development and tier; population-based gold income and growth survive save/restore");
            }
            PrototypeCampaignBalanceSettings.Current = growthOriginalBalance;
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

            var claimCommandWorldA = new PrototypeTerritoryWorld();
            var claimCommandWorldB = new PrototypeTerritoryWorld();
            bool claimCommandWorldsRestored =
                claimCommandWorldA.Restore(world.width, world.height, world.seed, world.turn,
                    new List<string>(world.factionIds), world.CreateSaveCopy(),
                    world.CreateEliminatedFactionSaveCopy()) &&
                claimCommandWorldB.Restore(world.width, world.height, world.seed, world.turn,
                    new List<string>(world.factionIds), world.CreateSaveCopy(),
                    world.CreateEliminatedFactionSaveCopy());
            int claimWoodCost = PrototypeCampaignCommandExecutor.FrontierClaimWoodCost;
            int claimFoodCost = PrototypeCampaignCommandExecutor.FrontierClaimFoodCost;
            int claimGoldCost = PrototypeCampaignCommandExecutor.FrontierClaimGoldCost;
            var claimTreasuryA = new PrototypeResourceBundle {
                wood=claimWoodCost, food=claimFoodCost, gold=claimGoldCost
            };
            var claimTreasuryB = new PrototypeResourceBundle {
                wood=claimWoodCost, food=claimFoodCost, gold=claimGoldCost
            };
            var claimCommand = new PrototypeCampaignCommand {
                actorFactionId="PLAYER", type=PrototypeCampaignCommandType.ClaimAdjacent
            };
            PrototypeTerritoryTile commandClaimA = null, commandClaimB = null;
            string claimCommandReasonA = string.Empty, claimCommandReasonB = string.Empty;
            int playerTilesBeforeCommandClaim = claimCommandWorldA.CountOwnedTiles("PLAYER");
            bool commandClaimAExecuted = claimCommandWorldsRestored &&
                PrototypeCampaignCommandExecutor.TryExecute(claimCommand, claimTreasuryA, null,
                    claimCommandWorldA, world.turn + 1, out commandClaimA, out claimCommandReasonA);
            bool commandClaimBExecuted = claimCommandWorldsRestored &&
                PrototypeCampaignCommandExecutor.TryExecute(claimCommand, claimTreasuryB, null,
                    claimCommandWorldB, world.turn + 1, out commandClaimB, out claimCommandReasonB);
            Check(commandClaimAExecuted && commandClaimBExecuted && commandClaimA != null &&
                commandClaimB != null && commandClaimA.x == commandClaimB.x &&
                commandClaimA.z == commandClaimB.z && commandClaimA.ownerFactionId == "PLAYER" &&
                claimCommandWorldA.CountOwnedTiles("PLAYER") == playerTilesBeforeCommandClaim + 1 &&
                claimTreasuryA.wood == 0 && claimTreasuryA.food == 0 && claimTreasuryA.gold == 0 &&
                claimTreasuryB.wood == 0 && claimTreasuryB.food == 0 && claimTreasuryB.gold == 0,
                "Shared player and AI frontier claim command applies canonical costs once and selects the same tile deterministically");
            var regionalClaimWorld = new PrototypeTerritoryWorld();
            bool regionalClaimRestored = regionalClaimWorld.Restore(world.width, world.height, world.seed,
                world.turn, new List<string>(world.factionIds), world.CreateSaveCopy(),
                world.CreateEliminatedFactionSaveCopy());
            int preferredClaimRegion = regionalClaimWorld.GetFactionBestEconomicFrontierRegion("PLAYER");
            var regionalClaimTreasury = new PrototypeResourceBundle {
                wood=claimWoodCost, food=claimFoodCost, gold=claimGoldCost
            };
            var regionalClaimCommand = new PrototypeCampaignCommand {
                actorFactionId="PLAYER", type=PrototypeCampaignCommandType.ClaimAdjacent,
                usePreferredFrontierRegion=true, preferredFrontierRegionIndex=preferredClaimRegion
            };
            PrototypeTerritoryTile regionalClaimedTile = null;
            string regionalClaimReason = string.Empty;
            bool regionalClaimExecuted = regionalClaimRestored && preferredClaimRegion >= 0 &&
                PrototypeCampaignCommandExecutor.TryExecute(regionalClaimCommand, regionalClaimTreasury,
                    null, regionalClaimWorld, world.turn + 3, out regionalClaimedTile, out regionalClaimReason);
            Check(regionalClaimExecuted && regionalClaimedTile != null &&
                regionalClaimWorld.GetRegionIndex(regionalClaimedTile.x, regionalClaimedTile.z) == preferredClaimRegion &&
                regionalClaimTreasury.wood == 0 && regionalClaimTreasury.food == 0 &&
                regionalClaimTreasury.gold == 0,
                "Shared campaign claim command honors an AI-selected economic frontier region while charging canonical costs");

            // Keep every resource exactly affordable except one configured positive cost.
            var insufficientClaimTreasury = new PrototypeResourceBundle {
                wood=claimWoodCost, food=claimFoodCost, gold=claimGoldCost
            };
            if (claimWoodCost > 0) insufficientClaimTreasury.wood--;
            else if (claimFoodCost > 0) insufficientClaimTreasury.food--;
            else if (claimGoldCost > 0) insufficientClaimTreasury.gold--;
            bool hasClaimShortage = claimWoodCost > 0 || claimFoodCost > 0 || claimGoldCost > 0;
            int rejectedWoodBefore = insufficientClaimTreasury.wood;
            int rejectedFoodBefore = insufficientClaimTreasury.food;
            int rejectedGoldBefore = insufficientClaimTreasury.gold;
            int ownershipBeforeRejectedCommand = claimCommandWorldA.CountOwnedTiles("PLAYER");
            bool rejectedInsufficientClaim = hasClaimShortage &&
                !PrototypeCampaignCommandExecutor.TryExecute(
                    claimCommand, insufficientClaimTreasury, null, claimCommandWorldA, world.turn + 2,
                    out commandClaimA, out claimCommandReasonA);
            Check(rejectedInsufficientClaim && commandClaimA == null &&
                claimCommandWorldA.CountOwnedTiles("PLAYER") == ownershipBeforeRejectedCommand &&
                insufficientClaimTreasury.wood == rejectedWoodBefore &&
                insufficientClaimTreasury.food == rejectedFoodBefore &&
                insufficientClaimTreasury.gold == rejectedGoldBefore,
                "Shared frontier claim rejects a configured resource shortage without changing ownership or treasury");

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
            Check(restoredCapital != null && restoredCapital.garrisonSpearmen == balance.capitalStartingSpearmen &&
                restoredCapital.garrisonArchers == balance.capitalStartingArchers &&
                restoredCapital.wallLevel == balance.capitalMinimumWallLevel &&
                restoredCapital.buildingLevel == balance.capitalMinimumBuildingLevel && restoredCapital.loyalty == 100,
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
                        if (boundaryWorld.CountOwnedTiles(boundaryIds[i]) != 1 ||
                            FindCapital(boundaryWorld, boundaryIds[i]) == null ||
                            !IsOwnedRealmConnected(boundaryWorld, boundaryIds[i]))
                            completeStartingRealms = false;
                Check(completeStartingRealms,
                    "Every faction at roster size " + rosterSize + " receives only its capital tile; expansion remains unseeded");
                if (generated)
                {
                    var boundaryRestore = new PrototypeTerritoryWorld();
                    Check(boundaryRestore.Restore(boundaryWorld.width, boundaryWorld.height,
                        boundaryWorld.seed, boundaryWorld.turn, new List<string>(boundaryWorld.factionIds),
                        boundaryWorld.CreateSaveCopy()),
                        "Territory save/restore accepts the " + rosterSize + "-faction roster boundary");
                }
            }

            var reconstructionIds = new List<string> { "PLAYER" };
            for (int i = 1; i < 50; i++) reconstructionIds.Add("AI_" + i.ToString("D3"));
            var reconstructionLand = new bool[width * height];
            var reconstructionTerrain = new int[reconstructionLand.Length];
            for (int i = 0; i < reconstructionLand.Length; i++)
            { reconstructionLand[i] = true; reconstructionTerrain[i] = i % 4; }
            var reconstructionWorld = new PrototypeTerritoryWorld();
            bool reconstructionGenerated = reconstructionWorld.Generate(width, height, seed + 900,
                reconstructionIds, reconstructionLand, reconstructionTerrain);
            var reconstructionHierarchy = new PrototypeFactionHierarchy();
            reconstructionHierarchy.CreateStartingFactions(50);
            if (reconstructionGenerated)
            {
                for (int i = 0; i < reconstructionWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile tile = reconstructionWorld.tiles[i];
                    if (tile != null && tile.ownerFactionId == "AI_049")
                    {
                        tile.ownerFactionId = string.Empty;
                        tile.isCapital = false;
                        tile.heirloomOwnerFactionId = string.Empty;
                        tile.imperialHeirloomOwnerFactionId = string.Empty;
                    }
                }
            }
            bool territoryEliminated = reconstructionGenerated &&
                reconstructionWorld.MarkFactionEliminated("AI_049");
            bool hierarchyEliminated = reconstructionHierarchy.MarkEliminated("AI_049");
            PrototypeTerritoryTile legitimacySite = null;
            if (territoryEliminated && hierarchyEliminated)
            {
                for (int z = 2; z < height - 2 && legitimacySite == null; z++)
                for (int x = 2; x < width - 2 && legitimacySite == null; x++)
                {
                    PrototypeTerritoryTile tile = reconstructionWorld.GetTile(x, z);
                    if (tile == null || !tile.isLand || !string.IsNullOrEmpty(tile.ownerFactionId)) continue;
                    int neutralNeighbors = 0;
                    if (string.IsNullOrEmpty(reconstructionWorld.GetTile(x - 1, z).ownerFactionId)) neutralNeighbors++;
                    if (string.IsNullOrEmpty(reconstructionWorld.GetTile(x + 1, z).ownerFactionId)) neutralNeighbors++;
                    if (string.IsNullOrEmpty(reconstructionWorld.GetTile(x, z - 1).ownerFactionId)) neutralNeighbors++;
                    if (string.IsNullOrEmpty(reconstructionWorld.GetTile(x, z + 1).ownerFactionId)) neutralNeighbors++;
                    if (neutralNeighbors >= 3) legitimacySite = tile;
                }
            }
            if (legitimacySite != null)
                legitimacySite.settlementId = "SURVIVING_HISTORIC_SETTLEMENT_AI_049";
            bool reconstructionEligible = reconstructionWorld.CanReconstructEliminatedFaction("AI_049");
            Check(reconstructionEligible,
                "Reconstruction eligibility can be queried without mutating the neutral legacy enclave");
            var reconstructionArmies = new PrototypeCampaignArmySystem();
            reconstructionArmies.Initialize(reconstructionHierarchy, reconstructionWorld);
            List<string> reconstructionEvents;
            string reconstructionReason;
            bool reconstructed = territoryEliminated && hierarchyEliminated && legitimacySite != null &&
                PrototypePoliticalTransitionSystem.TryReconstructFaction(reconstructionHierarchy,
                    reconstructionWorld, "AI_049", "AI_049_RULER_002", 12,
                    out reconstructionEvents, out reconstructionReason, reconstructionArmies);
            Check(reconstructed && !reconstructionHierarchy.Find("AI_049").isEliminated &&
                reconstructionHierarchy.Find("AI_049").rulerId == "AI_049_RULER_002" &&
                reconstructionHierarchy.Find("AI_049").reignNumber == 2 &&
                reconstructionWorld.CountOwnedTiles("AI_049") == 4 &&
                reconstructionWorld.CountOwnedSettlements("AI_049") == 1 &&
                FindSettlement(reconstructionWorld, "SURVIVING_HISTORIC_SETTLEMENT_AI_049") != null &&
                reconstructionArmies.FindArmy("AI_049") != null &&
                reconstructionArmies.FindArmy("AI_049").order == PrototypeCampaignArmyOrder.Defend &&
                reconstructionWorld.HasValidTerritoryOwnership(),
                "Eliminated faction reconstructs only from a connected neutral enclave with surviving historical legitimacy");
            Check(!reconstructionWorld.IsFactionEliminated("AI_049") &&
                !reconstructionWorld.CanReconstructEliminatedFaction("AI_049") &&
                reconstructionHierarchy.GetIntegrityIssues().Count == 0,
                "Reconstruction consumes the legacy enclave and synchronizes territorial and political elimination state");
            var reconstructedTerritorySave = new PrototypeTerritoryWorld();
            var reconstructedHierarchySave = new PrototypeFactionHierarchy();
            var reconstructedArmySave = new PrototypeCampaignArmySystem();
            bool reconstructedWorldRestored = reconstructedTerritorySave.Restore(
                reconstructionWorld.width, reconstructionWorld.height,
                reconstructionWorld.seed, reconstructionWorld.turn,
                new List<string>(reconstructionWorld.factionIds), reconstructionWorld.CreateSaveCopy(),
                reconstructionWorld.CreateEliminatedFactionSaveCopy()) &&
                reconstructedHierarchySave.Restore(reconstructionHierarchy.CreateSaveCopy());
            bool reconstructedArmyRestored = reconstructedWorldRestored &&
                reconstructedArmySave.Restore(reconstructionArmies.CreateSaveCopy(),
                    reconstructedHierarchySave, reconstructedTerritorySave);
            Check(reconstructedWorldRestored && reconstructedArmyRestored &&
                reconstructedTerritorySave.HasValidTerritoryOwnership() &&
                reconstructedHierarchySave.Find("AI_049").rulerId == "AI_049_RULER_002" &&
                reconstructedArmySave.FindArmy("AI_049") != null &&
                !reconstructedTerritorySave.IsFactionEliminated("AI_049") &&
                reconstructedHierarchySave.GetIntegrityIssues().Count == 0,
                "Reconstructed sovereign identity, new ruler and connected capital survive coordinated save/restore");

            Check(world.GetRegionIndex(0, 0) == 0 && world.GetRegionIndex(width - 1, height - 1) == 8 &&
                world.GetRegionIndex(-1, 0) == -1 && world.GetRegionIndex(width, 0) == -1,
                "Strategic region indexing maps the nine canonical map sectors and rejects out-of-bounds tiles");
            int regionMinX, regionMinZ, regionMaxX, regionMaxZ;
            Check(world.GetRegionName(0) == "Region 1" && world.GetRegionName(8) == "Region 9" &&
                string.IsNullOrEmpty(world.GetRegionName(9)) &&
                world.TryGetRegionBounds(0, out regionMinX, out regionMinZ, out regionMaxX, out regionMaxZ) &&
                regionMinX == 0 && regionMinZ == 0 && regionMaxX < width && regionMaxZ < height &&
                !world.TryGetRegionBounds(9, out regionMinX, out regionMinZ, out regionMaxX, out regionMaxZ),
                "Strategic regions expose stable neutral labels and valid coordinate bounds");
            var regionProbe = new PrototypeTerritoryWorld();
            bool regionProbeRestored = regionProbe.Restore(world.width, world.height, world.seed,
                world.turn, new List<string>(world.factionIds), world.CreateSaveCopy(),
                world.CreateEliminatedFactionSaveCopy());
            int regionLandTiles = 0, expectedRegionSettlements = 0;
            int expectedHamlets = 0, expectedTowns = 0, expectedCities = 0, expectedCapitals = 0;
            int expectedDevelopmentTotal = 0;
            long expectedFacilityLevels = 0;
            PrototypeTerritoryTile firstRegionTile = null;
            if (regionProbeRestored)
            {
                for (int i = 0; i < regionProbe.tiles.Count; i++)
                {
                    PrototypeTerritoryTile tile = regionProbe.tiles[i];
                    if (tile == null || !tile.isLand || regionProbe.GetRegionIndex(tile.x, tile.z) != 0) continue;
                    regionLandTiles++;
                    if (firstRegionTile == null) firstRegionTile = tile;
                    tile.ownerFactionId = "PLAYER";
                    tile.loyalty = 80;
                    if (!string.IsNullOrEmpty(tile.settlementId))
                    {
                        tile.settlementPopulation = 100;
                        tile.settlementProsperity = 70;
                        expectedDevelopmentTotal += PrototypeMathf.Max(0, tile.settlementDevelopmentLevel);
                        switch (tile.settlementTier)
                        {
                            case 1: expectedHamlets++; break;
                            case 2: expectedTowns++; break;
                            case 3: expectedCities++; break;
                            case 4: expectedCapitals++; break;
                        }
                        expectedFacilityLevels += (long)PrototypeMathf.Max(0, tile.farmLevel) +
                            PrototypeMathf.Max(0, tile.lumberyardLevel) +
                            PrototypeMathf.Max(0, tile.quarryLevel) +
                            PrototypeMathf.Max(0, tile.mineLevel) +
                            PrototypeMathf.Max(0, tile.marketLevel) +
                            PrototypeMathf.Max(0, tile.pastureLevel);
                        expectedRegionSettlements++;
                    }
                }
            }
            PrototypeTerritoryRegionStatus fullyGovernedRegion = regionProbeRestored
                ? regionProbe.GetRegionStatus(0) : null;
            Check(regionLandTiles > 0 && fullyGovernedRegion != null &&
                fullyGovernedRegion.controllerFactionId == "PLAYER" &&
                fullyGovernedRegion.occupationPercent == 100 &&
                regionProbe.IsRegionGovernedBy("PLAYER", 0) &&
                regionProbe.GetFactionRegionOccupationPercent("PLAYER", 0) == 100 &&
                fullyGovernedRegion.averageLoyalty == 80 &&
                regionProbe.CountGovernedRegions("PLAYER") == 1 &&
                fullyGovernedRegion.settlementCount == expectedRegionSettlements &&
                fullyGovernedRegion.totalSettlementPopulation == expectedRegionSettlements * 100 &&
                fullyGovernedRegion.averageSettlementProsperity == (expectedRegionSettlements > 0 ? 70 : 0) &&
                fullyGovernedRegion.hamletCount == expectedHamlets &&
                fullyGovernedRegion.townCount == expectedTowns &&
                fullyGovernedRegion.cityCount == expectedCities &&
                fullyGovernedRegion.capitalCount == expectedCapitals &&
                fullyGovernedRegion.hamletCount + fullyGovernedRegion.townCount +
                    fullyGovernedRegion.cityCount + fullyGovernedRegion.capitalCount <=
                    fullyGovernedRegion.settlementCount &&
                fullyGovernedRegion.averageSettlementDevelopmentLevel ==
                    (expectedRegionSettlements > 0 ? expectedDevelopmentTotal / expectedRegionSettlements : 0) &&
                fullyGovernedRegion.totalSpecialistFacilityLevels ==
                    (expectedFacilityLevels > int.MaxValue ? int.MaxValue : (int)expectedFacilityLevels) &&
                fullyGovernedRegion.controlState == PrototypeRegionControlState.Governed &&
                regionProbe.CountFactionSettlementsInRegion("PLAYER", 0) == expectedRegionSettlements &&
                regionProbe.GetFactionRegionPopulation("PLAYER", 0) == expectedRegionSettlements * 100,
                "A region becomes governed only when one faction controls every land tile in its sector");
            PrototypeFactionSettlementSummary playerRegionSettlementSummary =
                regionProbe.GetFactionSettlementSummary("PLAYER", 0);
            PrototypeFactionSettlementSummary playerFactionSettlementSummary =
                regionProbe.GetFactionSettlementSummary("PLAYER");
            int summedRegionalSettlementCount = 0;
            int summedRegionalPopulation = 0;
            for (int summaryRegion = 0;
                summaryRegion < PrototypeTerritoryWorld.StrategicRegionCount; summaryRegion++)
            {
                PrototypeFactionSettlementSummary regionalSummary =
                    regionProbe.GetFactionSettlementSummary("PLAYER", summaryRegion);
                summedRegionalSettlementCount += regionalSummary.settlementCount;
                summedRegionalPopulation += regionalSummary.totalPopulation;
            }
            Check(playerRegionSettlementSummary.settlementCount == expectedRegionSettlements &&
                playerRegionSettlementSummary.totalPopulation == expectedRegionSettlements * 100 &&
                playerRegionSettlementSummary.hamletCount == expectedHamlets &&
                playerRegionSettlementSummary.townCount == expectedTowns &&
                playerRegionSettlementSummary.cityCount == expectedCities &&
                playerRegionSettlementSummary.capitalCount == expectedCapitals &&
                playerFactionSettlementSummary.settlementCount == summedRegionalSettlementCount &&
                playerFactionSettlementSummary.totalPopulation == summedRegionalPopulation &&
                regionProbe.GetFactionSettlementSummary("PLAYER", -2).settlementCount == 0 &&
                regionProbe.GetFactionSettlementSummary("PLAYER", 9).settlementCount == 0 &&
                regionProbe.GetFactionSettlementSummary("UNKNOWN").settlementCount == 0,
                "Faction and regional settlement development summaries reconcile and reject invalid scopes");
            List<PrototypeSettlementOverview> playerSettlementOverviews =
                regionProbe.GetFactionSettlementOverviews("PLAYER");
            int regionalOverviewCount = 0;
            bool regionalOverviewsMatch = true;
            for (int overviewRegion = 0;
                overviewRegion < PrototypeTerritoryWorld.StrategicRegionCount; overviewRegion++)
            {
                List<PrototypeSettlementOverview> regionalOverviews =
                    regionProbe.GetFactionSettlementOverviews("PLAYER", overviewRegion);
                regionalOverviewCount += regionalOverviews.Count;
                for (int overviewIndex = 0; overviewIndex < regionalOverviews.Count; overviewIndex++)
                    if (regionProbe.GetRegionIndex(regionalOverviews[overviewIndex].x,
                        regionalOverviews[overviewIndex].z) != overviewRegion)
                        regionalOverviewsMatch = false;
            }
            bool overviewOrderingStable = true;
            for (int overviewIndex = 1; overviewIndex < playerSettlementOverviews.Count; overviewIndex++)
                if (string.CompareOrdinal(playerSettlementOverviews[overviewIndex - 1].settlementId,
                    playerSettlementOverviews[overviewIndex].settlementId) > 0)
                    overviewOrderingStable = false;
            PrototypeSettlementOverview firstSettlementOverview = playerSettlementOverviews.Count == 0
                ? null : playerSettlementOverviews[0];
            PrototypeTerritoryTile firstOverviewTile = firstSettlementOverview == null ? null :
                regionProbe.GetTile(firstSettlementOverview.x, firstSettlementOverview.z);
            bool overviewDetached = firstSettlementOverview != null && firstOverviewTile != null &&
                firstSettlementOverview.population == PrototypeMathf.Max(0, firstOverviewTile.settlementPopulation) &&
                firstSettlementOverview.hourlyFood ==
                    regionProbe.GetSettlementHourlyProduction("PLAYER", firstOverviewTile.x, firstOverviewTile.z).food;
            int originalOverviewTilePopulation = firstOverviewTile == null
                ? 0 : firstOverviewTile.settlementPopulation;
            if (firstSettlementOverview != null) firstSettlementOverview.population = -123;
            List<PrototypeSettlementOverview> refreshedSettlementOverviews =
                regionProbe.GetFactionSettlementOverviews("PLAYER");
            overviewDetached = overviewDetached && firstOverviewTile != null &&
                firstOverviewTile.settlementPopulation == originalOverviewTilePopulation &&
                refreshedSettlementOverviews.Count == playerSettlementOverviews.Count &&
                refreshedSettlementOverviews.Count > 0 &&
                refreshedSettlementOverviews[0].population ==
                    PrototypeMathf.Max(0, originalOverviewTilePopulation);
            bool overviewUnknownFactionSafe =
                regionProbe.GetFactionSettlementOverviews("UNKNOWN").Count == 0;
            bool overviewInvalidNegativeRegionSafe =
                regionProbe.GetFactionSettlementOverviews("PLAYER", -2).Count == 0;
            bool overviewInvalidHighRegionSafe =
                regionProbe.GetFactionSettlementOverviews("PLAYER", 9).Count == 0;
            int independentlyCountedFactionSettlements = 0;
            for (int tileIndex = 0; tileIndex < regionProbe.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = regionProbe.tiles[tileIndex];
                if (tile != null && tile.ownerFactionId == "PLAYER" &&
                    !string.IsNullOrEmpty(tile.settlementId))
                    independentlyCountedFactionSettlements++;
            }
            bool overviewFactionCountMatches =
                playerSettlementOverviews.Count == independentlyCountedFactionSettlements &&
                playerFactionSettlementSummary.settlementCount == independentlyCountedFactionSettlements;
            long overviewFarmLevels = 0, overviewLumberyardLevels = 0;
            long overviewQuarryLevels = 0, overviewMineLevels = 0;
            long overviewMarketLevels = 0, overviewPastureLevels = 0;
            for (int overviewIndex = 0; overviewIndex < playerSettlementOverviews.Count; overviewIndex++)
            {
                PrototypeSettlementOverview overview = playerSettlementOverviews[overviewIndex];
                if (overview == null) continue;
                overviewFarmLevels += Math.Max(0, overview.farmLevel);
                overviewLumberyardLevels += Math.Max(0, overview.lumberyardLevel);
                overviewQuarryLevels += Math.Max(0, overview.quarryLevel);
                overviewMineLevels += Math.Max(0, overview.mineLevel);
                overviewMarketLevels += Math.Max(0, overview.marketLevel);
                overviewPastureLevels += Math.Max(0, overview.pastureLevel);
            }
            long tileFarmLevels = 0, tileLumberyardLevels = 0;
            long tileQuarryLevels = 0, tileMineLevels = 0;
            long tileMarketLevels = 0, tilePastureLevels = 0;
            for (int tileIndex = 0; tileIndex < regionProbe.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = regionProbe.tiles[tileIndex];
                if (tile == null || tile.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                tileFarmLevels += Math.Max(0, tile.farmLevel);
                tileLumberyardLevels += Math.Max(0, tile.lumberyardLevel);
                tileQuarryLevels += Math.Max(0, tile.quarryLevel);
                tileMineLevels += Math.Max(0, tile.mineLevel);
                tileMarketLevels += Math.Max(0, tile.marketLevel);
                tilePastureLevels += Math.Max(0, tile.pastureLevel);
            }
            bool overviewFacilityTotalsMatch =
                overviewFarmLevels == tileFarmLevels &&
                overviewLumberyardLevels == tileLumberyardLevels &&
                overviewQuarryLevels == tileQuarryLevels &&
                overviewMineLevels == tileMineLevels &&
                overviewMarketLevels == tileMarketLevels &&
                overviewPastureLevels == tilePastureLevels;
            bool overviewRegionPartitionMatches =
                regionalOverviewCount == playerSettlementOverviews.Count && regionalOverviewsMatch;
            Check(overviewFacilityTotalsMatch,
                "Settlement overview facility levels aggregate exactly to owned territory facilities for AI economy planning");
            bool overviewContractPassed = overviewFactionCountMatches &&
                overviewRegionPartitionMatches && overviewOrderingStable && overviewDetached &&
                overviewUnknownFactionSafe && overviewInvalidNegativeRegionSafe &&
                overviewInvalidHighRegionSafe;
            if (!overviewContractPassed)
                Debug.LogError("Settlement overview diagnostic: factionCount=" +
                    playerSettlementOverviews.Count + ", factionSummaryCount=" +
                    playerFactionSettlementSummary.settlementCount + ", regionSummaryCount=" +
                    playerRegionSettlementSummary.settlementCount +
                    ", independentTileCount=" + independentlyCountedFactionSettlements +
                    ", factionCountMatches=" + overviewFactionCountMatches +
                    ", regionalCount=" + regionalOverviewCount + ", regionScopesMatch=" +
                    regionalOverviewsMatch + ", ordering=" + overviewOrderingStable +
                    ", detached=" + overviewDetached +
                    ", firstOverviewExists=" + (firstSettlementOverview != null) +
                    ", firstTileExists=" + (firstOverviewTile != null) +
                    ", firstTilePopulation=" + (firstOverviewTile == null ? -1 :
                        firstOverviewTile.settlementPopulation) +
                    ", unknownFactionSafe=" + overviewUnknownFactionSafe +
                    ", negativeRegionSafe=" + overviewInvalidNegativeRegionSafe +
                    ", highRegionSafe=" + overviewInvalidHighRegionSafe);
            Check(overviewContractPassed,
                "Settlement overview snapshots are ordered, region-scoped, detached, and ownership-safe");
            PrototypeSettlementOverview lookedUpSettlement = firstSettlementOverview == null
                ? null : regionProbe.GetFactionSettlementOverview("PLAYER", firstSettlementOverview.settlementId);
            bool settlementLookupMatches = firstSettlementOverview != null && lookedUpSettlement != null &&
                lookedUpSettlement.settlementId == firstSettlementOverview.settlementId &&
                lookedUpSettlement.x == firstSettlementOverview.x &&
                lookedUpSettlement.z == firstSettlementOverview.z &&
                firstOverviewTile != null &&
                lookedUpSettlement.population ==
                    PrototypeMathf.Max(0, firstOverviewTile.settlementPopulation);
            bool duplicateSettlementIdRejected = false;
            if (playerSettlementOverviews.Count > 1)
            {
                PrototypeSettlementOverview secondSettlementOverview = playerSettlementOverviews[1];
                PrototypeTerritoryTile secondOverviewTile = regionProbe.GetTile(
                    secondSettlementOverview.x, secondSettlementOverview.z);
                if (secondOverviewTile != null)
                {
                    string originalSecondSettlementId = secondOverviewTile.settlementId;
                    secondOverviewTile.settlementId = firstSettlementOverview.settlementId;
                    duplicateSettlementIdRejected =
                        regionProbe.GetFactionSettlementOverview("PLAYER",
                            firstSettlementOverview.settlementId) == null;
                    secondOverviewTile.settlementId = originalSecondSettlementId;
                }
            }
            Check(settlementLookupMatches && duplicateSettlementIdRejected &&
                regionProbe.GetFactionSettlementOverview("UNKNOWN", "ANY") == null &&
                regionProbe.GetFactionSettlementOverview("PLAYER", string.Empty) == null,
                "Settlement ID lookup returns one owned snapshot and rejects missing or ambiguous identities");
            PrototypeTerritoryRegionOverview regionOverview = regionProbe.GetRegionOverview(0);
            List<PrototypeRegionFactionControl> expectedRegionControls =
                regionProbe.GetRegionFactionControls(0);
            bool regionOverviewMatches = regionOverview != null &&
                regionOverview.status != null && regionOverview.status.regionIndex == 0 &&
                regionOverview.factions.Count == expectedRegionControls.Count;
            for (int controlIndex = 0;
                regionOverview != null && controlIndex < regionOverview.factions.Count &&
                    controlIndex < expectedRegionControls.Count; controlIndex++)
            {
                PrototypeRegionFactionOverview actualFaction =
                    regionOverview.factions[controlIndex];
                PrototypeRegionFactionControl expectedFaction = expectedRegionControls[controlIndex];
                regionOverviewMatches = regionOverviewMatches &&
                    actualFaction.factionId == expectedFaction.factionId &&
                    actualFaction.landTiles == expectedFaction.landTiles &&
                    actualFaction.occupationPercent == expectedFaction.occupationPercent;
            }
            int regionOverviewSettlementCount = 0;
            int previousRegionSettlementIndex = -1;
            for (int regionFactionIndex = 0;
                regionOverview != null && regionFactionIndex < regionOverview.factions.Count;
                regionFactionIndex++)
            {
                PrototypeRegionFactionOverview factionOverview =
                    regionOverview.factions[regionFactionIndex];
                PrototypeFactionSettlementSummary expectedSettlementSummary =
                    regionProbe.GetFactionSettlementSummary(factionOverview.factionId, 0);
                PrototypeResourceBundle expectedRegionProduction =
                    regionProbe.GetRegionHourlyProduction(factionOverview.factionId, 0);
                PrototypeRegionGarrisonSummary expectedRegionGarrison =
                    regionProbe.GetRegionGarrisonStrength(factionOverview.factionId, 0);
                regionOverviewMatches = regionOverviewMatches &&
                    factionOverview.settlementCount == expectedSettlementSummary.settlementCount &&
                    factionOverview.totalPopulation == expectedSettlementSummary.totalPopulation &&
                    factionOverview.hourlyFood == expectedRegionProduction.food &&
                    factionOverview.hourlyWood == expectedRegionProduction.wood &&
                    factionOverview.hourlyStone == expectedRegionProduction.stone &&
                    factionOverview.hourlyIron == expectedRegionProduction.iron &&
                    factionOverview.hourlyGold == expectedRegionProduction.gold &&
                    factionOverview.spearmen == expectedRegionGarrison.spearmen &&
                    factionOverview.archers == expectedRegionGarrison.archers &&
                    factionOverview.constructionQueueCount ==
                        regionProbe.GetRegionConstructionQueueCount(factionOverview.factionId, 0) &&
                    factionOverview.constructionWorkHoursRemaining ==
                        regionProbe.GetRegionConstructionWorkHoursRemaining(factionOverview.factionId, 0);
            }
            for (int regionSettlementIndex = 0;
                regionOverview != null && regionSettlementIndex < regionOverview.settlements.Count;
                regionSettlementIndex++)
            {
                PrototypeSettlementOverview settlement = regionOverview.settlements[regionSettlementIndex];
                if (regionProbe.GetRegionIndex(settlement.x, settlement.z) != 0 ||
                    regionProbe.GetFactionSettlementOverview(settlement.factionId, settlement.settlementId) == null)
                    regionOverviewMatches = false;
                if (regionSettlementIndex > 0)
                {
                    PrototypeSettlementOverview previous =
                        regionOverview.settlements[regionSettlementIndex - 1];
                    int byFaction = string.CompareOrdinal(previous.factionId, settlement.factionId);
                    int byId = string.CompareOrdinal(previous.settlementId, settlement.settlementId);
                    if (byFaction > 0 || (byFaction == 0 && byId > 0))
                        regionOverviewMatches = false;
                }
                regionOverviewSettlementCount++;
            }
            int expectedRegionSettlementCount = 0;
            for (int overviewFactionIndex = 0; overviewFactionIndex < regionProbe.factionIds.Count;
                overviewFactionIndex++)
                expectedRegionSettlementCount += regionProbe.GetFactionSettlementSummary(
                    regionProbe.factionIds[overviewFactionIndex], 0).settlementCount;
            regionOverviewMatches = regionOverviewMatches &&
                regionOverviewSettlementCount == expectedRegionSettlementCount &&
                regionProbe.GetRegionOverview(-1) == null &&
                regionProbe.GetRegionOverview(PrototypeTerritoryWorld.StrategicRegionCount) == null;
            Check(regionOverviewMatches,
                "Strategic region overview reconciles faction economy, garrisons, construction, and settlement directories");
            List<PrototypeRegionFactionOverview> playerRegionOverviews =
                regionProbe.GetFactionRegionOverviews("PLAYER");
            PrototypeFactionSettlementSummary fullPlayerOverviewSummary =
                regionProbe.GetFactionSettlementSummary("PLAYER");
            PrototypeResourceBundle fullPlayerOverviewProduction =
                regionProbe.GetHourlyProduction("PLAYER");
            int regionalOverviewSettlements = 0, regionalOverviewPopulation = 0;
            int regionalOverviewFood = 0, regionalOverviewWood = 0, regionalOverviewStone = 0;
            int regionalOverviewIron = 0, regionalOverviewGold = 0;
            int regionalOverviewSpearmen = 0, regionalOverviewArchers = 0;
            int regionalOverviewQueueCount = 0, regionalOverviewWorkHours = 0;
            bool playerRegionOverviewOrder = playerRegionOverviews.Count ==
                PrototypeTerritoryWorld.StrategicRegionCount;
            for (int playerRegionIndex = 0; playerRegionIndex < playerRegionOverviews.Count;
                playerRegionIndex++)
            {
                PrototypeRegionFactionOverview regional = playerRegionOverviews[playerRegionIndex];
                playerRegionOverviewOrder = playerRegionOverviewOrder &&
                    regional.regionIndex == playerRegionIndex &&
                    regional.factionId == "PLAYER" &&
                    regional.landTiles == regionProbe.CountFactionOwnedLandTilesInRegion(
                        "PLAYER", playerRegionIndex);
                regionalOverviewSettlements += regional.settlementCount;
                regionalOverviewPopulation += regional.totalPopulation;
                regionalOverviewFood += regional.hourlyFood;
                regionalOverviewWood += regional.hourlyWood;
                regionalOverviewStone += regional.hourlyStone;
                regionalOverviewIron += regional.hourlyIron;
                regionalOverviewGold += regional.hourlyGold;
                regionalOverviewSpearmen += regional.spearmen;
                regionalOverviewArchers += regional.archers;
                regionalOverviewQueueCount += regional.constructionQueueCount;
                regionalOverviewWorkHours += regional.constructionWorkHoursRemaining;
            }
            PrototypeRegionGarrisonSummary fullPlayerOverviewGarrison =
                new PrototypeRegionGarrisonSummary();
            for (int playerTileIndex = 0; playerTileIndex < regionProbe.tiles.Count; playerTileIndex++)
            {
                PrototypeTerritoryTile playerTile = regionProbe.tiles[playerTileIndex];
                if (playerTile == null || playerTile.ownerFactionId != "PLAYER") continue;
                fullPlayerOverviewGarrison.spearmen += PrototypeMathf.Max(0, playerTile.garrisonSpearmen);
                fullPlayerOverviewGarrison.archers += PrototypeMathf.Max(0, playerTile.garrisonArchers);
            }
            playerRegionOverviewOrder = playerRegionOverviewOrder &&
                regionalOverviewSettlements == fullPlayerOverviewSummary.settlementCount &&
                regionalOverviewPopulation == fullPlayerOverviewSummary.totalPopulation &&
                regionalOverviewFood == fullPlayerOverviewProduction.food &&
                regionalOverviewWood == fullPlayerOverviewProduction.wood &&
                regionalOverviewStone == fullPlayerOverviewProduction.stone &&
                regionalOverviewIron == fullPlayerOverviewProduction.iron &&
                regionalOverviewGold == fullPlayerOverviewProduction.gold &&
                regionalOverviewSpearmen == fullPlayerOverviewGarrison.spearmen &&
                regionalOverviewArchers == fullPlayerOverviewGarrison.archers &&
                regionalOverviewQueueCount == regionProbe.GetFactionConstructionQueueCount("PLAYER") &&
                regionalOverviewWorkHours == regionProbe.GetFactionConstructionWorkHoursRemaining("PLAYER") &&
                regionProbe.GetFactionRegionOverviews("UNKNOWN").Count == 0;
            Check(playerRegionOverviewOrder,
                "Faction regional management rows reconcile all nine regions to faction-wide economy and holdings");
            PrototypeSettlementOverview regionOverviewFirstSettlement =
                regionOverview == null || regionOverview.settlements.Count == 0
                    ? null : regionOverview.settlements[0];
            PrototypeTerritoryTile regionOverviewSourceTile = regionOverviewFirstSettlement == null
                ? null : regionProbe.GetTile(regionOverviewFirstSettlement.x, regionOverviewFirstSettlement.z);
            if (regionOverviewFirstSettlement != null) regionOverviewFirstSettlement.population = -456;
            bool regionOverviewDetached = regionOverviewFirstSettlement != null &&
                regionOverviewSourceTile != null && regionOverviewSourceTile.settlementPopulation >= 0 &&
                regionProbe.GetFactionSettlementOverview(regionOverviewSourceTile.ownerFactionId,
                    regionOverviewSourceTile.settlementId).population ==
                    regionOverviewSourceTile.settlementPopulation;
            regionOverviewMatches = regionOverviewMatches && regionOverviewDetached;
            var settlementSummaryEdgeWorld = new PrototypeTerritoryWorld();
            bool settlementSummaryEdgeRestored = settlementSummaryEdgeWorld.Restore(
                world.width, world.height, world.seed, world.turn,
                new List<string>(world.factionIds), world.CreateSaveCopy(),
                world.CreateEliminatedFactionSaveCopy());
            PrototypeFactionSettlementSummary validSettlementSummaryBeforeEdgeCases =
                settlementSummaryEdgeRestored
                    ? settlementSummaryEdgeWorld.GetFactionSettlementSummary("PLAYER")
                    : new PrototypeFactionSettlementSummary();
            List<PrototypeTerritoryTile> validSettlementSummarySaveCopy =
                settlementSummaryEdgeRestored ? settlementSummaryEdgeWorld.CreateSaveCopy() : null;
            PrototypeTerritoryTile settlementSummaryEdgeTile = null;
            if (settlementSummaryEdgeRestored)
            {
                for (int edgeIndex = 0; edgeIndex < settlementSummaryEdgeWorld.tiles.Count; edgeIndex++)
                {
                    PrototypeTerritoryTile candidate = settlementSummaryEdgeWorld.tiles[edgeIndex];
                    if (candidate != null && candidate.ownerFactionId == "PLAYER" &&
                        !string.IsNullOrEmpty(candidate.settlementId))
                    {
                        candidate.settlementPopulation = int.MaxValue;
                        candidate.settlementProsperity = 150;
                        candidate.settlementDevelopmentLevel = -5;
                        candidate.settlementTier = 99;
                        candidate.farmLevel = int.MaxValue;
                        candidate.lumberyardLevel = int.MaxValue;
                        settlementSummaryEdgeTile = candidate;
                        break;
                    }
                }
            }
            PrototypeFactionSettlementSummary edgeSettlementSummary =
                settlementSummaryEdgeWorld.GetFactionSettlementSummary("PLAYER");
            Check(settlementSummaryEdgeTile != null &&
                edgeSettlementSummary.totalPopulation == int.MaxValue &&
                edgeSettlementSummary.averageProsperity >= 0 &&
                edgeSettlementSummary.averageProsperity <= 100 &&
                edgeSettlementSummary.averageDevelopmentLevel >= 0 &&
                edgeSettlementSummary.totalSpecialistFacilityLevels == int.MaxValue &&
                edgeSettlementSummary.hamletCount + edgeSettlementSummary.townCount +
                    edgeSettlementSummary.cityCount + edgeSettlementSummary.capitalCount <
                    edgeSettlementSummary.settlementCount,
                "Settlement summaries clamp extreme values and ignore unknown settlement tiers safely");
            var settlementSummaryRoundTripWorld = new PrototypeTerritoryWorld();
            bool settlementSummaryRoundTripRestored = settlementSummaryEdgeRestored &&
                validSettlementSummarySaveCopy != null &&
                settlementSummaryRoundTripWorld.Restore(settlementSummaryEdgeWorld.width,
                    settlementSummaryEdgeWorld.height, settlementSummaryEdgeWorld.seed,
                    settlementSummaryEdgeWorld.turn, new List<string>(settlementSummaryEdgeWorld.factionIds),
                    validSettlementSummarySaveCopy,
                    settlementSummaryEdgeWorld.CreateEliminatedFactionSaveCopy());
            PrototypeFactionSettlementSummary roundTripSettlementSummary =
                settlementSummaryRoundTripWorld.GetFactionSettlementSummary("PLAYER");
            PrototypeTerritoryRegionStatus edgeRegionStatus = settlementSummaryEdgeTile == null
                ? null : settlementSummaryEdgeWorld.GetRegionStatus(
                    settlementSummaryEdgeWorld.GetRegionIndex(settlementSummaryEdgeTile.x,
                        settlementSummaryEdgeTile.z));
            Check(settlementSummaryRoundTripRestored &&
                roundTripSettlementSummary.settlementCount == validSettlementSummaryBeforeEdgeCases.settlementCount &&
                roundTripSettlementSummary.totalPopulation == validSettlementSummaryBeforeEdgeCases.totalPopulation &&
                roundTripSettlementSummary.averageProsperity == validSettlementSummaryBeforeEdgeCases.averageProsperity &&
                roundTripSettlementSummary.averageDevelopmentLevel == validSettlementSummaryBeforeEdgeCases.averageDevelopmentLevel &&
                roundTripSettlementSummary.totalSpecialistFacilityLevels ==
                    validSettlementSummaryBeforeEdgeCases.totalSpecialistFacilityLevels &&
                edgeRegionStatus != null && edgeRegionStatus.totalSpecialistFacilityLevels == int.MaxValue,
                "Settlement development summaries are derived consistently after save and restore");
            PrototypeResourceBundle fullFactionProduction = regionProbe.GetHourlyProduction("PLAYER");
            int regionalWood = 0, regionalStone = 0, regionalIron = 0, regionalFood = 0, regionalGold = 0;
            int regionalSpearmen = 0, regionalArchers = 0;
            for (int regionIndex = 0; regionIndex < PrototypeTerritoryWorld.StrategicRegionCount; regionIndex++)
            {
                PrototypeResourceBundle regionalProduction = regionProbe.GetRegionHourlyProduction("PLAYER", regionIndex);
                regionalWood += regionalProduction.wood; regionalStone += regionalProduction.stone;
                regionalIron += regionalProduction.iron; regionalFood += regionalProduction.food;
                regionalGold += regionalProduction.gold;
                PrototypeRegionGarrisonSummary regionalGarrison = regionProbe.GetRegionGarrisonStrength("PLAYER", regionIndex);
                regionalSpearmen += regionalGarrison.spearmen; regionalArchers += regionalGarrison.archers;
            }
            PrototypeRegionGarrisonSummary fullFactionGarrison = new PrototypeRegionGarrisonSummary();
            for (int tileIndex = 0; tileIndex < regionProbe.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile ownedTile = regionProbe.tiles[tileIndex];
                if (ownedTile == null || ownedTile.ownerFactionId != "PLAYER") continue;
                fullFactionGarrison.spearmen += PrototypeMathf.Max(0, ownedTile.garrisonSpearmen);
                fullFactionGarrison.archers += PrototypeMathf.Max(0, ownedTile.garrisonArchers);
            }
            Check(fullFactionProduction.wood == regionalWood && fullFactionProduction.stone == regionalStone &&
                fullFactionProduction.iron == regionalIron && fullFactionProduction.food == regionalFood &&
                fullFactionProduction.gold == regionalGold &&
                fullFactionGarrison.spearmen == regionalSpearmen && fullFactionGarrison.archers == regionalArchers &&
                regionProbe.GetRegionHourlyProduction("PLAYER", -1).wood == 0 &&
                regionProbe.GetRegionGarrisonStrength("PLAYER", 9).Total == 0,
                "Regional production and garrison summaries partition faction totals without changing campaign rates");
            PrototypeTerritoryTile playerCapitalForEconomy = FindCapital(regionProbe, "PLAYER");
            if (playerCapitalForEconomy == null && regionProbeRestored)
            {
                // The production probe owns only region zero, which is not guaranteed
                // to contain the generated capital. Give one owned land tile an
                // explicit settlement identity so this check exercises the public
                // settlement query instead of depending on capital placement.
                for (int siteIndex = 0; siteIndex < regionProbe.tiles.Count; siteIndex++)
                {
                    PrototypeTerritoryTile candidate = regionProbe.tiles[siteIndex];
                    if (candidate == null || !candidate.isLand ||
                        candidate.ownerFactionId != "PLAYER") continue;
                    candidate.settlementId = "VALIDATION_PLAYER_SETTLEMENT";
                    candidate.settlementPopulation = System.Math.Max(
                        candidate.settlementPopulation, balance.goldIncomePopulationPerUnit);
                    candidate.lordCastleLevel = System.Math.Max(1, candidate.lordCastleLevel);
                    candidate.settlementTier = System.Math.Max(1, candidate.settlementTier);
                    playerCapitalForEconomy = candidate;
                    break;
                }
            }
            // Region zero rewrites settlement population for its governance fixture.
            // Restore a guaranteed positive single-site gold yield after selecting the
            // production probe so this assertion tests authorization, not fixture income.
            if (playerCapitalForEconomy != null)
            {
                playerCapitalForEconomy.settlementPopulation = System.Math.Max(
                    playerCapitalForEconomy.settlementPopulation,
                    balance.goldIncomePopulationPerUnit);
                playerCapitalForEconomy.lordCastleLevel = System.Math.Max(
                    1, playerCapitalForEconomy.lordCastleLevel);
                playerCapitalForEconomy.settlementTier = System.Math.Max(
                    1, playerCapitalForEconomy.settlementTier);
            }
            PrototypeResourceBundle capitalHourlyProduction = playerCapitalForEconomy == null
                ? new PrototypeResourceBundle()
                : regionProbe.GetSettlementHourlyProduction("PLAYER",
                    playerCapitalForEconomy.x, playerCapitalForEconomy.z);
            PrototypeResourceBundle unauthorizedSettlementProduction = playerCapitalForEconomy == null
                ? new PrototypeResourceBundle()
                : regionProbe.GetSettlementHourlyProduction("AI_001",
                    playerCapitalForEconomy.x, playerCapitalForEconomy.z);
            Check(playerCapitalForEconomy != null && capitalHourlyProduction != null &&
                capitalHourlyProduction.food > 0 && capitalHourlyProduction.gold > 0 &&
                capitalHourlyProduction.food >= 2 +
                    playerCapitalForEconomy.farmLevel * System.Math.Max(0, balance.facilityFarmHourlyYield) +
                    playerCapitalForEconomy.pastureLevel * System.Math.Max(0, balance.facilityPastureHourlyYield) &&
                capitalHourlyProduction.wood >= playerCapitalForEconomy.lumberyardLevel *
                    System.Math.Max(0, balance.facilityLumberyardHourlyYield) &&
                capitalHourlyProduction.stone >= playerCapitalForEconomy.quarryLevel *
                    System.Math.Max(0, balance.facilityQuarryHourlyYield) &&
                capitalHourlyProduction.iron >= playerCapitalForEconomy.mineLevel *
                    System.Math.Max(0, balance.facilityMineHourlyYield) &&
                capitalHourlyProduction.gold >=
                    playerCapitalForEconomy.settlementPopulation /
                        System.Math.Max(1, balance.goldIncomePopulationPerUnit) +
                    playerCapitalForEconomy.lordCastleLevel *
                        System.Math.Max(0, balance.goldIncomePerLordCastleLevel) &&
                unauthorizedSettlementProduction.food == 0 && unauthorizedSettlementProduction.wood == 0 &&
                unauthorizedSettlementProduction.stone == 0 && unauthorizedSettlementProduction.iron == 0 &&
                unauthorizedSettlementProduction.gold == 0 &&
                regionProbe.GetSettlementHourlyProduction("PLAYER", -1, -1).food == 0 &&
                regionProbe.GetSettlementFacilityHourlyProduction("PLAYER", -1, -1).gold == 0 &&
                regionProbe.GetSettlementConstructionQueueCount("PLAYER", -1, -1) == 0 &&
                regionProbe.GetSettlementConstructionWorkHoursRemaining("PLAYER", -1, -1) == 0,
                "Settlement-level production and construction queries reject unauthorized and invalid sites");
            PrototypeResourceBundle factionSettlementProduction =
                regionProbe.GetFactionSettlementHourlyProduction("PLAYER");
            int regionSettlementFood = 0, regionSettlementWood = 0, regionSettlementStone = 0;
            int regionSettlementIron = 0, regionSettlementGold = 0;
            for (int regionIndex = 0; regionIndex < PrototypeTerritoryWorld.StrategicRegionCount; regionIndex++)
            {
                PrototypeResourceBundle regionSettlementProduction =
                    regionProbe.GetRegionSettlementHourlyProduction("PLAYER", regionIndex);
                regionSettlementFood += regionSettlementProduction.food;
                regionSettlementWood += regionSettlementProduction.wood;
                regionSettlementStone += regionSettlementProduction.stone;
                regionSettlementIron += regionSettlementProduction.iron;
                regionSettlementGold += regionSettlementProduction.gold;
            }
            PrototypeResourceBundle capitalFacilityProduction = playerCapitalForEconomy == null
                ? new PrototypeResourceBundle()
                : regionProbe.GetSettlementFacilityHourlyProduction("PLAYER",
                    playerCapitalForEconomy.x, playerCapitalForEconomy.z);
            Check(playerCapitalForEconomy != null && capitalFacilityProduction != null &&
                factionSettlementProduction.food == regionSettlementFood &&
                factionSettlementProduction.wood == regionSettlementWood &&
                factionSettlementProduction.stone == regionSettlementStone &&
                factionSettlementProduction.iron == regionSettlementIron &&
                factionSettlementProduction.gold == regionSettlementGold &&
                capitalFacilityProduction.food == playerCapitalForEconomy.farmLevel *
                    System.Math.Max(0, balance.facilityFarmHourlyYield) +
                    playerCapitalForEconomy.pastureLevel *
                    System.Math.Max(0, balance.facilityPastureHourlyYield) &&
                capitalFacilityProduction.wood == playerCapitalForEconomy.lumberyardLevel *
                    System.Math.Max(0, balance.facilityLumberyardHourlyYield) &&
                capitalFacilityProduction.stone == playerCapitalForEconomy.quarryLevel *
                    System.Math.Max(0, balance.facilityQuarryHourlyYield) &&
                capitalFacilityProduction.iron == playerCapitalForEconomy.mineLevel *
                    System.Math.Max(0, balance.facilityMineHourlyYield) &&
                capitalFacilityProduction.gold == playerCapitalForEconomy.marketLevel *
                    System.Math.Max(0, balance.facilityMarketHourlyYield) &&
                regionProbe.GetRegionSettlementHourlyProduction("PLAYER", -1).food == 0,
                "Faction and regional settlement production reconcile, with facility-only yields isolated");
            if (firstRegionTile != null) firstRegionTile.ownerFactionId = "AI_001";
            PrototypeTerritoryRegionStatus dividedRegion = regionProbeRestored
                ? regionProbe.GetRegionStatus(0) : null;
            Check(dividedRegion != null && dividedRegion.isContested,
                "Contested region status is true when two owners hold land in the same region");
            Check(dividedRegion != null && string.IsNullOrEmpty(dividedRegion.controllerFactionId),
                "Contested region has no single controller faction");
            Check(dividedRegion != null && dividedRegion.occupationPercent == 100,
                "Contested region occupation includes land held by all owners");
            string secondaryOwnerId = firstRegionTile == null ? string.Empty : firstRegionTile.ownerFactionId;
            Dictionary<string, int> contestedOwnerCounts = regionProbe.GetRegionFactionLandCounts(0);
            int secondaryFactionTiles = regionProbe.CountFactionOwnedLandTilesInRegion(secondaryOwnerId, 0);
            int secondaryOccupation = regionProbe.GetFactionRegionOccupationPercent(secondaryOwnerId, 0);
            bool secondaryOwnerListed = !string.IsNullOrEmpty(secondaryOwnerId) &&
                contestedOwnerCounts.ContainsKey(secondaryOwnerId);
            int listedSecondaryTiles = secondaryOwnerListed ? contestedOwnerCounts[secondaryOwnerId] : 0;
            int expectedSecondaryOccupation = regionLandTiles <= 0 ? 0 :
                (int)((long)listedSecondaryTiles * 100L / regionLandTiles);
            Check(firstRegionTile != null && firstRegionTile.isLand && secondaryOwnerId == "AI_001" &&
                secondaryOwnerListed && listedSecondaryTiles > 0 && secondaryFactionTiles == listedSecondaryTiles &&
                secondaryOccupation == expectedSecondaryOccupation,
                "Secondary faction ownership is included consistently in regional occupation queries");
            Check(!regionProbe.IsRegionGovernedBy("PLAYER", 0),
                "A contested region is not considered governed by one faction");
            Check(regionProbe.CountContestedRegions() >= 1 && dividedRegion != null &&
                dividedRegion.distinctOwnerCount == 2 &&
                dividedRegion.controlState == PrototypeRegionControlState.Contested,
                "Contested region count and distinct owner state agree");
            Check(dividedRegion != null && dividedRegion.minimumLoyalty >= 0 &&
                dividedRegion.maximumLoyalty <= 100 &&
                dividedRegion.minimumLoyalty <= dividedRegion.averageLoyalty &&
                dividedRegion.averageLoyalty <= dividedRegion.maximumLoyalty,
                "Contested region exposes a valid loyalty distribution");
            List<PrototypeTerritoryRegionStatus> allRegionStatuses = regionProbe.GetAllRegionStatuses();
            List<PrototypeRegionFactionControl> regionFactionControls = regionProbe.GetRegionFactionControls(0);
            List<string> playerRegionSettlementIds = regionProbe.GetFactionSettlementIdsInRegion("PLAYER", 0);
            Check(allRegionStatuses != null && allRegionStatuses.Count == PrototypeTerritoryWorld.StrategicRegionCount &&
                regionFactionControls.Count == 2 && regionFactionControls[0].landTiles >= regionFactionControls[1].landTiles &&
                regionFactionControls[0].factionId == "PLAYER" &&
                regionFactionControls[0].occupationPercent + regionFactionControls[1].occupationPercent <= 100 &&
                playerRegionSettlementIds != null,
                "Region overview returns nine snapshots and deterministic faction control and settlement data");
            List<PrototypeRegionFactionControl> invalidRegionControls = regionProbe.GetRegionFactionControls(9);
            Check(invalidRegionControls != null && invalidRegionControls.Count == 0 &&
                regionProbe.GetRegionFactionLandCounts(-1).Count == 0 &&
                regionProbe.GetFactionSettlementIdsInRegion("PLAYER", 9).Count == 0,
                "Regional overview APIs safely return empty results for invalid region identifiers");
            if (firstRegionTile != null) firstRegionTile.ownerFactionId = null;
            PrototypeTerritoryRegionStatus partiallyOccupiedRegion = regionProbeRestored
                ? regionProbe.GetRegionStatus(0) : null;
            Check(partiallyOccupiedRegion != null && !partiallyOccupiedRegion.isContested &&
                string.IsNullOrEmpty(partiallyOccupiedRegion.controllerFactionId) &&
                partiallyOccupiedRegion.occupationPercent < 100 &&
                partiallyOccupiedRegion.controlState == PrototypeRegionControlState.Partial &&
                partiallyOccupiedRegion.unownedLandTiles == 1 &&
                partiallyOccupiedRegion.distinctOwnerCount == 1 &&
                !regionProbe.IsRegionGovernedBy("PLAYER", 0),
                "Unoccupied land prevents a faction from claiming full regional governance");

            for (int tileIndex = 0; tileIndex < regionProbe.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = regionProbe.tiles[tileIndex];
                if (tile != null && tile.isLand && regionProbe.GetRegionIndex(tile.x, tile.z) == 0)
                    tile.ownerFactionId = null;
            }
            PrototypeTerritoryRegionStatus unclaimedRegion = regionProbe.GetRegionStatus(0);
            Check(unclaimedRegion != null && unclaimedRegion.controlState == PrototypeRegionControlState.Unclaimed &&
                unclaimedRegion.distinctOwnerCount == 0 &&
                unclaimedRegion.unownedLandTiles == unclaimedRegion.totalLandTiles,
                "A region with no sovereign owner is explicitly classified as unclaimed");

            PrototypeCampaignBalanceSettings originalBalance = PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings testBalance = PrototypeCampaignBalanceSettings.CreateDefaults();
            testBalance.farmWood = 13;
            testBalance.farmGold = 9;
            testBalance.constructionWorkHours = 7;
            testBalance.spearmenWood = 7;
            testBalance.spearmenIron = 2;
            testBalance.spearmenFood = 11;
            testBalance.spearmenGold = 5;
            testBalance.spearmenAmount = 2;
            testBalance.garrisonSpearmenFood = 8;
            testBalance.garrisonSpearmenIron = 2;
            testBalance.garrisonSpearmenGold = 3;
            testBalance.garrisonSpearmenAmount = 2;
            testBalance.settlementProjectWood = 17;
            testBalance.wallWoodBase = 5;
            testBalance.wallWoodPerLevel = 2;
            testBalance.wallStoneBase = 7;
            testBalance.wallStonePerLevel = 3;
            testBalance.wallIronBase = 4;
            testBalance.wallIronPerLevel = 2;
            testBalance.defenseWoodBase = 9;
            testBalance.defenseWoodPerLevel = 3;
            testBalance.defenseStoneBase = 8;
            testBalance.defenseStonePerLevel = 2;
            testBalance.defenseIronBase = 1;
            testBalance.defenseIronPerLevel = 3;
            testBalance.fortificationGoldBase = 6;
            testBalance.fortificationGoldPerLevel = 4;
            PrototypeCampaignBalanceSettings.Current = testBalance;
            PrototypeResourceBundle tunedFarmCost;
            int tunedConstructionHours;
            bool tunedFarmTerms = PrototypeCampaignFacilityRules.TryGetTerms(0,
                out tunedFarmCost, out tunedConstructionHours);
            PrototypeResourceBundle tunedWallCost;
            bool tunedWallTerms = PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                true, 3, out tunedWallCost);
            PrototypeResourceBundle tunedWorksCost;
            bool tunedWorksTerms = PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                false, 3, out tunedWorksCost);
            var tunedRecruitmentTreasury = new PrototypeResourceBundle {
                wood=7, iron=2, food=11, gold=5
            };
            var tunedRecruitmentForce = new PrototypeForce();
            string tunedRecruitmentReason;
            bool tunedRecruitmentSucceeded = PrototypeRecruitmentRules.TryRecruit(
                tunedRecruitmentTreasury, tunedRecruitmentForce, "spearmen", out tunedRecruitmentReason);
            string tunedRecruitmentSummary = PrototypeRecruitmentRules.GetCostSummary("spearmen");
            var tunedGarrisonProbe = new PrototypeTerritoryWorld();
            bool tunedGarrisonWorldRestored = tunedGarrisonProbe.Restore(world.width, world.height,
                world.seed, world.turn, new List<string>(world.factionIds), world.CreateSaveCopy(),
                world.CreateEliminatedFactionSaveCopy());
            PrototypeTerritoryTile tunedGarrisonSite = tunedGarrisonWorldRestored
                ? FindCapital(tunedGarrisonProbe, "PLAYER") : null;
            int tunedGarrisonUnits = 0, tunedGarrisonFood = 0, tunedGarrisonIron = 0, tunedGarrisonGold = 0;
            if (tunedGarrisonSite != null) tunedGarrisonSite.barracksLevel = 1;
            bool tunedGarrisonSucceeded = tunedGarrisonSite != null &&
                tunedGarrisonProbe.TryRecruitSettlementGarrison("PLAYER", tunedGarrisonSite.x,
                    tunedGarrisonSite.z, false, 8, 2, 3, out tunedGarrisonUnits,
                    out tunedGarrisonFood, out tunedGarrisonIron, out tunedGarrisonGold);
            Check(tunedFarmTerms && tunedFarmCost.wood == 13 && tunedFarmCost.gold == 9 &&
                tunedConstructionHours == 7 && tunedWallTerms &&
                tunedWallCost.wood == 11 && tunedWallCost.stone == 16 &&
                tunedWallCost.iron == 10 && tunedWallCost.gold == 18 &&
                tunedWorksTerms && tunedWorksCost.wood == 18 &&
                tunedWorksCost.stone == 14 && tunedWorksCost.iron == 10 &&
                tunedWorksCost.gold == 18 &&
                PrototypeCampaignCommandExecutor.SettlementProjectWoodCost == 17 &&
                tunedRecruitmentSucceeded && tunedRecruitmentForce.spearman == 2 &&
                tunedRecruitmentTreasury.wood == 0 && tunedRecruitmentTreasury.iron == 0 &&
                tunedRecruitmentTreasury.food == 0 && tunedRecruitmentTreasury.gold == 0 &&
                tunedRecruitmentSummary.Contains("2 Spearmen") &&
                tunedRecruitmentSummary.Contains("W7 I2 F11 G5") && tunedGarrisonSucceeded &&
                tunedGarrisonUnits == 2 && tunedGarrisonFood == 8 && tunedGarrisonIron == 2 &&
                tunedGarrisonGold == 3,
                "Construction, settlement projects, fortifications, field recruitment, garrisons, and UI terms all read mutable shared balance values");
            var economyWorld = new PrototypeTerritoryWorld();
            bool economyWorldReady = economyWorld.Generate(width, height, seed + 91, ids, land, terrain);
            PrototypeResourceBundle equalStart = PrototypeStartingKit.CreateResources();
            if (economyWorldReady)
            {
                economyWorld.InitializeSettlementInventories("PLAYER", equalStart);
                economyWorld.InitializeSettlementInventories("AI_001", equalStart);
            }
            PrototypeTerritoryTile playerCapital = economyWorldReady
                ? economyWorld.GetFactionCapitalSettlement("PLAYER") : null;
            PrototypeTerritoryTile aiCapital = economyWorldReady
                ? economyWorld.GetFactionCapitalSettlement("AI_001") : null;
            Check(economyWorldReady && playerCapital != null && aiCapital != null &&
                playerCapital.resourceWood == aiCapital.resourceWood &&
                playerCapital.resourceStone == aiCapital.resourceStone &&
                playerCapital.resourceIron == aiCapital.resourceIron &&
                playerCapital.resourceFood == aiCapital.resourceFood,
                "Player and AI sovereigns receive identical independent capital inventories");

            PrototypeTerritoryTile secondPlayerVillage = null;
            if (playerCapital != null)
            {
                int[] dx = { -1, 1, 0, 0 }, dz = { 0, 0, -1, 1 };
                for (int d = 0; d < 4; d++)
                {
                    PrototypeTerritoryTile candidate = economyWorld.GetTile(
                        playerCapital.x + dx[d], playerCapital.z + dz[d]);
                    if (candidate == null || !candidate.isLand ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId)) continue;
                    candidate.ownerFactionId = "PLAYER";
                    candidate.settlementId = "TEST_PLAYER_VILLAGE";
                    candidate.settlementTier = 1;
                    secondPlayerVillage = candidate;
                    break;
                }
            }
            if (secondPlayerVillage == null && playerCapital != null)
            {
                for (int i = 0; i < economyWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = economyWorld.tiles[i];
                    if (candidate == null || !candidate.isLand ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId)) continue;
                    candidate.ownerFactionId = "PLAYER";
                    candidate.settlementId = "TEST_PLAYER_VILLAGE";
                    candidate.settlementTier = 1;
                    secondPlayerVillage = candidate;
                    break;
                }
            }
            bool localInventoryIsolation = false, marketCaravanDelivered = false;
            if (playerCapital != null && secondPlayerVillage != null)
            {
                int originalDestinationWood = secondPlayerVillage.resourceWood;
                int originalCapitalWood = playerCapital.resourceWood;
                string localSpendReason;
                bool spentLocally = economyWorld.TrySpendSettlementResources("PLAYER",
                    playerCapital.x, playerCapital.z,
                    new PrototypeResourceBundle { wood=10 }, out localSpendReason);
                localInventoryIsolation = spentLocally &&
                    playerCapital.resourceWood == originalCapitalWood - 10 &&
                    secondPlayerVillage.resourceWood == originalDestinationWood;
                playerCapital.marketLevel = 1;
                playerCapital.resourceWood = Math.Max(playerCapital.resourceWood, 100);
                string transportReason;
                bool dispatched = economyWorld.TryDispatchMarketTransport("PLAYER",
                    playerCapital.x, playerCapital.z, secondPlayerVillage.x, secondPlayerVillage.z,
                    new PrototypeResourceBundle { wood=50 }, out transportReason);
                if (dispatched)
                {
                    for (int hour = 0; hour < 128; hour++)
                        economyWorld.AdvanceSettlementEconomyHour();
                    marketCaravanDelivered = secondPlayerVillage.resourceWood >= originalDestinationWood + 50;
                }
            }
            Check(localInventoryIsolation,
                "Spending from one village does not alter another village's independent stock");
            Check(marketCaravanDelivered,
                "Market transport deducts cargo at departure and delivers it after travel time");

            PrototypeCampaignBalanceSettings.Current = originalBalance;

            PrototypeCampaignBalanceSettings pacingProbe = PrototypeCampaignBalanceSettings.CreateDefaults();
            PrototypeCampaignBalanceSettings.Current = pacingProbe;
            bool progressiveConstructionPacing =
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(1) == 1 &&
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(2) == 2 &&
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(3) == 5 &&
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(4) == 10 &&
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(5) == 20;
            Check(progressiveConstructionPacing,
                "Single-player facility construction scales from one minute to twenty minutes by target level");
            PrototypeCampaignBalanceSettings.Current = originalBalance;

            var constructionWorld = new PrototypeTerritoryWorld();
            bool constructionWorldRestored = constructionWorld.Restore(world.width, world.height,
                world.seed, world.turn, new List<string>(world.factionIds), world.CreateSaveCopy(),
                world.CreateEliminatedFactionSaveCopy());
            PrototypeTerritoryTile constructionSite = null;
            bool constructionSiteFound = constructionWorldRestored &&
                constructionWorld.TryFindFacilityConstructionSite("PLAYER", 0, out constructionSite);

            var legacyConstructionQueueSave = constructionWorldRestored
                ? constructionWorld.CreateSaveCopy() : new List<PrototypeTerritoryTile>();
            PrototypeTerritoryTile legacyConstructionQueueTile = null;
            for (int legacyTileIndex = 0; legacyTileIndex < legacyConstructionQueueSave.Count; legacyTileIndex++)
            {
                PrototypeTerritoryTile candidate = legacyConstructionQueueSave[legacyTileIndex];
                if (candidate == null || candidate.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(candidate.settlementId) || candidate.lumberyardLevel != 0)
                    continue;
                legacyConstructionQueueTile = candidate;
                break;
            }
            if (legacyConstructionQueueTile != null)
            {
                if (legacyConstructionQueueTile.constructionQueue == null)
                    legacyConstructionQueueTile.constructionQueue = new List<PrototypeSettlementConstructionOrder>();
                else
                    legacyConstructionQueueTile.constructionQueue.Clear();
                legacyConstructionQueueTile.constructionQueue.Add(new PrototypeSettlementConstructionOrder {
                    facilityType=1, targetLevel=1, remainingWorkHours=-1
                });
            }
            var legacyConstructionQueueWorld = new PrototypeTerritoryWorld();
            bool legacyConstructionQueueRestored = constructionWorldRestored &&
                legacyConstructionQueueTile != null &&
                legacyConstructionQueueWorld.Restore(constructionWorld.width, constructionWorld.height,
                    constructionWorld.seed, constructionWorld.turn,
                    new List<string>(constructionWorld.factionIds), legacyConstructionQueueSave,
                    constructionWorld.CreateEliminatedFactionSaveCopy());
            PrototypeTerritoryTile restoredLegacyConstructionTile = legacyConstructionQueueRestored
                ? legacyConstructionQueueWorld.GetTile(legacyConstructionQueueTile.x, legacyConstructionQueueTile.z) : null;
            Check(legacyConstructionQueueRestored && restoredLegacyConstructionTile != null &&
                restoredLegacyConstructionTile.constructionQueue != null &&
                restoredLegacyConstructionTile.constructionQueue.Count > 0 &&
                restoredLegacyConstructionTile.constructionQueue[
                    restoredLegacyConstructionTile.constructionQueue.Count - 1].remainingWorkHours ==
                    PrototypeCampaignFacilityRules.GetConstructionWorkHours(1),
                "Legacy negative first-upgrade construction sentinel migrates to the current configured campaign duration");
            // Every facility upgrade, including the first player upgrade, uses the
            // same configurable campaign-hour construction duration.
            PrototypeCampaignBalanceSettings constructionBalance = PrototypeCampaignBalanceSettings.CreateDefaults();
            constructionBalance.constructionWorkHours = 7;
            // Isolate queue carry-over from the separate lord-castle speed mechanic.
            constructionBalance.lordCastleConstructionSpeedPerLevel = 0;
            constructionBalance.lordCastleConstructionSpeedMaximum = 0;
            PrototypeCampaignBalanceSettings.Current = constructionBalance;
            if (constructionSiteFound) constructionSite.constructionQueue.Clear();
            var constructionTreasury = new PrototypeResourceBundle {
                wood=19, stone=0, iron=0, food=0, gold=15
            };
            var constructionCommand = new PrototypeCampaignCommand {
                actorFactionId="PLAYER", type=PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                facilityType=0, settlementX=constructionSite == null ? -1 : constructionSite.x,
                settlementZ=constructionSite == null ? -1 : constructionSite.z,
                constructionWorkHours=PrototypeCampaignFacilityRules.ConstructionWorkHours,
                woodCost=20, goldCost=15
            };
            string constructionReason;
            PrototypeTerritoryTile ignoredConstructionTile;
            int originalQueueCount = constructionSite == null || constructionSite.constructionQueue == null
                ? 0 : constructionSite.constructionQueue.Count;
            bool rejectedUnaffordableConstruction = constructionSiteFound &&
                !PrototypeCampaignCommandExecutor.TryExecute(constructionCommand, constructionTreasury,
                    null, constructionWorld, constructionWorld.turn, out ignoredConstructionTile,
                    out constructionReason);
            Check(rejectedUnaffordableConstruction && constructionTreasury.wood == 19 &&
                (constructionSite.constructionQueue == null ? 0 : constructionSite.constructionQueue.Count) == originalQueueCount,
                "Facility construction rejects insufficient resources without charging or queuing work");
            constructionTreasury.wood = 20;
            bool constructionQueued = constructionSiteFound &&
                PrototypeCampaignCommandExecutor.TryExecute(constructionCommand, constructionTreasury,
                    null, constructionWorld, constructionWorld.turn, out ignoredConstructionTile,
                    out constructionReason);
            int expectedConstructionHours = constructionSite == null ? 0 :
                PrototypeCampaignFacilityRules.GetConstructionWorkHours(constructionSite.farmLevel + 1);
            Check(constructionQueued && constructionTreasury.wood == 0 && constructionTreasury.gold == 0 &&
                constructionSite.constructionQueue.Count == originalQueueCount + 1 &&
                constructionWorld.HasQueuedFacilityConstruction("PLAYER", 0) &&
                !constructionWorld.HasQueuedFacilityConstruction("PLAYER", 4) &&
                constructionSite.constructionQueue[constructionSite.constructionQueue.Count - 1].remainingWorkHours == expectedConstructionHours,
                "Shared construction command charges resources exactly once, appends a balance-timed order, and exposes queued facility state");
            int facilityLevelBeforeWork = constructionSite.farmLevel;
            var constructionCompletionEvents = new List<PrototypeCompletedSettlementConstruction>();
            int incompleteConstructionCount = constructionWorld.AdvanceSettlementConstruction(
                System.Math.Max(0, expectedConstructionHours - 1), constructionCompletionEvents);
            Check(incompleteConstructionCount == 0 && constructionCompletionEvents.Count == 0 &&
                constructionSite.farmLevel == facilityLevelBeforeWork &&
                constructionSite.constructionQueue.Count == originalQueueCount + 1,
                "Facility remains unchanged and emits no completion event before its full construction duration elapses");
            int completedConstructionCount = constructionWorld.AdvanceSettlementConstruction(1, constructionCompletionEvents);
            PrototypeSettlementOverview completedFarmOverview =
                constructionWorld.GetFactionSettlementOverview("PLAYER", constructionSite.settlementId);
            Check(completedFarmOverview != null &&
                completedFarmOverview.farmLevel == facilityLevelBeforeWork + 1 &&
                completedConstructionCount == 1 && constructionCompletionEvents.Count == 1 &&
                constructionCompletionEvents[0].factionId == "PLAYER" &&
                constructionCompletionEvents[0].facilityType == 0 &&
                constructionCompletionEvents[0].completedLevel == facilityLevelBeforeWork + 1 &&
                constructionSite.farmLevel == facilityLevelBeforeWork + 1 &&
                constructionSite.constructionQueue.Count == originalQueueCount &&
                !constructionWorld.HasQueuedFacilityConstruction("PLAYER", 0),
                "Completed construction upgrades the facility, removes its queue order, clears queued state, and emits one ownership-scoped completion event");
            // This fixture tests consecutive level upgrades, so provide the required
            // lord-castle progression rather than bypassing the campaign unlock rule.
            constructionSite.lordCastleLevel = 2;
            int facilityLevelBeforeBatch = constructionSite.farmLevel;
            bool firstBatchOrderQueued = constructionWorld.TryEnqueueFacilityConstruction(
                "PLAYER", constructionSite.x, constructionSite.z, 0, 24, out constructionReason);
            bool secondBatchOrderQueued = constructionWorld.TryEnqueueFacilityConstruction(
                "PLAYER", constructionSite.x, constructionSite.z, 0, 24, out constructionReason);
            int batchCompletedOrders = constructionWorld.AdvanceSettlementConstruction(48);
            Check(firstBatchOrderQueued && secondBatchOrderQueued && batchCompletedOrders == 2 &&
                constructionSite.farmLevel == facilityLevelBeforeBatch + 2 &&
                constructionSite.constructionQueue.Count == 0,
                "Unused campaign hours carry forward to complete consecutive settlement construction orders");
            bool workloadFirstQueued = constructionWorld.TryEnqueueFacilityConstruction(
                "PLAYER", constructionSite.x, constructionSite.z, 1, 17, out constructionReason);
            bool workloadSecondQueued = constructionWorld.TryEnqueueFacilityConstruction(
                "PLAYER", constructionSite.x, constructionSite.z, 2, 29, out constructionReason);
            int partialConstructionCompletions = constructionWorld.AdvanceSettlementConstruction(5);
            int settlementQueueCount = constructionWorld.GetSettlementConstructionQueueCount(
                "PLAYER", constructionSite.x, constructionSite.z);
            int settlementWorkHours = constructionWorld.GetSettlementConstructionWorkHoursRemaining(
                "PLAYER", constructionSite.x, constructionSite.z);
            int factionWorkHours = constructionWorld.GetFactionConstructionWorkHoursRemaining("PLAYER");
            int regionWorkHours = constructionWorld.GetRegionConstructionWorkHoursRemaining("PLAYER",
                constructionWorld.GetRegionIndex(constructionSite.x, constructionSite.z));
            bool queueDetailsMatch = constructionSite.constructionQueue != null &&
                constructionSite.constructionQueue.Count == 2 &&
                constructionSite.constructionQueue[0].facilityType == 1 &&
                constructionSite.constructionQueue[0].targetLevel == constructionSite.lumberyardLevel + 1 &&
                constructionSite.constructionQueue[0].remainingWorkHours == 12 &&
                constructionSite.constructionQueue[1].facilityType == 2 &&
                constructionSite.constructionQueue[1].targetLevel == constructionSite.quarryLevel + 1 &&
                constructionSite.constructionQueue[1].remainingWorkHours == 29;
            Check(workloadFirstQueued && workloadSecondQueued && partialConstructionCompletions == 0 &&
                queueDetailsMatch && settlementQueueCount == 2 &&
                settlementWorkHours == 41 && factionWorkHours == 41 && regionWorkHours == 41 &&
                constructionWorld.GetFactionConstructionQueueCount("PLAYER") == 2 &&
                constructionWorld.GetRegionConstructionQueueCount("PLAYER",
                    constructionWorld.GetRegionIndex(constructionSite.x, constructionSite.z)) == 2 &&
                constructionWorld.GetFactionConstructionQueueCount("AI_001") == 0 &&
                constructionWorld.GetRegionConstructionQueueCount("PLAYER", -1) == 0 &&
                constructionWorld.GetSettlementConstructionWorkHoursRemaining(
                    "AI_001", constructionSite.x, constructionSite.z) == 0 &&
                constructionWorld.GetRegionConstructionWorkHoursRemaining("PLAYER", -1) == 0,
                "Construction queue exposes ordered facility levels and live per-order remaining hours; settlement, faction, and regional totals reconcile without leaking ownership");
            PrototypeCampaignBalanceSettings.Current = originalBalance;
        }

        private static bool PrepareConnectedPathToSettlement(PrototypeTerritoryWorld world,
            string factionId, PrototypeTerritoryTile target)
        {
            if (world == null || target == null || string.IsNullOrEmpty(factionId)) return false;
            PrototypeTerritoryTile capital = FindCapital(world, factionId);
            if (capital == null) return false;
            int total = world.tiles.Count;
            var parent = new int[total];
            var visited = new bool[total];
            for (int i = 0; i < total; i++) parent[i] = -1;
            int start = capital.z * world.width + capital.x;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            visited[start] = true;
            int goal = -1;
            while (queue.Count > 0)
            {
                int index = queue.Dequeue();
                PrototypeTerritoryTile current = world.tiles[index];
                int distance = Mathf.Abs(current.x - target.x) + Mathf.Abs(current.z - target.z);
                if (distance == 1) { goal = index; break; }
                int[] nextIndices = {
                    current.z * world.width + current.x - 1,
                    current.z * world.width + current.x + 1,
                    (current.z - 1) * world.width + current.x,
                    (current.z + 1) * world.width + current.x
                };
                for (int n = 0; n < nextIndices.Length; n++)
                {
                    int next = nextIndices[n];
                    if (next < 0 || next >= total || visited[next]) continue;
                    PrototypeTerritoryTile candidate = world.tiles[next];
                    if (candidate == null || !candidate.isLand ||
                        (!string.IsNullOrEmpty(candidate.ownerFactionId) &&
                         candidate.ownerFactionId != factionId) ||
                        (candidate != capital && !string.IsNullOrEmpty(candidate.settlementId)) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId)) continue;
                    int nx = next % world.width, nz = next / world.width;
                    if (Mathf.Abs(nx - current.x) + Mathf.Abs(nz - current.z) != 1) continue;
                    visited[next] = true;
                    parent[next] = index;
                    queue.Enqueue(next);
                }
            }
            if (goal < 0) return false;
            var path = new List<int>();
            for (int cursor = goal; cursor != start && cursor >= 0; cursor = parent[cursor])
            {
                path.Add(cursor);
                if (parent[cursor] < 0) return false;
            }
            path.Reverse();
            for (int i = 0; i < path.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[path[i]];
                if (tile.ownerFactionId == factionId) continue;
                if (!world.TryClaimTile(factionId, tile.x, tile.z, world.turn)) return false;
            }
            return true;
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
            // A fresh campaign starts with one capital; later expansions may add
            // any number of connected tiles. Do not encode the retired four-tile start.
            if (start < 0 || expected < 1) return false;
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
