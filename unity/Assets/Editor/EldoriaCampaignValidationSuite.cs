#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Eldoria.WorldPrototype;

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
            RunRoutine("Fixed-hour campaign clock", RunCampaignClockChecks, ref routineFailures);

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
                Debug.Log("ELDORIA VALIDATION SUITE: PASS — all 13 routines completed with zero failed assertions or logged errors.");
            else
                Debug.LogError("ELDORIA VALIDATION SUITE: FAIL — " + routineFailures +
                    " routine exception(s), " + loggedFailures +
                    " logged error(s)/failed assertion(s). Do not treat routine completion as a passing suite.");
        }


        private static void RunCampaignClockChecks()
        {
            float oneXRemaining, threeXRemaining;
            int oneXHours = SimulateCampaignClock(0.02f, 30000, 60f, out oneXRemaining);
            int threeXHours = SimulateCampaignClock(0.06f, 10000, 60f, out threeXRemaining);
            Check(oneXHours == 10 && threeXHours == 10 &&
                Mathf.Abs(oneXRemaining - threeXRemaining) < 0.001f,
                "1x and 3x playback advance the same campaign hours for equal elapsed game time" +\n                " (1x=" + oneXHours + "h/" + oneXRemaining.ToString("R") + "s, 3x=" +\n                threeXHours + "h/" + threeXRemaining.ToString("R") + "s)");

            float backlog = 0f;
            int firstFrameHours = 0;
            bool elapsedPending = true;
            for (int i = 0; i < 8; i++)
            {
                if (!PrototypeCampaignClock.TryConsumeHour(
                    ref backlog, elapsedPending ? 600f : 0f, 60f)) break;
                elapsedPending = false;
                firstFrameHours++;
            }
            int deferredHours = 0;
            for (int i = 0; i < 8; i++)
            {
                if (!PrototypeCampaignClock.TryConsumeHour(ref backlog, 0f, 60f)) break;
                deferredHours++;
            }
            Check(firstFrameHours == 8 && deferredHours == 2 && Mathf.Abs(backlog) < 0.001f,
                "A long frame processes a bounded number of hours and preserves the remaining backlog");

            float invalidAccumulator = float.NaN;
            bool invalidElapsedRejectedAsTime = PrototypeCampaignClock.TryConsumeHour(
                ref invalidAccumulator, float.NaN, 60f);
            Check(!invalidElapsedRejectedAsTime && Mathf.Abs(invalidAccumulator) < 0.001f,
                "Invalid elapsed-time values cannot corrupt the campaign clock");
        }

        private static int SimulateCampaignClock(
            float frameElapsed, int frameCount, float hourDuration, out float remaining)
        {
            float accumulator = 0f;
            int hours = 0;
            for (int frame = 0; frame < frameCount; frame++)
            {
                bool elapsedPending = true;
                for (int processed = 0; processed < 8; processed++)
                {
                    if (!PrototypeCampaignClock.TryConsumeHour(ref accumulator,
                        elapsedPending ? frameElapsed : 0f, hourDuration)) break;
                    elapsedPending = false;
                    hours++;
                }
            }
            remaining = accumulator;
            return hours;
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA CAMPAIGN CLOCK CHECK PASSED: " + label);
            else Debug.LogError("ELDORIA CAMPAIGN CLOCK CHECK FAILED: " + label);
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
