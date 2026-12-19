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
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            var kingProfile = new PrototypeRulerProfile {
                settlements = PrototypeVassalRules.KingSettlementsRequired,
                regionsControlled = PrototypeVassalRules.KingRegionsRequired,
                prestige = PrototypeVassalRules.KingPrestigeRequired,
                familyHeirlooms = PrototypeVassalRules.KingFamilyHeirloomsRequired,
                imperialHeirlooms = PrototypeVassalRules.KingImperialHeirloomsRequired
            };
            Check(PrototypeVassalRules.GetRulerRank(kingProfile) == PrototypeRulerRank.King,
                "King threshold uses the canonical rank requirements"); checks++;
            bool everyKingRequirementEnforced = true;
            kingProfile.settlements--;
            everyKingRequirementEnforced &= PrototypeVassalRules.GetRulerRank(kingProfile) != PrototypeRulerRank.King;
            kingProfile.settlements++;
            kingProfile.regionsControlled--;
            everyKingRequirementEnforced &= PrototypeVassalRules.GetRulerRank(kingProfile) != PrototypeRulerRank.King;
            kingProfile.regionsControlled++;
            kingProfile.prestige--;
            everyKingRequirementEnforced &= PrototypeVassalRules.GetRulerRank(kingProfile) != PrototypeRulerRank.King;
            kingProfile.prestige++;
            kingProfile.familyHeirlooms--;
            everyKingRequirementEnforced &= PrototypeVassalRules.GetRulerRank(kingProfile) != PrototypeRulerRank.King;
            kingProfile.familyHeirlooms++;
            kingProfile.imperialHeirlooms--;
            everyKingRequirementEnforced &= PrototypeVassalRules.GetRulerRank(kingProfile) != PrototypeRulerRank.King;
            Check(everyKingRequirementEnforced,
                "Each individual King requirement is necessary for royal rank"); checks++;

            Check(PrototypeVassalRules.GetRulerRank(new PrototypeRulerProfile {
                settlements = balance.grandLordSettlementsRequired,
                prestige = balance.grandLordPrestigeRequired,
                familyHeirlooms = balance.grandLordFamilyHeirloomsRequired
            }) == PrototypeRulerRank.GrandLord, "Grand lord threshold"); checks++;

            Check(PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.Lord) == 0 &&
                PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.GrandLord) == balance.grandLordMaxVassals &&
                PrototypeVassalRules.GetMaxVassals(PrototypeRulerRank.King) == balance.kingMaxVassals,
                "Vassal caps"); checks++;

            var candidate = new PrototypeVassalRecord {
                powerRatio = 2f, warPressure = 5f, isAdjacent = true, sharesEnemy = true
            };
            Check(PrototypeVassalRules.CalculateAcceptanceScore(PrototypeRulerRank.GrandLord, candidate) ==
                Mathf.Min(balance.vassalPowerScoreCap,
                    candidate.powerRatio * balance.vassalPowerScorePerRatio) +
                balance.grandLordVassalAcceptanceRankBonus + candidate.warPressure +
                balance.vassalAdjacentBonus + balance.vassalSharedEnemyBonus,
                "Acceptance score exact 100"); checks++;

            var production = new PrototypeResourceBundle { wood = 100, stone = 50, iron = 20, food = 200, gold = 40 };
            var generous = new PrototypeVassalRecord {
                policy = PrototypeTributePolicy.Generous, discontent = 10, powerRatio = 2f
            };
            var tick = PrototypeVassalRules.TickHour(generous, production);
            Check(tick.nextDiscontent == 10 + balance.generousDiscontentDelta &&
                tick.state == PrototypeVassalRules.GetVassalState(10 + balance.generousDiscontentDelta),
                "Generous discontent tick"); checks++;
            Check(tick.tribute != null && tick.tribute.wood == 100 * balance.generousTributePercent / 100 &&
                tick.tribute.stone == 50 * balance.generousTributePercent / 100 &&
                tick.tribute.iron == 20 * balance.generousTributePercent / 100 &&
                tick.tribute.food == 200 * balance.generousTributePercent / 100 &&
                tick.tribute.gold == 40 * balance.generousTributePercent / 100,
                "Generous tribute floors each resource (actual " +
                (tick.tribute == null ? "null" : tick.tribute.wood + "/" + tick.tribute.stone + "/" +
                tick.tribute.iron + "/" + tick.tribute.food + "/" + tick.tribute.gold) + ")"); checks++;

            var restless = new PrototypeVassalRecord {
                policy = PrototypeTributePolicy.Standard, discontent = balance.vassalRestlessDiscontent, powerRatio = 2f
            };
            var restlessTick = PrototypeVassalRules.TickHour(restless, production);
            Check(restlessTick.state == PrototypeVassalState.Restless &&
                restlessTick.tribute != null && restlessTick.tribute.wood == 100 * balance.standardTributePercent *
                    balance.restlessTributeMultiplierPercent / 10000 &&
                Mathf.Approximately(restlessTick.strikeRefusalChance, balance.restlessStrikeRefusalChance),
                "Restless tribute multiplier and refusal chance (state " + restlessTick.state +
                ", wood " + (restlessTick.tribute == null ? -1 : restlessTick.tribute.wood) +
                ", refusal " + restlessTick.strikeRefusalChance + ")"); checks++;

            var weak = new PrototypeVassalRecord {
                policy = PrototypeTributePolicy.Standard, discontent = 0, powerRatio = 1f
            };
            Check(PrototypeVassalRules.TickHour(weak, production).nextDiscontent ==
                balance.weakOverlordDiscontentIncrease,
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
