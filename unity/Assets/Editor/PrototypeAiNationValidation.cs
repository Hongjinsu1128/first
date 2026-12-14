using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeAiNationValidation
    {
        [MenuItem("Eldoria/Validation/Run AI Nation Administration Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(50);
            var ai = new PrototypeAiNationSimulation();
            ai.Initialize(hierarchy);
            Check(ai.Nations.Count == 49, "Every AI sovereign receives an administration state");
            Check(ai.Nations[0].factionId == "AI_001", "AI states preserve canonical faction identity");
            Check(hierarchy.Find("PLAYER") != null && hierarchy.Find("PLAYER").isPlayer,
                "Player is excluded from autonomous AI decisions");

            int startingFood = ai.Nations[0].food;
            var first = ai.AdvanceHour();
            Check(first.Count == 49, "Every AI nation advances once per campaign hour");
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

            var copy = ai.CreateSaveCopy();
            var restored = new PrototypeAiNationSimulation();
            Check(restored.Restore(copy, hierarchy), "AI nation state restores from save data");
            Check(restored.Nations.Count == ai.Nations.Count &&
                restored.Nations[0].turnsOperated == ai.Nations[0].turnsOperated &&
                restored.Nations[0].food == ai.Nations[0].food,
                "AI economy and long-term state persist without drift");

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
