using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeRecruitmentValidation
    {
        [MenuItem("Eldoria/Validation/Run Recruitment Rule Checks")]
        public static void Run()
        {
            var treasury = new PrototypeResourceBundle {
                wood=200, iron=100, food=500, gold=200, stone=80
            };
            var force = new PrototypeForce();
            string reason;
            PrototypeResourceBundle spearmenCost, archersCost, cavalryCost, ramCost, catapultCost;
            int spearmenAmount, archersAmount, cavalryAmount, ramAmount, catapultAmount;
            bool termsAvailable =
                PrototypeRecruitmentRules.TryGetTerms("spearmen", out spearmenCost, out spearmenAmount) &&
                PrototypeRecruitmentRules.TryGetTerms("archers", out archersCost, out archersAmount) &&
                PrototypeRecruitmentRules.TryGetTerms("cavalry", out cavalryCost, out cavalryAmount) &&
                PrototypeRecruitmentRules.TryGetTerms("ram", out ramCost, out ramAmount) &&
                PrototypeRecruitmentRules.TryGetTerms("catapult", out catapultCost, out catapultAmount);
            int woodBefore = treasury.wood, ironBefore = treasury.iron;
            int foodBefore = treasury.food, goldBefore = treasury.gold;
            bool spearmenRecruited = PrototypeRecruitmentRules.TryRecruit(
                treasury, force, "spearmen", out reason);
            Check(termsAvailable && spearmenRecruited && force.spearman == spearmenAmount &&
                treasury.wood == woodBefore - spearmenCost.wood &&
                treasury.iron == ironBefore - spearmenCost.iron &&
                treasury.food == foodBefore - spearmenCost.food &&
                treasury.gold == goldBefore - spearmenCost.gold,
                "Spearmen recruitment applies the configured canonical costs and batch size exactly");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "archers", out reason) &&
                force.archer == archersAmount, "Archer recruitment adds the configured ranged company");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "cavalry", out reason) &&
                force.cavalry == cavalryAmount, "Cavalry recruitment adds the configured mounted company");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "ram", out reason) &&
                force.ram == ramAmount, "Ram recruitment adds the configured siege engine");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "catapult", out reason) &&
                force.catapult == catapultAmount, "Catapult recruitment adds the configured ranged siege engine");

            var poorTreasury = new PrototypeResourceBundle { wood=1, iron=0, food=0, gold=0 };
            var unchangedForce = new PrototypeForce { spearman=7 };
            Check(!PrototypeRecruitmentRules.TryRecruit(poorTreasury, unchangedForce, "spearmen", out reason) &&
                poorTreasury.wood == 1 && poorTreasury.iron == 0 &&
                poorTreasury.food == 0 && poorTreasury.gold == 0 &&
                unchangedForce.spearman == 7,
                "Insufficient resources never partially charge or add units");
            int savedWood = treasury.wood, savedIron = treasury.iron;
            int savedFood = treasury.food, savedGold = treasury.gold;
            int savedSpearmen = force.spearman, savedArchers = force.archer;
            int savedCavalry = force.cavalry, savedRams = force.ram, savedCatapults = force.catapult;
            Check(!PrototypeRecruitmentRules.TryRecruit(treasury, force, "unknown", out reason) &&
                treasury.wood == savedWood && treasury.iron == savedIron &&
                treasury.food == savedFood && treasury.gold == savedGold &&
                force.spearman == savedSpearmen && force.archer == savedArchers &&
                force.cavalry == savedCavalry && force.ram == savedRams &&
                force.catapult == savedCatapults,
                "Unknown unit identifiers leave the treasury and army unchanged");

            GameObject recoveryObject = new GameObject("RecruitmentRecoveryValidation");
            PrototypeArmyController recoveryArmy = recoveryObject.AddComponent<PrototypeArmyController>();
            Vector3 rallyPosition = new Vector3(24f, 3f, 36f);
            recoveryArmy.ApplyCampaignBattleLoss(1f, "Validation: field army annihilated.");
            bool armyWasDefeated = recoveryArmy.IsDefeated &&
                recoveryArmy.GetForceSnapshot().Total == 0;
            recoveryArmy.AddPlayerUnits(5, 0, 0, 0, 0);
            recoveryArmy.SetCampaignPosition(rallyPosition);
            Check(armyWasDefeated && !recoveryArmy.IsDefeated &&
                recoveryArmy.GetForceSnapshot().spearman == 5 &&
                recoveryArmy.GetForceSnapshot().Total == 5 &&
                Vector3.Distance(recoveryArmy.transform.position, rallyPosition) < 0.001f,
                "A genuinely defeated zero-strength field army can be reconstituted with recruits and rallied at a friendly settlement");
            Object.DestroyImmediate(recoveryObject);

            PrototypeResourceBundle requiredSpearmenCost;
            int ignoredSpearmenAmount;
            PrototypeRecruitmentRules.TryGetTerms("spearmen", out requiredSpearmenCost, out ignoredSpearmenAmount);
            var woodShort = new PrototypeResourceBundle {
                wood=System.Math.Max(0, requiredSpearmenCost.wood - 1),
                iron=requiredSpearmenCost.iron, food=requiredSpearmenCost.food,
                gold=requiredSpearmenCost.gold
            };
            var ironShort = new PrototypeResourceBundle {
                wood=requiredSpearmenCost.wood,
                iron=System.Math.Max(0, requiredSpearmenCost.iron - 1),
                food=requiredSpearmenCost.food, gold=requiredSpearmenCost.gold
            };
            var foodShort = new PrototypeResourceBundle {
                wood=requiredSpearmenCost.wood, iron=requiredSpearmenCost.iron,
                food=System.Math.Max(0, requiredSpearmenCost.food - 1), gold=requiredSpearmenCost.gold
            };
            var goldShort = new PrototypeResourceBundle {
                wood=requiredSpearmenCost.wood, iron=requiredSpearmenCost.iron,
                food=requiredSpearmenCost.food, gold=System.Math.Max(0, requiredSpearmenCost.gold - 1)
            };
            Check(!PrototypeRecruitmentRules.TryRecruit(woodShort, new PrototypeForce(), "spearmen", out reason) &&
                !PrototypeRecruitmentRules.TryRecruit(ironShort, new PrototypeForce(), "spearmen", out reason) &&
                !PrototypeRecruitmentRules.TryRecruit(foodShort, new PrototypeForce(), "spearmen", out reason) &&
                !PrototypeRecruitmentRules.TryRecruit(goldShort, new PrototypeForce(), "spearmen", out reason) &&
                woodShort.wood == System.Math.Max(0, requiredSpearmenCost.wood - 1) &&
                ironShort.iron == System.Math.Max(0, requiredSpearmenCost.iron - 1) &&
                foodShort.food == System.Math.Max(0, requiredSpearmenCost.food - 1) &&
                goldShort.gold == System.Math.Max(0, requiredSpearmenCost.gold - 1),
                "Each configured recruitment resource independently rejects an underfunded order without partial charge");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA RECRUITMENT CHECK FAILED: " + label);
            else Debug.Log("ELDORIA RECRUITMENT CHECK PASSED: " + label);
        }
    }
}
