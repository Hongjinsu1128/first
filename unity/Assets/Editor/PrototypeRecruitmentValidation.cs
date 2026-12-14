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
            Check(!PrototypeRecruitmentRules.TryRecruit(treasury, force, "unknown", out reason),
                "Unknown unit identifiers are rejected");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA RECRUITMENT CHECK FAILED: " + label);
            else Debug.Log("ELDORIA RECRUITMENT CHECK PASSED: " + label);
        }
    }
}
