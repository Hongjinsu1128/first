#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class EldoriaCampaignValidationSuite
    {
        [MenuItem("Eldoria/Validation/Run All Campaign Checks")]
        public static void RunAll()
        {
            int routineFailures = 0;
            int loggedFailures = 0;
            Application.LogCallback captureFailures = (condition, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception) loggedFailures++;
            };
            Application.logMessageReceived += captureFailures;
            Debug.Log("ELDORIA VALIDATION SUITE: starting all campaign checks.");

            RunRoutine("Faction hierarchy", PrototypeFactionHierarchyValidation.Run, ref routineFailures);
            RunRoutine("Vassal golden rules", PrototypeVassalRulesValidation.Run, ref routineFailures);
            RunRoutine("Recruitment", PrototypeRecruitmentValidation.Run, ref routineFailures);
            RunRoutine("Territory world", PrototypeTerritoryWorldValidation.Run, ref routineFailures);
            RunRoutine("Campaign war", PrototypeWarSystemValidation.Run, ref routineFailures);
            RunRoutine("Campaign diplomacy", PrototypeDiplomacySystemValidation.Run, ref routineFailures);
            RunRoutine("AI nation administration", PrototypeAiNationValidation.Run, ref routineFailures);
            RunRoutine("AI diplomacy", PrototypeAiDiplomacyValidation.Run, ref routineFailures);
            RunRoutine("Autonomous vassal", PrototypeAutonomousVassalValidation.Run, ref routineFailures);
            RunRoutine("Campaign army and combat", PrototypeCampaignArmyValidation.Run, ref routineFailures);
            RunRoutine("Campaign endgame", PrototypeCampaignEndgameValidation.Run, ref routineFailures);
            RunRoutine("Cross-system integrity", PrototypeIntegrityValidation.Run, ref routineFailures);

            Application.logMessageReceived -= captureFailures;

            if (routineFailures == 0 && loggedFailures == 0)
                Debug.Log("ELDORIA VALIDATION SUITE: PASS — all 12 routines completed with zero failed assertions or logged errors.");
            else
                Debug.LogError("ELDORIA VALIDATION SUITE: FAIL — " + routineFailures +
                    " routine exception(s), " + loggedFailures +
                    " logged error(s)/failed assertion(s). Do not treat routine completion as a passing suite.");
        }

        private static void RunRoutine(string name, System.Action routine, ref int failures)
        {
            try
            {
                Debug.Log("ELDORIA VALIDATION SUITE: running " + name + ".");
                routine();
            }
            catch (System.Exception exception)
            {
                failures++;
                Debug.LogError("ELDORIA VALIDATION SUITE: " + name +
                    " aborted with an exception. " + exception);
            }
        }
    }
}
#endif
