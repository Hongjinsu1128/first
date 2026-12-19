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
            bool spearmenTermsAvailable =
                PrototypeRecruitmentRules.TryGetTerms("spearmen", out spearmenCost, out spearmenAmount);
            bool archersTermsAvailable =
                PrototypeRecruitmentRules.TryGetTerms("archers", out archersCost, out archersAmount);
            bool cavalryTermsAvailable =
                PrototypeRecruitmentRules.TryGetTerms("cavalry", out cavalryCost, out cavalryAmount);
            bool ramTermsAvailable =
                PrototypeRecruitmentRules.TryGetTerms("ram", out ramCost, out ramAmount);
            bool catapultTermsAvailable =
                PrototypeRecruitmentRules.TryGetTerms("catapult", out catapultCost, out catapultAmount);
            bool termsAvailable = spearmenTermsAvailable && archersTermsAvailable &&
                cavalryTermsAvailable && ramTermsAvailable && catapultTermsAvailable;
            // Fund the fixture from the configured terms so balance tuning does not
            // make a later unit's positive test fail merely because the test purse is stale.
            treasury.wood = 1 + spearmenCost.wood + archersCost.wood +
                cavalryCost.wood + ramCost.wood + catapultCost.wood;
            treasury.iron = 1 + spearmenCost.iron + archersCost.iron +
                cavalryCost.iron + ramCost.iron + catapultCost.iron;
            treasury.food = 1 + spearmenCost.food + archersCost.food +
                cavalryCost.food + ramCost.food + catapultCost.food;
            treasury.gold = 1 + spearmenCost.gold + archersCost.gold +
                cavalryCost.gold + ramCost.gold + catapultCost.gold;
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
            woodBefore = treasury.wood; ironBefore = treasury.iron;
            foodBefore = treasury.food; goldBefore = treasury.gold;
            bool archersRecruited = PrototypeRecruitmentRules.TryRecruit(
                treasury, force, "archers", out reason);
            Check(archersTermsAvailable && archersRecruited && force.archer == archersAmount &&
                treasury.wood == woodBefore - archersCost.wood &&
                treasury.iron == ironBefore - archersCost.iron &&
                treasury.food == foodBefore - archersCost.food &&
                treasury.gold == goldBefore - archersCost.gold,
                "Archer recruitment applies configured costs and batch size exactly");
            woodBefore = treasury.wood; ironBefore = treasury.iron;
            foodBefore = treasury.food; goldBefore = treasury.gold;
            bool cavalryRecruited = PrototypeRecruitmentRules.TryRecruit(
                treasury, force, "cavalry", out reason);
            Check(cavalryTermsAvailable && cavalryRecruited && force.cavalry == cavalryAmount &&
                treasury.wood == woodBefore - cavalryCost.wood &&
                treasury.iron == ironBefore - cavalryCost.iron &&
                treasury.food == foodBefore - cavalryCost.food &&
                treasury.gold == goldBefore - cavalryCost.gold,
                "Cavalry recruitment applies configured costs and batch size exactly");
            woodBefore = treasury.wood; ironBefore = treasury.iron;
            foodBefore = treasury.food; goldBefore = treasury.gold;
            bool ramRecruited = PrototypeRecruitmentRules.TryRecruit(
                treasury, force, "ram", out reason);
            Check(ramTermsAvailable && ramRecruited && force.ram == ramAmount &&
                treasury.wood == woodBefore - ramCost.wood &&
                treasury.iron == ironBefore - ramCost.iron &&
                treasury.food == foodBefore - ramCost.food &&
                treasury.gold == goldBefore - ramCost.gold,
                "Ram recruitment applies configured costs and batch size exactly");
            woodBefore = treasury.wood; ironBefore = treasury.iron;
            foodBefore = treasury.food; goldBefore = treasury.gold;
            bool catapultRecruited = PrototypeRecruitmentRules.TryRecruit(
                treasury, force, "catapult", out reason);
            Check(catapultTermsAvailable && catapultRecruited && force.catapult == catapultAmount &&
                treasury.wood == woodBefore - catapultCost.wood &&
                treasury.iron == ironBefore - catapultCost.iron &&
                treasury.food == foodBefore - catapultCost.food &&
                treasury.gold == goldBefore - catapultCost.gold,
                "Catapult recruitment applies configured costs and batch size exactly");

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
            bool anyPositiveRecruitmentCost = requiredSpearmenCost.wood > 0 ||
                requiredSpearmenCost.iron > 0 || requiredSpearmenCost.food > 0 ||
                requiredSpearmenCost.gold > 0;
            bool woodShortRejected = requiredSpearmenCost.wood <= 0 ||
                RejectsWithoutMutation(woodShort);
            bool ironShortRejected = requiredSpearmenCost.iron <= 0 ||
                RejectsWithoutMutation(ironShort);
            bool foodShortRejected = requiredSpearmenCost.food <= 0 ||
                RejectsWithoutMutation(foodShort);
            bool goldShortRejected = requiredSpearmenCost.gold <= 0 ||
                RejectsWithoutMutation(goldShort);
            Check(anyPositiveRecruitmentCost && woodShortRejected && ironShortRejected &&
                foodShortRejected && goldShortRejected,
                "Each positive configured recruitment cost independently rejects an underfunded order without partial charge");
        }

        private static bool RejectsWithoutMutation(PrototypeResourceBundle treasury)
        {
            int wood = treasury.wood, iron = treasury.iron, food = treasury.food, gold = treasury.gold;
            var force = new PrototypeForce { spearman=2, archer=3, cavalry=4, ram=1, catapult=1 };
            int spearmen = force.spearman, archers = force.archer, cavalry = force.cavalry;
            int rams = force.ram, catapults = force.catapult;
            string reason;
            bool rejected = !PrototypeRecruitmentRules.TryRecruit(treasury, force, "spearmen", out reason);
            return rejected && treasury.wood == wood && treasury.iron == iron &&
                treasury.food == food && treasury.gold == gold &&
                force.spearman == spearmen && force.archer == archers &&
                force.cavalry == cavalry && force.ram == rams && force.catapult == catapults;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA RECRUITMENT CHECK FAILED: " + label);
            else Debug.Log("ELDORIA RECRUITMENT CHECK PASSED: " + label);
        }
    }
}
