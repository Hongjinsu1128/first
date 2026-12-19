#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using Eldoria.WorldPrototype;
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

            var lifecycleHierarchy = new PrototypeFactionHierarchy();
            var lifecycleTerritory = new PrototypeTerritoryWorld();
            Check(lifecycleHierarchy.Restore(hierarchy.CreateSaveCopy()) &&
                lifecycleTerritory.Restore(territory.width, territory.height, territory.seed,
                    territory.turn, new List<string>(territory.factionIds),
                    territory.CreateSaveCopy(), territory.CreateEliminatedFactionSaveCopy()),
                "Political lifecycle fixture clones hierarchy and territory without shared mutable state");
            PrototypeFaction fallenOverlord = lifecycleHierarchy.Find("AI_001");
            PrototypeFaction releasedVassalA = lifecycleHierarchy.Find("AI_002");
            PrototypeFaction releasedVassalB = lifecycleHierarchy.Find("AI_003");
            fallenOverlord.overlordId = "PLAYER";
            fallenOverlord.vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_001", policy = PrototypeTributePolicy.Standard,
                powerRatio = 1f, discontent = 0
            };
            releasedVassalA.overlordId = "AI_001";
            releasedVassalA.vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_002", policy = PrototypeTributePolicy.Standard,
                powerRatio = 1f, discontent = 0
            };
            releasedVassalB.overlordId = "AI_002";
            releasedVassalB.vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_003", policy = PrototypeTributePolicy.Standard,
                powerRatio = 1f, discontent = 0
            };
            for (int i = 0; i < lifecycleTerritory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = lifecycleTerritory.tiles[i];
                if (tile == null || tile.ownerFactionId != "AI_001") continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
            }
            var lifecycleWars = new PrototypeWarSystem();
            var lifecycleDiplomacy = new PrototypeDiplomacySystem();
            var lifecycleArmies = new PrototypeCampaignArmySystem();
            lifecycleArmies.Initialize(lifecycleHierarchy, lifecycleTerritory);
            List<string> eliminationEvents;
            string eliminationReason;
            bool eliminationCommitted = PrototypePoliticalTransitionSystem.TryFinalizeElimination(
                lifecycleHierarchy, lifecycleTerritory, lifecycleWars, lifecycleDiplomacy,
                lifecycleArmies, "AI_001", 12, out eliminationEvents, out eliminationReason);
            Check(eliminationCommitted && fallenOverlord.isEliminated &&
                lifecycleTerritory.IsFactionEliminated("AI_001") &&
                releasedVassalA.IsIndependent && releasedVassalB.overlordId == "AI_002" &&
                lifecycleArmies.FindArmy("AI_001") == null,
                "Canonical elimination releases only direct vassals and removes the defeated army");
            Check(PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                lifecycleHierarchy, lifecycleTerritory, lifecycleWars, lifecycleDiplomacy,
                lifecycleArmies, lifecycleTerritory.turn).Count == 0,
                "Elimination leaves a fully consistent live campaign snapshot");

            var restoredLifecycleHierarchy = new PrototypeFactionHierarchy();
            var restoredLifecycleTerritory = new PrototypeTerritoryWorld();
            var restoredLifecycleWars = new PrototypeWarSystem();
            var restoredLifecycleDiplomacy = new PrototypeDiplomacySystem();
            var restoredLifecycleArmies = new PrototypeCampaignArmySystem();
            bool lifecycleRestored =
                restoredLifecycleHierarchy.Restore(lifecycleHierarchy.CreateSaveCopy()) &&
                restoredLifecycleTerritory.Restore(lifecycleTerritory.width, lifecycleTerritory.height,
                    lifecycleTerritory.seed, lifecycleTerritory.turn,
                    new List<string>(lifecycleTerritory.factionIds),
                    lifecycleTerritory.CreateSaveCopy(),
                    lifecycleTerritory.CreateEliminatedFactionSaveCopy()) &&
                restoredLifecycleWars.Restore(lifecycleWars.CreateSaveCopy(), restoredLifecycleHierarchy) &&
                restoredLifecycleDiplomacy.Restore(
                    lifecycleDiplomacy.CreateSaveCopy(), restoredLifecycleHierarchy) &&
                restoredLifecycleArmies.Restore(
                    lifecycleArmies.CreateSaveCopy(), restoredLifecycleHierarchy, restoredLifecycleTerritory);
            Check(lifecycleRestored &&
                PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                    restoredLifecycleHierarchy, restoredLifecycleTerritory, restoredLifecycleWars,
                    restoredLifecycleDiplomacy, restoredLifecycleArmies, 12).Count == 0 &&
                restoredLifecycleHierarchy.Find("AI_001").isEliminated &&
                restoredLifecycleHierarchy.Find("AI_002").IsIndependent &&
                restoredLifecycleHierarchy.Find("AI_003").overlordId == "AI_002",
                "Elimination, territorial death marker, nested vassalage and army roster survive coordinated save/restore");

            var vassalTransitionHierarchy = new PrototypeFactionHierarchy();
            Check(vassalTransitionHierarchy.Restore(hierarchy.CreateSaveCopy()),
                "Independent-vassal transition fixture clones the starting hierarchy");
            vassalTransitionHierarchy.SetFactionProgress("PLAYER", 3, 0, 300, 2, 0);
            var vassalTransitionWars = new PrototypeWarSystem();
            Check(vassalTransitionWars.Restore(new List<PrototypeWarRecord> {
                new PrototypeWarRecord {
                    attackerId = "PLAYER", defenderId = "AI_004",
                    declaredTurn = 2, endedTurn = -1, isActive = true,
                    outcome = PrototypeWarOutcome.Ongoing
                }
            }, vassalTransitionHierarchy), "Independent-vassal fixture includes a valid sovereign war");
            var vassalTransitionDiplomacy = new PrototypeDiplomacySystem();
            var vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_004", policy = PrototypeTributePolicy.Generous,
                discontent = 0, powerRatio = 3f, hasExistingOverlord = false,
                overlordPrestigeHigher = true, isAdjacent = true,
                sharesEnemy = true, warPressure = 50f
            };
            List<string> vassalTransitionEvents;
            string vassalTransitionReason;
            int vassalAcceptanceScore;
            bool vassalTransitionCommitted =
                PrototypePoliticalTransitionSystem.TryAcceptIndependentVassal(
                    vassalTransitionHierarchy, vassalTransitionWars,
                    vassalTransitionDiplomacy, "PLAYER", "AI_004", vassalTerms, 8,
                    out vassalAcceptanceScore, out vassalTransitionEvents,
                    out vassalTransitionReason);
            Check(vassalTransitionCommitted &&
                vassalTransitionHierarchy.Find("AI_004").overlordId == "PLAYER" &&
                vassalTransitionWars.GetActiveWar("PLAYER", "AI_004") == null &&
                vassalTransitionWars.Wars[0].outcome != PrototypeWarOutcome.Ongoing &&
                PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                    vassalTransitionHierarchy, territory, vassalTransitionWars,
                    vassalTransitionDiplomacy, null, 8).Count == 0,
                "Canonical independent vassalization ends sovereign war and preserves cross-system integrity");

            var defeatedSubmissionHierarchy = new PrototypeFactionHierarchy();
            Check(defeatedSubmissionHierarchy.Restore(hierarchy.CreateSaveCopy()),
                "Defeated-submission fixture clones the independent sovereign roster");
            defeatedSubmissionHierarchy.SetFactionProgress("PLAYER", 3, 0, 300, 2, 0);
            var defeatedSubmissionWars = new PrototypeWarSystem();
            var defeatedSubmissionDiplomacy = new PrototypeDiplomacySystem();
            List<string> defeatedSubmissionEvents;
            string defeatedSubmissionReason;
            int defeatedSubmissionScore;
            bool defeatedSubmissionCommitted =
                PrototypePoliticalTransitionSystem.TryAcceptDefeatedVassal(
                    defeatedSubmissionHierarchy, defeatedSubmissionWars,
                    defeatedSubmissionDiplomacy, "PLAYER", "AI_005", 75, true, 9,
                    out defeatedSubmissionScore, out defeatedSubmissionEvents,
                    out defeatedSubmissionReason);
            Check(defeatedSubmissionCommitted &&
                defeatedSubmissionHierarchy.Find("AI_005").overlordId == "PLAYER" &&
                defeatedSubmissionHierarchy.Find("AI_005").vassalTerms.discontent == 10 &&
                PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                    defeatedSubmissionHierarchy, territory, defeatedSubmissionWars,
                    defeatedSubmissionDiplomacy, null, 9).Count == 0,
                "Defeated sovereign submission uses the same canonical vassalage transition and remains campaign-valid");

            var diplomacy = new PrototypeDiplomacySystem();
            Check(diplomacy.GetIntegrityIssues(hierarchy).Count == 0,
                "Fresh diplomacy state has no invalid treaty records");

            var politicalAuditHierarchy = new PrototypeFactionHierarchy();
            Check(politicalAuditHierarchy.Restore(hierarchy.CreateSaveCopy()),
                "Cross-system political audit receives an isolated hierarchy snapshot");
            PrototypeFaction auditVassal = politicalAuditHierarchy.Find("AI_001");
            auditVassal.overlordId = "PLAYER";
            auditVassal.vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_001", policy = PrototypeTributePolicy.Standard,
                powerRatio = 1f, discontent = 0
            };
            var invalidSameRealmTreaty = new PrototypeDiplomacySystem();
            Check(invalidSameRealmTreaty.Restore(new List<PrototypeDiplomacyRelation> {
                new PrototypeDiplomacyRelation {
                    factionA = "PLAYER", factionB = "AI_001", relationScore = 10,
                    treaty = PrototypeTreatyType.NonAggression, startTurn = 0,
                    endTurn = 24, lastInteractionTurn = 0, lastWarConclusionTurn = -1
                }
            }, politicalAuditHierarchy), "Malformed-but-locally-valid treaty fixture can be assembled");
            List<string> sameRealmTreatyIssues =
                PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                    politicalAuditHierarchy, territory, new PrototypeWarSystem(),
                    invalidSameRealmTreaty, null, 1);
            Check(sameRealmTreatyIssues.Exists(issue => issue.Contains("Active treaty")),
                "Cross-system audit rejects an active sovereign treaty between members of one realm");

            var invalidSameRealmWar = new PrototypeWarSystem();
            Check(invalidSameRealmWar.Restore(new List<PrototypeWarRecord> {
                new PrototypeWarRecord {
                    attackerId = "PLAYER", defenderId = "AI_001",
                    declaredTurn = 0, endedTurn = -1, isActive = true,
                    outcome = PrototypeWarOutcome.Ongoing
                }
            }, politicalAuditHierarchy), "Malformed-but-locally-valid war fixture can be assembled");
            List<string> sameRealmWarIssues =
                PrototypePoliticalTransitionSystem.GetCampaignIntegrityIssues(
                    politicalAuditHierarchy, territory, invalidSameRealmWar,
                    new PrototypeDiplomacySystem(), null, 1);
            Check(sameRealmWarIssues.Exists(issue => issue.Contains("Active war")),
                "Cross-system audit rejects an active war between members of one realm");

            var wars = new PrototypeWarSystem();
            Check(wars.GetRecordIntegrityIssues().Count == 0 &&
                wars.GetWarQueueIntegrityIssues(hierarchy).Count == 0,
                "Fresh war records and sovereign front queues are internally consistent");

            var currentSaveFixture = new PrototypeWorldSaveData
            {
                saveVersion = 7,
                fractionalProduction = new float[5],
                fractionalFoodUpkeep = 0.25f,
                owners = new string[9],
                farmLevels = new int[9],
                lumberLevels = new int[9],
                quarryLevels = new int[9],
                mineLevels = new int[9],
                marketLevels = new int[9],
                factions = hierarchy.CreateSaveCopy()
            };
            for (int i = 0; i < currentSaveFixture.owners.Length; i++)
                currentSaveFixture.owners[i] = "Unclaimed";
            PrototypeWorldSaveData currentSaveRoundTrip =
                JsonUtility.FromJson<PrototypeWorldSaveData>(JsonUtility.ToJson(currentSaveFixture));
            Check(currentSaveRoundTrip != null && currentSaveRoundTrip.saveVersion == 7 &&
                currentSaveRoundTrip.fractionalProduction != null &&
                currentSaveRoundTrip.fractionalProduction.Length == 5 &&
                currentSaveRoundTrip.factions != null &&
                currentSaveRoundTrip.owners.Length == 9,
                "Current campaign save schema survives Unity JSON serialization round-trip");

            // A real version-2 payload predates fractional production. Its JSON
            // must omit the new fields rather than serializing a current-schema
            // object whose null arrays may be emitted as empty arrays by Unity.
            const string legacyVersionTwoJson =
                "{\"saveVersion\":2,\"owners\":[\"Unclaimed\",\"Unclaimed\",\"Unclaimed\",\"Unclaimed\",\"Unclaimed\",\"Unclaimed\",\"Unclaimed\",\"Unclaimed\",\"Unclaimed\"]," +
                "\"farmLevels\":[0,0,0,0,0,0,0,0,0],\"lumberLevels\":[0,0,0,0,0,0,0,0,0]," +
                "\"quarryLevels\":[0,0,0,0,0,0,0,0,0],\"mineLevels\":[0,0,0,0,0,0,0,0,0]," +
                "\"marketLevels\":[0,0,0,0,0,0,0,0,0]}";
            PrototypeWorldSaveData legacySaveRoundTrip =
                JsonUtility.FromJson<PrototypeWorldSaveData>(legacyVersionTwoJson);
            Check(legacySaveRoundTrip != null && legacySaveRoundTrip.saveVersion == 2 &&
                legacySaveRoundTrip.fractionalProduction == null &&
                legacySaveRoundTrip.owners.Length == 9,
                "Legacy version-2 save retains its pre-fractional-production schema for migration");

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

            if (Screen.width >= 640 && Screen.height >= 480)
            {
                var hudProbe = new GameObject("Eldoria HUD Hit-Test Validation");
                PrototypeScreenRouter router = hudProbe.AddComponent<PrototypeScreenRouter>();
                PrototypeSettlementHud hud = hudProbe.AddComponent<PrototypeSettlementHud>();
                FieldInfo routerField = typeof(PrototypeSettlementHud).GetField(
                    "screenRouter", BindingFlags.Instance | BindingFlags.NonPublic);
                if (routerField != null) routerField.SetValue(hud, router);

                PrototypeHudRects layout = PrototypeHudLayout.Current(false);
                // Hit-test inputs are screen-space (bottom-left origin); derive them
                // from the exact GUI-space rectangles used by drawing, then convert.
                Vector2 ToScreenPoint(Vector2 guiPoint)
                {
                    return new Vector2(guiPoint.x * layout.scale,
                        Screen.height - guiPoint.y * layout.scale);
                }
                Vector2 resourceBarPoint = ToScreenPoint(layout.topBar.center);
                Vector2 managementPanelPoint = ToScreenPoint(layout.settlementPanel.center);
                Vector2 commandPanelPoint = ToScreenPoint(layout.commandPanel.center);
                Vector2 worldPoint = ToScreenPoint(new Vector2(
                    layout.width - 2f, layout.height * 0.5f));

                bool domesticHitTests = routerField != null &&
                    hud.IsPointerOverHud(resourceBarPoint) &&
                    hud.IsPointerOverHud(managementPanelPoint) &&
                    !hud.IsPointerOverHud(commandPanelPoint) &&
                    !hud.IsPointerOverHud(worldPoint);
                router.ShowWorldMap();
                bool worldMapHitTests = routerField != null &&
                    hud.IsPointerOverHud(resourceBarPoint) &&
                    !hud.IsPointerOverHud(managementPanelPoint) &&
                    hud.IsPointerOverHud(commandPanelPoint) &&
                    !hud.IsPointerOverHud(worldPoint);
                Check(domesticHitTests && worldMapHitTests,
                    "HUD hit-testing blocks orders over shared, domestic and world-map panels while leaving uncovered map areas clickable on both screens");
                Object.DestroyImmediate(hudProbe);
            }
            else
            {
                Debug.LogWarning("ELDORIA INTEGRITY CHECK SKIPPED: HUD hit-testing requires a Game View of at least 640x480.");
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
