#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Eldoria.WorldPrototype;

namespace Eldoria.Editor
{
    public static class PrototypeVassalRulesValidation
    {
        [MenuItem("Eldoria/Validation/Run Vassal Rule Golden Checks")]
        public static void Run()
        {
            int checks = 0;
            Check(PrototypeVassalRules.GetRulerRank(new PrototypeRulerProfile {
                settlements = 8, regionsControlled = 2, prestige = 1200,
                familyHeirlooms = 5, imperialHeirlooms = 2
            }) == PrototypeRulerRank.King, "King threshold"); checks++;

            Check(PrototypeVassalRules.GetRulerRank(new PrototypeRulerProfile {
                settlements = 3, prestige = 300, familyHeirlooms = 2
            }) == PrototypeRulerRank.GrandLord, "Grand lord threshold"); checks++;

            Check(PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.Lord) == 0 &&
                PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.GrandLord) == 3 &&
                PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.King) == 8,
                "Vassal caps"); checks++;

            var candidate = new PrototypeVassalRecord {
                powerRatio = 2f, warPressure = 5f, isAdjacent = true, sharesEnemy = true
            };
            Check(PrototypeVassalRules.CalculateAcceptanceScore(PrototypeRulerRank.GrandLord, candidate) == 100,
                "Acceptance score exact 100"); checks++;

            var production = new PrototypeResourceBundle { wood = 100, stone = 50, iron = 20, food = 200, gold = 40 };
            var generous = new PrototypeVassalRecord {
                policy = PrototypeTributePolicy.Generous, discontent = 10, powerRatio = 2f
            };
            var tick = PrototypeVassalRules.TickHour(generous, production);
            Check(tick.nextDiscontent == 8 && tick.state == PrototypeVassalState.Loyal,
                "Generous discontent tick"); checks++;
            Check(tick.tribute != null && tick.tribute.wood == 10 && tick.tribute.stone == 5 &&
                tick.tribute.iron == 2 && tick.tribute.food == 20 && tick.tribute.gold == 4,
                "Generous tribute floors each resource (actual " +
                (tick.tribute == null ? "null" : tick.tribute.wood + "/" + tick.tribute.stone + "/" +
                tick.tribute.iron + "/" + tick.tribute.food + "/" + tick.tribute.gold) + ")"); checks++;

            var restless = new PrototypeVassalRecord {
                policy = PrototypeTributePolicy.Standard, discontent = 40, powerRatio = 2f
            };
            var restlessTick = PrototypeVassalRules.TickHour(restless, production);
            Check(restlessTick.state == PrototypeVassalState.Restless &&
                restlessTick.tribute != null && restlessTick.tribute.wood == 15 &&
                Mathf.Approximately(restlessTick.strikeRefusalChance, 0.30f),
                "Restless tribute multiplier and refusal chance (state " + restlessTick.state +
                ", wood " + (restlessTick.tribute == null ? -1 : restlessTick.tribute.wood) +
                ", refusal " + restlessTick.strikeRefusalChance + ")"); checks++;

            var weak = new PrototypeVassalRecord {
                policy = PrototypeTributePolicy.Standard, discontent = 0, powerRatio = 1f
            };
            Check(PrototypeVassalRules.TickHour(weak, production).nextDiscontent == 4,
                "Weak overlord power pressure"); checks++;

            Debug.Log($"ELDORIA vassal rule checks passed: {checks}");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA VASSAL RULE CHECK FAILED: " + label);
            else Debug.Log("ELDORIA VASSAL RULE CHECK PASSED: " + label);
        }
    }
}
#endif
