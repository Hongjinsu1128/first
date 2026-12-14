using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    public enum PrototypeAiStrategicGoal
    {
        EstablishEconomy, SecureFood, ExpandHoldings, BuildPrestige, StrengthenArmy
    }

    [Serializable]
    public sealed class PrototypeAiNationState
    {
        public string factionId;
        public int wood = 80, stone = 60, iron = 35, food = 180, gold = 90;
        public int farms, lumberyards, quarries, mines, markets;
        public int spearmen = 8, archers = 4, cavalry;
        public int prestige;
        public int familyHeirlooms;
        public int imperialHeirlooms;
        public int settlementProjects;
        public int turnsOperated;
        public PrototypeAiStrategicGoal currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
        public string lastDecision = "Founding administration";
        public int foodShortageHours;
        public int settlements = 1;
        public int regions = 1;
        public int ownedTiles = 1;

        public int MilitaryStrength => spearmen + archers + cavalry * 2;
    }

    public struct PrototypeAiTurnResult
    {
        public string factionId;
        public PrototypeAiStrategicGoal goal;
        public string decision;
        public int foodDelta;
        public int militaryDelta;
        public bool territoryClaimed;
        public int claimedX, claimedZ;
        public string overlordId;
        public PrototypeResourceBundle hourlyProduction;
        public PrototypeResourceBundle tribute;
        public int vassalDiscontent;
        public bool tributePaid, strikeRefused, rebelled;
    }

    /// <summary>
    /// Deterministic first-pass AI nation administration.
    /// Economy coefficients and construction costs are prototype tuning values;
    /// canonical combat, food upkeep and ruler thresholds remain external rules.
    /// </summary>
    [Serializable]
    public sealed class PrototypeAiNationSimulation
    {
        [SerializeField] private List<PrototypeAiNationState> nations = new List<PrototypeAiNationState>();
        public IReadOnlyList<PrototypeAiNationState> Nations => nations;

        public void Initialize(PrototypeFactionHierarchy hierarchy)
        {
            nations.Clear();
            if (hierarchy == null) return;
            int aiIndex = 0;
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer) continue;
                nations.Add(new PrototypeAiNationState {
                    factionId = faction.factionId,
                    wood = 70 + (aiIndex * 17 % 31),
                    stone = 50 + (aiIndex * 13 % 27),
                    iron = 30 + (aiIndex * 7 % 19),
                    food = 170 + (aiIndex * 23 % 61),
                    gold = 80 + (aiIndex * 11 % 41),
                    spearmen = 6 + (aiIndex % 4) * 2,
                    archers = 4 + (aiIndex % 3) * 2
                });
                aiIndex++;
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
                int beforeFood = n.food;
                int beforeArmy = n.MilitaryStrength;
                PrototypeResourceBundle production = Produce(n, territoryWorld, diplomacySystem, currentTurn);
                PayUpkeep(n);

                string overlordId = string.Empty;
                PrototypeResourceBundle tribute = null;
                int discontent = -1;
                bool tributePaid = false, strikeRefused = false, rebelled = false;
                string vassalDecision = string.Empty;
                PrototypeFaction faction = hierarchy == null ? null : hierarchy.Find(n.factionId);
                if (faction != null && !string.IsNullOrEmpty(faction.overlordId))
                {
                    overlordId = faction.overlordId;
                    PrototypeFaction overlordFaction = hierarchy.Find(overlordId);
                    if (faction.vassalTerms != null && overlordFaction != null)
                    {
                        int overlordPower = overlordFaction.isPlayer ? Mathf.Max(1, playerMilitaryStrength) :
                            Mathf.Max(1, FindAiStrength(nations, overlordId));
                        faction.vassalTerms.powerRatio = overlordPower / (float)Mathf.Max(1, n.MilitaryStrength);
                        faction.vassalTerms.overlordPrestigeHigher = overlordFaction.prestige > faction.prestige;
                        faction.vassalTerms.isAdjacent = territoryWorld != null &&
                            territoryWorld.AreFactionsAdjacent(overlordId, n.factionId);
                        faction.vassalTerms.sharesEnemy = warSystem != null &&
                            warSystem.SharesActiveEnemy(overlordId, n.factionId);
                        faction.vassalTerms.warPressure = warSystem != null &&
                            warSystem.IsFactionAtWar(n.factionId) ? 25f : 0f;
                    }
                    PrototypeVassalTickResult tick;
                    if (!hierarchy.TickVassalHour(n.factionId, production, out tick))
                        tick = default(PrototypeVassalTickResult);
                    discontent = tick.nextDiscontent;
                    if (tick.rebelsNow || (tick.state == PrototypeVassalState.Disloyal &&
                        DeterministicRoll(n.factionId, currentTurn, worldSeed, 0x19) < tick.independenceCheckChance))
                    {
                        hierarchy.ReleaseVassal(overlordId, n.factionId);
                        rebelled = true;
                        vassalDecision = "Rebelled and declared independence.";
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
                string decision;
                bool territoryClaimed = false;
                int claimedX = -1, claimedZ = -1;
                if (territoryWorld != null && n.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings)
                {
                    PrototypeTerritoryTile tile;
                    if (territoryWorld.TryClaimAdjacent(n.factionId, currentTurn, out tile))
                    {
                        territoryClaimed = true;
                        claimedX = tile.x; claimedZ = tile.z;
                        n.ownedTiles = territoryWorld.CountOwnedTiles(n.factionId);
                        n.settlements = Mathf.Max(1, territoryWorld.CountOwnedSettlements(n.factionId));
                        n.regions = Mathf.Max(1, territoryWorld.CountOwnedRegions(n.factionId));
                        n.familyHeirlooms = territoryWorld.CountOwnedFamilyHeirlooms(n.factionId);
                        n.imperialHeirlooms = territoryWorld.CountOwnedImperialHeirlooms(n.factionId);
                        if (!string.IsNullOrEmpty(tile.settlementId)) n.prestige += 12;
                        decision = string.IsNullOrEmpty(tile.settlementId)
                            ? "Claimed adjacent land and extended the frontier."
                            : "Captured a neutral village and secured its holdings.";
                    }
                    else decision = "No reachable unclaimed frontier; consolidating holdings.";
                }
                else decision = MakeDecision(n);
                if (!string.IsNullOrEmpty(vassalDecision)) decision = vassalDecision + " " + decision;
                n.turnsOperated++;
                n.lastDecision = decision;
                results.Add(new PrototypeAiTurnResult {
                    factionId = n.factionId, goal = n.currentGoal, decision = decision,
                    foodDelta = n.food - beforeFood, militaryDelta = n.MilitaryStrength - beforeArmy,
                    territoryClaimed = territoryClaimed, claimedX = claimedX, claimedZ = claimedZ,
                    overlordId = overlordId, hourlyProduction = production, tribute = tribute,
                    vassalDiscontent = discontent, tributePaid = tributePaid,
                    strikeRefused = strikeRefused, rebelled = rebelled
                });
            }
            return results;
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

        private static PrototypeResourceBundle Produce(PrototypeAiNationState n, PrototypeTerritoryWorld territoryWorld,
            PrototypeDiplomacySystem diplomacySystem, int currentTurn)
        {
            int land = Mathf.Max(1, n.settlements + n.ownedTiles / 6);
            var production = new PrototypeResourceBundle {
                food = land * (8 + n.farms * 6),
                wood = land * (1 + n.lumberyards * 2),
                stone = land * (1 + n.quarries),
                iron = land * (1 + n.mines),
                gold = land * (1 + n.markets)
            };
            if (territoryWorld != null) production.Add(territoryWorld.GetHourlyProduction(n.factionId));
            if (diplomacySystem != null)
                production.gold += diplomacySystem.GetTradeIncomeBonus(n.factionId, currentTurn);
            n.food += production.food; n.wood += production.wood; n.stone += production.stone;
            n.iron += production.iron; n.gold += production.gold;
            return production;
        }

        private static PrototypeResourceBundle RemoveResources(PrototypeAiNationState n, PrototypeResourceBundle requested)
        {
            if (requested == null) return new PrototypeResourceBundle();
            var removed = new PrototypeResourceBundle {
                wood=Mathf.Min(n.wood, requested.wood), stone=Mathf.Min(n.stone, requested.stone),
                iron=Mathf.Min(n.iron, requested.iron), food=Mathf.Min(n.food, requested.food),
                gold=Mathf.Min(n.gold, requested.gold)
            };
            n.wood -= removed.wood; n.stone -= removed.stone; n.iron -= removed.iron;
            n.food -= removed.food; n.gold -= removed.gold;
            return removed;
        }

        public int GetMilitaryStrength(string factionId)
        {
            return FindAiStrength(nations, factionId);
        }

        public bool AddResources(string factionId, PrototypeResourceBundle bundle)
        {
            if (bundle == null) return false;
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || n.factionId != factionId) continue;
                n.wood += Mathf.Max(0, bundle.wood); n.stone += Mathf.Max(0, bundle.stone);
                n.iron += Mathf.Max(0, bundle.iron); n.food += Mathf.Max(0, bundle.food);
                n.gold += Mathf.Max(0, bundle.gold);
                return true;
            }
            return false;
        }

        private static void PayUpkeep(PrototypeAiNationState n)
        {
            int upkeep = n.spearmen + n.archers + (n.cavalry * 2);
            n.food = Mathf.Max(0, n.food - upkeep);
            if (n.food == 0) n.foodShortageHours++;
            else n.foodShortageHours = 0;
        }

        private static void ChooseGoal(PrototypeAiNationState n)
        {
            if (n.food < 90 || n.foodShortageHours > 0)
                n.currentGoal = PrototypeAiStrategicGoal.SecureFood;
            else if (n.settlements < 3)
                n.currentGoal = PrototypeAiStrategicGoal.ExpandHoldings;
            else if (n.prestige < 300)
                n.currentGoal = PrototypeAiStrategicGoal.BuildPrestige;
            else if (n.MilitaryStrength < 90)
                n.currentGoal = PrototypeAiStrategicGoal.StrengthenArmy;
            else if (n.settlements < 8 || n.regions < 2 ||
                n.familyHeirlooms < 5 || n.imperialHeirlooms < 2)
                n.currentGoal = PrototypeAiStrategicGoal.ExpandHoldings;
            else if (n.prestige < 1200)
                n.currentGoal = PrototypeAiStrategicGoal.BuildPrestige;
            else
                n.currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
        }

        private static string MakeDecision(PrototypeAiNationState n)
        {
            switch (n.currentGoal)
            {
                case PrototypeAiStrategicGoal.SecureFood:
                    if (n.wood >= 20 && n.gold >= 15)
                    {
                        n.wood -= 20; n.gold -= 15; n.farms++;
                        return "Built a farm to stabilize food supply.";
                    }
                    return "Farm unavailable; preserving the treasury for food security.";
                case PrototypeAiStrategicGoal.ExpandHoldings:
                    if (n.wood >= 30 && n.stone >= 15 && n.gold >= 20)
                    {
                        n.wood -= 30; n.stone -= 15; n.gold -= 20;
                        n.settlementProjects++; n.prestige += 12;
                        return "Prepared a frontier settlement project.";
                    }
                    return "Accumulating resources for territorial expansion.";
                case PrototypeAiStrategicGoal.BuildPrestige:
                {
                    bool pursuingKing = n.settlements >= 8 && n.regions >= 2 &&
                        n.familyHeirlooms >= 5 && n.imperialHeirlooms >= 2;
                    int prestigeTarget = pursuingKing ? 1200 : 300;
                    if (n.prestige < prestigeTarget && n.wood >= 25 && n.stone >= 25 && n.gold >= 35)
                    {
                        n.wood -= 25; n.stone -= 25; n.gold -= 35;
                        n.markets++; n.prestige += 20;
                        return "Improved the market quarter and ruler prestige.";
                    }
                    return "Accumulating materials for prestige development.";
                }
                case PrototypeAiStrategicGoal.StrengthenArmy:
                    if (n.food >= 100 && n.iron >= 10 && n.gold >= 20)
                    {
                        n.iron -= 10; n.gold -= 20; n.spearmen += 8;
                        return "Recruited an additional spear company.";
                    }
                    return "Maintaining the army while rebuilding reserves.";
                default:
                    if (n.wood >= 30 && n.gold >= 25 && n.lumberyards < 2)
                    {
                        n.wood -= 30; n.gold -= 25; n.lumberyards++;
                        return "Expanded timber production.";
                    }
                    if (n.wood >= 30 && n.gold >= 25)
                    {
                        n.wood -= 30; n.gold -= 25; n.farms++;
                        return "Expanded agricultural production.";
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
                    prestige=n.prestige, familyHeirlooms=n.familyHeirlooms, imperialHeirlooms=n.imperialHeirlooms,
                    turnsOperated=n.turnsOperated, currentGoal=n.currentGoal, lastDecision=n.lastDecision,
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
                    n.spearmen < 0 || n.archers < 0 || n.cavalry < 0 ||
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
                    prestige=n.prestige, familyHeirlooms=n.familyHeirlooms, imperialHeirlooms=n.imperialHeirlooms,
                    turnsOperated=n.turnsOperated, currentGoal=n.currentGoal, lastDecision=n.lastDecision,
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
            int lowFood = 0, totalArmy = 0;
            for (int i = 0; i < nations.Count; i++)
            {
                if (nations[i] == null) continue;
                if (nations[i].food < 90) lowFood++;
                totalArmy += nations[i].MilitaryStrength;
            }
            return "AI NATIONS " + nations.Count + "  |  FOOD ALERT " + lowFood +
                "  |  COMBINED FORCE " + totalArmy;
        }
    }
}
