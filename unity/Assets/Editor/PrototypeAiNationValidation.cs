using System.Collections.Generic;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeAiNationValidation
    {
        [MenuItem("Eldoria/Validation/Run AI Nation Administration Checks")]
        public static void Run()
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            Check(Shader.Find("Eldoria/Manhwa Vertex Terrain") != null,
                "Manhwa terrain shader is discoverable and compiled by the active Unity project");
            var commandTreasury = new PrototypeResourceBundle {
                wood = balance.spearmenWood * 2, iron = balance.spearmenIron * 2,
                food = balance.spearmenFood * 2, gold = balance.spearmenGold * 2
            };
            var commandForce = new PrototypeForce();
            var recruitCommand = new PrototypeCampaignCommand {
                actorFactionId = "AI_001",
                type = PrototypeCampaignCommandType.Recruit,
                unitType = "spearmen"
            };
            string commandReason;
            bool commandExecuted = PrototypeCampaignCommandExecutor.TryExecute(
                recruitCommand, commandTreasury, commandForce, out commandReason);
            Check(commandExecuted && commandForce.spearman == balance.spearmenAmount &&
                commandTreasury.wood == balance.spearmenWood &&
                commandTreasury.iron == balance.spearmenIron &&
                commandTreasury.food == balance.spearmenFood &&
                commandTreasury.gold == balance.spearmenGold,
                "Player and AI recruitment commands share one validated execution path");
            var invalidCommand = new PrototypeCampaignCommand {
                actorFactionId = string.Empty,
                type = PrototypeCampaignCommandType.Recruit,
                unitType = "spearmen"
            };
            int unchangedSpearmen = commandForce.spearman;
            bool invalidCommandExecuted = PrototypeCampaignCommandExecutor.TryExecute(
                invalidCommand, commandTreasury, commandForce, out commandReason);
            Check(!invalidCommandExecuted && commandForce.spearman == unchangedSpearmen,
                "Invalid campaign command actors are rejected without mutating force state");
            invalidCommand.actorFactionId = "   ";
            bool whitespaceActorExecuted = PrototypeCampaignCommandExecutor.TryExecute(
                invalidCommand, commandTreasury, commandForce, out commandReason);
            Check(!whitespaceActorExecuted && commandForce.spearman == unchangedSpearmen,
                "Whitespace-only campaign command actors are rejected without mutation");
            invalidCommand.actorFactionId = "AI_001";
            invalidCommand.type = (PrototypeCampaignCommandType)999;
            bool unsupportedCommandExecuted = PrototypeCampaignCommandExecutor.TryExecute(
                invalidCommand, commandTreasury, commandForce, out commandReason);
            Check(!unsupportedCommandExecuted && commandForce.spearman == unchangedSpearmen,
                "Unsupported campaign command types are rejected without mutation");

            var lootHierarchy = new PrototypeFactionHierarchy();
            lootHierarchy.CreateStartingFactions(45);
            var lootSimulation = new PrototypeAiNationSimulation();
            lootSimulation.Initialize(lootHierarchy);
            // Starting troops now live only in the territory garrison. This isolated
            // no-map probe explicitly seeds a mobile force because it tests raid
            // casualties against a field-army ledger, not capital starting strength.
            for (int i = 0; i < lootSimulation.Nations.Count; i++)
                if (lootSimulation.Nations[i] != null &&
                    lootSimulation.Nations[i].factionId == "AI_001")
                    lootSimulation.Nations[i].spearmen = 30;
            PrototypeForce beforeLootForce = lootSimulation.GetForceSnapshot("AI_001");
            PrototypeResourceBundle loot;
            bool looted = lootSimulation.TryLootResources("AI_001", 0.15f, out loot);
            bool armyLossApplied = lootSimulation.ApplyMilitaryLoss("AI_001", 0.5f);
            Check(looted && loot != null && loot.wood > 0 && loot.gold > 0,
                "Successful player raids transfer a share of the enemy treasury");
            Check(armyLossApplied && beforeLootForce != null &&
                lootSimulation.GetMilitaryStrength("AI_001") < beforeLootForce.Total,
                "Player frontier battles can reduce the opposing sovereign's field army");

            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(50);
            var ai = new PrototypeAiNationSimulation();
            ai.Initialize(hierarchy);
            var foodPolicyNation = new PrototypeAiNationState {
                factionId = "AI_POLICY", food = 180, spearmen = 20, archers = 10
            };
            var foodDeficitProduction = new PrototypeResourceBundle {
                food = 20, wood = 12, stone = 8, iron = 8, gold = 10
            };
            Check(PrototypeAiNationSimulation.ShouldPrioritizeEconomicStability(
                    foodPolicyNation, foodDeficitProduction, 35),
                "Peacetime AI shifts investment toward food production when output cannot cover upkeep and reserves are low");
            Check(PrototypeAiNationSimulation.ShouldDeferOptionalMilitaryGrowth(
                    foodPolicyNation, foodDeficitProduction, 35),
                "AI defers additional recurring military upkeep during a low-reserve food deficit");
            foodPolicyNation.food = 900;
            foodPolicyNation.wood = 500;
            foodPolicyNation.stone = 500;
            foodPolicyNation.iron = 500;
            foodPolicyNation.gold = 500;
            var stableFoodProduction = new PrototypeResourceBundle {
                food = 40, wood = 12, stone = 8, iron = 8, gold = 10
            };
            Check(!PrototypeAiNationSimulation.ShouldPrioritizeEconomicStability(
                    foodPolicyNation, stableFoodProduction, 35) &&
                !PrototypeAiNationSimulation.ShouldDeferOptionalMilitaryGrowth(
                    foodPolicyNation, stableFoodProduction, 35),
                "A resource-rich AI with sustainable food output remains eligible for normal military growth");
            foodPolicyNation.wood = 0;
            foodPolicyNation.stone = 0;
            foodPolicyNation.iron = 0;
            foodPolicyNation.gold = 0;
            var weakMaterialProduction = new PrototypeResourceBundle {
                food = 40, wood = 0, stone = 0, iron = 0, gold = 0
            };
            Check(PrototypeAiNationSimulation.ShouldPrioritizeEconomicStability(
                    foodPolicyNation, weakMaterialProduction, 35),
                "AI restores depleted timber, stone, or iron production before optional growth even when food is sustainable");
            foodPolicyNation.wood = 500;
            foodPolicyNation.stone = 500;
            foodPolicyNation.iron = 500;
            foodPolicyNation.gold = 500;
            foodPolicyNation.food = 180;
            foodPolicyNation.foodShortageHours = 2;
            Check(PrototypeAiNationSimulation.ShouldPrioritizeEconomicStability(
                    foodPolicyNation, stableFoodProduction, 35) &&
                PrototypeAiNationSimulation.ShouldDeferOptionalMilitaryGrowth(
                    foodPolicyNation, stableFoodProduction, 35),
                "Recorded food-shortage pressure is not ignored by AI investment or recruitment policy");
            foodPolicyNation.foodShortageHours = 0;

            Check(balance.aiFoodEmergencyThreshold > 0 &&
                balance.aiExpansionCooldownBaseHours > 0 &&
                balance.aiExpansionCooldownVariationHours > 0 &&
                balance.aiMaximumLootShare >= 0f && balance.aiMaximumLootShare <= 1f &&
                balance.aiDefenseInvestmentReserveWood >= 0 &&
                balance.aiDefenseInvestmentReserveStone >= 0 &&
                balance.aiDefenseInvestmentReserveIron >= 0 &&
                balance.aiDefenseInvestmentReserveGold >= 0 &&
                balance.aiArmyRetreatMinimumPower > 0 &&
                balance.aiArmyRetreatPowerRatioPercent > 0 &&
                balance.aiArmySiegePreparedWallLevel >= 0 &&
                balance.aiArmyRetreatCooldownOutmatched >= 0 &&
                balance.aiArmyRetreatCooldownUnprepared >= 0 &&
                balance.aiVassalDispatchMinimumMilitaryStrength >= 0 &&
                balance.aiVassalDispatchMaximumPolicyShare >= 0f &&
                balance.aiVassalDispatchMaximumPolicyShare <= 1f,
                "AI strategic thresholds, expansion pacing, loot, defense, retreat, and vassal dispatch settings are editable balance values");
            PrototypeCampaignBalanceSettings originalAiTuning = PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings aiTuningProbe = PrototypeCampaignBalanceSettings.CreateDefaults();
            aiTuningProbe.aiCavalryStrengthWeight = 7;
            PrototypeCampaignBalanceSettings.Current = aiTuningProbe;
            var weightedAiProbe = new PrototypeAiNationState { spearmen = 0, archers = 0, cavalry = 2 };
            bool aiStrengthUsesBalance = weightedAiProbe.MilitaryStrength == 14;
            PrototypeCampaignBalanceSettings.Current = originalAiTuning;
            Check(aiStrengthUsesBalance,
                "Legacy AI field-army valuation remains deterministic during the migration window");
            Check(ai.Nations.Count == hierarchy.Factions.Count - 1, "Every non-player sovereign receives an administration state");
            Check(ai.Nations[0].factionId == "AI_001", "AI states preserve canonical faction identity");
            Check(hierarchy.Find("PLAYER") != null && hierarchy.Find("PLAYER").isPlayer,
                "Player is excluded from autonomous AI decisions");
            var constructionRewardHierarchy = new PrototypeFactionHierarchy();
            constructionRewardHierarchy.CreateStartingFactions(45);
            var constructionRewardAi = new PrototypeAiNationSimulation();
            constructionRewardAi.Initialize(constructionRewardHierarchy);
            PrototypeFaction constructionRewardPlayer = constructionRewardHierarchy.Find("PLAYER");
            PrototypeAiNationState constructionRewardNation = constructionRewardAi.Nations[0];
            int playerPrestigeBeforeMarket = constructionRewardPlayer.prestige;
            int aiPrestigeBeforeMarket = constructionRewardNation.prestige;
            bool nonMarketReward = PrototypeCampaignConstructionRewards.ApplyCompletedFacility(
                "PLAYER", 0, constructionRewardHierarchy, constructionRewardAi);
            bool playerMarketReward = PrototypeCampaignConstructionRewards.ApplyCompletedFacility(
                "PLAYER", 4, constructionRewardHierarchy, constructionRewardAi);
            bool aiMarketReward = PrototypeCampaignConstructionRewards.ApplyCompletedFacility(
                constructionRewardNation.factionId, 4, constructionRewardHierarchy, constructionRewardAi);
            Check(!nonMarketReward && playerMarketReward && aiMarketReward &&
                constructionRewardPlayer.prestige == playerPrestigeBeforeMarket + balance.campaignMarketCompletionPrestigeReward &&
                constructionRewardPlayer.profile.prestige == constructionRewardPlayer.prestige &&
                constructionRewardNation.prestige == aiPrestigeBeforeMarket + balance.campaignMarketCompletionPrestigeReward &&
                constructionRewardNation.markets == 1,
                "Player and AI receive the configured prestige market reward only on construction completion");
            bool eliminatedPlayerReward = false;
            constructionRewardPlayer.isEliminated = true;
            eliminatedPlayerReward = PrototypeCampaignConstructionRewards.ApplyCompletedFacility(
                "PLAYER", 4, constructionRewardHierarchy, constructionRewardAi);
            Check(!eliminatedPlayerReward &&
                constructionRewardPlayer.prestige == playerPrestigeBeforeMarket + balance.campaignMarketCompletionPrestigeReward,
                "Eliminated player factions cannot receive delayed market construction rewards");
            PrototypeResourceBundle canonicalStartingKit = PrototypeStartingKit.CreateResources();
            bool everyAiHasCanonicalStartingResources = ai.Nations.Count > 0;
            for (int i = 0; i < ai.Nations.Count; i++)
            {
                PrototypeAiNationState nation = ai.Nations[i];
                if (nation == null || nation.wood != canonicalStartingKit.wood ||
                    nation.stone != canonicalStartingKit.stone ||
                    nation.iron != canonicalStartingKit.iron ||
                    nation.food != canonicalStartingKit.food ||
                    nation.gold != canonicalStartingKit.gold)
                    everyAiHasCanonicalStartingResources = false;
            }
            Check(everyAiHasCanonicalStartingResources &&
                canonicalStartingKit.wood == balance.startingWood &&
                canonicalStartingKit.stone == balance.startingStone &&
                canonicalStartingKit.iron == balance.startingIron &&
                canonicalStartingKit.food == balance.startingFood &&
                canonicalStartingKit.gold == balance.startingGold,
                "Every AI sovereign receives the same canonical resource kit as a new player campaign");

            ai.Nations[0].spearmen = 30;
            ai.Nations[0].archers = 0;
            int startingFood = ai.Nations[0].food;
            int startingWood = ai.Nations[0].wood;
            int startingGold = ai.Nations[0].gold;
            var territory = new PrototypeTerritoryWorld();
            var factionIds = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) factionIds.Add(hierarchy.Factions[i].factionId);
            var land = new bool[60 * 60];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            Check(territory.Generate(60, 60, 271828, factionIds, land, terrain),
                "AI campaign receives a shared territory world");

            var closedFrontierTerritory = new PrototypeTerritoryWorld();
            Check(closedFrontierTerritory.Generate(60, 60, 271828, factionIds, land, terrain),
                "AI closed-frontier scenario receives a deterministic territory fixture");
            // This test targets AI behavior after its first expansion. Build two
            // legal connected holdings from the capital instead of assigning arbitrary
            // same-region tiles that could create an impossible disconnected realm.
            bool ai003ExpansionFixture = SeedConnectedHoldings(
                closedFrontierTerritory, "AI_003", 2);
            Check(ai003ExpansionFixture,
                "Closed-frontier fixture starts from a connected three-tile AI_003 realm");
            for (int tileIndex = 0; tileIndex < closedFrontierTerritory.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = closedFrontierTerritory.tiles[tileIndex];
                if (tile != null && tile.isLand && string.IsNullOrEmpty(tile.ownerFactionId))
                    tile.ownerFactionId = "AI_002";
            }
            Check(closedFrontierTerritory.GetFactionUnclaimedFrontierRegions("AI_003").Count == 0,
                "Closed-frontier scenario has no immediately claimable land for AI_003");
            var closedFrontierAi = new PrototypeAiNationSimulation();
            closedFrontierAi.Initialize(hierarchy);
            closedFrontierAi.nations.RemoveAll(n => n == null || n.factionId != "AI_003");
            PrototypeAiNationState closedFrontierNation = closedFrontierAi.nations.Count == 1
                ? closedFrontierAi.nations[0] : null;
            if (closedFrontierNation != null)
            {
                // Use the active balance settings instead of fixture literals so
                // designer-tuned settlement project prices cannot invalidate this test.
                closedFrontierNation.food = 5000;
                closedFrontierNation.wood = PrototypeCampaignCommandExecutor.SettlementProjectWoodCost;
                closedFrontierNation.stone = PrototypeCampaignCommandExecutor.SettlementProjectStoneCost;
                closedFrontierNation.gold = PrototypeCampaignCommandExecutor.SettlementProjectGoldCost;
            }
            // The state default is a future turn (currently 1). Capture it rather
            // than assuming zero: the regression is that a closed frontier must not
            // push the existing cooldown farther into the future.
            int closedFrontierCooldownBefore = closedFrontierNation == null
                ? 0 : closedFrontierNation.nextExpansionTurn;
            closedFrontierTerritory.turn = 1;
            List<PrototypeAiTurnResult> closedFrontierTurns =
                closedFrontierAi.AdvanceHour(closedFrontierTerritory, hierarchy, 1, 271828);
            bool closedFrontierResultFound = closedFrontierTurns.Count == 1 &&
                closedFrontierTurns[0].factionId == "AI_003";
            bool closedFrontierWasClaimed = closedFrontierResultFound &&
                closedFrontierTurns[0].territoryClaimed;
            Check(closedFrontierResultFound && closedFrontierNation != null &&
                !closedFrontierWasClaimed &&
                closedFrontierNation.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings &&
                closedFrontierNation.nextExpansionTurn == closedFrontierCooldownBefore &&
                closedFrontierNation.settlementProjects == 1 &&
                closedFrontierNation.lastDecision.Contains("Funded settlement works"),
                "AI skips empty-frontier cooldown and continues its settlement development decision");

            var reserveFrontierTerritory = new PrototypeTerritoryWorld();
            Check(reserveFrontierTerritory.Generate(60, 60, 271828, factionIds, land, terrain) &&
                reserveFrontierTerritory.GetFactionUnclaimedFrontierRegions("AI_001").Count > 0,
                "AI upkeep-reserve scenario has a reachable unclaimed frontier");
            var reserveFrontierAi = new PrototypeAiNationSimulation();
            reserveFrontierAi.Initialize(hierarchy);
            reserveFrontierAi.nations.RemoveAll(n => n == null || n.factionId != "AI_001");
            PrototypeAiNationState reserveFrontierNation = reserveFrontierAi.nations.Count == 1
                ? reserveFrontierAi.nations[0] : null;
            int reserveHourlyProduction = reserveFrontierTerritory.GetHourlyProduction("AI_001").food;
            int reserveGarrisonUpkeep = reserveFrontierTerritory.GetFactionGarrisonUpkeep("AI_001");
            // Make the starting treasury non-negative even on maps whose hourly
            // food production exceeds the old fixed 400-spearman fixture.
            int reserveFoodAfterTick = balance.aiFoodEmergencyThreshold +
                (balance.aiFoodTreasuryReserve - balance.aiFoodEmergencyThreshold) / 2;
            if (reserveFrontierNation != null)
            {
                // The territory world owns the starting garrison and its local upkeep.
                // Do not seed the retired AI field-army ledger in this scenario: doing so
                // would make a village-economy reserve test depend on a second, obsolete
                // military food account.
                reserveFrontierNation.spearmen = 0;
                reserveFrontierNation.archers = 0;
                reserveFrontierNation.cavalry = 0;
                reserveFrontierNation.rams = 0;
                reserveFrontierNation.catapults = 0;
                PrototypeTerritoryTile reserveCapital =
                    reserveFrontierTerritory.GetFactionCapitalSettlement("AI_001");
                if (reserveCapital != null)
                {
                    // AdvanceSettlementEconomyHour applies local production first and
                    // charges this settlement's garrison once. Seed the actual village
                    // store so the post-tick balance lands between the configured
                    // emergency and expansion reserve thresholds.
                    reserveCapital.resourceFood = System.Math.Max(0,
                        reserveFoodAfterTick - reserveHourlyProduction + reserveGarrisonUpkeep);
                }
            }
            int reserveFrontierCooldownBefore = reserveFrontierNation == null
                ? 0 : reserveFrontierNation.nextExpansionTurn;
            reserveFrontierTerritory.turn = 1;
            List<PrototypeAiTurnResult> reserveFrontierTurns =
                reserveFrontierAi.AdvanceHour(reserveFrontierTerritory, hierarchy, 1, 271828);
            bool reserveFrontierResultFound = reserveFrontierTurns.Count == 1 &&
                reserveFrontierTurns[0].factionId == "AI_001";
            Check(reserveFrontierResultFound && reserveFrontierNation != null &&
                !reserveFrontierTurns[0].territoryClaimed &&
                reserveFoodAfterTick > balance.aiFoodEmergencyThreshold &&
                reserveFoodAfterTick < balance.aiFoodTreasuryReserve &&
                reserveFrontierNation.food == reserveFoodAfterTick &&
                reserveFrontierNation.nextExpansionTurn == reserveFrontierCooldownBefore &&
                reserveFrontierNation.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings,
                "AI expansion reserve uses authoritative village food after settlement-garrison upkeep");

            var commandTerritory = new PrototypeTerritoryWorld();
            Check(commandTerritory.Generate(60, 60, 271828, factionIds, land, terrain),
                "Shared frontier command receives a deterministic territory fixture");
            var claimTreasury = new PrototypeResourceBundle {
                wood = balance.frontierClaimWood + 10,
                food = balance.frontierClaimFood + 10,
                gold = balance.frontierClaimGold + 10
            };
            var claimCommand = new PrototypeCampaignCommand {
                actorFactionId = "AI_001",
                type = PrototypeCampaignCommandType.ClaimAdjacent
            };
            int tilesBeforeCommandClaim = commandTerritory.CountOwnedTiles("AI_001");
            PrototypeTerritoryTile claimedCommandTile;
            string claimReason;
            bool claimExecuted = PrototypeCampaignCommandExecutor.TryExecute(
                claimCommand, claimTreasury, null, commandTerritory, 7,
                out claimedCommandTile, out claimReason);
            Check(claimExecuted && claimedCommandTile != null &&
                commandTerritory.CountOwnedTiles("AI_001") == tilesBeforeCommandClaim + 1 &&
                claimTreasury.wood == 10 && claimTreasury.food == 10 && claimTreasury.gold == 10,
                "Shared frontier command claims one adjacent tile and deducts canonical costs once");
            var frontierClaimCost = new PrototypeResourceBundle {
                wood = balance.frontierClaimWood, food = balance.frontierClaimFood,
                gold = balance.frontierClaimGold
            };
            var poorClaimTreasury = CreateOneResourceShort(frontierClaimCost);
            var poorClaimTreasuryBefore = CopyResources(poorClaimTreasury);
            bool frontierClaimHasCost = HasPositiveResourceCost(frontierClaimCost);
            int tilesBeforeRejectedClaim = commandTerritory.CountOwnedTiles("AI_001");
            bool poorClaimExecuted = frontierClaimHasCost && PrototypeCampaignCommandExecutor.TryExecute(
                claimCommand, poorClaimTreasury, null, commandTerritory, 8,
                out claimedCommandTile, out claimReason);
            Check(!frontierClaimHasCost || (!poorClaimExecuted && claimedCommandTile == null &&
                commandTerritory.CountOwnedTiles("AI_001") == tilesBeforeRejectedClaim &&
                ResourcesEqual(poorClaimTreasury, poorClaimTreasuryBefore)),
                "Insufficient frontier command resources reject without territory or treasury mutation");

            PrototypeResourceBundle facilityUpgradeCost;
            int ignoredFacilityWorkHours;
            bool facilityUpgradeTermsAvailable = PrototypeCampaignFacilityRules.TryGetTerms(
                0, out facilityUpgradeCost, out ignoredFacilityWorkHours);
            var facilityTreasury = new PrototypeResourceBundle {
                wood = facilityUpgradeTermsAvailable ? facilityUpgradeCost.wood : 0,
                stone = facilityUpgradeTermsAvailable ? facilityUpgradeCost.stone : 0,
                iron = facilityUpgradeTermsAvailable ? facilityUpgradeCost.iron : 0,
                food = facilityUpgradeTermsAvailable ? facilityUpgradeCost.food : 0,
                gold = facilityUpgradeTermsAvailable ? facilityUpgradeCost.gold : 0
            };
            var facilityCommand = new PrototypeCampaignCommand {
                actorFactionId = "AI_001",
                type = PrototypeCampaignCommandType.UpgradeSpecialistFacility,
                facilityType = 0,
                woodCost = facilityUpgradeTermsAvailable ? facilityUpgradeCost.wood : 0,
                goldCost = facilityUpgradeTermsAvailable ? facilityUpgradeCost.gold : 0
            };
            PrototypeTerritoryTile upgradedFacilityTile;
            bool facilityUpgraded = PrototypeCampaignCommandExecutor.TryExecute(
                facilityCommand, facilityTreasury, null, commandTerritory, 9,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(facilityUpgradeTermsAvailable && facilityUpgraded && upgradedFacilityTile != null &&
                upgradedFacilityTile.farmLevel > 0 &&
                facilityTreasury.wood == 0 && facilityTreasury.stone == 0 &&
                facilityTreasury.iron == 0 && facilityTreasury.food == 0 && facilityTreasury.gold == 0,
                "Shared specialist facility command upgrades a farm and charges its exact costs once");

            var poorFacilityTreasury = facilityUpgradeTermsAvailable
                ? CreateOneResourceShort(facilityUpgradeCost) : new PrototypeResourceBundle();
            var poorFacilityTreasuryBefore = CopyResources(poorFacilityTreasury);
            bool facilityUpgradeHasCost = facilityUpgradeTermsAvailable &&
                HasPositiveResourceCost(facilityUpgradeCost);
            PrototypeTerritoryTile facilitySiteAfterSuccess = upgradedFacilityTile;
            int farmLevelBeforeRejectedUpgrade = facilitySiteAfterSuccess == null ? 0 : facilitySiteAfterSuccess.farmLevel;
            bool poorFacilityUpgrade = facilityUpgradeHasCost && PrototypeCampaignCommandExecutor.TryExecute(
                facilityCommand, poorFacilityTreasury, null, commandTerritory, 10,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(!facilityUpgradeHasCost || (!poorFacilityUpgrade && upgradedFacilityTile == null &&
                facilitySiteAfterSuccess != null && facilitySiteAfterSuccess.farmLevel == farmLevelBeforeRejectedUpgrade &&
                commandTerritory.CountOwnedTiles("AI_001") == tilesBeforeRejectedClaim &&
                ResourcesEqual(poorFacilityTreasury, poorFacilityTreasuryBefore)),
                "Insufficient specialist facility command resources reject without treasury or territory mutation");

            string[] facilityActors = { "PLAYER", "AI_001" };
            for (int actorIndex = 0; actorIndex < facilityActors.Length; actorIndex++)
            {
                string facilityActor = facilityActors[actorIndex];
                for (int facilityType = 0; facilityType <= 5; facilityType++)
                {
                    PrototypeResourceBundle canonicalCost;
                    int canonicalWorkHours;
                    bool termsAvailable = PrototypeCampaignFacilityRules.TryGetTerms(
                        facilityType, out canonicalCost, out canonicalWorkHours);
                    var parityTerritory = new PrototypeTerritoryWorld();
                    bool parityWorldGenerated = parityTerritory.Generate(
                        60, 60, 271828, factionIds, land, terrain);
                    PrototypeTerritoryTile facilitySite = null;
                    bool siteAvailable = parityWorldGenerated &&
                        parityTerritory.TryFindFacilityConstructionSite(
                            facilityActor, facilityType, out facilitySite);
                    var parityTreasury = new PrototypeResourceBundle {
                        wood = (canonicalCost == null ? 0 : canonicalCost.wood) + 7,
                        stone = (canonicalCost == null ? 0 : canonicalCost.stone) + 7,
                        iron = (canonicalCost == null ? 0 : canonicalCost.iron) + 7,
                        food = (canonicalCost == null ? 0 : canonicalCost.food) + 7,
                        gold = (canonicalCost == null ? 0 : canonicalCost.gold) + 7
                    };
                    PrototypeSettlementOverview facilityBefore = facilitySite == null ? null :
                        parityTerritory.GetFactionSettlementOverview(facilityActor, facilitySite.settlementId);
                    var parityCommand = new PrototypeCampaignCommand {
                        actorFactionId = facilityActor,
                        type = PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                        facilityType = facilityType,
                        settlementX = facilitySite == null ? -1 : facilitySite.x,
                        settlementZ = facilitySite == null ? -1 : facilitySite.z
                    };
                    PrototypeTerritoryTile ignoredClaim;
                    PrototypeTerritoryTile ignoredUpgrade;
                    bool parityQueued = termsAvailable && siteAvailable && facilityBefore != null &&
                        PrototypeCampaignCommandExecutor.TryExecute(parityCommand, parityTreasury,
                            null, parityTerritory, 11, out ignoredClaim, out ignoredUpgrade, out claimReason);
                    bool exactCostCharged = parityQueued &&
                        parityTreasury.wood == 7 && parityTreasury.stone == 7 &&
                        parityTreasury.iron == 7 && parityTreasury.food == 7 &&
                        parityTreasury.gold == 7;
                    int beforeLevel = 0;
                    if (facilityBefore != null)
                    {
                        switch (facilityType)
                        {
                            case 0: beforeLevel = facilityBefore.farmLevel; break;
                            case 1: beforeLevel = facilityBefore.lumberyardLevel; break;
                            case 2: beforeLevel = facilityBefore.quarryLevel; break;
                            case 3: beforeLevel = facilityBefore.mineLevel; break;
                            case 4: beforeLevel = facilityBefore.marketLevel; break;
                            case 5: beforeLevel = facilityBefore.pastureLevel; break;
                        }
                    }
                    // TryGetTerms returns the canonical command duration sentinel;
                    // the shared territory queue resolves it to the target-level duration.
                    int expectedConstructionHours = parityQueued
                        ? PrototypeCampaignFacilityRules.GetConstructionWorkHours(beforeLevel + 1)
                        : canonicalWorkHours;
                    bool canonicalDurationQueued = parityQueued &&
                        facilitySite.constructionQueue != null && facilitySite.constructionQueue.Count > 0 &&
                        facilitySite.constructionQueue[0] != null &&
                        facilitySite.constructionQueue[0].remainingWorkHours == expectedConstructionHours;
                    PrototypeResourceBundle productionBefore = parityQueued
                        ? parityTerritory.GetSettlementFacilityHourlyProduction(facilityActor, facilitySite.x, facilitySite.z) : new PrototypeResourceBundle();
                    var completionEvents = new List<PrototypeCompletedSettlementConstruction>();
                    int incompleteHours = parityQueued
                        ? parityTerritory.AdvanceSettlementConstruction(expectedConstructionHours - 1, completionEvents) : 0;
                    PrototypeResourceBundle productionBeforeCompletion = parityQueued
                        ? parityTerritory.GetSettlementFacilityHourlyProduction(facilityActor, facilitySite.x, facilitySite.z) : new PrototypeResourceBundle();
                    bool productionWaitedForCompletion = parityQueued && incompleteHours == 0 &&
                        completionEvents.Count == 0 &&
                        productionBeforeCompletion.food == productionBefore.food &&
                        productionBeforeCompletion.wood == productionBefore.wood &&
                        productionBeforeCompletion.stone == productionBefore.stone &&
                        productionBeforeCompletion.iron == productionBefore.iron &&
                        productionBeforeCompletion.gold == productionBefore.gold;
                    int finalWorkHour = parityQueued
                        ? parityTerritory.AdvanceSettlementConstruction(1, completionEvents) : 0;
                    int parityCompleted = incompleteHours + finalWorkHour;
                    PrototypeResourceBundle productionAfter = parityQueued
                        ? parityTerritory.GetSettlementFacilityHourlyProduction(facilityActor, facilitySite.x, facilitySite.z) : new PrototypeResourceBundle();
                    PrototypeCampaignBalanceSettings activeBalance = PrototypeCampaignBalanceSettings.Current;
                    int expectedFoodDelta = facilityType == 0 ? activeBalance.facilityFarmHourlyYield :
                        facilityType == 5 ? activeBalance.facilityPastureHourlyYield : 0;
                    int expectedWoodDelta = facilityType == 1 ? activeBalance.facilityLumberyardHourlyYield : 0;
                    int expectedStoneDelta = facilityType == 2 ? activeBalance.facilityQuarryHourlyYield : 0;
                    int expectedIronDelta = facilityType == 3 ? activeBalance.facilityMineHourlyYield : 0;
                    int expectedGoldDelta = 0; // Markets unlock exchange; they never produce gold.
                    bool productionDeltaMatches =
                        productionAfter.food - productionBefore.food == expectedFoodDelta &&
                        productionAfter.wood - productionBefore.wood == expectedWoodDelta &&
                        productionAfter.stone - productionBefore.stone == expectedStoneDelta &&
                        productionAfter.iron - productionBefore.iron == expectedIronDelta &&
                        productionAfter.gold - productionBefore.gold == expectedGoldDelta;
                    PrototypeSettlementOverview facilityAfter = facilitySite == null ? null :
                        parityTerritory.GetFactionSettlementOverview(facilityActor, facilitySite.settlementId);
                    int afterLevel = 0;
                    if (facilityAfter != null)
                    {
                        switch (facilityType)
                        {
                            case 0: afterLevel = facilityAfter.farmLevel; break;
                            case 1: afterLevel = facilityAfter.lumberyardLevel; break;
                            case 2: afterLevel = facilityAfter.quarryLevel; break;
                            case 3: afterLevel = facilityAfter.mineLevel; break;
                            case 4: afterLevel = facilityAfter.marketLevel; break;
                            case 5: afterLevel = facilityAfter.pastureLevel; break;
                        }
                    }
                    bool parityPassed = parityQueued && exactCostCharged && canonicalDurationQueued &&
                        productionWaitedForCompletion &&
                        parityCompleted == 1 && completionEvents.Count == 1 &&
                        completionEvents[0].factionId == facilityActor &&
                        completionEvents[0].facilityType == facilityType &&
                        afterLevel == beforeLevel + 1 && productionDeltaMatches;
                    if (!parityPassed)
                        UnityEngine.Debug.LogError("ELDORIA AI FACILITY DIAGNOSTIC: actor=" + facilityActor +
                            " facility=" + facilityType + " site=" + siteAvailable +
                            " queued=" + parityQueued + " reason=" + claimReason +
                            " cost=" + exactCostCharged + " duration=" + canonicalDurationQueued +
                            " waited=" + productionWaitedForCompletion + " completed=" + parityCompleted +
                            " events=" + completionEvents.Count + " level=" + beforeLevel + "->" + afterLevel +
                            " production=" + productionDeltaMatches +
                            " delta=" + (productionAfter.food-productionBefore.food) + "," +
                            (productionAfter.wood-productionBefore.wood) + "," +
                            (productionAfter.stone-productionBefore.stone) + "," +
                            (productionAfter.iron-productionBefore.iron) + "," +
                            (productionAfter.gold-productionBefore.gold) + " expected=" +
                            expectedFoodDelta + "," + expectedWoodDelta + "," + expectedStoneDelta + "," +
                            expectedIronDelta + "," + expectedGoldDelta);
                    Check(parityPassed,
                        "Shared construction and hourly production parity for " + facilityActor +
                        " facility " + facilityType +
                        " (canonical cost, no pre-completion yield, exact post-completion yield and ownership event)");
                }
            }


            var settlementProjectCost = new PrototypeResourceBundle {
                wood = PrototypeCampaignCommandExecutor.SettlementProjectWoodCost,
                stone = PrototypeCampaignCommandExecutor.SettlementProjectStoneCost,
                gold = PrototypeCampaignCommandExecutor.SettlementProjectGoldCost
            };
            var poorSettlementTreasury = CreateOneResourceShort(settlementProjectCost);
            var poorSettlementTreasuryBefore = CopyResources(poorSettlementTreasury);
            bool settlementProjectHasCost = HasPositiveResourceCost(settlementProjectCost);
            var settlementFundingCommand = new PrototypeCampaignCommand {
                actorFactionId = "AI_001",
                type = PrototypeCampaignCommandType.FundSettlementProject,
                settlementProjectCount = 0,
                woodCost = settlementProjectCost.wood,
                stoneCost = settlementProjectCost.stone,
                goldCost = settlementProjectCost.gold
            };
            int settlementTilesBeforeFunding = commandTerritory.CountOwnedTiles("AI_001");
            bool poorSettlementFunding = PrototypeCampaignCommandExecutor.TryExecute(
                settlementFundingCommand, poorSettlementTreasury, null, commandTerritory, 11,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(!settlementProjectHasCost || (!poorSettlementFunding && claimedCommandTile == null &&
                commandTerritory.CountOwnedTiles("AI_001") == settlementTilesBeforeFunding &&
                ResourcesEqual(poorSettlementTreasury, poorSettlementTreasuryBefore)),
                "Insufficient settlement project resources reject without treasury or territory mutation");

            var discountedSettlementCommand = settlementFundingCommand;
            discountedSettlementCommand.woodCost = settlementProjectCost.wood == 1
                ? settlementProjectCost.wood + 1 : PrototypeMathf.Max(0, settlementProjectCost.wood - 1);
            var discountedTreasury = new PrototypeResourceBundle {
                wood = settlementProjectCost.wood * 2,
                stone = settlementProjectCost.stone * 2,
                gold = settlementProjectCost.gold * 2
            };
            bool discountedSettlementFunding = PrototypeCampaignCommandExecutor.TryExecute(
                discountedSettlementCommand, discountedTreasury, null, commandTerritory, 11,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(!discountedSettlementFunding &&
                discountedTreasury.wood == settlementProjectCost.wood * 2 &&
                discountedTreasury.stone == settlementProjectCost.stone * 2 &&
                discountedTreasury.gold == settlementProjectCost.gold * 2,
                "Settlement project command rejects caller-supplied discounted costs");

            var unownedSettlementCommand = settlementFundingCommand;
            unownedSettlementCommand.actorFactionId = "NO_OWNED_TERRITORY";
            var unownedSettlementTreasury = new PrototypeResourceBundle {
                wood = settlementProjectCost.wood * 2,
                stone = settlementProjectCost.stone * 2,
                gold = settlementProjectCost.gold * 2
            };
            bool unownedSettlementFunding = PrototypeCampaignCommandExecutor.TryExecute(
                unownedSettlementCommand, unownedSettlementTreasury, null, commandTerritory, 11,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(!unownedSettlementFunding &&
                unownedSettlementTreasury.wood == settlementProjectCost.wood * 2 &&
                unownedSettlementTreasury.stone == settlementProjectCost.stone * 2 &&
                unownedSettlementTreasury.gold == settlementProjectCost.gold * 2,
                "Settlement project funding rejects factions without owned territory");

            var settlementTreasury = new PrototypeResourceBundle {
                wood = settlementProjectCost.wood * 2,
                stone = settlementProjectCost.stone * 2,
                gold = settlementProjectCost.gold * 2
            };
            bool firstSettlementStage = PrototypeCampaignCommandExecutor.TryExecute(
                settlementFundingCommand, settlementTreasury, null, commandTerritory, 12,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            var secondSettlementStageCommand = settlementFundingCommand;
            secondSettlementStageCommand.settlementProjectCount = 1;
            bool secondSettlementStage = PrototypeCampaignCommandExecutor.TryExecute(
                secondSettlementStageCommand, settlementTreasury, null, commandTerritory, 13,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(firstSettlementStage && secondSettlementStage &&
                settlementTreasury.wood == 0 && settlementTreasury.stone == 0 &&
                settlementTreasury.gold == 0,
                "Shared settlement project command funds both stages and charges exact costs");

            // Settlement-development planning requires three owned tiles in one region.
            // Starting realms now have one capital, so this scenario explicitly supplies
            // two post-expansion holdings rather than relying on a four-tile free start.
            bool ai001ExpansionFixture = SeedConnectedHoldings(
                commandTerritory, "AI_001", 2);
            Check(ai001ExpansionFixture,
                "Settlement-development fixture starts from a connected three-tile AI_001 realm");
            var prematureSettlementCommand = new PrototypeCampaignCommand {
                actorFactionId = "AI_001",
                type = PrototypeCampaignCommandType.EstablishSettlement,
                settlementProjectCount = 1
            };
            int settlementsBeforePremature = commandTerritory.CountOwnedSettlements("AI_001");
            bool prematureSettlement = PrototypeCampaignCommandExecutor.TryExecute(
                prematureSettlementCommand, null, null, commandTerritory, 14,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(!prematureSettlement && claimedCommandTile == null &&
                commandTerritory.CountOwnedSettlements("AI_001") == settlementsBeforePremature,
                "Settlement establishment rejects before two project stages without territory mutation");

            var excessSettlementStageCommand = prematureSettlementCommand;
            excessSettlementStageCommand.settlementProjectCount = 3;
            bool excessSettlementStage = PrototypeCampaignCommandExecutor.TryExecute(
                excessSettlementStageCommand, null, null, commandTerritory, 14,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(!excessSettlementStage && claimedCommandTile == null &&
                commandTerritory.CountOwnedSettlements("AI_001") == settlementsBeforePremature,
                "Settlement establishment rejects invalid project stages above the exact completion stage");

            int plannedSettlementRegion =
                commandTerritory.GetFactionBestSettlementDevelopmentRegion("AI_001");
            var establishSettlementCommand = prematureSettlementCommand;
            establishSettlementCommand.settlementProjectCount = 2;
            establishSettlementCommand.usePreferredSettlementRegion = plannedSettlementRegion >= 0;
            establishSettlementCommand.preferredSettlementRegionIndex = plannedSettlementRegion;
            bool settlementEstablished = PrototypeCampaignCommandExecutor.TryExecute(
                establishSettlementCommand, null, null, commandTerritory, 15,
                out claimedCommandTile, out upgradedFacilityTile, out claimReason);
            Check(plannedSettlementRegion >= 0 &&
                commandTerritory.GetFactionBestSettlementDevelopmentRegion("UNKNOWN") == -1 &&
                settlementEstablished && claimedCommandTile != null &&
                !string.IsNullOrEmpty(claimedCommandTile.settlementId) &&
                commandTerritory.GetRegionIndex(claimedCommandTile.x, claimedCommandTile.z) ==
                    plannedSettlementRegion &&
                commandTerritory.CountOwnedSettlements("AI_001") == settlementsBeforePremature + 1,
                "AI settlement planning uses population, prosperity, development, and regional land to found in its selected region");

            territory.turn = 1;
            int aiFirstNationTilesBefore = territory.CountOwnedTiles("AI_001");
            // Snapshot the authoritative garrison burden before the tick mutates
            // territory; the post-tick value is not a valid input to a pre-tick ledger check.
            int firstHourGarrisonUpkeep = territory.GetFactionGarrisonUpkeep("AI_001");
            var first = ai.AdvanceHour(territory);
            int claimed = 0;
            for (int i = 0; i < first.Count; i++) if (first[i].territoryClaimed) claimed++;
            Check(first.Count == ai.Nations.Count, "Every AI nation advances once per campaign hour");
            Check(claimed == ai.Nations.Count &&
                territory.CountOwnedTiles("AI_001") == aiFirstNationTilesBefore + 1,
                "AI expansion claims one adjacent tile for each eligible sovereign's developed starting core");
            Check(ai.Nations[0].wood == startingWood + first[0].hourlyProduction.wood - balance.frontierClaimWood &&
                ai.Nations[0].gold == startingGold + first[0].hourlyProduction.gold - balance.frontierClaimGold,
                "Autonomous frontier expansion deducts its wood and gold cost after production");
            Check(ai.Nations[0].nextExpansionTurn >= 1 + balance.aiExpansionCooldownBaseHours,
                "Autonomous expansion receives a deterministic multi-hour cooldown instead of claiming every hour");
            int expectedFirstHourFood = startingFood + first[0].hourlyProduction.food -
                firstHourGarrisonUpkeep -
                (first[0].territoryClaimed ? balance.frontierClaimFood : 0);
            int actualFirstHourFood = ai.Nations[0].food;
            Check(ai.Nations[0].turnsOperated == 1 &&
                actualFirstHourFood == System.Math.Max(0, expectedFirstHourFood),
                "AI economy produces food and pays its authoritative settlement-garrison upkeep deterministically" +
                " | start=" + startingFood +
                ", production=" + first[0].hourlyProduction.food +
                ", garrisonUpkeep=" + firstHourGarrisonUpkeep +
                ", claimCost=" + (first[0].territoryClaimed ? balance.frontierClaimFood : 0) +
                ", expected=" + System.Math.Max(0, expectedFirstHourFood) +
                ", actual=" + actualFirstHourFood);

            var reconstructionAi = new PrototypeAiNationSimulation();
            reconstructionAi.Initialize(hierarchy);
            PrototypeAiNationState reconstructedState = reconstructionAi.Nations[0];
            reconstructedState.ownedTiles = 0;
            reconstructedState.settlements = 0;
            reconstructedState.regions = 0;
            reconstructedState.familyHeirlooms = 0;
            reconstructedState.imperialHeirlooms = 0;
            reconstructionAi.AdvanceHour(territory, hierarchy, territory.turn + 1, 271828);
            Check(reconstructedState.ownedTiles == territory.CountOwnedTiles("AI_001") &&
                reconstructedState.settlements == Mathf.Max(1, territory.CountOwnedSettlements("AI_001")) &&
                reconstructedState.regions == Mathf.Max(1, territory.CountOwnedRegions("AI_001")) &&
                reconstructedState.ownedTiles > 0 && reconstructedState.settlements > 0,
                "An active AI realm rebuilds its economic footprint from authoritative territory after reconstruction");
            Check(hierarchy.Find("AI_001").controlledSettlements == reconstructedState.settlements &&
                hierarchy.Find("AI_001").controlledRegions == reconstructedState.regions,
                "Reconstructed AI territory progress is reconciled into the political hierarchy");

            ai.Nations[0].food = 10;
            ai.Nations[0].spearmen = 0;
            ai.Nations[0].archers = 0;
            ai.Nations[0].cavalry = 0;
            ai.Nations[0].rams = 0;
            ai.Nations[0].catapults = 0;
            ai.Nations[0].wood = 40;
            ai.Nations[0].gold = 40;
            ai.AdvanceHour();
            Check(ai.Nations[0].currentGoal == PrototypeAiStrategicGoal.SecureFood &&
                ai.Nations[0].farms > 0,
                "AI responds to a food crisis with farm construction");
            Check(ai.Nations[0].lastDecision != "Founding administration",
                "AI records an executed strategic decision");

            var foodRecoveryHierarchy = new PrototypeFactionHierarchy();
            foodRecoveryHierarchy.CreateStartingFactions(50);
            var foodRecoveryAi = new PrototypeAiNationSimulation();
            foodRecoveryAi.Initialize(foodRecoveryHierarchy);
            PrototypeAiNationState foodRecoveryNation = foodRecoveryAi.Nations[0];
            foodRecoveryNation.food = 0;
            foodRecoveryNation.spearmen = 20;
            foodRecoveryNation.archers = 0;
            foodRecoveryNation.cavalry = 0;
            foodRecoveryNation.rams = 0;
            foodRecoveryNation.catapults = 0;
            foodRecoveryAi.AdvanceHour();
            Check(foodRecoveryNation.food == 0 && foodRecoveryNation.foodShortageHours == 1 &&
                foodRecoveryNation.currentGoal == PrototypeAiStrategicGoal.SecureFood &&
                foodRecoveryNation.farms == 1,
                "AI food shortage is recorded and its first recovery farm is invested through the normal decision path");
            // The first farm's output is tested against a deliberately reduced
            // upkeep load; otherwise a 20-spearman force still consumes more food
            // than one newly completed farm can produce in a single hour.
            foodRecoveryNation.spearmen = 0;
            foodRecoveryNation.wood = 0;
            foodRecoveryNation.gold = 0;
            foodRecoveryAi.AdvanceHour();
            Check(foodRecoveryNation.food > 0 && foodRecoveryNation.foodShortageHours == 0,
                "AI food-shortage duration resets only after hourly production covers upkeep and leaves a positive reserve");

            var foodSecurityHierarchy = new PrototypeFactionHierarchy();
            foodSecurityHierarchy.CreateStartingFactions(50);
            var foodSecurityAi = new PrototypeAiNationSimulation();
            foodSecurityAi.Initialize(foodSecurityHierarchy);
            PrototypeAiNationState foodSecurityNation = foodSecurityAi.Nations[0];
            foodSecurityNation.food = 0;
            // Keep upkeep above regional output so the scenario remains a genuine crisis
            // regardless of terrain-specific starting food production.
            foodSecurityNation.spearmen = 200;
            foodSecurityNation.archers = 0;
            foodSecurityNation.cavalry = 0;
            foodSecurityNation.rams = 0;
            foodSecurityNation.catapults = 0;
            foodSecurityNation.wood = 100;
            foodSecurityNation.gold = 100;
            int foodCrisisSpearmenBefore = foodSecurityNation.spearmen;
            int foodCrisisArchersBefore = foodSecurityNation.archers;
            int foodCrisisCavalryBefore = foodSecurityNation.cavalry;
            PrototypeCampaignBalanceSettings foodSecurityOriginalBalance =
                PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings foodSecurityBalance =
                PrototypeCampaignBalanceSettings.CreateDefaults();
            // Keep the farm visibly in progress across the two hourly AI decisions.
            foodSecurityBalance.constructionWorkHours = 2;
            PrototypeCampaignBalanceSettings.Current = foodSecurityBalance;
            var foodSecurityTerritory = new PrototypeTerritoryWorld();
            var foodSecurityFactionIds = new List<string>();
            for (int factionIndex = 0; factionIndex < foodSecurityHierarchy.Factions.Count; factionIndex++)
                foodSecurityFactionIds.Add(foodSecurityHierarchy.Factions[factionIndex].factionId);
            Check(foodSecurityTerritory.Generate(60, 60, 314159, foodSecurityFactionIds, land, terrain),
                "Food security AI receives a deterministic territory fixture");
            PrototypeTerritoryTile foodSecurityCapital =
                foodSecurityTerritory.GetFactionCapitalSettlement(foodSecurityNation.factionId);
            if (foodSecurityCapital != null) foodSecurityCapital.resourceFood = 0;
            foodSecurityTerritory.turn = 1;
            foodSecurityAi.AdvanceHour(foodSecurityTerritory, foodSecurityHierarchy, 1, 314159);
            int queuedFoodFarms = 0;
            PrototypeTerritoryTile foodSecuritySite = null;
            for (int tileIndex = 0; tileIndex < foodSecurityTerritory.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = foodSecurityTerritory.tiles[tileIndex];
                if (tile == null || tile.ownerFactionId != foodSecurityNation.factionId ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                if (tile.constructionQueue != null)
                    for (int orderIndex = 0; orderIndex < tile.constructionQueue.Count; orderIndex++)
                        if (tile.constructionQueue[orderIndex] != null &&
                            tile.constructionQueue[orderIndex].facilityType == 0)
                        {
                            queuedFoodFarms++;
                            foodSecuritySite = tile;
                        }
            }
            bool foodFarmQueued = foodSecurityTerritory.HasQueuedFacilityConstruction(
                foodSecurityNation.factionId, 0);
            foodSecurityNation.food = 0;
            foodSecurityAi.AdvanceHour(foodSecurityTerritory, foodSecurityHierarchy, 2, 314159);
            int queuedFoodFarmsAfterSecondHour = 0;
            for (int tileIndex = 0; tileIndex < foodSecurityTerritory.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = foodSecurityTerritory.tiles[tileIndex];
                if (tile == null || tile.ownerFactionId != foodSecurityNation.factionId ||
                    string.IsNullOrEmpty(tile.settlementId) || tile.constructionQueue == null) continue;
                for (int orderIndex = 0; orderIndex < tile.constructionQueue.Count; orderIndex++)
                    if (tile.constructionQueue[orderIndex] != null &&
                        tile.constructionQueue[orderIndex].facilityType == 0)
                        queuedFoodFarmsAfterSecondHour++;
            }
            Check(foodFarmQueued && queuedFoodFarms == 1 && queuedFoodFarmsAfterSecondHour == 1 &&
                foodSecuritySite != null && foodSecuritySite.constructionQueue.Count == 1,
                "Territory-backed AI food crisis queues exactly one farm and does not duplicate it on the next hourly decision");

            Check(foodSecurityNation.spearmen == foodCrisisSpearmenBefore &&
                foodSecurityNation.archers == foodCrisisArchersBefore &&
                foodSecurityNation.cavalry == foodCrisisCavalryBefore,
                "Legacy AI food-security policy preserves its field-army ledger during migration");
            PrototypeCampaignBalanceSettings.Current = foodSecurityOriginalBalance;

            var settlementBuilder = new PrototypeTerritoryWorld();
            Check(settlementBuilder.Generate(60, 60, 271828, factionIds, land, terrain),
                "Settlement construction uses the current configurable territory grid");
            for (int i = 0; i < 3; i++)
            {
                PrototypeTerritoryTile ignoredTile;
                settlementBuilder.TryClaimAdjacent("AI_001", i + 1, out ignoredTile);
            }
            int settlementsBefore = settlementBuilder.CountOwnedSettlements("AI_001");
            PrototypeTerritoryTile founded;
            Check(settlementBuilder.TryEstablishSettlement("AI_001", 4, out founded) &&
                settlementBuilder.CountOwnedSettlements("AI_001") == settlementsBefore + 1 &&
                founded.ownerFactionId == "AI_001",
                "A sovereign can found a permanent settlement on its own connected land");

            var defenseCommandWorld = new PrototypeTerritoryWorld();
            Check(defenseCommandWorld.Generate(60, 60, 161803, factionIds, land, terrain),
                "Defense command fixture generates a campaign territory");
            PrototypeTerritoryTile defenseCommandSite = null;
            for (int z = 0; z < defenseCommandWorld.height && defenseCommandSite == null; z++)
            for (int x = 0; x < defenseCommandWorld.width; x++)
            {
                PrototypeTerritoryTile candidate = defenseCommandWorld.GetTile(x, z);
                if (candidate != null && candidate.ownerFactionId == "AI_001" &&
                    !string.IsNullOrEmpty(candidate.settlementId))
                { defenseCommandSite = candidate; break; }
            }
            PrototypeTerritoryTile defenseHostileNeighbor = null;
            if (defenseCommandSite != null)
            {
                PrototypeTerritoryTile[] neighbors = {
                    defenseCommandWorld.GetTile(defenseCommandSite.x - 1, defenseCommandSite.z),
                    defenseCommandWorld.GetTile(defenseCommandSite.x + 1, defenseCommandSite.z),
                    defenseCommandWorld.GetTile(defenseCommandSite.x, defenseCommandSite.z - 1),
                    defenseCommandWorld.GetTile(defenseCommandSite.x, defenseCommandSite.z + 1)
                };
                for (int i = 0; i < neighbors.Length; i++)
                    if (neighbors[i] != null && neighbors[i].isLand)
                    { defenseHostileNeighbor = neighbors[i]; break; }
                // Keep exactly one hostile approach so the reserve regression does not
                // accidentally select a different, cheaper frontier settlement.
                for (int i = 0; i < defenseCommandWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile tile = defenseCommandWorld.tiles[i];
                    if (tile != null && tile.ownerFactionId != "AI_001")
                        tile.ownerFactionId = string.Empty;
                }
                if (defenseHostileNeighbor != null)
                    defenseHostileNeighbor.ownerFactionId = "AI_002";
            }
            var defenseCommandTreasury = new PrototypeResourceBundle {
                wood=500, stone=500, iron=500, food=500, gold=500
            };
            int defenseRatingBefore = defenseCommandWorld.GetFactionFortificationRating("AI_001");
            var defenseCommand = new PrototypeCampaignCommand {
                actorFactionId="AI_001", type=PrototypeCampaignCommandType.UpgradeSettlementDefense,
                upgradeWalls=true
            };
            PrototypeTerritoryTile defenseCommandResult;
            string defenseCommandReason;
            bool defenseCommandSucceeded = PrototypeCampaignCommandExecutor.TryExecute(
                defenseCommand, defenseCommandTreasury, null, defenseCommandWorld, 1,
                out _, out defenseCommandResult, out defenseCommandReason);
            Check(defenseCommandSucceeded && defenseCommandResult != null &&
                defenseCommandWorld.GetFactionFortificationRating("AI_001") == defenseRatingBefore + 3 &&
                defenseCommandTreasury.wood < 500 && defenseCommandTreasury.stone < 500 &&
                defenseCommandTreasury.iron < 500 && defenseCommandTreasury.gold < 500,
                "AI and player defense upgrades share canonical wall costs and territorial fortification mutation");
            var unthreatenedDefenseWorld = new PrototypeTerritoryWorld();
            bool unthreatenedGenerated = unthreatenedDefenseWorld.Generate(60, 60, 161803, factionIds, land, terrain);
            if (unthreatenedGenerated)
                for (int z = 0; z < unthreatenedDefenseWorld.height; z++)
                for (int x = 0; x < unthreatenedDefenseWorld.width; x++)
                {
                    PrototypeTerritoryTile candidate = unthreatenedDefenseWorld.GetTile(x, z);
                    if (candidate != null && candidate.ownerFactionId != "AI_001")
                        candidate.ownerFactionId = string.Empty;
                }
            var unthreatenedTreasury = new PrototypeResourceBundle {
                wood=500, stone=500, iron=500, food=500, gold=500
            };
            bool unthreatenedUpgrade = unthreatenedGenerated &&
                PrototypeCampaignCommandExecutor.TryExecute(defenseCommand, unthreatenedTreasury,
                    null, unthreatenedDefenseWorld, 1, out _, out defenseCommandResult, out defenseCommandReason);
            Check(!unthreatenedUpgrade,
                "Defense investment is rejected when a realm has no hostile-adjacent settlement");
            var capitalDefenseWorld = new PrototypeTerritoryWorld();
            bool capitalDefenseGenerated = capitalDefenseWorld.Generate(60, 60, 271828, factionIds, land, terrain);
            PrototypeTerritoryTile capitalDefenseSite = null;
            if (capitalDefenseGenerated)
            {
                for (int z = 0; z < capitalDefenseWorld.height; z++)
                for (int x = 0; x < capitalDefenseWorld.width; x++)
                {
                    PrototypeTerritoryTile candidate = capitalDefenseWorld.GetTile(x, z);
                    if (candidate != null && candidate.ownerFactionId == "AI_001" &&
                        candidate.isCapital && !string.IsNullOrEmpty(candidate.settlementId))
                        capitalDefenseSite = candidate;
                    else if (candidate != null && candidate.ownerFactionId != "AI_001")
                        candidate.ownerFactionId = string.Empty;
                }
            }
            bool capitalBorderPrepared = false;
            if (capitalDefenseSite != null)
            {
                PrototypeTerritoryTile[] neighbors = {
                    capitalDefenseWorld.GetTile(capitalDefenseSite.x - 1, capitalDefenseSite.z),
                    capitalDefenseWorld.GetTile(capitalDefenseSite.x + 1, capitalDefenseSite.z),
                    capitalDefenseWorld.GetTile(capitalDefenseSite.x, capitalDefenseSite.z - 1),
                    capitalDefenseWorld.GetTile(capitalDefenseSite.x, capitalDefenseSite.z + 1)
                };
                for (int i = 0; i < neighbors.Length; i++)
                    if (neighbors[i] != null)
                    { neighbors[i].isLand = true; neighbors[i].ownerFactionId = "AI_002"; capitalBorderPrepared = true; break; }
            }
            var capitalDefenseTreasury = new PrototypeResourceBundle {
                wood=500, stone=500, iron=500, food=500, gold=500
            };
            bool capitalDefenseUpgraded = capitalDefenseGenerated && capitalBorderPrepared &&
                PrototypeCampaignCommandExecutor.TryExecute(defenseCommand, capitalDefenseTreasury,
                    null, capitalDefenseWorld, 1, out _, out defenseCommandResult, out defenseCommandReason);
            Check(capitalDefenseUpgraded && defenseCommandResult == capitalDefenseSite,
                "Strategic defense selection prioritizes an exposed capital");

            var chokeDefenseWorld = new PrototypeTerritoryWorld();
            bool chokeDefenseGenerated = chokeDefenseWorld.Generate(60, 60, 314159, factionIds, land, terrain);
            PrototypeTerritoryTile chokeDefenseSite = null;
            PrototypeTerritoryTile[] chokeNeighbors = null;
            if (chokeDefenseGenerated)
            {
                for (int z = 0; z < chokeDefenseWorld.height && chokeDefenseSite == null; z++)
                for (int x = 0; x < chokeDefenseWorld.width; x++)
                {
                    PrototypeTerritoryTile candidate = chokeDefenseWorld.GetTile(x, z);
                    if (candidate == null) continue;
                    if (candidate.ownerFactionId != "AI_001")
                    { candidate.ownerFactionId = string.Empty; continue; }
                    if (string.IsNullOrEmpty(candidate.settlementId)) continue;
                    PrototypeTerritoryTile[] adjacent = {
                        chokeDefenseWorld.GetTile(x - 1, z), chokeDefenseWorld.GetTile(x + 1, z),
                        chokeDefenseWorld.GetTile(x, z - 1), chokeDefenseWorld.GetTile(x, z + 1)
                    };
                    int landNeighbors = 0;
                    for (int i = 0; i < adjacent.Length; i++)
                        if (adjacent[i] != null && adjacent[i].isLand) landNeighbors++;
                    if (landNeighbors >= 2 || (x > 0 && x < chokeDefenseWorld.width - 1))
                    { chokeDefenseSite = candidate; chokeNeighbors = adjacent; break; }
                }
            }
            int hostileChokeEdges = 0;
            if (chokeNeighbors != null)
                for (int i = 0; i < chokeNeighbors.Length && hostileChokeEdges < 2; i++)
                    if (chokeNeighbors[i] != null)
                    { chokeNeighbors[i].isLand = true; chokeNeighbors[i].ownerFactionId = "AI_002"; hostileChokeEdges++; }
            var chokeDefenseTreasury = new PrototypeResourceBundle {
                wood=500, stone=500, iron=500, food=500, gold=500
            };
            bool chokeDefenseUpgraded = chokeDefenseGenerated && chokeDefenseSite != null &&
                hostileChokeEdges == 2 &&
                PrototypeCampaignCommandExecutor.TryExecute(defenseCommand, chokeDefenseTreasury,
                    null, chokeDefenseWorld, 1, out _, out defenseCommandResult, out defenseCommandReason);
            Check(chokeDefenseUpgraded && defenseCommandResult == chokeDefenseSite,
                "Strategic defense selection recognizes a narrow settlement approach facing multiple hostile edges");
            if (defenseCommandSite != null)
            {
                defenseCommandSite.wallLevel = 0;
                defenseCommandSite.buildingLevel = 0;
            }
            var defensePriorityNation = new PrototypeAiNationState {
                factionId = "AI_001", spearmen = 500, archers = 200,
                wood = 500, stone = 500, iron = 500, gold = 500, food = 5000
            };
            bool exposedRealmPrioritizesDefense = defenseCommandSite != null &&
                PrototypeAiNationSimulation.ShouldPrioritizeFrontierDefense(
                    defensePriorityNation, defenseCommandWorld, 100);
            Check(exposedRealmPrioritizesDefense,
                "An exposed realm with adequate field strength and affordable defenses prioritizes frontier security");
            var insufficientDefenseNation = new PrototypeAiNationState {
                factionId = "AI_001", spearmen = 500, archers = 200,
                wood = 0, stone = 0, iron = 0, gold = 0, food = 5000
            };
            Check(!PrototypeAiNationSimulation.ShouldPrioritizeFrontierDefense(
                insufficientDefenseNation, defenseCommandWorld, 100),
                "An exposed realm does not divert expansion into an unaffordable defense upgrade");
            PrototypeResourceBundle wallReserveCost, worksReserveCost;
            PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(true, 0, out wallReserveCost);
            PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(false, 0, out worksReserveCost);
            var reserveProtectedNation = new PrototypeAiNationState {
                factionId = "AI_001", spearmen = 500, archers = 200,
                wood = balance.aiDefenseInvestmentReserveWood + PrototypeMathf.Min(wallReserveCost.wood, worksReserveCost.wood) - 1,
                stone = balance.aiDefenseInvestmentReserveStone + PrototypeMathf.Min(wallReserveCost.stone, worksReserveCost.stone) - 1,
                iron = balance.aiDefenseInvestmentReserveIron + PrototypeMathf.Min(wallReserveCost.iron, worksReserveCost.iron) - 1,
                gold = balance.aiDefenseInvestmentReserveGold + PrototypeMathf.Min(wallReserveCost.gold, worksReserveCost.gold) - 1,
                food = 5000
            };
            Check(!PrototypeAiNationSimulation.ShouldPrioritizeFrontierDefense(
                reserveProtectedNation, defenseCommandWorld, 100),
                "AI does not spend its protected economic reserves on frontier defense");
            Check(!PrototypeAiNationSimulation.ShouldPrioritizeFrontierDefense(
                defensePriorityNation, unthreatenedDefenseWorld, 100),
                "A well-defended or unexposed resource-rich realm remains eligible for expansion");
            var economyAi = new PrototypeAiNationSimulation();
            economyAi.Initialize(hierarchy);
            var economyNation = economyAi.Nations[0];
            economyNation.settlements = balance.kingSettlementsRequired; economyNation.regions = balance.kingRegionsRequired; economyNation.prestige = balance.kingPrestigeRequired;
            economyNation.familyHeirlooms = balance.kingFamilyHeirloomsRequired; economyNation.imperialHeirlooms = balance.kingImperialHeirloomsRequired;
            economyNation.ownedTiles = 8;
            economyNation.spearmen = 90; economyNation.archers = 0; economyNation.cavalry = 0;
            economyNation.food = 500; economyNation.wood = 200; economyNation.stone = 0;
            economyNation.iron = 100; economyNation.gold = 500;
            economyAi.AdvanceHour();
            Check(economyNation.quarries > 0, "Mature AI realm develops missing stone industry");
            economyNation.stone = 200; economyNation.iron = 0;
            economyAi.AdvanceHour();
            Check(economyNation.mines > 0, "Mature AI realm develops missing iron industry");

            var recruitAi = new PrototypeAiNationSimulation();
            recruitAi.Initialize(hierarchy);
            var recruitNation = recruitAi.Nations[0];
            recruitNation.spearmen = 30; recruitNation.archers = 0;
            recruitNation.settlements = 5; recruitNation.ownedTiles = 5; recruitNation.prestige = balance.grandLordPrestigeRequired;
            recruitNation.familyHeirlooms = 2;
            recruitNation.food = 500; recruitNation.iron = 100; recruitNation.gold = 500;
            recruitAi.AdvanceHour();
            Check(recruitNation.archers >= balance.archersAmount,
                "AI army composition recruits ranged support instead of only spearmen");

            var reserveAi = new PrototypeAiNationSimulation();
            reserveAi.Initialize(hierarchy);
            PrototypeAiNationState reserveNation = reserveAi.Nations[0];
            reserveNation.spearmen = 80;
            reserveNation.archers = 0;
            reserveNation.cavalry = 0;
            reserveNation.settlements = 4;
            reserveNation.ownedTiles = 0;
            reserveNation.prestige = balance.grandLordPrestigeRequired;
            reserveNation.familyHeirlooms = 2;
            reserveNation.food = PrototypeMathf.Max(0, balance.aiFoodEconomicReserve - 1);
            reserveNation.iron = 100;
            reserveNation.gold = 500;
            reserveAi.AdvanceHour();
            Check(reserveNation.food > 0 && reserveNation.archers == 0 &&
                reserveNation.spearmen == 80,
                "Legacy AI recruitment reserve protects the old field-army ledger during migration");

            var wartimeRecoveryAi = new PrototypeAiNationSimulation();
            wartimeRecoveryAi.Initialize(hierarchy);
            PrototypeAiNationState wartimeRecoveryNation = wartimeRecoveryAi.Nations[0];
            wartimeRecoveryNation.spearmen = 0;
            wartimeRecoveryNation.archers = 0;
            wartimeRecoveryNation.cavalry = 0;
            wartimeRecoveryNation.rams = 0;
            wartimeRecoveryNation.catapults = 0;
            wartimeRecoveryNation.food = 500;
            wartimeRecoveryNation.wood = 100;
            wartimeRecoveryNation.iron = 50;
            wartimeRecoveryNation.gold = 100;
            var wartimeRecoveryWars = new PrototypeWarSystem();
            wartimeRecoveryWars.wars.Add(new PrototypeWarRecord {
                attackerId = "AI_001", defenderId = "AI_002", declaredTurn = 1,
                isActive = true, outcome = PrototypeWarOutcome.Ongoing
            });
            wartimeRecoveryAi.AdvanceHour(null, hierarchy, 1, 271828,
                wartimeRecoveryWars, 0);
            Check(wartimeRecoveryNation.MilitaryStrength > 0 &&
                wartimeRecoveryNation.currentGoal == PrototypeAiStrategicGoal.StrengthenArmy &&
                wartimeRecoveryNation.lastDecision.Contains("Recruited a spear company"),
                "LEGACY COMPATIBILITY: AI can rebuild the old zero-strength field army through shared recruitment");

            var postWarRecoveryAi = new PrototypeAiNationSimulation();
            postWarRecoveryAi.Initialize(hierarchy);
            PrototypeAiNationState postWarRecoveryNation = postWarRecoveryAi.Nations[0];
            postWarRecoveryNation.spearmen = 0;
            postWarRecoveryNation.archers = 0;
            postWarRecoveryNation.cavalry = 0;
            postWarRecoveryNation.rams = 0;
            postWarRecoveryNation.catapults = 0;
            postWarRecoveryNation.food = 500;
            postWarRecoveryNation.wood = 100;
            postWarRecoveryNation.iron = 50;
            postWarRecoveryNation.gold = 100;
            var postWarRecoveryWars = new PrototypeWarSystem();
            postWarRecoveryWars.wars.Add(new PrototypeWarRecord {
                attackerId = "AI_001", defenderId = "AI_002", declaredTurn = 1,
                endedTurn = 10, isActive = false, outcome = PrototypeWarOutcome.WhitePeace
            });
            var postWarRecoveryDiplomacy = new PrototypeDiplomacySystem();
            postWarRecoveryDiplomacy.RecordWarConclusion("AI_001", "AI_002", 0, true, 10);
            int postWarRecoveryProbeTurn = 10 + balance.postWarRecoveryWindow;
            postWarRecoveryAi.AdvanceHour(null, hierarchy, postWarRecoveryProbeTurn, 314159,
                postWarRecoveryWars, 0, postWarRecoveryDiplomacy);
            Check(postWarRecoveryNation.MilitaryStrength > 0 &&
                postWarRecoveryNation.currentGoal == PrototypeAiStrategicGoal.StrengthenArmy &&
                postWarRecoveryNation.lastDecision.Contains("Recruited a spear company"),
                "An AI sovereign with a defeated army prioritizes field-force recovery within the configured post-war recovery window");
            var postWarFoodAi = new PrototypeAiNationSimulation();
            postWarFoodAi.Initialize(hierarchy);
            PrototypeAiNationState postWarFoodNation = postWarFoodAi.Nations[0];
            postWarFoodNation.spearmen = 70;
            postWarFoodNation.archers = 30;
            postWarFoodNation.cavalry = 0;
            postWarFoodNation.rams = 0;
            postWarFoodNation.catapults = 0;
            postWarFoodNation.food = 0;
            postWarFoodNation.wood = 100;
            postWarFoodNation.iron = 50;
            postWarFoodNation.gold = 100;
            postWarFoodAi.AdvanceHour(null, hierarchy, postWarRecoveryProbeTurn, 141421,
                postWarRecoveryWars, 0, postWarRecoveryDiplomacy);
            Check(postWarFoodNation.food < balance.aiFoodEmergencyThreshold &&
                postWarFoodNation.currentGoal == PrototypeAiStrategicGoal.SecureFood,
                "LEGACY COMPATIBILITY: post-war AI food security precedes rebuilding the old field army");

            var postWarEconomyAi = new PrototypeAiNationSimulation();
            postWarEconomyAi.Initialize(hierarchy);
            PrototypeAiNationState postWarEconomyNation = postWarEconomyAi.Nations[0];
            postWarEconomyNation.spearmen = 70;
            postWarEconomyNation.archers = 30;
            postWarEconomyNation.cavalry = 0;
            postWarEconomyNation.rams = 0;
            postWarEconomyNation.catapults = 0;
            // Leave a healthy reserve after this fixture's 100-unit hourly army upkeep.
            postWarEconomyNation.food = 1000;
            postWarEconomyNation.wood = 0;
            postWarEconomyNation.stone = 0;
            postWarEconomyNation.iron = 0;
            postWarEconomyNation.gold = 0;
            postWarEconomyAi.AdvanceHour(null, hierarchy, postWarRecoveryProbeTurn, 161803,
                postWarRecoveryWars, 0, postWarRecoveryDiplomacy);
            Check(postWarEconomyNation.currentGoal == PrototypeAiStrategicGoal.EstablishEconomy,
                "LEGACY COMPATIBILITY: post-war AI restores economic reserves before rebuilding the old field army");

            var expiredPostWarAi = new PrototypeAiNationSimulation();
            expiredPostWarAi.Initialize(hierarchy);
            PrototypeAiNationState expiredPostWarNation = expiredPostWarAi.Nations[0];
            expiredPostWarNation.spearmen = 0;
            expiredPostWarNation.archers = 0;
            expiredPostWarNation.cavalry = 0;
            expiredPostWarNation.rams = 0;
            expiredPostWarNation.catapults = 0;
            expiredPostWarNation.food = 500;
            expiredPostWarNation.wood = 100;
            expiredPostWarNation.iron = 50;
            expiredPostWarNation.gold = 100;
            int expiredPostWarProbeTurn = 10 + balance.postWarRecoveryWindow + 1;
            expiredPostWarAi.AdvanceHour(null, hierarchy, expiredPostWarProbeTurn, 314159,
                postWarRecoveryWars, 0, postWarRecoveryDiplomacy);
            Check(expiredPostWarNation.currentGoal != PrototypeAiStrategicGoal.StrengthenArmy ||
                expiredPostWarNation.MilitaryStrength >= balance.aiWartimeMilitaryMinimum,
                "Post-war emergency army recovery expires after its bounded recovery window");

            // A postwar submission must continue through the live AI hourly path:
            // production is calculated, generous tribute is removed from the vassal,
            // loyalty advances, and a later rebellion releases the faction.
            var postwarVassalHierarchy = new PrototypeFactionHierarchy();
            postwarVassalHierarchy.CreateStartingFactions(50);
            bool postwarVassalProgressReady =
                postwarVassalHierarchy.SetFactionProgress("PLAYER",
                    balance.grandLordSettlementsRequired, 1, balance.grandLordPrestigeRequired,
                    balance.grandLordFamilyHeirloomsRequired, 0) &&
                postwarVassalHierarchy.SetFactionProgress("AI_001", 1, 1, 50, 0, 0);
            int postwarSubmissionScore = 0;
            string postwarSubmissionReason = string.Empty;
            bool postwarSubmissionAccepted = postwarVassalProgressReady &&
                postwarVassalHierarchy.TryAcceptDefeatedVassal("PLAYER", "AI_001", 55, true,
                    out postwarSubmissionScore, out postwarSubmissionReason);
            var postwarVassalTerritory = new PrototypeTerritoryWorld();
            bool postwarVassalMapReady = postwarVassalTerritory.Generate(
                60, 60, 271828, factionIds, land, terrain);
            var postwarVassalAi = new PrototypeAiNationSimulation();
            postwarVassalAi.Initialize(postwarVassalHierarchy);
            postwarVassalAi.nations.RemoveAll(n => n == null || n.factionId != "AI_001");
            PrototypeAiNationState postwarVassalNation = postwarVassalAi.Nations.Count == 1
                ? postwarVassalAi.Nations[0] : null;
            if (postwarVassalNation != null)
            {
                postwarVassalNation.wood = 10000;
                postwarVassalNation.stone = 10000;
                postwarVassalNation.iron = 10000;
                postwarVassalNation.food = 10000;
                postwarVassalNation.gold = 10000;
                postwarVassalNation.spearmen = 0;
                postwarVassalNation.archers = 0;
                postwarVassalNation.cavalry = 0;
                postwarVassalNation.rams = 0;
                postwarVassalNation.catapults = 0;
            }
            PrototypeCampaignBalanceSettings vassalBalance = PrototypeCampaignBalanceSettings.Current;
            PrototypeFaction postwarVassalFaction = postwarVassalHierarchy.Find("AI_001");
            int discontentBeforeGenerousTribute = postwarVassalFaction != null &&
                postwarVassalFaction.vassalTerms != null ? postwarVassalFaction.vassalTerms.discontent : 0;
            int loyaltyBeforeGenerousTribute = postwarVassalHierarchy.GetVassalLoyalty("AI_001");
            postwarVassalTerritory.turn = 1;
            List<PrototypeAiTurnResult> postwarVassalTurns =
                postwarVassalAi.AdvanceHour(postwarVassalTerritory, postwarVassalHierarchy,
                    1, 271828, null, 100000);
            bool postwarVassalTickPresent = postwarVassalTurns.Count == 1;
            PrototypeAiTurnResult postwarVassalTick = postwarVassalTickPresent
                ? postwarVassalTurns[0] : default(PrototypeAiTurnResult);
            bool postwarTributeMatchesProduction = postwarVassalTickPresent &&
                postwarVassalTick.hourlyProduction != null && postwarVassalTick.tribute != null &&
                postwarVassalTick.tribute.wood == postwarVassalTick.hourlyProduction.wood * vassalBalance.generousTributePercent / 100 &&
                postwarVassalTick.tribute.stone == postwarVassalTick.hourlyProduction.stone * vassalBalance.generousTributePercent / 100 &&
                postwarVassalTick.tribute.iron == postwarVassalTick.hourlyProduction.iron * vassalBalance.generousTributePercent / 100 &&
                postwarVassalTick.tribute.food == postwarVassalTick.hourlyProduction.food * vassalBalance.generousTributePercent / 100 &&
                postwarVassalTick.tribute.gold == postwarVassalTick.hourlyProduction.gold * vassalBalance.generousTributePercent / 100;
            Check(postwarSubmissionAccepted &&
                postwarSubmissionScore >= vassalBalance.vassalAcceptanceThreshold &&
                postwarVassalMapReady && postwarVassalNation != null &&
                postwarVassalTickPresent && postwarVassalTick.overlordId == "PLAYER" &&
                postwarVassalTick.tributePaid && postwarTributeMatchesProduction &&
                postwarVassalTick.vassalDiscontent == PrototypeMathf.Clamp(
                    discontentBeforeGenerousTribute + vassalBalance.generousDiscontentDelta, 0, 100) &&
                postwarVassalHierarchy.GetVassalLoyalty("AI_001") > loyaltyBeforeGenerousTribute,
                "A defeated AI vassal pays the configured generous tribute from hourly production and gains loyalty on the live campaign tick");

            if (postwarVassalFaction != null && postwarVassalFaction.vassalTerms != null)
            {
                postwarVassalFaction.vassalTerms.policy = PrototypeTributePolicy.Harsh;
                postwarVassalFaction.vassalTerms.discontent = PrototypeMathf.Max(0,
                    vassalBalance.vassalRebellionDiscontent - vassalBalance.harshDiscontentDelta);
            }
            postwarVassalTerritory.turn = 2;
            List<PrototypeAiTurnResult> postwarRebellionTurns =
                postwarVassalAi.AdvanceHour(postwarVassalTerritory, postwarVassalHierarchy,
                    2, 271828, null, 100000);
            bool postwarRebellionPresent = postwarRebellionTurns.Count == 1;
            PrototypeAiTurnResult postwarRebellion = postwarRebellionPresent
                ? postwarRebellionTurns[0] : default(PrototypeAiTurnResult);
            Check(postwarRebellionPresent && postwarRebellion.rebelled &&
                !postwarRebellion.tributePaid && postwarVassalHierarchy.IsSovereign("AI_001") &&
                postwarVassalHierarchy.Find("AI_001").vassalTerms == null,
                "A vassal reaching the configured rebellion discontent threshold rebels on the live hourly path and immediately regains sovereignty without paying tribute");

            ai.Nations[0].rams = 2;
            ai.Nations[0].catapults = 1;
            var copy = ai.CreateSaveCopy();
            var restored = new PrototypeAiNationSimulation();
            Check(restored.Restore(copy, hierarchy), "AI nation state restores from save data");
            Check(restored.Nations.Count == ai.Nations.Count &&
                restored.Nations[0].turnsOperated == ai.Nations[0].turnsOperated &&
                restored.Nations[0].food == ai.Nations[0].food &&
                restored.Nations[0].ownedTiles == ai.Nations[0].ownedTiles &&
                restored.Nations[0].rams == ai.Nations[0].rams &&
                restored.Nations[0].catapults == ai.Nations[0].catapults &&
                restored.Nations[0].nextExpansionTurn == ai.Nations[0].nextExpansionTurn,
                "AI economy and long-term state persist without drift");

            var movementSave = new PrototypeWorldSaveData {
                saveVersion = 5, hasArmyState = true, hasArmyDestination = true,
                hasPendingCampaignAttack = true, pendingCampaignAttackX = 7, pendingCampaignAttackZ = 11,
                armyPosition = new Vector3(12f, 1.5f, 18f),
                armyDestination = new Vector3(42f, 2f, 57f)
            };
            PrototypeWorldSaveData movementRoundTrip = JsonUtility.FromJson<PrototypeWorldSaveData>(
                JsonUtility.ToJson(movementSave));
            Check(movementRoundTrip != null && movementRoundTrip.hasArmyDestination &&
                movementRoundTrip.armyDestination == movementSave.armyDestination &&
                movementRoundTrip.hasPendingCampaignAttack &&
                movementRoundTrip.pendingCampaignAttackX == 7 && movementRoundTrip.pendingCampaignAttackZ == 11,
                "Player army movement and pending frontier attack survive campaign JSON serialization");

            var garrisonSave = new PrototypeWorldSaveData {
                saveVersion = 5, hasGarrisonState = true, enemyRetreating = true,
                enemyHasRetreatDestination = true, enemyInitialForceTotal = 120,
                garrisonPosition = new Vector3(21f, 3f, 34f),
                retreatDestination = new Vector3(48f, 2f, 63f)
            };
            PrototypeWorldSaveData garrisonRoundTrip = JsonUtility.FromJson<PrototypeWorldSaveData>(
                JsonUtility.ToJson(garrisonSave));
            Check(garrisonRoundTrip != null && garrisonRoundTrip.enemyRetreating &&
                garrisonRoundTrip.enemyHasRetreatDestination &&
                garrisonRoundTrip.enemyInitialForceTotal == 120 &&
                garrisonRoundTrip.garrisonPosition == garrisonSave.garrisonPosition &&
                garrisonRoundTrip.retreatDestination == garrisonSave.retreatDestination,
                "Enemy pursuit and retreat state survives campaign JSON serialization");

            var fullSave = new PrototypeWorldSaveData {
                saveVersion = 7, fractionalProduction = new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f },
                fractionalFoodUpkeep = 0.75f, campaignChronicle = new[] { "Founded", "Won a battle" },
                owners = new[] { "Player", "Hostile", "Unclaimed", "Unclaimed", "Unclaimed",
                    "Unclaimed", "Unclaimed", "Unclaimed", "Unclaimed" },
                wood = 123, stone = 234, iron = 345, food = 456, gold = 567,
                farmLevels = new int[9], lumberLevels = new int[9], quarryLevels = new int[9],
                mineLevels = new int[9], marketLevels = new int[9],
                hasArmyState = true, hasArmyDestination = true, hasPendingCampaignAttack = true,
                armyPosition = new Vector3(12f, 2f, 18f), armyDestination = new Vector3(32f, 2f, 41f),
                playerSpearman = 20, playerArcher = 15, playerCavalry = 8, playerRam = 2, playerCatapult = 1,
                pendingCampaignAttackX = 31, pendingCampaignAttackZ = 40,
                selectedCommand = "March", lastBattleSummary = "Frontier victory",
                battleLog = new[] { "Battle began", "Victory" },
                worldMapSize = 60, worldSeed = 271828, worldTreeCount = 400,
                startingFactionCount = 50, worldCellSize = 1.5f, worldHeightScale = 3f, worldNoiseScale = 0.02f,
                territoryWidth = 60, territoryHeight = 60, territorySeed = 271828, territoryTurn = 120,
                campaignEndgame = new PrototypeCampaignEndgameState {
                    outcome = PrototypeCampaignOutcome.InProgress, endTurn = -1,
                    lastEvaluatedTurn = 120, elapsedTurns = 120
                },
                hasGarrisonState = true, garrisonPosition = new Vector3(22f, 1f, 33f),
                enemySpearman = 30, enemyArcher = 20, enemyCavalry = 10,
                enemyRam = 1, enemyCatapult = 1, enemyWallLevel = 2, enemyBuildingLevel = 3,
                enemyLoyalty = 65, enemyInitialForceTotal = 62, enemyFactionId = "AI_001",
                enemyRetreating = true, enemyHasRetreatDestination = true,
                retreatDestination = new Vector3(45f, 1f, 52f)
            };
            PrototypeWorldSaveData fullSaveRoundTrip = JsonUtility.FromJson<PrototypeWorldSaveData>(
                JsonUtility.ToJson(fullSave));
            Check(fullSaveRoundTrip != null && fullSaveRoundTrip.saveVersion == 7 &&
                fullSaveRoundTrip.fractionalProduction.Length == 5 &&
                Mathf.Approximately(fullSaveRoundTrip.fractionalProduction[4], 0.5f) &&
                Mathf.Approximately(fullSaveRoundTrip.fractionalFoodUpkeep, 0.75f) &&
                fullSaveRoundTrip.campaignChronicle.Length == 2 &&
                fullSaveRoundTrip.wood == 123 && fullSaveRoundTrip.gold == 567 &&
                fullSaveRoundTrip.hasArmyDestination && fullSaveRoundTrip.hasPendingCampaignAttack &&
                fullSaveRoundTrip.armyDestination == fullSave.armyDestination &&
                fullSaveRoundTrip.pendingCampaignAttackX == 31 && fullSaveRoundTrip.pendingCampaignAttackZ == 40 &&
                fullSaveRoundTrip.playerSpearman == 20 && fullSaveRoundTrip.playerCatapult == 1 &&
                fullSaveRoundTrip.battleLog.Length == 2 &&
                fullSaveRoundTrip.worldMapSize == 60 && fullSaveRoundTrip.worldSeed == 271828 &&
                fullSaveRoundTrip.territoryTurn == 120 &&
                fullSaveRoundTrip.campaignEndgame.elapsedTurns == 120 &&
                fullSaveRoundTrip.enemyFactionId == "AI_001" &&
                fullSaveRoundTrip.enemyRetreating && fullSaveRoundTrip.enemyHasRetreatDestination &&
                fullSaveRoundTrip.retreatDestination == fullSave.retreatDestination &&
                fullSaveRoundTrip.enemyInitialForceTotal == 62,
                "Version 7 campaign DTO preserves economy, chronology, map, legacy army compatibility, battle, garrison and endgame data");

            copy[0].factionId = "PLAYER";
            var rejected = new PrototypeAiNationSimulation();
            Check(!rejected.Restore(copy, hierarchy), "AI save rejects player identity injection");
        }

        private static bool SeedConnectedHoldings(PrototypeTerritoryWorld world,
            string factionId, int additionalTiles)
        {
            if (world == null || world.tiles == null || additionalTiles < 0) return false;
            PrototypeTerritoryTile capital = null;
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId)
                { capital = world.tiles[i]; break; }
            if (capital == null) return false;
            if (additionalTiles == 0) return true;

            int region = world.GetRegionIndex(capital.x, capital.z);
            var queue = new Queue<PrototypeTerritoryTile>();
            var visited = new HashSet<int>();
            queue.Enqueue(capital);
            visited.Add(capital.z * world.width + capital.x);
            int added = 0;
            while (queue.Count > 0 && added < additionalTiles)
            {
                PrototypeTerritoryTile current = queue.Dequeue();
                PrototypeTerritoryTile[] neighbors = {
                    world.GetTile(current.x - 1, current.z),
                    world.GetTile(current.x + 1, current.z),
                    world.GetTile(current.x, current.z - 1),
                    world.GetTile(current.x, current.z + 1)
                };
                for (int n = 0; n < neighbors.Length && added < additionalTiles; n++)
                {
                    PrototypeTerritoryTile candidate = neighbors[n];
                    if (candidate == null || !candidate.isLand ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        !string.IsNullOrEmpty(candidate.settlementId) ||
                        !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                        !string.IsNullOrEmpty(candidate.imperialHeirloomId) ||
                        world.GetRegionIndex(candidate.x, candidate.z) != region) continue;
                    int index = candidate.z * world.width + candidate.x;
                    if (!visited.Add(index)) continue;
                    candidate.ownerFactionId = factionId;
                    candidate.claimedTurn = world.turn;
                    queue.Enqueue(candidate);
                    added++;
                }
            }
            return added == additionalTiles;
        }

        private static PrototypeResourceBundle CopyResources(PrototypeResourceBundle source)
        {
            return new PrototypeResourceBundle {
                wood = source == null ? 0 : source.wood,
                stone = source == null ? 0 : source.stone,
                iron = source == null ? 0 : source.iron,
                food = source == null ? 0 : source.food,
                gold = source == null ? 0 : source.gold
            };
        }

        private static bool ResourcesEqual(PrototypeResourceBundle a, PrototypeResourceBundle b)
        {
            return a != null && b != null && a.wood == b.wood && a.stone == b.stone &&
                a.iron == b.iron && a.food == b.food && a.gold == b.gold;
        }

        private static PrototypeResourceBundle CreateOneResourceShort(PrototypeResourceBundle cost)
        {
            var result = new PrototypeResourceBundle {
                wood = cost == null ? 0 : System.Math.Max(0, cost.wood),
                stone = cost == null ? 0 : System.Math.Max(0, cost.stone),
                iron = cost == null ? 0 : System.Math.Max(0, cost.iron),
                food = cost == null ? 0 : System.Math.Max(0, cost.food),
                gold = cost == null ? 0 : System.Math.Max(0, cost.gold)
            };
            if (result.wood > 0) result.wood--;
            else if (result.stone > 0) result.stone--;
            else if (result.iron > 0) result.iron--;
            else if (result.food > 0) result.food--;
            else if (result.gold > 0) result.gold--;
            return result;
        }

        private static bool HasPositiveResourceCost(PrototypeResourceBundle cost)
        {
            return cost != null && (cost.wood > 0 || cost.stone > 0 ||
                cost.iron > 0 || cost.food > 0 || cost.gold > 0);
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA AI NATION CHECK FAILED: " + label);
            else Debug.Log("ELDORIA AI NATION CHECK PASSED: " + label);
        }
    }
}
