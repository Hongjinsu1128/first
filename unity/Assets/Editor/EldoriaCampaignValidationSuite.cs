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
            RunRoutine("Core force data invariants", RunCoreForceChecks, ref routineFailures);
            RunRoutine("Campaign screen routing (legacy military labels)", PrototypeScreenRouterValidation.Run, ref routineFailures);

            RunRoutine("Faction hierarchy", PrototypeFactionHierarchyValidation.Run, ref routineFailures);
            RunRoutine("Vassal golden rules", PrototypeVassalRulesValidation.Run, ref routineFailures);
            RunRoutine("Recruitment rules and legacy army recovery compatibility", PrototypeRecruitmentValidation.Run, ref routineFailures);
            RunRoutine("Settlement buildings and unlocks", PrototypeSettlementBuildingValidation.Run, ref routineFailures);
            RunRoutine("Market exchange and population-based gold income", PrototypeMarketExchangeValidation.Run, ref routineFailures);
            RunRoutine("Territory world", PrototypeTerritoryWorldValidation.Run, ref routineFailures);
            RunRoutine("Campaign war", PrototypeWarSystemValidation.Run, ref routineFailures);
            RunRoutine("Village march lifecycle primitives", PrototypeVillageMarchValidation.Run, ref routineFailures);
            RunRoutine("Travian military ownership architecture", PrototypeCampaignArchitectureValidation.Run, ref routineFailures);
            RunRoutine("Campaign diplomacy", PrototypeDiplomacySystemValidation.Run, ref routineFailures);
            RunRoutine("AI nation administration and legacy field-army compatibility", PrototypeAiNationValidation.Run, ref routineFailures);
            RunRoutine("AI diplomacy", PrototypeAiDiplomacyValidation.Run, ref routineFailures);
            RunRoutine("Autonomous vassal", PrototypeAutonomousVassalValidation.Run, ref routineFailures);
            RunRoutine("Legacy campaign army compatibility and shared combat rules", PrototypeCampaignArmyValidation.Run, ref routineFailures);
            RunRoutine("Campaign endgame (legacy army gate under migration)", PrototypeCampaignEndgameValidation.Run, ref routineFailures);
            RunRoutine("New-game to save/load campaign flow", PrototypeCampaignFlowValidation.Run, ref routineFailures);
            RunRoutine("Cross-system integrity", PrototypeIntegrityValidation.Run, ref routineFailures);

            Application.logMessageReceived -= captureFailures;

            if (routineFailures == 0 && loggedFailures == 0)
                Debug.Log("ELDORIA VALIDATION SUITE: PASS — all 20 routines completed with zero failed assertions or logged errors.");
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
                "1x and 3x playback advance the same campaign hours for equal elapsed game time" +
                " (1x=" + oneXHours + "h/" + oneXRemaining.ToString("R") + "s, 3x=" +
                threeXHours + "h/" + threeXRemaining.ToString("R") + "s)");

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

        private static void RunCoreForceChecks()
        {
            PrototypeForce normal = new PrototypeForce
            {
                spearman = 10, archer = 5, cavalry = 3, ram = 1, catapult = 1
            };
            Check(normal.Total == 20,
                "Force totals preserve ordinary unit counts");

            PrototypeForce overflowing = new PrototypeForce
            {
                spearman = int.MaxValue, archer = int.MaxValue,
                cavalry = -50, ram = 10, catapult = 10
            };
            Check(overflowing.Total == int.MaxValue,
                "Force totals saturate safely instead of overflowing into negative strength");

            PrototypeAiNationState strategicState = new PrototypeAiNationState
            {
                spearmen = int.MaxValue, archers = int.MaxValue,
                cavalry = int.MaxValue, rams = int.MaxValue, catapults = int.MaxValue
            };
            Check(strategicState.MilitaryStrength == int.MaxValue,
                "AI strategic military strength also saturates at the integer boundary");

            PrototypeForce negative = new PrototypeForce
            {
                spearman = -10, archer = -20, cavalry = -30, ram = -40, catapult = -50
            };
            Check(negative.Total == 0,
                "Invalid negative unit counts do not contribute to strategic force totals");

            PrototypeForce casualties = new PrototypeForce { spearman = 9, archer = 7 };
            casualties.ApplyLoss(0.5f);
            Check(casualties.spearman == 4 && casualties.archer == 4,
                "Casualty application keeps deterministic midpoint-to-even rounding");

            PrototypeForce invalidLoss = new PrototypeForce { spearman = 9, archer = 7 };
            invalidLoss.ApplyLoss(float.NaN);
            Check(invalidLoss.spearman == 9 && invalidLoss.archer == 7,
                "Non-finite casualty ratios cannot erase or corrupt a force");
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
            if (condition) Debug.Log("ELDORIA CORE CHECK PASSED: " + label);
            else Debug.LogError("ELDORIA CORE CHECK FAILED: " + label);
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
