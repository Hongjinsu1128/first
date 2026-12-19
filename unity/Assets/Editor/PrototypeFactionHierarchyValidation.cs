using UnityEditor;
using UnityEngine;
using Eldoria.WorldPrototype;

namespace Eldoria.Editor
{
    public static class PrototypeFactionHierarchyValidation
    {
        [MenuItem("Eldoria/Validation/Run Starting Faction and Vassal Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(50);
            Check(hierarchy.Factions.Count == 50, "Scenario creates the requested faction count");
            var minimumRoster = new PrototypeFactionHierarchy();
            minimumRoster.CreateStartingFactions(1);
            Check(minimumRoster.Factions.Count == 2, "Faction count clamps to the minimum of two");
            var maximumRoster = new PrototypeFactionHierarchy();
            maximumRoster.CreateStartingFactions(101);
            Check(maximumRoster.Factions.Count == 100, "Faction count clamps to the maximum of one hundred");
            var minimumRosterRestore = new PrototypeFactionHierarchy();
            var maximumRosterRestore = new PrototypeFactionHierarchy();
            Check(minimumRosterRestore.Restore(minimumRoster.CreateSaveCopy()) &&
                minimumRosterRestore.Factions.Count == 2 &&
                maximumRosterRestore.Restore(maximumRoster.CreateSaveCopy()) &&
                maximumRosterRestore.Factions.Count == 100,
                "Faction rosters at both scenario limits survive save and restore");
            Check(hierarchy.Factions[0].isPlayer && hierarchy.Factions[0].IsIndependent, "Player starts independent");
            Check(hierarchy.Factions[1].IsIndependent && hierarchy.Factions[49].IsIndependent, "AI factions start independent");
            Check(hierarchy.CountVassals("PLAYER") == 0, "No preassigned vassals");

            PrototypeFaction player = hierarchy.Find("PLAYER");
            player.controlledSettlements = 3;
            player.prestige = 300;
            player.profile.familyHeirlooms = 2;
            hierarchy.RefreshRank("PLAYER");
            Check(player.rank == PrototypeRulerRank.GrandLord, "Promotion follows canonical thresholds");

            var relation = new PrototypeVassalRecord
            {
                powerRatio = 2f, warPressure = 5f, isAdjacent = true, sharesEnemy = true
            };
            int score;
            string reason;
            bool accepted = hierarchy.TryAcceptVassal("PLAYER", "AI_001", relation, out score, out reason);
            Check(accepted && score >= 100, "Existing AI faction becomes vassal without deletion");
            if (!accepted) return;
            Check(hierarchy.Find("AI_001").overlordId == "PLAYER", "Political parent link assigned");
            Check(hierarchy.Find("AI_001").vassalTerms != null &&
                hierarchy.Find("AI_001").vassalTerms.policy == PrototypeTributePolicy.Standard,
                "Vassal tribute terms attach to the existing faction");
            var restored = new PrototypeFactionHierarchy();
            Check(restored.Restore(hierarchy.CreateSaveCopy()) &&
                restored.Find("AI_001").vassalTerms != null &&
                restored.Find("AI_001").vassalTerms.discontent == relation.discontent,
                "Vassal terms survive hierarchy save/load copy");
            var malformed = hierarchy.CreateSaveCopy();
            malformed.Find(x => x.factionId == "AI_001").vassalTerms = null;
            Check(!restored.Restore(malformed), "Restore rejects a vassal missing its relationship terms");
            var missingPlayer = hierarchy.CreateSaveCopy();
            missingPlayer.Find(x => x.factionId == "PLAYER").isPlayer = false;
            Check(!restored.Restore(missingPlayer), "Restore requires exactly one canonical player faction");
            hierarchy.Find("AI_001").vassalTerms.policy = PrototypeTributePolicy.Generous;
            hierarchy.Find("AI_001").vassalTerms.discontent = 50;
            PrototypeVassalTickResult hourlyTick;
            bool ticked = hierarchy.TickVassalHour("AI_001",
                new PrototypeResourceBundle { wood = 100, stone = 50, iron = 20, food = 200, gold = 40 },
                out hourlyTick);
            Check(ticked && hourlyTick.state == PrototypeVassalState.Restless &&
                hourlyTick.nextDiscontent == 48 && hourlyTick.tribute.wood == 7 &&
                hierarchy.Find("AI_001").vassalTerms.discontent == 48,
                "Hourly governance applies the restless-state tribute multiplier and persists discontent");
            Check(hierarchy.Factions.Count == 50, "Vassalage does not create or delete factions");
            PrototypeFaction successionTarget = hierarchy.Find("AI_002");
            string originalFactionId = successionTarget.factionId;
            string originalOverlordId = successionTarget.overlordId;
            int originalSettlements = successionTarget.controlledSettlements;
            string firstRulerId = successionTarget.rulerId;
            string successionReason;
            bool rulerSucceeded = hierarchy.TryReplaceRuler("AI_002", "AI_002_RULER_002", out successionReason);
            Check(rulerSucceeded && successionTarget.factionId == originalFactionId &&
                successionTarget.rulerId == "AI_002_RULER_002" && successionTarget.reignNumber == 2 &&
                successionTarget.previousRulerIds.Count == 1 &&
                successionTarget.previousRulerIds[0] == firstRulerId &&
                successionTarget.overlordId == originalOverlordId &&
                successionTarget.controlledSettlements == originalSettlements,
                "Ruler succession changes the ruler identity while preserving faction, liege and holdings");
            Check(!hierarchy.TryReplaceRuler("AI_002", firstRulerId, out successionReason) &&
                !hierarchy.TryReplaceRuler("AI_002", "AI_002_RULER_002", out successionReason),
                "Ruler succession rejects restoring a former ruler or repeating the current ruler");
            var restoredRulerSuccession = new PrototypeFactionHierarchy();
            Check(restoredRulerSuccession.Restore(hierarchy.CreateSaveCopy()) &&
                restoredRulerSuccession.Find("AI_002").rulerId == "AI_002_RULER_002" &&
                restoredRulerSuccession.Find("AI_002").reignNumber == 2 &&
                restoredRulerSuccession.Find("AI_002").previousRulerIds.Count == 1 &&
                restoredRulerSuccession.GetIntegrityIssues().Count == 0,
                "Ruler identity and reign history survive save/restore without sharing mutable history");
            var legacyRulerSave = hierarchy.CreateSaveCopy();
            PrototypeFaction legacyRulerFaction = legacyRulerSave.Find(x => x.factionId == "AI_003");
            legacyRulerFaction.rulerId = null;
            legacyRulerFaction.reignNumber = 0;
            legacyRulerFaction.previousRulerIds = null;
            var migratedLegacyRulerHierarchy = new PrototypeFactionHierarchy();
            Check(migratedLegacyRulerHierarchy.Restore(legacyRulerSave) &&
                migratedLegacyRulerHierarchy.Find("AI_003").rulerId == "AI_003_RULER_001" &&
                migratedLegacyRulerHierarchy.Find("AI_003").reignNumber == 1 &&
                migratedLegacyRulerHierarchy.Find("AI_003").previousRulerIds.Count == 0 &&
                migratedLegacyRulerHierarchy.GetIntegrityIssues().Count == 0,
                "Pre-succession saves migrate to deterministic initial ruler identities");
            Check(!hierarchy.TryAcceptVassal("PLAYER", "AI_001", relation, out score, out reason),
                "Already-subordinate faction cannot be accepted twice");
            Check(hierarchy.ReleaseVassal("PLAYER", "AI_001") && hierarchy.Find("AI_001").IsIndependent &&
                hierarchy.Find("AI_001").vassalTerms == null,
                "Released faction returns to independence and clears overlord terms");
            Check(hierarchy.SetFactionProgress("AI_002", 8, 2, 1200, 5, 2), "Faction progression input accepted");
            hierarchy.RefreshAllRanks();
            Check(hierarchy.Find("AI_002").rank == PrototypeRulerRank.King, "AI rank promotion follows king threshold");
            Check(hierarchy.CountIndependentFactions() == 50, "Independent faction count is tracked");
            // Eliminating an overlord releases only its direct vassals. Their own
            // subordinate chains must remain intact under the newly independent ruler.
            var succession = new PrototypeFactionHierarchy();
            succession.CreateStartingFactions(50);
            PrototypeFaction fallen = succession.Find("AI_010");
            PrototypeFaction formerOverlord = succession.Find("PLAYER");
            PrototypeFaction releasedA = succession.Find("AI_011");
            PrototypeFaction releasedB = succession.Find("AI_012");
            PrototypeFaction nestedVassal = succession.Find("AI_013");
            fallen.overlordId = "PLAYER";
            fallen.vassalTerms = new PrototypeVassalRecord { vassalId = "AI_010" };
            releasedA.overlordId = "AI_010";
            releasedA.vassalTerms = new PrototypeVassalRecord { vassalId = "AI_011" };
            releasedB.overlordId = "AI_010";
            releasedB.vassalTerms = new PrototypeVassalRecord { vassalId = "AI_012" };
            nestedVassal.overlordId = "AI_011";
            nestedVassal.vassalTerms = new PrototypeVassalRecord { vassalId = "AI_013" };
            fallen.controlledSettlements = 3;
            fallen.controlledRegions = 2;
            fallen.profile.settlements = 3;
            fallen.profile.regionsControlled = 2;
            bool eliminationApplied = succession.MarkEliminated("AI_010");
            Check(eliminationApplied && fallen.isEliminated &&
                string.IsNullOrEmpty(fallen.overlordId) && fallen.vassalTerms == null &&
                fallen.controlledSettlements == 0 && fallen.controlledRegions == 0 &&
                fallen.profile.settlements == 0 && fallen.profile.regionsControlled == 0,
                "Eliminated overlord clears its own liege and realm progression data");
            Check(formerOverlord != null && succession.CountVassals("PLAYER") == 0 &&
                releasedA.IsIndependent && releasedB.IsIndependent &&
                releasedA.vassalTerms == null && releasedB.vassalTerms == null,
                "Eliminated vassal is detached from its overlord and direct vassals regain independence");
            Check(nestedVassal.overlordId == "AI_011" &&
                succession.GetPoliticalRoot("AI_013") == "AI_011" &&
                succession.GetPoliticalRoot("AI_012") == "AI_012",
                "Nested vassal chains remain attached to their released sovereign");
            Check(!succession.MarkEliminated("AI_010"),
                "Faction elimination is idempotent and cannot repeat succession effects");
            Check(succession.GetIntegrityIssues().Count == 0,
                "Vassal succession after overlord elimination leaves a valid political hierarchy");
            var restoredSuccession = new PrototypeFactionHierarchy();
            Check(restoredSuccession.Restore(succession.CreateSaveCopy()) &&
                restoredSuccession.Find("AI_010").isEliminated &&
                restoredSuccession.Find("AI_011").IsIndependent &&
                restoredSuccession.Find("AI_012").IsIndependent &&
                restoredSuccession.Find("AI_013").overlordId == "AI_011" &&
                restoredSuccession.GetPoliticalRoot("AI_013") == "AI_011" &&
                restoredSuccession.GetIntegrityIssues().Count == 0,
                "Elimination succession and nested vassal chain survive hierarchy save and restore");
            var realmProbe = new PrototypeFactionHierarchy();
            realmProbe.CreateStartingFactions(45);
            PrototypeFaction realmRoot = realmProbe.Find("PLAYER");
            realmRoot.controlledSettlements = 4;
            realmRoot.controlledRegions = 2;
            realmRoot.prestige = 500;
            realmRoot.profile.settlements = 4;
            realmRoot.profile.regionsControlled = 2;
            realmRoot.profile.prestige = 500;
            realmProbe.RefreshRank("PLAYER");
            string[] realmIds = { "AI_001", "AI_002", "AI_003", "AI_004" };
            int[] realmDiscontent = { 10, 45, 75, 90 };
            for (int i = 0; i < realmIds.Length; i++)
            {
                PrototypeFaction member = realmProbe.Find(realmIds[i]);
                member.overlordId = i < 2 ? "PLAYER" : "AI_001";
                member.vassalTerms = new PrototypeVassalRecord {
                    vassalId = member.factionId, discontent = realmDiscontent[i]
                };
                member.controlledSettlements = i + 1;
                member.controlledRegions = 1;
                member.prestige = (i + 1) * 100;
                member.profile.settlements = i + 1;
                member.profile.regionsControlled = 1;
                member.profile.prestige = (i + 1) * 100;
                realmProbe.RefreshRank(member.factionId);
            }
            PrototypeRealmPoliticalSummary realmSummary = realmProbe.GetRealmPoliticalSummary("AI_003");
            Check(realmSummary.sovereignFactionId == "PLAYER" && realmSummary.realmMemberCount == 5 &&
                realmSummary.independentFactionCount == 1 && realmSummary.directVassalCount == 2,
                "Realm summary resolves nested vassal membership and direct vassals");
            Check(realmSummary.loyalVassalCount == 1 && realmSummary.restlessVassalCount == 1 &&
                realmSummary.disloyalVassalCount == 1 && realmSummary.rebelliousVassalCount == 1 &&
                realmSummary.averageVassalLoyalty == 45 && realmSummary.averageVassalDiscontent == 55,
                "Realm summary classifies loyalty using canonical vassal-state thresholds");
            Check(realmSummary.controlledSettlementTotal == 14 &&
                realmSummary.controlledRegionTotal == 6 && realmSummary.prestigeTotal == 1500,
                "Realm summary aggregates member holdings and prestige without mutating factions");
            Check(realmProbe.GetRealmPoliticalSummary("UNKNOWN").realmMemberCount == 0 &&
                realmProbe.GetRealmPoliticalSummary("PLAYER").realmMemberCount == 5,
                "Realm summary handles unknown IDs and sovereign-root queries safely");
            Check(realmProbe.GetIntegrityIssues().Count == 0,
                "Nested realm summary fixture retains valid hierarchy integrity");
            Debug.Log("ELDORIA faction hierarchy checks completed.");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA FACTION CHECK FAILED: " + label);
            else Debug.Log("ELDORIA FACTION CHECK PASSED: " + label);
        }
    }
}
