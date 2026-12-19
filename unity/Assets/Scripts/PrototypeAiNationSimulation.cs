using System;
using System.Collections.Generic;
using Eldoria.WorldPrototype;

namespace Eldoria
{
    public struct PrototypeAiTurnResult
    {
        public string factionId;
        public PrototypeAiStrategicGoal goal;
        public string decision;
        public int foodDelta;
        public int militaryDelta;
        public bool territoryClaimed;
        public bool settlementFounded;
        public int claimedX, claimedZ;
        public string overlordId;
        public PrototypeResourceBundle hourlyProduction;
        public PrototypeResourceBundle tribute;
        public int vassalDiscontent;
        public int vassalPreviousDiscontent;
        public bool tributePaid, strikeRefused, rebelled;
    }

    /// <summary>
    /// Deterministic AI nation administration.
    /// Tunable economy, investment, upkeep, expansion, and force-valuation values
    /// are sourced from the shared campaign balance asset. Command validation,
    /// world-generation contracts, and deterministic hash behavior remain rules.
    /// </summary>
    [Serializable]
    public sealed class PrototypeAiNationSimulation
    {
        public List<PrototypeAiNationState> nations = new List<PrototypeAiNationState>();
        public int difficultyLevel = 1;
        public IReadOnlyList<PrototypeAiNationState> Nations => nations;

        public void SetDifficultyLevel(int level)
        {
            difficultyLevel = Math.Max(0, Math.Min(2, level));
        }

        /// <summary>
        /// Applies the AI market reward only after the shared territory queue reports
        /// that the market level has actually completed.
        /// </summary>
        public bool ApplyCompletedFacilityConstruction(string factionId, int facilityType)
        {
            if (facilityType != 4 || string.IsNullOrEmpty(factionId) || nations == null) return false;
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState nation = nations[i];
                if (nation == null || nation.factionId != factionId) continue;
                nation.markets = SaturatingResourceAdd(nation.markets, 1);
                nation.prestige = SaturatingResourceAdd(nation.prestige, PrototypeCampaignBalanceSettings.Current.campaignMarketCompletionPrestigeReward);
                return true;
            }
            return false;
        }

