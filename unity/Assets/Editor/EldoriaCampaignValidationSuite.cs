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
            Debug.Log("ELDORIA VALIDATION SUITE: starting all campaign checks.");
            PrototypeFactionHierarchyValidation.Run();
            PrototypeVassalRulesValidation.Run();
            PrototypeRecruitmentValidation.Run();
            PrototypeTerritoryWorldValidation.Run();
            PrototypeWarSystemValidation.Run();
            PrototypeDiplomacySystemValidation.Run();
            PrototypeAiNationValidation.Run();
            PrototypeAiDiplomacyValidation.Run();
            PrototypeAutonomousVassalValidation.Run();
            PrototypeCampaignArmyValidation.Run();
            PrototypeCampaignEndgameValidation.Run();
            Debug.Log("ELDORIA VALIDATION SUITE: all validation routines completed. Review the Console for any FAILED entries.");
        }
    }
}
#endif
