using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeDiplomacySystemValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Diplomacy Checks")]
        public static void Run()
        {
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 61921, ids, land, terrain),
                "Diplomacy test world generates");
            bool frontierPrepared = PrepareBorder(territory, "PLAYER", "AI_001");
            Check(frontierPrepared, "Player and AI sovereign share a connected frontier");
            if (!frontierPrepared) return;

            var wars = new PrototypeWarSystem();
            var diplomacy = new PrototypeDiplomacySystem();
            int score;
            string reason;
            Check(!diplomacy.TryOfferTreaty(hierarchy, territory, wars, "PLAYER", "AI_001",
                PrototypeTreatyType.NonAggression, 0, out score, out reason),
                "Insufficient initial relations reject a treaty");
            for (int turn = 1; turn <= 78; turn++)
                diplomacy.AdvanceHour(turn, territory, wars, hierarchy);
            Check(diplomacy.TryOfferTreaty(hierarchy, territory, wars, "PLAYER", "AI_001",
                PrototypeTreatyType.NonAggression, 78, out score, out reason),
                "Improved peaceful frontier relations allow a non-aggression pact");
            Check(diplomacy.BlocksWar("PLAYER", "AI_001", 78),
                "Non-aggression pact blocks a war declaration");
            Check(diplomacy.BreakTreaty("PLAYER", "AI_001", 78, out reason) &&
                !diplomacy.BlocksWar("PLAYER", "AI_001", 78),
                "Breaking a treaty restores the possibility of war");

            for (int turn = 79; turn <= 288; turn++)
                diplomacy.AdvanceHour(turn, territory, wars, hierarchy);
            Check(diplomacy.TryOfferTreaty(hierarchy, territory, wars, "PLAYER", "AI_001",
                PrototypeTreatyType.TradePact, 288, out score, out reason),
                "Improved relations allow a trade pact");
            Check(diplomacy.GetTradeIncomeBonus("PLAYER", 288) == balance.tradeIncomePerPact,
                "Trade pact grants recurring gold income");
            Check(diplomacy.GetTreaty("PLAYER", "AI_001", 288) == PrototypeTreatyType.TradePact,
                "Treaty type and duration are tracked");

            var saved = diplomacy.CreateSaveCopy();
            var restored = new PrototypeDiplomacySystem();
            Check(restored.Restore(saved, hierarchy) &&
                restored.GetTreaty("PLAYER", "AI_001", 288) == PrototypeTreatyType.TradePact,
                "Diplomatic relations persist through save and restore");
            var releaseHierarchy = new PrototypeFactionHierarchy();
            releaseHierarchy.CreateStartingFactions(45);
            var releaseIds = new List<string>();
            for (int i = 0; i < releaseHierarchy.Factions.Count; i++)
                releaseIds.Add(releaseHierarchy.Factions[i].factionId);
            var releaseTerritory = new PrototypeTerritoryWorld();
            bool releaseWorldReady = releaseTerritory.Generate(width, height, 77123,
                releaseIds, land, terrain) &&
                PrepareBorder(releaseTerritory, "AI_001", "AI_002");
            Check(releaseWorldReady, "Vassal release test world has a valid sovereign frontier");
            if (releaseWorldReady)
            {
                var releaseWars = new PrototypeWarSystem();
                var releaseDiplomacy = new PrototypeDiplomacySystem();
                string releaseWarReason;
                bool releaseWarDeclared = releaseWars.DeclareWar(releaseHierarchy,
                    releaseTerritory, "AI_001", "AI_002", 4, out releaseWarReason);
                PrototypeFaction releasedCandidate = releaseHierarchy.Find("AI_001");
                releasedCandidate.overlordId = "PLAYER";
                releasedCandidate.vassalTerms = new PrototypeVassalRecord { vassalId = "AI_001" };
                List<string> vassalizedWarChanges =
                    releaseWars.ReconcileSovereignWars(releaseHierarchy, 5);
                Check(releaseWarDeclared && releaseWars.GetActiveWar("AI_001", "AI_002") == null,
                    "A faction entering vassalage cannot continue an independent sovereign war");
                List<string> releaseEvents;
                string releaseReason;
                bool releaseCommitted = PrototypePoliticalTransitionSystem.TryReleaseVassal(
                    releaseHierarchy, releaseWars, releaseDiplomacy, "PLAYER", "AI_001", 6,
                    out releaseEvents, out releaseReason);
                Check(releaseCommitted && releasedCandidate.IsIndependent &&
                    releasedCandidate.vassalTerms == null &&
                    releaseHierarchy.GetIntegrityIssues().Count == 0 &&
                    releaseDiplomacy.GetIntegrityIssues(releaseHierarchy).Count == 0,
                    "Vassal release commits political independence and cross-system integrity");
                Check(releaseWars.GetActiveWar("AI_001", "AI_002") == null &&
                    vassalizedWarChanges.Count > 0 &&
                    releaseDiplomacy.GetRelationScore("AI_001", "AI_002") == -balance.whitePeaceRelationImpact,
                    "Release preserves the white-peace consequence of the war ended on vassalization");
                int relationAfterRelease = releaseDiplomacy.GetRelationScore("AI_001", "AI_002");
                List<string> repeatedReconciliation =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        releaseHierarchy, releaseWars, releaseDiplomacy, 7);
                Check(releaseDiplomacy.GetRelationScore("AI_001", "AI_002") == relationAfterRelease &&
                    repeatedReconciliation.Count == 0,
                    "Repeated political reconciliation never applies a war conclusion twice");
                var savedReleaseRelations = releaseDiplomacy.CreateSaveCopy();
                var restoredReleaseDiplomacy = new PrototypeDiplomacySystem();
                Check(restoredReleaseDiplomacy.Restore(savedReleaseRelations, releaseHierarchy) &&
                    restoredReleaseDiplomacy.GetRelationScore("AI_001", "AI_002") == relationAfterRelease,
                    "Released sovereign war consequences persist through diplomacy save and restore");
            }

            saved[0].factionA = "UNKNOWN_FACTION";
            Check(!new PrototypeDiplomacySystem().Restore(saved, hierarchy),
                "Restore rejects treaties with unknown sovereigns");
        }

        private static bool PrepareBorder(PrototypeTerritoryWorld world, string attacker, string defender)
        {
            return PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(world, attacker, defender);
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA DIPLOMACY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA DIPLOMACY CHECK PASSED: " + label);
        }
    }
}
