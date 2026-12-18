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
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "spearmen", out reason) &&
                force.spearman == 5 && treasury.wood == 190 && treasury.iron == 95 &&
                treasury.food == 470 && treasury.gold == 185,
                "Spearmen recruitment spends the correct resources and adds five troops");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "archers", out reason) &&
                force.archer == 5, "Archer recruitment adds a ranged company");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "cavalry", out reason) &&
                force.cavalry == 2, "Cavalry recruitment adds two mounted troops");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "ram", out reason) &&
                force.ram == 1, "Ram recruitment adds a siege engine");
            Check(PrototypeRecruitmentRules.TryRecruit(treasury, force, "catapult", out reason) &&
                force.catapult == 1, "Catapult recruitment adds a ranged siege engine");

            var poorTreasury = new PrototypeResourceBundle { wood=1, iron=0, food=0, gold=0 };
            var unchangedForce = new PrototypeForce { spearman=7 };
            Check(!PrototypeRecruitmentRules.TryRecruit(poorTreasury, unchangedForce, "spearmen", out reason) &&
                poorTreasury.wood == 1 && unchangedForce.spearman == 7,
                "Insufficient resources never partially charge or add units");
            Check(!PrototypeRecruitmentRules.TryRecruit(treasury, force, "unknown", out reason) &&
                treasury.wood == 95 && treasury.iron == 52 && treasury.food == 320 &&
                treasury.gold == 75 && force.spearman == 5 && force.archer == 5 &&
                force.cavalry == 2 && force.ram == 1 && force.catapult == 1,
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

            var woodShort = new PrototypeResourceBundle { wood=9, iron=100, food=500, gold=200 };
            var ironShort = new PrototypeResourceBundle { wood=200, iron=4, food=500, gold=200 };
            var foodShort = new PrototypeResourceBundle { wood=200, iron=100, food=29, gold=200 };
            var goldShort = new PrototypeResourceBundle { wood=200, iron=100, food=500, gold=14 };
            Check(!PrototypeRecruitmentRules.TryRecruit(woodShort, new PrototypeForce(), "spearmen", out reason) &&
                !PrototypeRecruitmentRules.TryRecruit(ironShort, new PrototypeForce(), "spearmen", out reason) &&
                !PrototypeRecruitmentRules.TryRecruit(foodShort, new PrototypeForce(), "spearmen", out reason) &&
                !PrototypeRecruitmentRules.TryRecruit(goldShort, new PrototypeForce(), "spearmen", out reason) &&
                woodShort.wood == 9 && ironShort.iron == 4 && foodShort.food == 29 && goldShort.gold == 14,
                "Each missing recruitment resource rejects the order without a partial charge");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA RECRUITMENT CHECK FAILED: " + label);
            else Debug.Log("ELDORIA RECRUITMENT CHECK PASSED: " + label);
        }
    }
}
