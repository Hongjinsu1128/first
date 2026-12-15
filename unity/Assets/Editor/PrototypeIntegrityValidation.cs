#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    /// <summary>
    /// Cross-system invariants that must hold after initialization and after recovery
    /// from deliberately corrupted in-memory state.
    /// </summary>
    public static class PrototypeIntegrityValidation
    {
        [MenuItem("Eldoria/Validation/Run Cross-System Integrity Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var factionIds = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++)
                factionIds.Add(hierarchy.Factions[i].factionId);

            const int width = 64;
            const int height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;

            var territory = new PrototypeTerritoryWorld();
            bool generated = territory.Generate(width, height, 884422, factionIds, land, terrain);
            Check(generated, "Integrity test continent generates for the minimum faction roster");
            if (!generated) return;

            Check(hierarchy.GetIntegrityIssues().Count == 0,
                "Fresh political hierarchy satisfies all faction and vassal invariants");
            Check(territory.HasValidTerritoryOwnership(),
                "Fresh territory has connected living realms and valid capital ownership");

            var diplomacy = new PrototypeDiplomacySystem();
            Check(diplomacy.GetIntegrityIssues(hierarchy).Count == 0,
                "Fresh diplomacy state has no invalid treaty records");

            var wars = new PrototypeWarSystem();
            Check(wars.GetRecordIntegrityIssues().Count == 0 &&
                wars.GetWarQueueIntegrityIssues(hierarchy).Count == 0,
                "Fresh war records and sovereign front queues are internally consistent");

            var armies = new PrototypeCampaignArmySystem();
            armies.Initialize(hierarchy, territory);
            Check(armies.Armies.Count == 44 &&
                armies.GetArmyIntegrityIssues(hierarchy, territory).Count == 0,
                "Every independent AI sovereign has exactly one valid army stationed on its own land");

            PrototypeFaction probeFaction = hierarchy.Find("AI_001");
            int originalPrestige = probeFaction.prestige;
            probeFaction.prestige = -1;
            Check(hierarchy.GetIntegrityIssues().Count > 0,
                "Political integrity audit detects corrupted campaign progress");
            probeFaction.prestige = originalPrestige;
            Check(hierarchy.GetIntegrityIssues().Count == 0,
                "Political integrity audit clears after the invalid value is repaired");

            if (armies.Armies.Count > 0)
            {
                PrototypeCampaignArmyState probeArmy = armies.Armies[0];
                int originalX = probeArmy.tileX;
                probeArmy.tileX = -1;
                Check(armies.GetArmyIntegrityIssues(hierarchy, territory).Count > 0,
                    "Campaign army integrity audit detects an army outside its owned territory");
                probeArmy.tileX = originalX;
                Check(armies.GetArmyIntegrityIssues(hierarchy, territory).Count == 0,
                    "Campaign army integrity audit clears after the army is returned to its owned tile");
            }
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA INTEGRITY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA INTEGRITY CHECK PASSED: " + label);
        }
    }
}
#endif
