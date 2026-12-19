#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using Eldoria;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    /// <summary>
    /// Guards the Travian-style military ownership contract. A failing check here
    /// is an intentional migration blocker, not a reason to weaken the invariant.
    /// </summary>
    public static class PrototypeCampaignArchitectureValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Architecture Checks")]
        public static void Run()
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(2);

            var factionIds = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++)
                if (hierarchy.Factions[i] != null)
                    factionIds.Add(hierarchy.Factions[i].factionId);

            const int width = 32;
            const int height = 32;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            bool generated = territory.Generate(width, height, 99173,
                factionIds, land, terrain);
            Check(generated, "Architecture fixture generates a valid capital-only world");
            if (!generated) return;

            var ai = new PrototypeAiNationSimulation();
            ai.Initialize(hierarchy);
            bool everyAiHasOnlySettlementGarrisonForce = ai.Nations.Count > 0;
            for (int i = 0; i < ai.Nations.Count; i++)
            {
                PrototypeAiNationState nation = ai.Nations[i];
                if (nation == null) { everyAiHasOnlySettlementGarrisonForce = false; continue; }

                PrototypeTerritoryTile capital = FindCapital(territory, nation.factionId);
                PrototypeForce garrison = capital == null ? null :
                    territory.GetSettlementGarrisonForceSnapshot(
                        nation.factionId, capital.x, capital.z);
                bool noSeparateStrategicForce =
                    nation.spearmen == 0 && nation.archers == 0 &&
                    nation.cavalry == 0 && nation.rams == 0 &&
                    nation.catapults == 0;
                bool canonicalCapitalForce = garrison != null &&
                    garrison.spearman == balance.capitalStartingSpearmen &&
                    garrison.archer == balance.capitalStartingArchers &&
                    garrison.cavalry == 0 && garrison.ram == 0 &&
                    garrison.catapult == 0;
                if (!noSeparateStrategicForce || !canonicalCapitalForce)
                    everyAiHasOnlySettlementGarrisonForce = false;
            }

            Check(everyAiHasOnlySettlementGarrisonForce,
                "AI starting troops exist only in capital settlement garrisons; the AI nation ledger owns no duplicate field army");

            PrototypeAiNationState upkeepProbe = ai.Nations.Count > 0 ? ai.Nations[0] : null;
            MethodInfo payUpkeep = typeof(PrototypeAiNationSimulation).GetMethod(
                "PayUpkeep", BindingFlags.NonPublic | BindingFlags.Static);
            if (upkeepProbe != null && payUpkeep != null)
            {
                PrototypeResourceBundle legacyStock = new PrototypeResourceBundle {
                    wood=upkeepProbe.wood, stone=upkeepProbe.stone, iron=upkeepProbe.iron,
                    food=upkeepProbe.food, gold=upkeepProbe.gold
                };
                territory.InitializeSettlementInventories(upkeepProbe.factionId, legacyStock);
                PrototypeTerritoryTile upkeepCapital = FindCapital(territory, upkeepProbe.factionId);
                int capitalFoodBefore = upkeepCapital == null ? 0 : upkeepCapital.resourceFood;
                int expectedFieldArmyUpkeep = 0;
                payUpkeep.Invoke(null, new object[] { upkeepProbe, territory });
                int capitalFoodAfter = upkeepCapital == null ? 0 : upkeepCapital.resourceFood;
                Check(upkeepCapital != null && capitalFoodBefore == capitalFoodAfter &&
                    upkeepProbe.spearmen == 0 && upkeepProbe.archers == 0 &&
                    upkeepProbe.cavalry == 0 && upkeepProbe.rams == 0 &&
                    upkeepProbe.catapults == 0 &&
                    upkeepProbe.food == territory.GetFactionLocalResourceTotal(upkeepProbe.factionId).food,
                    "AI garrison upkeep is owned by village economy; PayUpkeep charges only separately recruited field forces");
            }
            else
            {
                Check(false, "AI upkeep path is available for the single-source garrison accounting check");
            }

            // The march model is deliberately tested separately from the campaign
            // loop. Keep this explicit until the campaign-hour integration is complete.
            var marchSystem = new PrototypeVillageMarchSystem();
            Check(marchSystem.Orders != null && marchSystem.Orders.Count == 0,
                "Village march orders have an independent, clean campaign-scoped ledger");
        }

        private static PrototypeTerritoryTile FindCapital(
            PrototypeTerritoryWorld world, string factionId)
        {
            if (world == null || world.tiles == null) return null;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile != null && tile.isCapital && tile.ownerFactionId == factionId)
                    return tile;
            }
            return null;
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA ARCHITECTURE CHECK: PASS — " + label);
            else Debug.LogError("ELDORIA ARCHITECTURE CHECK FAILED: " + label);
        }
    }
}
#endif
