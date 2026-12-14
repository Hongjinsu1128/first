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
            return AdvanceHour(null);
        }

        public List<PrototypeAiTurnResult> AdvanceHour(PrototypeTerritoryWorld territoryWorld)
        {
            var results = new List<PrototypeAiTurnResult>(nations.Count);
            for (int i = 0; i < nations.Count; i++)
            {
                PrototypeAiNationState n = nations[i];
                if (n == null || string.IsNullOrEmpty(n.factionId)) continue;
                int beforeFood = n.food;
                int beforeArmy = n.MilitaryStrength;
                Produce(n);
                PayUpkeep(n);
                ChooseGoal(n);
                string decision;
                bool territoryClaimed = false;
                int claimedX = -1, claimedZ = -1;
                if (territoryWorld != null && n.currentGoal == PrototypeAiStrategicGoal.ExpandHoldings)
                {
                    PrototypeTerritoryTile tile;
                    if (territoryWorld.TryClaimAdjacent(n.factionId, territoryWorld.turn, out tile))
                    {
                        territoryClaimed = true;
                        claimedX = tile.x; claimedZ = tile.z;
                        n.ownedTiles = territoryWorld.CountOwnedTiles(n.factionId);
                        n.settlements = Mathf.Max(1, territoryWorld.CountOwnedSettlements(n.factionId));
                        n.regions = Mathf.Max(1, territoryWorld.CountOwnedRegions(n.factionId));
                        n.familyHeirlooms = territoryWorld.CountOwnedFamilyHeirlooms(n.factionId);
                        if (!string.IsNullOrEmpty(tile.settlementId)) n.prestige += 12;
                        decision = string.IsNullOrEmpty(tile.settlementId)
                            ? "Claimed adjacent land and extended the frontier."
                            : "Captured a neutral village and secured its holdings.";
                    }
                    else decision = "No reachable unclaimed frontier; consolidating holdings.";
                }
                else decision = MakeDecision(n);
                n.turnsOperated++;
                n.lastDecision = decision;
                results.Add(new PrototypeAiTurnResult {
                    factionId = n.factionId, goal = n.currentGoal, decision = decision,
                    foodDelta = n.food - beforeFood, militaryDelta = n.MilitaryStrength - beforeArmy,
                    territoryClaimed = territoryClaimed, claimedX = claimedX, claimedZ = claimedZ
                });
            }
            return results;
        }

        private static void Produce(PrototypeAiNationState n)
        {
            int land = Mathf.Max(1, n.settlements);
            n.food += land * (8 + n.farms * 6);
            n.wood += land * (1 + n.lumberyards * 2);
            n.stone += land * (1 + n.quarries);
            n.iron += land * (1 + n.mines);
            n.gold += land * (1 + n.markets);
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
            else if (n.settlementProjects < 2)
                n.currentGoal = PrototypeAiStrategicGoal.ExpandHoldings;
            else if (n.prestige < 300)
                n.currentGoal = PrototypeAiStrategicGoal.BuildPrestige;
            else if (n.MilitaryStrength < 90)
                n.currentGoal = PrototypeAiStrategicGoal.StrengthenArmy;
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
                    if (n.wood >= 25 && n.stone >= 25 && n.gold >= 35)
                    {
                        n.wood -= 25; n.stone -= 25; n.gold -= 35;
                        n.markets++; n.prestige += 20;
                        return "Improved the market quarter and ruler prestige.";
                    }
                    return "Accumulating materials for prestige development.";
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
                    prestige=n.prestige, familyHeirlooms=n.familyHeirlooms,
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
                    n.prestige < 0 || n.familyHeirlooms < 0 || n.settlementProjects < 0 || n.turnsOperated < 0 ||
                    n.foodShortageHours < 0 || n.settlements < 1 || n.regions < 1 ||
                    n.ownedTiles < n.settlements ||
                    !Enum.IsDefined(typeof(PrototypeAiStrategicGoal), n.currentGoal))
                    return false;
                restored.Add(new PrototypeAiNationState {
                    factionId=n.factionId, wood=n.wood, stone=n.stone, iron=n.iron, food=n.food, gold=n.gold,
                    farms=n.farms, lumberyards=n.lumberyards, quarries=n.quarries, mines=n.mines, markets=n.markets,
                    settlementProjects=n.settlementProjects, spearmen=n.spearmen, archers=n.archers, cavalry=n.cavalry,
                    prestige=n.prestige, familyHeirlooms=n.familyHeirlooms,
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
