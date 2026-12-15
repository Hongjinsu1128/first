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
            var lootHierarchy = new PrototypeFactionHierarchy();
            lootHierarchy.CreateStartingFactions(45);
            var lootSimulation = new PrototypeAiNationSimulation();
            lootSimulation.Initialize(lootHierarchy);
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
            Check(ai.Nations.Count == 49, "Every AI sovereign receives an administration state");
            Check(ai.Nations[0].factionId == "AI_001", "AI states preserve canonical faction identity");
            Check(hierarchy.Find("PLAYER") != null && hierarchy.Find("PLAYER").isPlayer,
                "Player is excluded from autonomous AI decisions");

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
            territory.turn = 1;
            var first = ai.AdvanceHour(territory);
            int claimed = 0;
            for (int i = 0; i < first.Count; i++) if (first[i].territoryClaimed) claimed++;
            Check(first.Count == 49, "Every AI nation advances once per campaign hour");
            Check(claimed == 49 && territory.CountOwnedTiles("AI_001") == 5,
                "AI expansion claims one adjacent tile for each eligible sovereign's developed starting core");
            Check(ai.Nations[0].wood == startingWood + first[0].hourlyProduction.wood - 10 &&
                ai.Nations[0].gold == startingGold + first[0].hourlyProduction.gold - 5,
                "Autonomous frontier expansion deducts its wood and gold cost after production");
            Check(ai.Nations[0].nextExpansionTurn >= 5,
                "Autonomous expansion receives a deterministic multi-hour cooldown instead of claiming every hour");
            Check(ai.Nations[0].turnsOperated == 1 && ai.Nations[0].food < startingFood,
                "AI economy produces and pays food upkeep deterministically");

            ai.Nations[0].food = 10;
            ai.Nations[0].wood = 40;
            ai.Nations[0].gold = 40;
            ai.AdvanceHour();
            Check(ai.Nations[0].currentGoal == PrototypeAiStrategicGoal.SecureFood &&
                ai.Nations[0].farms > 0,
                "AI responds to a food crisis with farm construction");
            Check(ai.Nations[0].lastDecision != "Founding administration",
                "AI records an executed strategic decision");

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

            var economyAi = new PrototypeAiNationSimulation();
            economyAi.Initialize(hierarchy);
            var economyNation = economyAi.Nations[0];
            economyNation.settlements = 8; economyNation.regions = 2; economyNation.prestige = 1200;
            economyNation.familyHeirlooms = 5; economyNation.imperialHeirlooms = 2;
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
            recruitNation.settlements = 3; recruitNation.prestige = 300;
            recruitNation.familyHeirlooms = 2;
            recruitNation.food = 500; recruitNation.iron = 100; recruitNation.gold = 500;
            recruitAi.AdvanceHour();
            Check(recruitNation.archers >= 6,
                "AI army composition recruits ranged support instead of only spearmen");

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

            copy[0].factionId = "PLAYER";
            var rejected = new PrototypeAiNationSimulation();
            Check(!rejected.Restore(copy, hierarchy), "AI save rejects player identity injection");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA AI NATION CHECK FAILED: " + label);
            else Debug.Log("ELDORIA AI NATION CHECK PASSED: " + label);
        }
    }
}