        public void Initialize(PrototypeFactionHierarchy hierarchy)
        {
            nations.Clear();
            if (hierarchy == null) return;
            // Every sovereign starts on equal footing. The capital garrison is the
            // canonical starting force shared by the player and all AI realms.
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer) continue;
                PrototypeResourceBundle startingResources = PrototypeStartingKit.CreateResources();
                nations.Add(new PrototypeAiNationState {
                    factionId = faction.factionId,
                    wood = startingResources.wood,
                    stone = startingResources.stone,
                    iron = startingResources.iron,
                    food = startingResources.food,
                    gold = startingResources.gold
                });
            }
        }

        public List<PrototypeAiTurnResult> AdvanceHour()
        {
            return AdvanceHour(null, null, 0, 0);
        }

        public List<PrototypeAiTurnResult> AdvanceHour(PrototypeTerritoryWorld territoryWorld)
        {
            return AdvanceHour(territoryWorld, null, territoryWorld == null ? 0 : territoryWorld.turn,
                territoryWorld == null ? 0 : territoryWorld.seed);
        }

        public List<PrototypeAiTurnResult> AdvanceHour(PrototypeTerritoryWorld territoryWorld,
            PrototypeFactionHierarchy hierarchy, int currentTurn, int worldSeed)
        {
            return AdvanceHour(territoryWorld, hierarchy, currentTurn, worldSeed, null, 0);
        }

        public List<PrototypeAiTurnResult> AdvanceHour(PrototypeTerritoryWorld territoryWorld,
            PrototypeFactionHierarchy hierarchy, int currentTurn, int worldSeed,
            PrototypeWarSystem warSystem, int playerMilitaryStrength)
        {
            return AdvanceHour(territoryWorld, hierarchy, currentTurn, worldSeed,
                warSystem, playerMilitaryStrength, null);
        }

        public List<PrototypeAiTurnResult> AdvanceHour(PrototypeTerritoryWorld territoryWorld,
            PrototypeFactionHierarchy hierarchy, int currentTurn, int worldSeed,
            PrototypeWarSystem warSystem, int playerMilitaryStrength,
            PrototypeDiplomacySystem diplomacySystem)
        {
            var results = new List<PrototypeAiTurnResult>(nations.Count);
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || string.IsNullOrEmpty(n.factionId)) continue;
                PrototypeFaction activeFaction = hierarchy == null ? null : hierarchy.Find(n.factionId);
                if (hierarchy != null && (activeFaction == null || activeFaction.isEliminated)) continue;

                // Territory is authoritative after political reconstruction, conquest,
                // settlement growth, and save restoration. Reconcile the AI ledger
                // before production or strategic decisions so a restored realm does
                // not continue operating with its former eliminated-state footprint.
                if (territoryWorld != null)
                {
                    n.ownedTiles = territoryWorld.CountOwnedTiles(n.factionId);
                    n.settlements = Math.Max(1, territoryWorld.CountOwnedSettlements(n.factionId));
                    n.regions = Math.Max(1, territoryWorld.CountOwnedRegions(n.factionId));
                    n.familyHeirlooms = territoryWorld.CountOwnedFamilyHeirlooms(n.factionId);
                    n.imperialHeirlooms = territoryWorld.CountOwnedImperialHeirlooms(n.factionId);
                    if (hierarchy != null)
                        hierarchy.SetFactionProgress(n.factionId, n.settlements, n.regions,
                            n.prestige, n.familyHeirlooms, n.imperialHeirlooms);
                }

                if (territoryWorld != null)
                {
                    // Migrate legacy campaign/fixture treasuries BEFORE the first
                    // local production and upkeep tick. Otherwise the first hour would
                    // charge garrisons against empty village stores, then migrate the
                    // old balance afterwards (effectively skipping that upkeep hour).
                    PrototypeResourceBundle localStock = territoryWorld.GetFactionLocalResourceTotal(n.factionId);
                    if (localStock.wood + (long)localStock.stone + localStock.iron + localStock.food == 0 &&
                        n.wood + (long)n.stone + n.iron + n.food > 0)
                    {
                        territoryWorld.InitializeSettlementInventories(n.factionId,
                            new PrototypeResourceBundle { wood=n.wood, stone=n.stone,
                                iron=n.iron, food=n.food, gold=n.gold });
                        localStock = territoryWorld.GetFactionLocalResourceTotal(n.factionId);
                    }
                    territoryWorld.AdvanceSettlementEconomyHour(n.factionId);
                    localStock = territoryWorld.GetFactionLocalResourceTotal(n.factionId);
                    n.wood = localStock.wood; n.stone = localStock.stone;
                    n.iron = localStock.iron; n.food = localStock.food;
                }
                int beforeFood = n.food;
                int beforeArmy = n.MilitaryStrength;
                int beforeSettlements = n.settlements;
                PrototypeResourceBundle production = Produce(n, territoryWorld, diplomacySystem, currentTurn);
                PayUpkeep(n, territoryWorld);

                string overlordId = string.Empty;
                PrototypeResourceBundle tribute = null;
                int discontent = -1;
                int previousDiscontent = -1;
                bool tributePaid = false, strikeRefused = false, rebelled = false;
                string vassalDecision = string.Empty;
                PrototypeFaction faction = hierarchy == null ? null : hierarchy.Find(n.factionId);
                if (faction != null && !string.IsNullOrEmpty(faction.overlordId))
                {
                    overlordId = faction.overlordId;
                    previousDiscontent = faction.vassalTerms == null ? -1 : faction.vassalTerms.discontent;
                    PrototypeFaction overlordFaction = hierarchy.Find(overlordId);
                    if (faction.vassalTerms != null && overlordFaction != null)
                    {
                        if (!overlordFaction.isPlayer)
                        {
                            if (faction.vassalTerms.discontent >= PrototypeCampaignBalanceSettings.Current.aiVassalGenerousPolicyThreshold &&
                                faction.vassalTerms.policy != PrototypeTributePolicy.Generous)
                                hierarchy.SetVassalPolicy(overlordId, n.factionId, PrototypeTributePolicy.Generous);
                            else if (faction.vassalTerms.discontent <= PrototypeCampaignBalanceSettings.Current.aiVassalStandardPolicyThreshold &&
                                faction.vassalTerms.policy == PrototypeTributePolicy.Generous)
                                hierarchy.SetVassalPolicy(overlordId, n.factionId, PrototypeTributePolicy.Standard);
                        }
                        int overlordPower = overlordFaction.isPlayer ? PrototypeMathf.Max(1, playerMilitaryStrength) :
                            PrototypeMathf.Max(1, GetMilitaryStrength(overlordId, territoryWorld));
                        int vassalPower = n.MilitaryStrength + (territoryWorld == null ? 0 :
                            territoryWorld.GetFactionGarrisonMilitaryStrength(n.factionId));
                        faction.vassalTerms.powerRatio = overlordPower / (float)PrototypeMathf.Max(1, vassalPower);
                        faction.vassalTerms.overlordPrestigeHigher = overlordFaction.prestige > faction.prestige;
                        faction.vassalTerms.isAdjacent = territoryWorld != null &&
                            territoryWorld.AreFactionsAdjacent(overlordId, n.factionId);
                        faction.vassalTerms.sharesEnemy = warSystem != null &&
                            warSystem.SharesActiveEnemy(overlordId, n.factionId);
                        faction.vassalTerms.warPressure = warSystem != null &&
                            warSystem.IsFactionAtWar(n.factionId) ? PrototypeCampaignBalanceSettings.Current.aiVassalWarPressure : 0f;
                    }
                    PrototypeVassalTickResult tick;
                    if (!hierarchy.TickVassalHour(n.factionId, production, out tick))
                        tick = default(PrototypeVassalTickResult);
                    discontent = tick.nextDiscontent;
                    if (tick.rebelsNow || (tick.state == PrototypeVassalState.Disloyal &&
                        DeterministicRoll(n.factionId, currentTurn, worldSeed, 0x19) < tick.independenceCheckChance))
                    {
                        List<string> independenceEvents;
                        string independenceReason;
                        rebelled = PrototypePoliticalTransitionSystem.TryReleaseVassal(
                            hierarchy, warSystem, diplomacySystem, overlordId, n.factionId,
                            currentTurn, out independenceEvents, out independenceReason);
                        vassalDecision = rebelled
                            ? "Rebelled and declared independence."
                            : "Rebellion could not complete: " + independenceReason;
                    }
                    else if (tick.state == PrototypeVassalState.Restless &&
                        DeterministicRoll(n.factionId, currentTurn, worldSeed, 0x2B) < tick.strikeRefusalChance)
                    {
                        strikeRefused = true;
                        vassalDecision = "Refused tribute during a vassal strike.";
                    }
                    else
                    {
                        tribute = RemoveResources(n, tick.tribute);
                        tributePaid = tribute != null &&
                            (tribute.wood + tribute.stone + tribute.iron + tribute.food + tribute.gold) > 0;
                        if (tributePaid) vassalDecision = "Paid tribute to " + overlordId + ".";
                    }
                }

                ChooseGoal(n);
                int wartimeRecoveryTarget = PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryBase + n.settlements * PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryPerSettlement,
                    PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryMinimum,
                    PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryMaximum);
                bool currentlyAtWar = warSystem != null && warSystem.IsFactionAtWar(n.factionId);
                bool recentlyConcludedWar = !currentlyAtWar &&
                    HasRecentWarConclusion(n.factionId, diplomacySystem, currentTurn);
                bool canRebuildDefeatedFieldArmy = n.MilitaryStrength == 0 &&
                    (CanAffordRecruitment(n, "spearmen") || CanAffordRecruitment(n, "archers"));
                if (currentlyAtWar &&
                    (n.food >= PrototypeCampaignBalanceSettings.Current.aiWarFoodReserve ||
                     canRebuildDefeatedFieldArmy) &&
                    n.MilitaryStrength < wartimeRecoveryTarget)
                    n.currentGoal = PrototypeAiStrategicGoal.StrengthenArmy;
                else if (recentlyConcludedWar)
                {
                    // Post-war recovery is staged: stabilize food first, rebuild the
                    // mobile force when its upkeep is sustainable, then restore depleted
                    // economic reserves before returning to ordinary expansion/prestige.
                    if (n.food < PrototypeCampaignBalanceSettings.Current.aiWarFoodReserve || n.foodShortageHours > 0)
                        n.currentGoal = PrototypeAiStrategicGoal.SecureFood;
                    else if (n.MilitaryStrength < wartimeRecoveryTarget)
                        n.currentGoal = PrototypeAiStrategicGoal.StrengthenArmy;
                    else if (n.food < PrototypeCampaignBalanceSettings.Current.aiFoodEconomicReserve || n.wood < PrototypeCampaignBalanceSettings.Current.aiWoodEconomicReserve || n.stone < PrototypeCampaignBalanceSettings.Current.aiStoneEconomicReserve ||
                        n.iron < PrototypeCampaignBalanceSettings.Current.aiIronEconomicReserve || n.gold < PrototypeCampaignBalanceSettings.Current.aiGoldEconomicReserve)
                        n.currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
                }
                long totalFoodUpkeep = GetFieldArmyHourlyFoodUpkeep(n) +
                    (territoryWorld == null ? 0L :
                        Math.Max(0, territoryWorld.GetFactionGarrisonUpkeep(n.factionId)));
                int safeFoodUpkeep = totalFoodUpkeep > int.MaxValue
                    ? int.MaxValue : (int)totalFoodUpkeep;
                // A food emergency must remain a food emergency: replacing SecureFood
                // with the broader economy goal can prevent the recovery farm from being
                // ordered. A one-capital start keeps exactly one first-expansion opportunity;
                // CanAffordFrontierClaim separately protects the next upkeep reserve and
                // blocks the spend when food is not actually available.
                bool protectsFoodRecovery = n.currentGoal == PrototypeAiStrategicGoal.SecureFood;
                bool protectsInitialCoreExpansion =
                    n.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings &&
                    n.ownedTiles == 1;
                // Once the realm has enough connected land for a town, do not let
                // the low-material reserve heuristic cancel an affordable settlement
                // project. An empty frontier is precisely when this development path
                // must continue instead of repeatedly reconsidering expansion.
                bool protectsAffordableSettlementDevelopment =
                    territoryWorld != null &&
                    n.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings &&
                    n.ownedTiles >= n.settlements + 2 &&
                    n.settlementProjects < 2 &&
                    n.wood >= PrototypeCampaignCommandExecutor.SettlementProjectWoodCost &&
                    n.stone >= PrototypeCampaignCommandExecutor.SettlementProjectStoneCost &&
                    n.gold >= PrototypeCampaignCommandExecutor.SettlementProjectGoldCost;
                bool prioritizeEconomicStability = !currentlyAtWar && !recentlyConcludedWar &&
                    !protectsFoodRecovery && !protectsInitialCoreExpansion &&
                    !protectsAffordableSettlementDevelopment &&
                    ShouldPrioritizeEconomicStability(n, production, safeFoodUpkeep);
                if (prioritizeEconomicStability)
                    n.currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
                bool prioritizeFrontierDefense = !currentlyAtWar && !recentlyConcludedWar &&
                    !prioritizeEconomicStability && !protectsInitialCoreExpansion &&
                    !protectsAffordableSettlementDevelopment &&
                    ShouldPrioritizeFrontierDefense(n, territoryWorld, wartimeRecoveryTarget);
                if (prioritizeFrontierDefense)
                    n.currentGoal = PrototypeAiStrategicGoal.StrengthenArmy;
                string decision;
                bool territoryClaimed = false;
                int claimedX = -1, claimedZ = -1;
                if (territoryWorld != null && n.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings &&
                    currentTurn >= n.nextExpansionTurn &&
                    territoryWorld.GetFactionUnclaimedFrontierRegions(n.factionId).Count > 0 &&
                    CanAffordFrontierClaim(n, territoryWorld))
                {
                    PrototypeTerritoryTile tile;
                    int preferredFrontierRegion = territoryWorld.GetFactionBestEconomicFrontierRegion(n.factionId);
                    if (TryClaimAdjacentThroughSharedRules(n, territoryWorld, currentTurn,
                        preferredFrontierRegion, out tile))
                    {
                        // A failed command must not consume the next expansion window.
                        // Only a completed shared-rules claim earns the deterministic cooldown.
                        n.nextExpansionTurn = AddCampaignTurns(currentTurn, GetExpansionInterval(n.factionId));
                        territoryClaimed = true;
                        claimedX = tile.x; claimedZ = tile.z;
                        n.ownedTiles = territoryWorld.CountOwnedTiles(n.factionId);
                        n.settlements = PrototypeMathf.Max(1, territoryWorld.CountOwnedSettlements(n.factionId));
                        n.regions = PrototypeMathf.Max(1, territoryWorld.CountOwnedRegions(n.factionId));
                        n.familyHeirlooms = territoryWorld.CountOwnedFamilyHeirlooms(n.factionId);
                        n.imperialHeirlooms = territoryWorld.CountOwnedImperialHeirlooms(n.factionId);
                        if (!string.IsNullOrEmpty(tile.settlementId)) n.prestige = SaturatingResourceAdd(n.prestige, PrototypeCampaignBalanceSettings.Current.aiSettlementFoundingPrestigeReward);
                        decision = string.IsNullOrEmpty(tile.settlementId)
                            ? "Claimed adjacent land and extended the frontier."
                            : "Captured a neutral village and secured its holdings.";
                    }
                    else if (n.wood < PrototypeCampaignBalanceSettings.Current.frontierClaimWood || n.food < PrototypeCampaignBalanceSettings.Current.frontierClaimFood || n.gold < PrototypeCampaignBalanceSettings.Current.frontierClaimGold)
                        decision = "Insufficient frontier funds; consolidating holdings.";
                    else decision = "No reachable unclaimed frontier; consolidating holdings.";
                }
                else decision = MakeDecision(n, territoryWorld, currentTurn, prioritizeFrontierDefense);
                if (!string.IsNullOrEmpty(vassalDecision)) decision = vassalDecision + " " + decision;
                if (territoryWorld != null)
                {
                    PrototypeResourceBundle reconciledStock = territoryWorld.SetFactionLocalResourceTotal(
                        n.factionId, new PrototypeResourceBundle {
                            wood=n.wood, stone=n.stone, iron=n.iron, food=n.food
                        });
                    n.wood=reconciledStock.wood; n.stone=reconciledStock.stone;
                    n.iron=reconciledStock.iron; n.food=reconciledStock.food;
                    TryDispatchAiMarketCaravan(n, territoryWorld);
                    PrototypeResourceBundle afterCaravan = territoryWorld.GetFactionLocalResourceTotal(n.factionId);
                    n.wood=afterCaravan.wood; n.stone=afterCaravan.stone;
                    n.iron=afterCaravan.iron; n.food=afterCaravan.food;
                }
                // AI decisions can change settlement counts, prestige, and heirloom
                // progress after the opening-of-hour reconciliation (for example,
                // founding a settlement grants prestige). Commit the final AI ledger
                // back to the canonical hierarchy before any campaign save snapshot.
                if (hierarchy != null)
                    hierarchy.SetFactionProgress(n.factionId, n.settlements, n.regions,
                        n.prestige, n.familyHeirlooms, n.imperialHeirlooms);

                n.turnsOperated = AddCampaignTurns(n.turnsOperated, 1);
                n.lastDecision = decision;
                results.Add(new PrototypeAiTurnResult {
                    factionId = n.factionId, goal = n.currentGoal, decision = decision,
                    foodDelta = n.food - beforeFood, militaryDelta = n.MilitaryStrength - beforeArmy,
                    territoryClaimed = territoryClaimed, settlementFounded = n.settlements > beforeSettlements,
                    claimedX = claimedX, claimedZ = claimedZ,
                    overlordId = overlordId, hourlyProduction = production, tribute = tribute,
                    vassalDiscontent = discontent, vassalPreviousDiscontent = previousDiscontent,
                    tributePaid = tributePaid,
                    strikeRefused = strikeRefused, rebelled = rebelled
                });
            }
            return results;
        }

        /// <summary>
        /// Adds a non-negative campaign-turn duration without wrapping at Int32.MaxValue.
        /// </summary>
        public static int AddCampaignTurns(int currentTurn, int duration)
        {
            long result = (long)currentTurn + Math.Max(0, duration);
            if (result > int.MaxValue) return int.MaxValue;
            if (result < int.MinValue) return int.MinValue;
            return (int)result;
        }

        private int GetExpansionInterval(string factionId)
        {
            unchecked
            {
                int hash = 23;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 31 + factionId[i];
                int interval = Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiExpansionCooldownBaseHours) +
                    ((hash & 0x7fffffff) % Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiExpansionCooldownVariationHours));
                if (difficultyLevel == 0) return Math.Max(1, (int)Math.Ceiling(interval * 1.5f));
                if (difficultyLevel >= 2) return Math.Max(1, (int)Math.Floor(interval * 0.7f));
                return interval;
            }
        }

        private static float DeterministicRoll(string factionId, int turn, int seed, int salt)
        {
            unchecked
            {
                uint hash = (uint)seed;
                hash = hash * 16777619u ^ (uint)turn;
                hash = hash * 16777619u ^ (uint)salt;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 16777619u ^ factionId[i];
                return (hash & 0x00FFFFFFu) / 16777216f;
            }
        }

        private static int SaturatingScaledYield(int land, int baseYield, int level, int perLevel)
        {
            long safeLand = Math.Max(0, land);
            long unitYield = (long)Math.Max(0, baseYield) +
                (long)Math.Max(0, level) * Math.Max(0, perLevel);
            if (safeLand == 0 || unitYield == 0) return 0;

            // The result is capped to Int32, so compare before multiplying.
            // Multiplying first can overflow Int64 when both saved land and
            // facility levels contain adversarial or legacy maximum values.
            if (unitYield >= int.MaxValue || safeLand > int.MaxValue / unitYield)
                return int.MaxValue;
            return (int)(safeLand * unitYield);
        }

        private static int SaturatingResourceAdd(int current, int amount)
        {
            long total = (long)Math.Max(0, current) + Math.Max(0, amount);
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        private static PrototypeResourceBundle Produce(PrototypeAiNationState n, PrototypeTerritoryWorld territoryWorld,
            PrototypeDiplomacySystem diplomacySystem, int currentTurn)
        {
            long landEstimate = (long)Math.Max(1, n.settlements) + Math.Max(0, n.ownedTiles) / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiProductionLandDivisor);
            int land = landEstimate > int.MaxValue ? int.MaxValue : (int)landEstimate;
            // The campaign territory model is authoritative when available: it already
            // includes terrain yields and each settlement's persistent facility levels.
            // Keep the abstract ledger only for isolated simulation/tests without a map.
            var production = territoryWorld == null
                ? new PrototypeResourceBundle {
                    food = SaturatingScaledYield(land, PrototypeCampaignBalanceSettings.Current.aiFoodBaseYieldPerLand,
                        n.farms, PrototypeCampaignBalanceSettings.Current.aiFoodYieldPerFarm),
                    wood = SaturatingScaledYield(land, PrototypeCampaignBalanceSettings.Current.aiWoodBaseYieldPerLand,
                        n.lumberyards, PrototypeCampaignBalanceSettings.Current.aiWoodYieldPerLumberyard),
                    stone = SaturatingScaledYield(land, PrototypeCampaignBalanceSettings.Current.aiStoneBaseYieldPerLand,
                        n.quarries, PrototypeCampaignBalanceSettings.Current.aiStoneYieldPerQuarry),
                    iron = SaturatingScaledYield(land, PrototypeCampaignBalanceSettings.Current.aiIronBaseYieldPerLand,
                        n.mines, PrototypeCampaignBalanceSettings.Current.aiIronYieldPerMine),
                    // Legacy no-map simulation has no settlement population/castle source;
                    // markets no longer create gold, so this path must not synthesize it.
                    gold = 0
                }
                : territoryWorld.GetHourlyProduction(n.factionId);
            if (diplomacySystem != null)
                production.gold = SaturatingResourceAdd(production.gold,
                    diplomacySystem.GetTradeIncomeBonus(n.factionId, currentTurn));
            if (territoryWorld == null)
            {
                n.food = SaturatingResourceAdd(n.food, production.food);
                n.wood = SaturatingResourceAdd(n.wood, production.wood);
                n.stone = SaturatingResourceAdd(n.stone, production.stone);
                n.iron = SaturatingResourceAdd(n.iron, production.iron);
            }
            else
            {
                PrototypeResourceBundle localStock = territoryWorld.GetFactionLocalResourceTotal(n.factionId);
                n.food=localStock.food; n.wood=localStock.wood;
                n.stone=localStock.stone; n.iron=localStock.iron;
            }
            n.gold = SaturatingResourceAdd(n.gold, production.gold);
            if (territoryWorld == null) TryAutoMarketExchange(n, territoryWorld);
            return production;
        }

        private static PrototypeResourceBundle RemoveResources(PrototypeAiNationState n, PrototypeResourceBundle requested)
        {
            if (requested == null) return new PrototypeResourceBundle();
            var removed = new PrototypeResourceBundle {
                wood=PrototypeMathf.Min(n.wood, requested.wood), stone=PrototypeMathf.Min(n.stone, requested.stone),
                iron=PrototypeMathf.Min(n.iron, requested.iron), food=PrototypeMathf.Min(n.food, requested.food),
                gold=PrototypeMathf.Min(n.gold, requested.gold)
            };
            n.wood -= removed.wood; n.stone -= removed.stone; n.iron -= removed.iron;
            n.food -= removed.food; n.gold -= removed.gold;
            return removed;
        }

        public PrototypeForce GetForceSnapshot(string factionId)
        {
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || n.factionId != factionId) continue;
                return new PrototypeForce {
                    spearman=n.spearmen, archer=n.archers, cavalry=n.cavalry,
                    ram=n.rams, catapult=n.catapults
                };
            }
            return null;
        }

        public bool ApplyMilitaryLoss(string factionId, float lossRatio)
        {
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || n.factionId != factionId) continue;
                PrototypeForce force = new PrototypeForce {
                    spearman=n.spearmen, archer=n.archers, cavalry=n.cavalry,
                    ram=n.rams, catapult=n.catapults
                };
                force.ApplyLoss(lossRatio);
                n.spearmen=force.spearman; n.archers=force.archer; n.cavalry=force.cavalry;
                n.rams=force.ram; n.catapults=force.catapult;
                return true;
            }
            return false;
        }

        private static int FindAiStrength(IList<PrototypeAiNationState> states, string factionId)
        {
            if (states == null || string.IsNullOrEmpty(factionId)) return 0;
            for (int i = 0; i < states.Count; i++)
            {
                PrototypeAiNationState nation = states[i];
                if (nation != null && nation.factionId == factionId)
                    return nation.MilitaryStrength;
            }
            return 0;
        }

        public int GetMilitaryStrength(string factionId)
        {
            return FindAiStrength(nations, factionId);
        }

        public int GetMilitaryStrength(string factionId, PrototypeTerritoryWorld territoryWorld)
        {
            int fieldStrength = FindAiStrength(nations, factionId);
            return fieldStrength + (territoryWorld == null ? 0 :
                territoryWorld.GetFactionGarrisonMilitaryStrength(factionId));
        }

        public bool TryLootResources(string factionId, float share, out PrototypeResourceBundle loot)
        {
            loot = new PrototypeResourceBundle();
            if (string.IsNullOrEmpty(factionId)) return false;
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || n.factionId != factionId) continue;
                float rate = PrototypeMathf.Clamp(share, 0f, PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiMaximumLootShare, 0f, 1f));
                var requested = new PrototypeResourceBundle {
                    wood=PrototypeMathf.FloorToInt(n.wood * rate), stone=PrototypeMathf.FloorToInt(n.stone * rate),
                    iron=PrototypeMathf.FloorToInt(n.iron * rate), food=PrototypeMathf.FloorToInt(n.food * rate),
                    gold=PrototypeMathf.FloorToInt(n.gold * rate)
                };
                loot = RemoveResources(n, requested);
                return true;
            }
            return false;
        }

        public bool AddResources(string factionId, PrototypeResourceBundle bundle)
        {
            if (bundle == null) return false;
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || n.factionId != factionId) continue;
                n.wood = SaturatingResourceAdd(n.wood, bundle.wood);
                n.stone = SaturatingResourceAdd(n.stone, bundle.stone);
                n.iron = SaturatingResourceAdd(n.iron, bundle.iron);
                n.food = SaturatingResourceAdd(n.food, bundle.food);
                n.gold = SaturatingResourceAdd(n.gold, bundle.gold);
                return true;
            }
            return false;
        }

        public bool AddResources(string factionId, PrototypeResourceBundle bundle,
            PrototypeTerritoryWorld territoryWorld)
        {
            if (bundle == null) return false;
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState nation = nations[i];
                if (nation == null || nation.factionId != factionId) continue;
                if (territoryWorld != null)
                {
                    PrototypeResourceBundle current = territoryWorld.GetFactionLocalResourceTotal(factionId);
                    current.wood = SaturatingResourceAdd(current.wood, bundle.wood);
                    current.stone = SaturatingResourceAdd(current.stone, bundle.stone);
                    current.iron = SaturatingResourceAdd(current.iron, bundle.iron);
                    current.food = SaturatingResourceAdd(current.food, bundle.food);
                    PrototypeResourceBundle stored = territoryWorld.SetFactionLocalResourceTotal(factionId, current);
                    nation.wood=stored.wood; nation.stone=stored.stone;
                    nation.iron=stored.iron; nation.food=stored.food;
                }
                else
                {
                    nation.wood = SaturatingResourceAdd(nation.wood, bundle.wood);
                    nation.stone = SaturatingResourceAdd(nation.stone, bundle.stone);
                    nation.iron = SaturatingResourceAdd(nation.iron, bundle.iron);
                    nation.food = SaturatingResourceAdd(nation.food, bundle.food);
                }
                nation.gold = SaturatingResourceAdd(nation.gold, bundle.gold);
                return true;
            }
            return false;
        }

        private static void TryDispatchAiMarketCaravan(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld)
        {
            if(nation==null || territoryWorld==null) return;
            PrototypeTerritoryTile source=null, destination=null;
            int sourceStock=-1, destinationStock=int.MaxValue, resourceIndex=-1;
            for(int i=0;i<territoryWorld.tiles.Count;i++)
            {
                PrototypeTerritoryTile tile=territoryWorld.tiles[i];
                if(tile==null || tile.ownerFactionId!=nation.factionId ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                if(tile.marketLevel>0 && (tile.marketTransportOrders==null ||
                    tile.marketTransportOrders.Count==0))
                {
                    int[] stocks={tile.resourceWood,tile.resourceStone,tile.resourceIron,tile.resourceFood};
                    for(int r=0;r<stocks.Length;r++)
                        if(stocks[r]>sourceStock) { sourceStock=stocks[r]; source=tile; resourceIndex=r; }
                }
                int localMinimum=Math.Min(Math.Min(tile.resourceWood,tile.resourceStone),
                    Math.Min(tile.resourceIron,tile.resourceFood));
                if(localMinimum<destinationStock) { destinationStock=localMinimum; destination=tile; }
            }
            if(source==null || destination==null || source==destination || sourceStock<250) return;
            int sourceValue=resourceIndex==0?source.resourceWood:resourceIndex==1?source.resourceStone:
                resourceIndex==2?source.resourceIron:source.resourceFood;
            int destinationValue=resourceIndex==0?destination.resourceWood:resourceIndex==1?destination.resourceStone:
                resourceIndex==2?destination.resourceIron:destination.resourceFood;
            if(sourceValue<=destinationValue+150) return;
            int capacity=PrototypeTerritoryWorld.GetSettlementStorageCapacity(destination,resourceIndex==3);
            int amount=Math.Min(250,Math.Min(source.marketLevel*1000,
                Math.Min(sourceValue-150,Math.Max(0,capacity-destinationValue))));
            if(amount<=0) return;
            var cargo=new PrototypeResourceBundle();
            if(resourceIndex==0)cargo.wood=amount;
            else if(resourceIndex==1)cargo.stone=amount;
            else if(resourceIndex==2)cargo.iron=amount;
            else cargo.food=amount;
            string ignored;
            territoryWorld.TryDispatchMarketTransport(nation.factionId,source.x,source.z,
                destination.x,destination.z,cargo,out ignored);
        }

        private static void TryAutoMarketExchange(PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld)
        {
            if (nation == null || territoryWorld == null || nation.gold <=
                PrototypeCampaignBalanceSettings.Current.aiGoldEconomicReserve ||
                territoryWorld.GetFactionMarketLevel(nation.factionId) < 1) return;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            string resource = null;
            int deficit = 0, perLot = 0;
            if (nation.food < balance.aiFoodEconomicReserve)
            { resource = "food"; deficit = balance.aiFoodEconomicReserve - nation.food; perLot = balance.marketFoodPerLot; }
            else if (nation.wood < balance.aiWoodEconomicReserve)
            { resource = "wood"; deficit = balance.aiWoodEconomicReserve - nation.wood; perLot = balance.marketWoodPerLot; }
            else if (nation.stone < balance.aiStoneEconomicReserve)
            { resource = "stone"; deficit = balance.aiStoneEconomicReserve - nation.stone; perLot = balance.marketStonePerLot; }
            else if (nation.iron < balance.aiIronEconomicReserve)
            { resource = "iron"; deficit = balance.aiIronEconomicReserve - nation.iron; perLot = balance.marketIronPerLot; }
            if (string.IsNullOrEmpty(resource) || perLot <= 0) return;
            int goldPerLot = Math.Max(1, balance.marketGoldPerLot);
            long lotsNeededLong = ((long)deficit + perLot - 1L) / perLot;
            int lotsNeeded = lotsNeededLong > int.MaxValue ? int.MaxValue : (int)lotsNeededLong;
            int spendableGold = Math.Max(0, nation.gold - Math.Max(0, balance.aiGoldEconomicReserve));
            int lotsAffordable = spendableGold / goldPerLot;
            long marketCapacityLong = (long)territoryWorld.GetFactionMarketLevel(nation.factionId) * Math.Max(1, balance.marketLotsPerLevel);
            int marketCapacity = marketCapacityLong > int.MaxValue ? int.MaxValue : (int)marketCapacityLong;
            int lots = Math.Min(marketCapacity, Math.Min(lotsNeeded, lotsAffordable));
            if (lots <= 0) return;
            var treasury = new PrototypeResourceBundle {
                wood = nation.wood, stone = nation.stone, iron = nation.iron,
                food = nation.food, gold = nation.gold
            };
            int received; string reason;
            if (!territoryWorld.TryExchangeAtFactionMarket(nation.factionId, treasury,
                resource, lots, out received, out reason)) return;
            nation.wood = treasury.wood; nation.stone = treasury.stone;
            nation.iron = treasury.iron; nation.food = treasury.food; nation.gold = treasury.gold;
        }

        private static void PayUpkeep(PrototypeAiNationState n, PrototypeTerritoryWorld territoryWorld)
        {
            // Settlement garrisons have already consumed food from their own village
            // granaries in AdvanceSettlementEconomyHour. Only separately recruited
            // mobile field forces are charged here, from the sovereign capital.
            long upkeep = GetFieldArmyHourlyFoodUpkeep(n);
            if (territoryWorld != null)
            {
                PrototypeTerritoryTile capital = territoryWorld.GetFactionCapitalSettlement(n.factionId);
                if (capital != null && upkeep > 0)
                    capital.resourceFood = (int)Math.Max(0L,
                        (long)capital.resourceFood - upkeep);
                n.food = territoryWorld.GetFactionLocalResourceTotal(n.factionId).food;
            }
            else n.food = (int)Math.Max(0L, (long)Math.Max(0, n.food) - upkeep);
            if (n.food == 0) n.foodShortageHours = AddCampaignTurns(n.foodShortageHours, 1);
            else n.foodShortageHours = 0;
        }

        private static int GetEconomicDoctrine(string factionId)
        {
            unchecked
            {
                uint hash = 2166136261u;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++)
                        hash = (hash ^ factionId[i]) * 16777619u;
                return (int)(hash % 4u);
            }
        }

        private static int PostWarRecoveryWindow => Math.Max(0, PrototypeCampaignBalanceSettings.Current.postWarRecoveryWindow);

        private static bool HasRecentWarConclusion(string factionId,
            PrototypeDiplomacySystem diplomacySystem, int currentTurn)
        {
            if (string.IsNullOrEmpty(factionId) || diplomacySystem == null || currentTurn < 0)
                return false;
            IReadOnlyList<PrototypeDiplomacyRelation> relations = diplomacySystem.Relations;
            for (int i = 0; i < relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = relations[i];
                if (relation == null ||
                    (relation.factionA != factionId && relation.factionB != factionId) ||
                    relation.lastWarConclusionTurn < 0 ||
                    relation.lastWarConclusionTurn > currentTurn)
                    continue;
                if (currentTurn - relation.lastWarConclusionTurn <= PostWarRecoveryWindow)
                    return true;
            }
            return false;
        }

        private static void ChooseGoal(PrototypeAiNationState n)
        {
            int doctrine = GetEconomicDoctrine(n.factionId);
            int militaryTarget = doctrine == 3 ? PrototypeCampaignBalanceSettings.Current.aiMilitaryTargetMartial : (doctrine == 2 ? PrototypeCampaignBalanceSettings.Current.aiMilitaryTargetIndustrial : PrototypeCampaignBalanceSettings.Current.aiMilitaryTargetAgrarian);
            int expansionThreshold = doctrine == 1 ? PrototypeCampaignBalanceSettings.Current.aiExpansionTargetMercantile : (doctrine == 0 ? PrototypeCampaignBalanceSettings.Current.aiExpansionTargetAgrarian : PrototypeCampaignBalanceSettings.Current.aiExpansionTargetOther);
            if (n.food < PrototypeCampaignBalanceSettings.Current.aiFoodEmergencyThreshold || n.foodShortageHours > 0)
                n.currentGoal = PrototypeAiStrategicGoal.SecureFood;
            // Every sovereign begins with one capital tile. Give that capital
            // exactly one guaranteed expansion opportunity before doctrine-specific
            // settlement thresholds divert the AI into prestige or industry.
            else if (n.ownedTiles == 1)
                n.currentGoal = PrototypeAiStrategicGoal.ExpandHoldings;
            else if (n.settlements < expansionThreshold)
                n.currentGoal = PrototypeAiStrategicGoal.ExpandHoldings;
            else if (n.prestige < PrototypeCampaignBalanceSettings.Current.grandLordPrestigeRequired)
                n.currentGoal = PrototypeAiStrategicGoal.BuildPrestige;
            else if (n.settlements >= PrototypeCampaignBalanceSettings.Current.kingSettlementsRequired &&
                n.regions >= PrototypeCampaignBalanceSettings.Current.kingRegionsRequired &&
                n.familyHeirlooms >= PrototypeCampaignBalanceSettings.Current.kingFamilyHeirloomsRequired &&
                n.imperialHeirlooms >= PrototypeCampaignBalanceSettings.Current.kingImperialHeirloomsRequired &&
                n.prestige >= PrototypeCampaignBalanceSettings.Current.kingPrestigeRequired &&
                (n.food < PrototypeCampaignBalanceSettings.Current.aiFoodEconomicReserve || n.wood < PrototypeCampaignBalanceSettings.Current.aiWoodEconomicReserve || n.stone < PrototypeCampaignBalanceSettings.Current.aiStoneEconomicReserve || n.iron < PrototypeCampaignBalanceSettings.Current.aiIronEconomicReserve || n.gold < PrototypeCampaignBalanceSettings.Current.aiGoldEconomicReserve))
                n.currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
            else if (n.MilitaryStrength < militaryTarget)
                n.currentGoal = PrototypeAiStrategicGoal.StrengthenArmy;
            else if (n.settlements < PrototypeCampaignBalanceSettings.Current.kingSettlementsRequired ||
                n.regions < PrototypeCampaignBalanceSettings.Current.kingRegionsRequired ||
                n.familyHeirlooms < PrototypeCampaignBalanceSettings.Current.kingFamilyHeirloomsRequired ||
                n.imperialHeirlooms < PrototypeCampaignBalanceSettings.Current.kingImperialHeirloomsRequired)
                n.currentGoal = PrototypeAiStrategicGoal.ExpandHoldings;
            else if (n.prestige < PrototypeCampaignBalanceSettings.Current.kingPrestigeRequired)
                n.currentGoal = PrototypeAiStrategicGoal.BuildPrestige;
            else
                n.currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
        }

        private static int GetTerritoryFacilityLevelTotal(
            PrototypeTerritoryWorld territoryWorld, string factionId, int facilityType)
        {
            if (territoryWorld == null || string.IsNullOrEmpty(factionId)) return 0;
            List<PrototypeSettlementOverview> settlements =
                territoryWorld.GetFactionSettlementOverviews(factionId);
            long total = 0;
            for (int i = 0; i < settlements.Count; i++)
            {
                PrototypeSettlementOverview settlement = settlements[i];
                if (settlement == null) continue;
                switch (facilityType)
                {
                    case 1: total += Math.Max(0, settlement.lumberyardLevel); break;
                    case 2: total += Math.Max(0, settlement.quarryLevel); break;
                    case 3: total += Math.Max(0, settlement.mineLevel); break;
                }
            }
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        private static long GetFieldArmyHourlyFoodUpkeep(PrototypeAiNationState nation)
        {
            if (nation == null) return 0L;
            return (long)(Math.Max(0, nation.spearmen) + (long)Math.Max(0, nation.archers)) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryFoodUpkeep) +
                (long)Math.Max(0, nation.cavalry) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryFoodUpkeep) +
                (long)Math.Max(0, nation.rams) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamFoodUpkeep) +
                (long)Math.Max(0, nation.catapults) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultFoodUpkeep);
        }

        private static int GetUnitHourlyFoodUpkeep(string unitType)
        {
            switch (unitType)
            {
                case "cavalry":
                case "ram":
                    return unitType == "cavalry" ? Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryFoodUpkeep) : Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamFoodUpkeep);
                case "catapult":
                    return PrototypeCampaignBalanceSettings.Current.aiCatapultFoodUpkeep;
                case "spearmen":
                case "archers":
                    return Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryFoodUpkeep);
                default:
                    return 0;
            }
        }

        private static bool CanAffordFrontierClaim(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld)
        {
            if (nation == null || territoryWorld == null ||
                nation.wood < PrototypeCampaignBalanceSettings.Current.frontierClaimWood || nation.gold < PrototypeCampaignBalanceSettings.Current.frontierClaimGold) return false;
            // A frontier claim is discretionary expansion spending. Keep the next
            // full field-army and settlement-garrison upkeep cycle protected.
            long nextHourlyUpkeep = GetFieldArmyHourlyFoodUpkeep(nation) +
                Math.Max(0, territoryWorld.GetFactionGarrisonUpkeep(nation.factionId));
            return nation.food >= (long)PrototypeCampaignBalanceSettings.Current.frontierClaimFood + nextHourlyUpkeep;
        }

        private static bool CanAffordRecruitment(PrototypeAiNationState nation, string unitType)
        {
            if (nation == null) return false;
            PrototypeResourceBundle cost;
            int amount;
            if (!PrototypeRecruitmentRules.TryGetTerms(unitType, out cost, out amount)) return false;
            // Recruitment must leave enough food for one full hourly upkeep cycle
            // after the new company joins the field army. This is an AI spending
            // safeguard only; the shared recruitment price remains unchanged.
            long foodReserve = GetFieldArmyHourlyFoodUpkeep(nation) +
                (long)Math.Max(0, amount) * GetUnitHourlyFoodUpkeep(unitType);
            long requiredFood = (long)Math.Max(0, cost.food) + foodReserve;
            return nation.wood >= cost.wood && nation.stone >= cost.stone &&
                nation.iron >= cost.iron && nation.food >= requiredFood && nation.gold >= cost.gold;
        }

        private static bool CanAffordGarrison(PrototypeAiNationState nation, bool archers)
        {
            if (nation == null) return false;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            int food = Math.Max(0, archers ? balance.garrisonArchersFood : balance.garrisonSpearmenFood);
            int iron = Math.Max(0, archers ? balance.garrisonArchersIron : balance.garrisonSpearmenIron);
            int gold = Math.Max(0, archers ? balance.garrisonArchersGold : balance.garrisonSpearmenGold);
            return nation.food >= food && nation.iron >= iron && nation.gold >= gold;
        }

        private static bool TryRecruitNationThroughSharedRules(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld, string unitType)
        {
            if (nation == null) return false;
            PrototypeTerritoryTile site = null;
            PrototypeResourceBundle cost;
            int amount;
            if (!PrototypeRecruitmentRules.TryGetTerms(unitType, out cost, out amount)) return false;
            int requiredBuilding = PrototypeRecruitmentRules.GetRequiredBuilding(unitType);
            if (territoryWorld != null)
            {
                for (int i=0;i<territoryWorld.tiles.Count;i++)
                {
                    PrototypeTerritoryTile candidate=territoryWorld.tiles[i];
                    if(candidate==null || candidate.ownerFactionId!=nation.factionId ||
                        string.IsNullOrEmpty(candidate.settlementId)) continue;
                    int localLevel=requiredBuilding==6?candidate.barracksLevel:
                        requiredBuilding==7?candidate.cavalryStableLevel:
                        requiredBuilding==8?candidate.workshopLevel:
                        requiredBuilding==9?candidate.smithyLevel:
                        requiredBuilding==10?candidate.lordCastleLevel:0;
                    if(localLevel<1 || candidate.resourceWood<cost.wood ||
                        candidate.resourceStone<cost.stone || candidate.resourceIron<cost.iron ||
                        candidate.resourceFood<cost.food) continue;
                    site=candidate; break;
                }
                if(site==null) return false;
            }
            var treasury = new PrototypeResourceBundle {
                wood=site==null?nation.wood:site.resourceWood,
                stone=site==null?nation.stone:site.resourceStone,
                iron=site==null?nation.iron:site.resourceIron,
                food=site==null?nation.food:site.resourceFood,
                gold=nation.gold
            };
            var force = new PrototypeForce {
                spearman=nation.spearmen, archer=nation.archers,
                cavalry=nation.cavalry, ram=nation.rams, catapult=nation.catapults
            };
            var command = new PrototypeCampaignCommand {
                actorFactionId=nation.factionId, type=PrototypeCampaignCommandType.Recruit,
                unitType=unitType, settlementX=site==null?0:site.x, settlementZ=site==null?0:site.z
            };
            string reason;
            if (!PrototypeCampaignCommandExecutor.TryExecute(command, treasury, force,
                territoryWorld, territoryWorld==null?0:territoryWorld.turn,
                out _, out reason)) return false;
            if(site!=null)
            {
                site.resourceWood=treasury.wood; site.resourceStone=treasury.stone;
                site.resourceIron=treasury.iron; site.resourceFood=treasury.food;
            }
            nation.gold=treasury.gold;
            if(site==null)
            {
                nation.wood=treasury.wood; nation.stone=treasury.stone;
                nation.iron=treasury.iron; nation.food=treasury.food;
            }
            else
            {
                PrototypeResourceBundle total=territoryWorld.GetFactionLocalResourceTotal(nation.factionId);
                nation.wood=total.wood; nation.stone=total.stone;
                nation.iron=total.iron; nation.food=total.food;
            }
            nation.spearmen=force.spearman; nation.archers=force.archer;
            nation.cavalry=force.cavalry; nation.rams=force.ram; nation.catapults=force.catapult;
            return true;
        }

        private static bool TryQueueMilitaryBuildingThroughSharedRules(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld, int facilityType)
        {
            if (nation == null || territoryWorld == null ||
                territoryWorld.HasFacilityLevel(nation.factionId, facilityType) ||
                territoryWorld.HasQueuedFacilityConstruction(nation.factionId, facilityType))
                return false;

            PrototypeResourceBundle cost;
            int workHours;
            if (!PrototypeCampaignFacilityRules.TryGetTerms(facilityType, out cost, out workHours))
                return false;
            PrototypeTerritoryTile site = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile candidate = territoryWorld.tiles[i];
                if (candidate == null || candidate.ownerFactionId != nation.factionId ||
                    string.IsNullOrEmpty(candidate.settlementId)) continue;
                int queueCount = candidate.constructionQueue == null ? 0 :
                    candidate.constructionQueue.Count;
                if (queueCount >= 32) continue;

                // Keep the lord castle with the settlement whose military
                // facilities it must unlock. Conversely, place new military
                // facilities where that settlement already has its own castle.
                int localMilitaryLevels = Math.Max(0, candidate.barracksLevel) +
                    Math.Max(0, candidate.cavalryStableLevel) +
                    Math.Max(0, candidate.workshopLevel) +
                    Math.Max(0, candidate.smithyLevel);
                int castleCompatibility = facilityType == PrototypeCampaignFacilityRules.LordCastle
                    ? localMilitaryLevels * 1000
                    : facilityType >= PrototypeCampaignFacilityRules.Barracks &&
                      facilityType <= PrototypeCampaignFacilityRules.Smithy
                        ? Math.Max(0, candidate.lordCastleLevel) * 1000 : 0;
                int score = castleCompatibility - queueCount * 100 +
                    (candidate.isCapital ? 10 : 0);
                if (score > bestScore) { bestScore = score; site = candidate; }
            }
            if (site == null || site.resourceWood < cost.wood ||
                site.resourceStone < cost.stone || site.resourceIron < cost.iron ||
                site.resourceFood < cost.food || nation.gold < cost.gold) return false;
            var treasury = new PrototypeResourceBundle {
                wood=site.resourceWood, stone=site.resourceStone, iron=site.resourceIron,
                food=site.resourceFood, gold=nation.gold
            };

            var command = new PrototypeCampaignCommand {
                actorFactionId=nation.factionId,
                type=PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                facilityType=facilityType,
                settlementX=site.x,
                settlementZ=site.z,
                constructionWorkHours=workHours
            };
            PrototypeTerritoryTile ignored;
            string reason;
            if (!PrototypeCampaignCommandExecutor.TryExecute(command, treasury, null,
                territoryWorld, territoryWorld.turn, out ignored, out reason))
                return false;
            site.resourceWood=treasury.wood; site.resourceStone=treasury.stone;
            site.resourceIron=treasury.iron; site.resourceFood=treasury.food;
            nation.gold=treasury.gold;
            PrototypeResourceBundle total=territoryWorld.GetFactionLocalResourceTotal(nation.factionId);
            nation.wood=total.wood; nation.stone=total.stone;
            nation.iron=total.iron; nation.food=total.food;
            return true;
        }

        private static bool TryClaimAdjacentThroughSharedRules(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld,
            int campaignTurn, int preferredFrontierRegion, out PrototypeTerritoryTile claimedTile)
        {
            claimedTile = null;
            if (nation == null || territoryWorld == null) return false;
            PrototypeTerritoryTile capital=territoryWorld.GetFactionCapitalSettlement(nation.factionId);
            if(capital==null) return false;
            var treasury = new PrototypeResourceBundle {
                wood=capital.resourceWood, stone=capital.resourceStone,
                iron=capital.resourceIron, food=capital.resourceFood, gold=nation.gold
            };
            var command = new PrototypeCampaignCommand {
                actorFactionId=nation.factionId, type=PrototypeCampaignCommandType.ClaimAdjacent,
                usePreferredFrontierRegion=preferredFrontierRegion>=0,
                preferredFrontierRegionIndex=preferredFrontierRegion
            };
            string reason;
            if(!PrototypeCampaignCommandExecutor.TryExecute(command,treasury,null,
                territoryWorld,campaignTurn,out claimedTile,out reason)) return false;
            capital.resourceWood=treasury.wood; capital.resourceStone=treasury.stone;
            capital.resourceIron=treasury.iron; capital.resourceFood=treasury.food;
            nation.gold=treasury.gold;
            PrototypeResourceBundle total=territoryWorld.GetFactionLocalResourceTotal(nation.factionId);
            nation.wood=total.wood; nation.stone=total.stone;
            nation.iron=total.iron; nation.food=total.food;
            return true;
        }

        private static bool TryFundSettlementProjectThroughSharedRules(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld)
        {
            if(nation==null || territoryWorld==null) return false;
            PrototypeTerritoryTile capital=territoryWorld.GetFactionCapitalSettlement(nation.factionId);
            if(capital==null) return false;
            var treasury=new PrototypeResourceBundle {
                wood=capital.resourceWood,stone=capital.resourceStone,
                iron=capital.resourceIron,food=capital.resourceFood,gold=nation.gold
            };
            var command=new PrototypeCampaignCommand {
                actorFactionId=nation.factionId,type=PrototypeCampaignCommandType.FundSettlementProject,
                settlementProjectCount=nation.settlementProjects,
                woodCost=PrototypeCampaignCommandExecutor.SettlementProjectWoodCost,
                stoneCost=PrototypeCampaignCommandExecutor.SettlementProjectStoneCost,
                goldCost=PrototypeCampaignCommandExecutor.SettlementProjectGoldCost
            };
            string reason;
            if(!PrototypeCampaignCommandExecutor.TryExecute(command,treasury,null,
                territoryWorld,0,out _,out _,out reason)) return false;
            capital.resourceWood=treasury.wood; capital.resourceStone=treasury.stone;
            capital.resourceIron=treasury.iron; capital.resourceFood=treasury.food;
            nation.gold=treasury.gold;
            PrototypeResourceBundle total=territoryWorld.GetFactionLocalResourceTotal(nation.factionId);
            nation.wood=total.wood; nation.stone=total.stone;
            nation.iron=total.iron; nation.food=total.food;
            nation.settlementProjects++;
            return true;
        }

        private static bool TryEstablishSettlementThroughSharedRules(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld,
            int campaignTurn, int preferredRegionIndex, out PrototypeTerritoryTile established)
        {
            established = null;
            if (nation == null || territoryWorld == null) return false;
            var command = new PrototypeCampaignCommand {
                actorFactionId=nation.factionId,
                type=PrototypeCampaignCommandType.EstablishSettlement,
                settlementProjectCount=nation.settlementProjects,
                usePreferredSettlementRegion=preferredRegionIndex >= 0,
                preferredSettlementRegionIndex=preferredRegionIndex
            };
            string reason;
            if (!PrototypeCampaignCommandExecutor.TryExecute(command, null, null,
                territoryWorld, campaignTurn, out established, out _, out reason))
                return false;
            nation.settlementProjects = 0;
            nation.settlements = territoryWorld.CountOwnedSettlements(nation.factionId);
            nation.prestige = SaturatingResourceAdd(nation.prestige, PrototypeCampaignBalanceSettings.Current.aiSettlementFoundingPrestigeReward);
            return true;
        }

        private static bool CanAffordFacility(PrototypeAiNationState nation, int facilityType)
        {
            if (nation == null) return false;
            PrototypeResourceBundle cost;
            if (!PrototypeCampaignFacilityRules.TryGetTerms(facilityType, out cost, out _))
                return false;
            return nation.wood >= cost.wood && nation.stone >= cost.stone &&
                nation.iron >= cost.iron && nation.food >= cost.food && nation.gold >= cost.gold;
        }

        private static bool TryUpgradeSpecialistFacility(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld,
            int facilityType, out PrototypeTerritoryTile upgradedTile)
        {
            upgradedTile = null;
            if (nation == null) return false;
            PrototypeResourceBundle cost;
            if (!PrototypeCampaignFacilityRules.TryGetTerms(facilityType, out cost, out _))
                return false;
            if (territoryWorld == null)
            {
                if (!CanAffordFacility(nation, facilityType)) return false;
                nation.wood-=cost.wood; nation.stone-=cost.stone; nation.iron-=cost.iron;
                nation.food-=cost.food; nation.gold-=cost.gold;
                return true;
            }
            if (territoryWorld.HasQueuedFacilityConstruction(nation.factionId, facilityType) ||
                !territoryWorld.TryFindFacilityConstructionSite(nation.factionId,facilityType,out upgradedTile))
                return false;
            if(upgradedTile.resourceWood<cost.wood || upgradedTile.resourceStone<cost.stone ||
                upgradedTile.resourceIron<cost.iron || upgradedTile.resourceFood<cost.food ||
                nation.gold<cost.gold) { upgradedTile=null; return false; }
            var treasury = new PrototypeResourceBundle {
                wood=upgradedTile.resourceWood, stone=upgradedTile.resourceStone,
                iron=upgradedTile.resourceIron, food=upgradedTile.resourceFood, gold=nation.gold
            };
            var command = new PrototypeCampaignCommand {
                actorFactionId=nation.factionId,
                type=PrototypeCampaignCommandType.EnqueueFacilityConstruction,
                facilityType=facilityType, settlementX=upgradedTile.x, settlementZ=upgradedTile.z
            };
            PrototypeTerritoryTile ignoredClaim;
            string reason;
            if (!PrototypeCampaignCommandExecutor.TryExecute(command,treasury,null,
                territoryWorld,territoryWorld.turn,out ignoredClaim,out reason))
            { upgradedTile=null; return false; }
            upgradedTile.resourceWood=treasury.wood; upgradedTile.resourceStone=treasury.stone;
            upgradedTile.resourceIron=treasury.iron; upgradedTile.resourceFood=treasury.food;
            nation.gold=treasury.gold;
            PrototypeResourceBundle total=territoryWorld.GetFactionLocalResourceTotal(nation.factionId);
            nation.wood=total.wood; nation.stone=total.stone;
            nation.iron=total.iron; nation.food=total.food;
            return true;
        }

        private static bool TryUpgradeNationDefenseThroughSharedRules(
            PrototypeAiNationState nation, PrototypeTerritoryWorld territoryWorld,
            bool upgradeWalls, out PrototypeTerritoryTile upgradedTile)
        {
            upgradedTile = null;
            if (nation == null || territoryWorld == null) return false;
            var treasury = new PrototypeResourceBundle {
                wood=nation.wood, stone=nation.stone, iron=nation.iron,
                food=nation.food, gold=nation.gold
            };
            var command = new PrototypeCampaignCommand {
                actorFactionId=nation.factionId,
                type=PrototypeCampaignCommandType.UpgradeSettlementDefense,
                upgradeWalls=upgradeWalls
            };
            string reason;
            if (!PrototypeCampaignCommandExecutor.TryExecute(command, treasury, null,
                territoryWorld, territoryWorld.turn, out _, out upgradedTile, out reason))
                return false;
            nation.wood=treasury.wood; nation.stone=treasury.stone;
            nation.iron=treasury.iron; nation.food=treasury.food;
            nation.gold=treasury.gold;
            return true;
        }

        /// <summary>
        /// Prevents peacetime force growth from outranking a persistent food deficit.
        /// A small production margin absorbs ordinary upkeep variation; the treasury
        /// reserve keeps the AI from spending its last food while waiting for farms.
        /// </summary>
        public static bool ShouldPrioritizeEconomicStability(PrototypeAiNationState nation,
            PrototypeResourceBundle hourlyProduction, int totalFoodUpkeep)
        {
            if (nation == null || hourlyProduction == null) return false;
            long requiredProduction = Math.Max(0L, totalFoodUpkeep) + PrototypeCampaignBalanceSettings.Current.aiMinimumFoodProductionReserve;
            bool foodReserveLow = nation.foodShortageHours > 0 ||
                (hourlyProduction.food < requiredProduction && nation.food < PrototypeCampaignBalanceSettings.Current.aiFoodTreasuryReserve);
            if (foodReserveLow) return true;

            // A healthy food balance alone is not a healthy treasury. When a
            // strategic construction material falls below its reserve floor and its
            // current output cannot rebuild that reserve, pause optional growth and let
            // the normal economy planner restore that production chain. Gold is excluded:
            // it now comes from population/castles, not a market production chain.
            return HasWeakMaterialReserve(nation.wood, hourlyProduction.wood,
                    PrototypeCampaignBalanceSettings.Current.aiMaterialWoodReserve,
                    PrototypeCampaignBalanceSettings.Current.aiMaterialWoodRecoveryOutput) ||
                HasWeakMaterialReserve(nation.stone, hourlyProduction.stone,
                    PrototypeCampaignBalanceSettings.Current.aiMaterialStoneReserve,
                    PrototypeCampaignBalanceSettings.Current.aiMaterialStoneRecoveryOutput) ||
                HasWeakMaterialReserve(nation.iron, hourlyProduction.iron,
                    PrototypeCampaignBalanceSettings.Current.aiMaterialIronReserve,
                    PrototypeCampaignBalanceSettings.Current.aiMaterialIronRecoveryOutput);
        }

        private static bool HasWeakMaterialReserve(int stock, int hourlyOutput,
            int reserveTarget, int recoveryOutput)
        {
            return Math.Max(0, stock) < reserveTarget &&
                Math.Max(0, hourlyOutput) < recoveryOutput;
        }

        /// <summary>
        /// During war the strategic goal may still request emergency recovery, but
        /// optional recruitment is deferred when the food reserve is low and ongoing
        /// production cannot cover the existing field and settlement garrison upkeep.
        /// </summary>
        public static bool ShouldDeferOptionalMilitaryGrowth(PrototypeAiNationState nation,
            PrototypeResourceBundle hourlyProduction, int totalFoodUpkeep)
        {
            if (nation == null || hourlyProduction == null) return false;
            return nation.foodShortageHours > 0 ||
                (nation.food < PrototypeCampaignBalanceSettings.Current.aiFoodEconomicReserve &&
                 hourlyProduction.food < Math.Max(0L, totalFoodUpkeep));
        }

        public static bool ShouldPrioritizeFrontierDefense(PrototypeAiNationState nation,
            PrototypeTerritoryWorld territoryWorld, int militaryTarget)
        {
            if (nation == null || territoryWorld == null ||
                nation.MilitaryStrength < Math.Max(0, militaryTarget)) return false;
            return territoryWorld.HasAffordableUnderdefendedFrontierSettlement(
                nation.factionId, nation.wood, nation.stone, nation.iron, nation.gold,
                true, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveWood, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveStone, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveIron, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveGold) ||
                territoryWorld.HasAffordableUnderdefendedFrontierSettlement(
                    nation.factionId, nation.wood, nation.stone, nation.iron, nation.gold,
                    false, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveWood, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveStone, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveIron, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveGold);
        }

        private static string MakeDecision(PrototypeAiNationState n,
            PrototypeTerritoryWorld territoryWorld, int currentTurn, bool prioritizeFrontierDefense)
        {
            switch (n.currentGoal)
            {
                case PrototypeAiStrategicGoal.SecureFood:
                {
                    if (CanAffordFacility(n, 0) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 0, out _))
                    {
                        if (territoryWorld == null)
                            n.farms = SaturatingResourceAdd(n.farms, 1);
                        return territoryWorld == null ? "Expanded farm capacity to stabilize food supply." : "Queued farm construction to stabilize food supply.";
                    }
                    return "Farm unavailable; preserving the treasury for food security.";
                }
                case PrototypeAiStrategicGoal.ExpandHoldings:
                    if (territoryWorld != null && n.ownedTiles >= n.settlements + 2)
                    {
                        int preferredSettlementRegion =
                            territoryWorld.GetFactionBestSettlementDevelopmentRegion(n.factionId);
                        if (preferredSettlementRegion >= 0)
                        {
                            if (n.settlementProjects < 2 &&
                                TryFundSettlementProjectThroughSharedRules(n, territoryWorld))
                                return "Funded settlement works (" + n.settlementProjects + "/2) for " +
                                    territoryWorld.GetRegionName(preferredSettlementRegion) + ".";
                            if (n.settlementProjects >= 2)
                            {
                                PrototypeTerritoryTile founded;
                                if (TryEstablishSettlementThroughSharedRules(n, territoryWorld, currentTurn,
                                    preferredSettlementRegion, out founded))
                                    return "Founded a new settlement in " +
                                        territoryWorld.GetRegionName(preferredSettlementRegion) +
                                        " at " + founded.x + ", " + founded.z + ".";
                            }
                        }
                    }
                    return "Reviewing settlement population, prosperity, and regional development before funding a new town.";
                case PrototypeAiStrategicGoal.BuildPrestige:
                {
                    bool pursuingKing = n.settlements >= PrototypeCampaignBalanceSettings.Current.kingSettlementsRequired &&
                        n.regions >= PrototypeCampaignBalanceSettings.Current.kingRegionsRequired &&
                        n.familyHeirlooms >= PrototypeCampaignBalanceSettings.Current.kingFamilyHeirloomsRequired &&
                        n.imperialHeirlooms >= PrototypeCampaignBalanceSettings.Current.kingImperialHeirloomsRequired;
                    int prestigeTarget = pursuingKing ? PrototypeCampaignBalanceSettings.Current.kingPrestigeRequired : PrototypeCampaignBalanceSettings.Current.grandLordPrestigeRequired;
                    if (territoryWorld != null &&
                        territoryWorld.HasQueuedFacilityConstruction(n.factionId, 4))
                        return "Market construction is underway; prestige is awarded when it completes.";
                    PrototypeTerritoryTile marketSite;
                    if (n.prestige < prestigeTarget && CanAffordFacility(n, 4) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 4, out marketSite))
                    {
                        if (territoryWorld == null)
                        {
                            // Keep the isolated legacy simulation immediate; campaign-world
                            // rewards are applied by the shared construction completion event.
                            n.markets = SaturatingResourceAdd(n.markets, 1);
                            n.prestige = SaturatingResourceAdd(n.prestige, PrototypeCampaignBalanceSettings.Current.campaignMarketCompletionPrestigeReward);
                            return "Improved the market quarter and ruler prestige.";
                        }
                        return "Queued market construction; prestige is awarded when the market opens.";
                    }
                    return "Accumulating materials for prestige development.";
                }
                case PrototypeAiStrategicGoal.StrengthenArmy:
                    int militaryDoctrine = GetEconomicDoctrine(n.factionId);
                    // A defeated sovereign must restore its first mobile company
                    // before optional doctrine spending or static garrison growth.
                    // The campaign army record is a persistent deployment token; this
                    // recruitment adds troops to the existing field-force ledger only.
                    if (territoryWorld != null && n.MilitaryStrength == 0 &&
                        territoryWorld.HasFacilityLevel(n.factionId,
                            PrototypeCampaignFacilityRules.Barracks) &&
                        CanAffordRecruitment(n, "spearmen") &&
                        TryRecruitNationThroughSharedRules(n, territoryWorld, "spearmen"))
                        return "Recruited a spear company to rebuild the field army.";
                    if (territoryWorld != null && !territoryWorld.HasFacilityLevel(n.factionId, 6) &&
                        TryQueueMilitaryBuildingThroughSharedRules(n, territoryWorld, 6))
                        return "Queued a barracks; infantry recruitment unlocks when it is complete.";
                    if (territoryWorld != null && territoryWorld.HasFacilityLevel(n.factionId, 6) &&
                        !territoryWorld.HasFacilityLevel(n.factionId, 10) &&
                        n.MilitaryStrength >= PrototypeMathf.Clamp(
                            PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryBase +
                            n.settlements * PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryPerSettlement,
                            PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryMinimum,
                            PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryMaximum) &&
                        TryQueueMilitaryBuildingThroughSharedRules(n, territoryWorld, 10))
                        return "Queued a lord castle; higher building levels and faster construction will unlock.";
                    if (territoryWorld != null && militaryDoctrine == 3 &&
                        !territoryWorld.HasFacilityLevel(n.factionId, 7) &&
                        TryQueueMilitaryBuildingThroughSharedRules(n, territoryWorld, 7))
                        return "Queued a cavalry stable for mounted recruitment.";
                    if (territoryWorld != null && militaryDoctrine == 2 &&
                        !territoryWorld.HasFacilityLevel(n.factionId, 8) &&
                        TryQueueMilitaryBuildingThroughSharedRules(n, territoryWorld, 8))
                        return "Queued a workshop for siege-engine recruitment.";
                    if (territoryWorld != null && territoryWorld.HasFacilityLevel(n.factionId, 10) &&
                        !territoryWorld.HasFacilityLevel(n.factionId, 9) &&
                        TryQueueMilitaryBuildingThroughSharedRules(n, territoryWorld, 9))
                        return "Queued a smithy to improve the realm's military equipment.";
                    // In peacetime, an affordable exposed settlement is secured before
                    // optional army growth. Active-war recovery never sets this flag.
                    if (prioritizeFrontierDefense)
                    {
                        PrototypeTerritoryTile priorityDefenseSite;
                        bool affordableWallTier = territoryWorld != null &&
                            territoryWorld.HasAffordableUnderdefendedFrontierSettlement(n.factionId,
                                n.wood, n.stone, n.iron, n.gold, true, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveWood, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveStone, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveIron, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveGold);
                        if (affordableWallTier && TryUpgradeNationDefenseThroughSharedRules(
                            n, territoryWorld, true, out priorityDefenseSite))
                            return "Prioritized frontier security and fortified " +
                                (priorityDefenseSite.isCapital ? "the capital" : "an exposed settlement") +
                                " at " + priorityDefenseSite.x + ", " + priorityDefenseSite.z + ".";
                        bool affordableWorksTier = territoryWorld != null &&
                            territoryWorld.HasAffordableUnderdefendedFrontierSettlement(n.factionId,
                                n.wood, n.stone, n.iron, n.gold, false, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveWood, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveStone, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveIron, PrototypeCampaignBalanceSettings.Current.aiDefenseInvestmentReserveGold);
                        if (affordableWorksTier && TryUpgradeNationDefenseThroughSharedRules(
                            n, territoryWorld, false, out priorityDefenseSite))
                            return "Prioritized frontier security and expanded defensive works at " +
                                priorityDefenseSite.x + ", " + priorityDefenseSite.z + ".";
                    }
                    // A war can still select emergency recovery, but do not add
                    // recurring food consumption when the current reserve is low and
                    // existing production cannot sustain the field and settlement forces.
                    if (territoryWorld != null)
                    {
                        PrototypeResourceBundle currentProduction =
                            territoryWorld.GetHourlyProduction(n.factionId);
                        long currentUpkeep = GetFieldArmyHourlyFoodUpkeep(n) +
                            Math.Max(0, territoryWorld.GetFactionGarrisonUpkeep(n.factionId));
                        int safeCurrentUpkeep = currentUpkeep > int.MaxValue
                            ? int.MaxValue : (int)currentUpkeep;
                        // A fully defeated field army is not optional growth:
                        // it has no mobile force to defend the realm or return to the
                        // front. Allow its first recovery company when the shared
                        // recruitment affordability check (including the new company's
                        // next-hour food upkeep) succeeds. Existing forces still defer
                        // discretionary reinforcement while food production recovers.
                        if (n.MilitaryStrength > 0 &&
                            ShouldDeferOptionalMilitaryGrowth(n, currentProduction, safeCurrentUpkeep))
                            return "Paused optional recruitment while food production recovers.";
                    }
                    // During an active war, restore the mobile field force before spending
                    // the same reserves on additional static garrisons or fortifications.
                    if (n.MilitaryStrength < PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryBase +
                        n.settlements * PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryPerSettlement,
                        PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryMinimum,
                        PrototypeCampaignBalanceSettings.Current.aiWartimeMilitaryMaximum))
                    {
                        if (n.archers < PrototypeMathf.CeilToInt(n.spearmen * PrototypeCampaignBalanceSettings.Current.aiArcherSupportRatio) &&
                            CanAffordRecruitment(n, "archers"))
                        {
                            bool recruitedArchers = TryRecruitNationThroughSharedRules(n, territoryWorld, "archers");
                            // Recruitment is issued in configured company sizes through the
                            // shared rules. Do not leave a force with only one company
                            // when its minimum ranged screen requires a second.
                            if (recruitedArchers && n.archers < PrototypeCampaignBalanceSettings.Current.aiStartingArchersBase + PrototypeCampaignBalanceSettings.Current.aiStartingArchersStep &&
                                CanAffordRecruitment(n, "archers"))
                                TryRecruitNationThroughSharedRules(n, territoryWorld, "archers");
                            if (recruitedArchers)
                                return "Reinforced the field army with archers after campaign losses.";
                        }
                        if (CanAffordRecruitment(n, "spearmen") &&
                            TryRecruitNationThroughSharedRules(n, territoryWorld, "spearmen"))
                            return "Recruited a spear company to rebuild the field army.";
                    }
                    // Stable doctrines shape the mobile force before additional static defenses.
                    // These units already participate in PrototypeForce combat and campaign saves.
                    if (militaryDoctrine == 2 && CanAffordRecruitment(n, "ram") &&
                        n.rams < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiMinimumSiegeEngine, n.settlements / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRamSettlementsDivisor)))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "ram"))
                            return "Industrial doctrine assembled a battering ram for siege operations.";
                    }
                    if (militaryDoctrine == 2 && CanAffordRecruitment(n, "catapult") &&
                        n.rams >= PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiMinimumSiegeEngine, n.settlements / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRamSettlementsDivisor)) &&
                        n.catapults < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiMinimumSiegeEngine, n.settlements / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiCatapultSettlementsDivisor)))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "catapult"))
                            return "Industrial doctrine deployed a field catapult for siege operations.";
                    }
                    if (militaryDoctrine == 3 && CanAffordRecruitment(n, "cavalry") && n.cavalry < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiDoctrineMinimumCavalry,
                        PrototypeMathf.FloorToInt(n.spearmen / Math.Max(1f, PrototypeCampaignBalanceSettings.Current.aiDoctrineCavalrySpearmanDivisor))))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "cavalry"))
                            return "Martial doctrine raised a heavier cavalry patrol.";
                    }
                    if (militaryDoctrine == 1 && CanAffordRecruitment(n, "archers") && n.archers < PrototypeMathf.CeilToInt(n.spearmen * PrototypeCampaignBalanceSettings.Current.aiDoctrineArcherRatio))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "archers"))
                            return "Mercantile doctrine funded a professional archer company.";
                    }
                    if (militaryDoctrine == 0 && CanAffordRecruitment(n, "spearmen") && n.spearmen < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiDoctrineMinimumSpearmen,
                        n.settlements * PrototypeCampaignBalanceSettings.Current.aiDoctrineSpearmenPerSettlement))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "spearmen"))
                            return "Agrarian doctrine maintained a dependable spear levy.";
                    }
                    PrototypeTerritoryTile garrisonSite;
                    int garrisonUnits, garrisonFood, garrisonIron, garrisonGold;
                    if (territoryWorld != null && CanAffordGarrison(n, false) &&
                        territoryWorld.TryRecruitFactionGarrison(n.factionId, false, n.food, n.iron, n.gold,
                            out garrisonSite, out garrisonUnits, out garrisonFood, out garrisonIron, out garrisonGold))
                    {
                        n.food -= garrisonFood; n.iron -= garrisonIron; n.gold -= garrisonGold;
                        return "Raised " + garrisonUnits + " settlement spearmen at " + garrisonSite.x + ", " + garrisonSite.z + ".";
                    }
                    if (territoryWorld != null && CanAffordGarrison(n, true) &&
                        territoryWorld.TryRecruitFactionGarrison(n.factionId, true, n.food, n.iron, n.gold,
                            out garrisonSite, out garrisonUnits, out garrisonFood, out garrisonIron, out garrisonGold))
                    {
                        n.food -= garrisonFood; n.iron -= garrisonIron; n.gold -= garrisonGold;
                        return "Raised " + garrisonUnits + " settlement archers at " + garrisonSite.x + ", " + garrisonSite.z + ".";
                    }
                    PrototypeTerritoryTile defenseSite;
                    if (TryUpgradeNationDefenseThroughSharedRules(n, territoryWorld, true, out defenseSite))
                        return "Fortified " + (defenseSite.isCapital ? "the capital" : "a settlement") +
                            " at " + defenseSite.x + ", " + defenseSite.z + ".";
                    if (TryUpgradeNationDefenseThroughSharedRules(n, territoryWorld, false, out defenseSite))
                        return "Expanded defensive works at " + defenseSite.x + ", " + defenseSite.z + ".";
                    if (CanAffordRecruitment(n, "archers") &&
                        n.archers < PrototypeMathf.CeilToInt(n.spearmen * PrototypeCampaignBalanceSettings.Current.aiArcherSupportRatio))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "archers"))
                            return "Recruited an archer company to support the infantry.";
                    }
                    if (CanAffordRecruitment(n, "cavalry") &&
                        n.cavalry < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiSupportMinimumCavalry,
                        PrototypeMathf.FloorToInt(n.spearmen / Math.Max(1f, PrototypeCampaignBalanceSettings.Current.aiCavalrySupportSpearmanDivisor))))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "cavalry"))
                            return "Recruited a light cavalry patrol.";
                    }
                    if (CanAffordRecruitment(n, "ram") &&
                        n.rams < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiMinimumSiegeEngine,
                            n.settlements / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRamSettlementsDivisor)))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "ram"))
                            return "Constructed a battering ram for future sieges.";
                    }
                    if (CanAffordRecruitment(n, "catapult") &&
                        n.catapults < PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiMinimumSiegeEngine,
                            n.settlements / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiCatapultSettlementsDivisor)))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "catapult"))
                            return "Constructed a field catapult for future sieges.";
                    }
                    if (CanAffordRecruitment(n, "spearmen"))
                    {
                        if (TryRecruitNationThroughSharedRules(n, territoryWorld, "spearmen"))
                            return "Recruited an additional spear company.";
                    }
                    return "Maintaining the army while rebuilding reserves.";
                default:
                    if (territoryWorld != null)
                    {
                        var economicTreasury = new PrototypeResourceBundle {
                            wood=n.wood, stone=n.stone, iron=n.iron,
                            food=n.food, gold=n.gold
                        };
                        long totalFoodUpkeep = GetFieldArmyHourlyFoodUpkeep(n) +
                            Math.Max(0, territoryWorld.GetFactionGarrisonUpkeep(n.factionId));
                        int foodUpkeep = totalFoodUpkeep > int.MaxValue
                            ? int.MaxValue : (int)totalFoodUpkeep;
                        int economicFacility = territoryWorld.GetFactionBestEconomicFacilityType(
                            n.factionId, economicTreasury, foodUpkeep);
                        PrototypeTerritoryTile economicSite;
                        if (economicFacility >= 0 && TryUpgradeSpecialistFacility(
                            n, territoryWorld, economicFacility, out economicSite))
                        {
                            switch (economicFacility)
                            {
                                case 0: return "Expanded farmland at " + economicSite.settlementId + " to cover food and army-upkeep demand.";
                                case 1: return "Expanded timber production at " + economicSite.settlementId + " to support regional construction.";
                                case 2: return "Expanded quarry output at " + economicSite.settlementId + " to strengthen stone reserves.";
                                case 3: return "Expanded mining output at " + economicSite.settlementId + " to support iron-dependent industry.";
                                case 4: return "Expanded market capacity at " + economicSite.settlementId + " for resource exchange.";
                                case 5: return "Expanded pasture output at " + economicSite.settlementId + " to reinforce food security.";
                            }
                        }
                        PrototypeTerritoryTile defenseInvestmentSite;
                        if (n.wood >= PrototypeCampaignBalanceSettings.Current.aiDefenseWallWoodReserve &&
                            n.stone >= PrototypeCampaignBalanceSettings.Current.aiDefenseWallStoneReserve &&
                            n.iron >= PrototypeCampaignBalanceSettings.Current.aiDefenseWallIronReserve &&
                            n.gold >= PrototypeCampaignBalanceSettings.Current.aiDefenseWallGoldReserve &&
                            TryUpgradeNationDefenseThroughSharedRules(n, territoryWorld, true, out defenseInvestmentSite))
                            return "Raised frontier walls at " + defenseInvestmentSite.settlementId + ".";
                        if (n.wood >= PrototypeCampaignBalanceSettings.Current.aiDefenseWorksWoodReserve &&
                            n.stone >= PrototypeCampaignBalanceSettings.Current.aiDefenseWorksStoneReserve &&
                            n.iron >= PrototypeCampaignBalanceSettings.Current.aiDefenseWallIronReserve &&
                            n.gold >= PrototypeCampaignBalanceSettings.Current.aiDefenseWallGoldReserve &&
                            TryUpgradeNationDefenseThroughSharedRules(n, territoryWorld, false, out defenseInvestmentSite))
                            return "Expanded frontier defensive works at " + defenseInvestmentSite.settlementId + ".";
                        return "Reviewed regional production and reserves; no affordable, suitable facility or threatened frontier defense investment is available.";
                    }
                    int doctrine = GetEconomicDoctrine(n.factionId);
                    PrototypeTerritoryTile doctrineSite;
                    if (doctrine == 0 && n.food < PrototypeCampaignBalanceSettings.Current.aiAgrarianFoodReserve && CanAffordFacility(n, 0) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 0, out doctrineSite))
                    {
                        if (territoryWorld == null)
                            n.farms = SaturatingResourceAdd(n.farms, 1);
                        return "Agrarian doctrine invested in expanded farmland.";
                    }
                    if (doctrine == 2 && n.iron < PrototypeCampaignBalanceSettings.Current.aiIndustrialIronReserve && CanAffordFacility(n, 3) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 3, out doctrineSite))
                    {
                        if (territoryWorld == null)
                            n.mines = SaturatingResourceAdd(n.mines, 1);
                        return "Industrial doctrine developed an iron mine.";
                    }
                    if (doctrine == 3 && n.iron < PrototypeCampaignBalanceSettings.Current.aiMartialIronReserve && CanAffordFacility(n, 3) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 3, out doctrineSite))
                    {
                        if (territoryWorld == null)
                            n.mines = SaturatingResourceAdd(n.mines, 1);
                        return "Martial doctrine invested in military industry.";
                    }
                    PrototypeTerritoryTile facilitySite;
                    if (n.food < PrototypeCampaignBalanceSettings.Current.aiFoodEconomicReserve && CanAffordFacility(n, 0) && TryUpgradeSpecialistFacility(n, territoryWorld, 0, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.farms = SaturatingResourceAdd(n.farms, 1);
                        return "Expanded farms to protect the food reserve.";
                    }
                    if (n.wood < PrototypeCampaignBalanceSettings.Current.aiWoodEconomicReserve && CanAffordFacility(n, 1) && TryUpgradeSpecialistFacility(n, territoryWorld, 1, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.lumberyards = SaturatingResourceAdd(n.lumberyards, 1);
                        return "Expanded timber production.";
                    }
                    if (n.stone < PrototypeCampaignBalanceSettings.Current.aiStoneEconomicReserve && CanAffordFacility(n, 2) && TryUpgradeSpecialistFacility(n, territoryWorld, 2, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.quarries = SaturatingResourceAdd(n.quarries, 1);
                        return "Opened a quarry to strengthen stone income.";
                    }
                    if (n.iron < PrototypeCampaignBalanceSettings.Current.aiIronEconomicReserve && CanAffordFacility(n, 3) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 3, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.mines = SaturatingResourceAdd(n.mines, 1);
                        return "Developed an iron mine for military industry.";
                    }
                    bool needsMarketExchange = n.food < PrototypeCampaignBalanceSettings.Current.aiFoodEconomicReserve ||
                        n.wood < PrototypeCampaignBalanceSettings.Current.aiWoodEconomicReserve ||
                        n.stone < PrototypeCampaignBalanceSettings.Current.aiStoneEconomicReserve ||
                        n.iron < PrototypeCampaignBalanceSettings.Current.aiIronEconomicReserve;
                    bool hasMarket = territoryWorld == null ? n.markets > 0 :
                        territoryWorld.GetFactionMarketLevel(n.factionId) > 0;
                    if (!hasMarket && needsMarketExchange &&
                        n.gold > PrototypeCampaignBalanceSettings.Current.aiGoldEconomicReserve &&
                        CanAffordFacility(n, 4) && TryUpgradeSpecialistFacility(n, territoryWorld, 4, out facilitySite))
                    {
                        if (territoryWorld == null) n.markets = SaturatingResourceAdd(n.markets, 1);
                        return "Opened a market to exchange gold for scarce resources.";
                    }
                    int lumberyardLevels = territoryWorld == null ? n.lumberyards :
                        GetTerritoryFacilityLevelTotal(territoryWorld, n.factionId, 1);
                    int quarryLevels = territoryWorld == null ? n.quarries :
                        GetTerritoryFacilityLevelTotal(territoryWorld, n.factionId, 2);
                    int mineLevels = territoryWorld == null ? n.mines :
                        GetTerritoryFacilityLevelTotal(territoryWorld, n.factionId, 3);
                    if (lumberyardLevels < PrototypeCampaignBalanceSettings.Current.aiLegacyFacilityLevelTarget && CanAffordFacility(n, 1) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 1, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.lumberyards = SaturatingResourceAdd(n.lumberyards, 1);
                        return "Expanded timber production.";
                    }
                    if (quarryLevels < PrototypeCampaignBalanceSettings.Current.aiLegacyFacilityLevelTarget && CanAffordFacility(n, 2) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 2, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.quarries = SaturatingResourceAdd(n.quarries, 1);
                        return "Expanded stone production.";
                    }
                    if (mineLevels < PrototypeCampaignBalanceSettings.Current.aiLegacyFacilityLevelTarget && CanAffordFacility(n, 3) &&
                        TryUpgradeSpecialistFacility(n, territoryWorld, 3, out facilitySite))
                    {
                        if (territoryWorld == null)
                            n.mines = SaturatingResourceAdd(n.mines, 1);
                        return "Expanded iron production.";
                    }
                    return "Balanced treasury and monitored neighboring powers.";
            }
        }

        public List<PrototypeAiNationState> CreateSaveCopy()
        {
            var copy = new List<PrototypeAiNationState>(nations.Count);
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null) { copy.Add(null); continue; }
                copy.Add(new PrototypeAiNationState {
                    factionId=n.factionId, wood=n.wood, stone=n.stone, iron=n.iron, food=n.food, gold=n.gold,
                    farms=n.farms, lumberyards=n.lumberyards, quarries=n.quarries, mines=n.mines, markets=n.markets,
                    settlementProjects=n.settlementProjects, spearmen=n.spearmen, archers=n.archers, cavalry=n.cavalry,
                    rams=n.rams, catapults=n.catapults,
                    prestige=n.prestige, familyHeirlooms=n.familyHeirlooms, imperialHeirlooms=n.imperialHeirlooms,
                    turnsOperated=n.turnsOperated, nextExpansionTurn=n.nextExpansionTurn,
                    currentGoal=n.currentGoal, lastDecision=n.lastDecision,
                    foodShortageHours=n.foodShortageHours, settlements=n.settlements, regions=n.regions, ownedTiles=n.ownedTiles
                });
            }
            return copy;
        }

        public bool Restore(List<PrototypeAiNationState> saved, PrototypeFactionHierarchy hierarchy)
        {
            if (saved == null || hierarchy == null || saved.Count != hierarchy.Factions.Count - 1) return false;
            var ids = new HashSet<string>();
            var restored = new List<PrototypeAiNationState>(saved.Count);
            for (int i = 0; i < saved.Count; i++)
            {
                PrototypeAiNationState n = saved[i];
                if (n == null || string.IsNullOrEmpty(n.factionId) || hierarchy.Find(n.factionId) == null ||
                    hierarchy.Find(n.factionId).isPlayer || !ids.Add(n.factionId) ||
                    n.wood < 0 || n.stone < 0 || n.iron < 0 || n.food < 0 || n.gold < 0 ||
                    n.spearmen < 0 || n.archers < 0 || n.cavalry < 0 || n.rams < 0 || n.catapults < 0 ||
                    n.farms < 0 || n.lumberyards < 0 || n.quarries < 0 || n.mines < 0 || n.markets < 0 ||
                    n.prestige < 0 || n.familyHeirlooms < 0 || n.imperialHeirlooms < 0 || n.settlementProjects < 0 || n.turnsOperated < 0 ||
                    n.foodShortageHours < 0 || n.settlements < 1 || n.regions < 1 ||
                    n.ownedTiles < n.settlements ||
                    !Enum.IsDefined(typeof(PrototypeAiStrategicGoal), n.currentGoal))
                    return false;
                restored.Add(new PrototypeAiNationState {
                    factionId=n.factionId, wood=n.wood, stone=n.stone, iron=n.iron, food=n.food, gold=n.gold,
                    farms=n.farms, lumberyards=n.lumberyards, quarries=n.quarries, mines=n.mines, markets=n.markets,
                    settlementProjects=n.settlementProjects, spearmen=n.spearmen, archers=n.archers, cavalry=n.cavalry,
                    rams=n.rams, catapults=n.catapults,
                    prestige=n.prestige, familyHeirlooms=n.familyHeirlooms, imperialHeirlooms=n.imperialHeirlooms,
                    turnsOperated=n.turnsOperated, nextExpansionTurn=PrototypeMathf.Max(1, n.nextExpansionTurn),
                    currentGoal=n.currentGoal, lastDecision=n.lastDecision,
                    foodShortageHours=n.foodShortageHours, settlements=n.settlements, regions=n.regions, ownedTiles=n.ownedTiles
                });
            }
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction f = hierarchy.Factions[i];
                if (f != null && !f.isPlayer && !ids.Contains(f.factionId)) return false;
            }
            nations = restored;
            return true;
        }

        public string GetSummary()
        {
            int lowFood = 0, active = 0;
            long totalArmy = 0;
            for (int i = 0; i < nations.Count; i++)
            {
                if (nations[i] == null) continue;
                if (nations[i].food < PrototypeCampaignBalanceSettings.Current.aiFoodEmergencyThreshold) lowFood++;
                totalArmy += nations[i].MilitaryStrength;
                active++;
            }
            return "AI NATIONS " + active + "  |  FOOD ALERT " + lowFood +
                "  |  COMBINED FORCE " + totalArmy;
        }

        public string GetSummary(PrototypeFactionHierarchy hierarchy)
        {
            int active = 0, lowFood = 0, eliminated = 0;
            long totalArmy = 0;
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState nation = nations[i];
                if (nation == null) continue;
                PrototypeFaction faction = hierarchy == null ? null : hierarchy.Find(nation.factionId);
                if (faction != null && faction.isEliminated) { eliminated++; continue; }
                active++;
                if (nation.food < PrototypeCampaignBalanceSettings.Current.aiFoodEmergencyThreshold) lowFood++;
                totalArmy += nation.MilitaryStrength;
            }
            return "AI SOVEREIGNS " + active + " ACTIVE / " + eliminated +
                " ELIMINATED  |  FOOD ALERT " + lowFood + "  |  COMBINED FORCE " + totalArmy;
        }
    }

    /// <summary>
    /// Applies market prestige only when the territory construction queue emits
    /// the corresponding completion event. Player and AI rewards share this path.
    /// </summary>
    public static class PrototypeCampaignConstructionRewards
    {
        public static bool ApplyCompletedFacility(string factionId, int facilityType,
            PrototypeFactionHierarchy hierarchy, PrototypeAiNationSimulation aiSimulation)
        {
            if (facilityType != 4 || string.IsNullOrEmpty(factionId)) return false;
            if (factionId == "PLAYER")
            {
                PrototypeFaction player = hierarchy == null ? null : hierarchy.Find("PLAYER");
                if (player == null || player.isEliminated) return false;
                player.prestige = player.prestige > int.MaxValue - PrototypeCampaignBalanceSettings.Current.campaignMarketCompletionPrestigeReward
                    ? int.MaxValue : Math.Max(0, player.prestige) + PrototypeCampaignBalanceSettings.Current.campaignMarketCompletionPrestigeReward;
                if (hierarchy != null) hierarchy.RefreshRank("PLAYER");
                return true;
            }
            return aiSimulation != null &&
                aiSimulation.ApplyCompletedFacilityConstruction(factionId, facilityType);
        }
    }
}
