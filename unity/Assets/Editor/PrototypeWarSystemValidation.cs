using System.Collections.Generic;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeWarSystemValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign War Checks")]
        public static void Run()
        {
            var economySaveProbe = new PrototypeWorldSaveData
            {
                saveVersion = 3,
                fractionalProduction = new[] { 0.125f, 0.25f, 0.375f, 0.5f, 0.625f },
                fractionalFoodUpkeep = 0.75f
            };
            string economySaveJson = JsonUtility.ToJson(economySaveProbe);
            PrototypeWorldSaveData restoredEconomySave =
                JsonUtility.FromJson<PrototypeWorldSaveData>(economySaveJson);
            Check(restoredEconomySave != null && restoredEconomySave.saveVersion == 3 &&
                restoredEconomySave.fractionalProduction != null &&
                restoredEconomySave.fractionalProduction.Length == 5 &&
                Mathf.Approximately(restoredEconomySave.fractionalProduction[0], 0.125f) &&
                Mathf.Approximately(restoredEconomySave.fractionalProduction[4], 0.625f) &&
                Mathf.Approximately(restoredEconomySave.fractionalFoodUpkeep, 0.75f),
                "Version 3 campaign JSON preserves fractional resource production and food upkeep");

            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 7123, ids, land, terrain),
                "War test world generates with sovereign capitals");
            if (!PrepareTransferFront(territory, "PLAYER", "AI_001"))
            {
                Check(false, "A legal connected border-transfer test front can be prepared");
                return;
            }
            Check(territory.AreFactionsAdjacent("PLAYER", "AI_001"),
                "Shared frontier identifies a valid war target");

            var wars = new PrototypeWarSystem();
            string reason;
            bool playerWarDeclared = wars.DeclareWar(hierarchy, territory, "PLAYER", "AI_001", 1, out reason);
            Check(playerWarDeclared, "Adjacent sovereigns can declare war");
            if (!playerWarDeclared) return;
            Check(!wars.DeclareWar(hierarchy, territory, "PLAYER", "AI_001", 1, out reason),
                "Duplicate active war declaration is rejected");
            bool warScoreAdded = wars.AddWarScore("PLAYER", "AI_001", 25);
            Check(warScoreAdded, "Combat results can update attacker war score");
            if (!warScoreAdded) return;
            PrototypeWarRecord active = wars.GetActiveWar("PLAYER", "AI_001");
            Check(active != null && active.warScore == 25 && active.battleCount == 1,
                "War score and battle count are retained");
            bool drawnBattleRecorded = wars.AddWarScore("PLAYER", "AI_001", 0);
            active = wars.GetActiveWar("PLAYER", "AI_001");
            Check(drawnBattleRecorded && active != null && active.warScore == 25 &&
                active.battleCount == 2,
                "A drawn battle increments battle history without changing war score");

            int defenderTilesBefore = territory.CountOwnedTiles("AI_001");
            Check(wars.TryConcludePeaceWithBorderTransfer("PLAYER", "AI_001", territory, 4, out reason),
                "A decisive war can conclude through a territorial peace treaty");
            Check(wars.GetActiveWar("PLAYER", "AI_001") == null && wars.CountActiveWars() == 0,
                "Peace closes the active war without deleting its history");
            Check(territory.CountOwnedTiles("AI_001") == defenderTilesBefore - 1 &&
                territory.CountOwnedTiles("PLAYER") > 1,
                "Territorial peace transfers one connected non-capital border tile");

            var saved = wars.CreateSaveCopy();
            if (saved.Count != 1) { Check(false, "War history contains exactly one concluded campaign"); return; }
            var restored = new PrototypeWarSystem();
            Check(restored.Restore(saved, hierarchy) && restored.Wars.Count == 1,
                "War history persists through save and restore");
            saved[0].attackerId = "UNKNOWN_FACTION";
            Check(!new PrototypeWarSystem().Restore(saved, hierarchy),
                "Restore rejects unknown war participants");

            var realmHierarchy = new PrototypeFactionHierarchy();
            realmHierarchy.CreateStartingFactions(45);
            var realmTerritory = new PrototypeTerritoryWorld();
            bool realmFrontPrepared = realmTerritory.Generate(
                width, height, 7124, ids, land, terrain) &&
                PrepareTransferFront(realmTerritory, "AI_001", "AI_002");
            Check(realmFrontPrepared,
                "A foreign sovereign can share a frontier with a prospective player vassal");
            if (!realmFrontPrepared) return;
            PrototypeFaction realmVassal = realmHierarchy.Find("AI_002");
            realmVassal.overlordId = "PLAYER";
            realmVassal.vassalTerms = new PrototypeVassalRecord { vassalId = "AI_002" };
            bool politicalRealmBorderPresent = PrototypeWarSystem.HasSharedRealmFrontier(
                realmHierarchy, realmTerritory, "PLAYER", "AI_001");
            var realmWars = new PrototypeWarSystem();
            bool realmWarDeclared = realmWars.DeclareWar(
                realmHierarchy, realmTerritory, "PLAYER", "AI_001", 2, out reason);
            Check(politicalRealmBorderPresent && realmWarDeclared,
                "Sovereigns can declare war through a frontier held by a political vassal");
            if (!realmWarDeclared) return;
            PrototypeTerritoryTile vassalPeaceFrontier = null;
            for (int i = 0; i < realmTerritory.tiles.Count; i++)
            {
                PrototypeTerritoryTile candidate = realmTerritory.tiles[i];
                if (candidate == null || candidate.ownerFactionId != "AI_001" ||
                    candidate.isCapital ||
                    !realmTerritory.CanTransferBorderTile("AI_001", "AI_002",
                        candidate.x, candidate.z)) continue;
                PrototypeTerritoryTile[] neighbors = {
                    realmTerritory.GetTile(candidate.x - 1, candidate.z),
                    realmTerritory.GetTile(candidate.x + 1, candidate.z),
                    realmTerritory.GetTile(candidate.x, candidate.z - 1),
                    realmTerritory.GetTile(candidate.x, candidate.z + 1)
                };
                bool bordersVassal = false;
                bool bordersOtherWinnerMember = false;
                for (int n = 0; n < neighbors.Length; n++)
                {
                    PrototypeTerritoryTile neighbor = neighbors[n];
                    if (neighbor == null || string.IsNullOrEmpty(neighbor.ownerFactionId)) continue;
                    if (neighbor.ownerFactionId == "AI_002") bordersVassal = true;
                    else if (realmHierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == "PLAYER")
                        bordersOtherWinnerMember = true;
                }
                if (bordersVassal && !bordersOtherWinnerMember)
                { vassalPeaceFrontier = candidate; break; }
            }
            int vassalHoldingsBeforePeace = realmTerritory.CountOwnedTiles("AI_002");
            int enemyHoldingsBeforePeace = realmTerritory.CountOwnedTiles("AI_001");
            realmWars.AddWarScore("PLAYER", "AI_001", 25);
            bool realmPeace = vassalPeaceFrontier != null &&
                realmWars.TryConcludeRealmPeace(realmHierarchy, "PLAYER", "AI_001",
                    realmTerritory, vassalPeaceFrontier.x, vassalPeaceFrontier.z, 8, out reason);
            Check(realmPeace && realmWars.GetActiveWar("PLAYER", "AI_001") == null &&
                realmTerritory.CountOwnedTiles("AI_002") == vassalHoldingsBeforePeace + 1 &&
                realmTerritory.CountOwnedTiles("AI_001") == enemyHoldingsBeforePeace - 1,
                "A realm-wide border peace transfers the defeated holding to the adjacent victorious vassal");
            // Use an independent front: the explicit treaty above consumes the
            // only prepared loser-to-vassal border tile in its fixture.
            var autonomousRealmTerritory = new PrototypeTerritoryWorld();
            bool autonomousRealmFrontPrepared = autonomousRealmTerritory.Generate(
                width, height, 7125, ids, land, terrain) &&
                PrepareTransferFront(autonomousRealmTerritory, "AI_001", "AI_002");
            var autonomousRealmPeaceWars = new PrototypeWarSystem();
            bool autonomousRealmWar = autonomousRealmFrontPrepared &&
                autonomousRealmPeaceWars.DeclareWar(
                    realmHierarchy, autonomousRealmTerritory, "PLAYER", "AI_001", 9, out reason);
            int autonomousVassalHoldingsBefore = autonomousRealmTerritory.CountOwnedTiles("AI_002");
            autonomousRealmPeaceWars.AddWarScore("PLAYER", "AI_001", 25);
            bool autonomousRealmPeace = autonomousRealmWar &&
                autonomousRealmPeaceWars.TryConcludeRealmPeaceWithBorderTransfer(
                    realmHierarchy, "PLAYER", "AI_001", autonomousRealmTerritory, 16, out reason);
            Check(autonomousRealmPeace &&
                autonomousRealmTerritory.CountOwnedTiles("AI_002") == autonomousVassalHoldingsBefore + 1,
                "Autonomous AI peace settlements can transfer territory to the victorious realm's vassal");

            var aiTerritory = new PrototypeTerritoryWorld();
            Check(aiTerritory.Generate(width, height, 99117, ids, land, terrain),
                "AI war test world generates deterministically");
            bool aiFrontPrepared = PrepareTransferFront(aiTerritory, "AI_001", "AI_002");
            Check(aiFrontPrepared, "AI sovereigns can establish a connected shared border");
            if (!aiFrontPrepared) return;

            var exhaustionWars = new PrototypeWarSystem();
            bool exhaustionWarDeclared = exhaustionWars.DeclareWar(
                hierarchy, aiTerritory, "AI_001", "AI_002", 0, out reason);
            var exhaustionDiplomacy = new PrototypeDiplomacySystem();
            List<string> exhaustionPeaceEvents = exhaustionWarDeclared
                ? exhaustionWars.EvaluateAiPeace(hierarchy, aiTerritory, 48, exhaustionDiplomacy)
                : new List<string>();
            PrototypeWarRecord exhaustionRecord = exhaustionWars.Wars.Count > 0
                ? exhaustionWars.Wars[0] : null;
            List<string> exhaustionDiplomacyEvents =
                PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                    hierarchy, exhaustionWars, exhaustionDiplomacy, 48);
            int relationAfterPeace = exhaustionDiplomacy.GetRelationScore("AI_001", "AI_002");
            Check(exhaustionWarDeclared && exhaustionPeaceEvents.Count == 1 &&
                exhaustionRecord != null && !exhaustionRecord.isActive &&
                exhaustionRecord.outcome == PrototypeWarOutcome.WhitePeace &&
                exhaustionRecord.endedTurn == 48,
                "AI stalemate peace ends a long-running zero-score war without transferring territory");
            Check(exhaustionDiplomacyEvents.Count == 1 && relationAfterPeace == -8 &&
                exhaustionDiplomacy.Relations.Count == 1 &&
                exhaustionDiplomacy.Relations[0].lastWarConclusionTurn == 48,
                "AI white peace records its diplomatic cost exactly once");
            PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                hierarchy, exhaustionWars, exhaustionDiplomacy, 48);
            Check(exhaustionDiplomacy.Relations.Count == 1 &&
                exhaustionDiplomacy.GetRelationScore("AI_001", "AI_002") == relationAfterPeace,
                "Repeated post-peace reconciliation does not duplicate diplomatic penalties");

            var aiSimulation = new PrototypeAiNationSimulation();
            aiSimulation.Initialize(hierarchy);
            for (int i = 0; i < aiSimulation.Nations.Count; i++)
            {
                aiSimulation.Nations[i].spearmen = 30;
                aiSimulation.Nations[i].archers = 0;
                if (aiSimulation.Nations[i].factionId == "AI_001")
                    aiSimulation.Nations[i].spearmen = 100;
                if (aiSimulation.Nations[i].factionId == "AI_002")
                    aiSimulation.Nations[i].spearmen = 10;
            }
            var aiWars = new PrototypeWarSystem();
            var aiDecisions = aiWars.EvaluateAiBorderWars(hierarchy, aiTerritory,
                aiSimulation.Nations, 100, 6);
            PrototypeWarRecord eliminationWar = aiWars.GetActiveWar("AI_001", "AI_002");
            Check(eliminationWar != null,
                "AI autonomously declares war when a strong border advantage exists");
            if (eliminationWar == null) return;
            aiWars.ConcludeWarsForEliminatedFaction("AI_002", 101);
            Check(eliminationWar != null && !eliminationWar.isActive &&
                eliminationWar.outcome == PrototypeWarOutcome.AttackerVictory &&
                eliminationWar.endedTurn == 101 && aiWars.CountActiveWars() == 0,
                "Eliminating a defending faction concludes its active war as attacker victory");
            aiWars.ConcludeWarsForEliminatedFaction("AI_002", 105);
            Check(eliminationWar != null && eliminationWar.endedTurn == 101 &&
                aiWars.Wars.Count == 1,
                "Repeated elimination cleanup preserves the original war conclusion and history");
            Check(hierarchy.MarkEliminated("AI_002"),
                "Defeated faction can be marked eliminated before campaign persistence");
            var restoredEliminationHierarchy = new PrototypeFactionHierarchy();
            Check(restoredEliminationHierarchy.Restore(hierarchy.CreateSaveCopy()) &&
                restoredEliminationHierarchy.Find("AI_002").isEliminated,
                "Eliminated faction state survives hierarchy save and restore");
            var restoredEliminationWars = new PrototypeWarSystem();
            Check(restoredEliminationWars.Restore(aiWars.CreateSaveCopy(), restoredEliminationHierarchy) &&
                restoredEliminationWars.Wars.Count == 1 &&
                !restoredEliminationWars.Wars[0].isActive &&
                restoredEliminationWars.Wars[0].outcome == PrototypeWarOutcome.AttackerVictory &&
                restoredEliminationWars.Wars[0].endedTurn == 101,
                "Concluded war history remains loadable after a signatory faction is eliminated");
            var invalidEliminationWars = aiWars.CreateSaveCopy();
            if (invalidEliminationWars.Count != 1) { Check(false, "Concluded war snapshot contains one history record"); return; }
            invalidEliminationWars[0].isActive = true;
            invalidEliminationWars[0].endedTurn = -1;
            invalidEliminationWars[0].outcome = PrototypeWarOutcome.Ongoing;
            Check(!new PrototypeWarSystem().Restore(invalidEliminationWars, restoredEliminationHierarchy),
                "Restore rejects an active war involving an eliminated faction");
            var independenceHierarchy = new PrototypeFactionHierarchy();
            independenceHierarchy.CreateStartingFactions(45);
            independenceHierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            var independenceTerritory = new PrototypeTerritoryWorld();
            Check(independenceTerritory.Generate(width, height, 99118, ids, land, terrain),
                "Independence test world generates");
            bool independenceFrontPrepared = PrepareTransferFront(independenceTerritory, "PLAYER", "AI_001");
            Check(independenceFrontPrepared, "Player and prospective overlord share a connected border");
            if (!independenceFrontPrepared) return;
            var vassalTerms = new PrototypeVassalRecord {
                vassalId="PLAYER", powerRatio=3f, warPressure=50f, isAdjacent=true, sharesEnemy=true
            };
            int independenceScore;
            bool playerVassalAccepted = independenceHierarchy.TryAcceptVassal(
                "AI_001", "PLAYER", vassalTerms, out independenceScore, out reason);
            Check(playerVassalAccepted,
                "Player can enter a valid vassal relationship for independence testing");
            if (!playerVassalAccepted) return;
            var independenceWars = new PrototypeWarSystem();
            Check(!independenceWars.DeclareWar(independenceHierarchy, independenceTerritory,
                "PLAYER", "AI_001", 7, out reason),
                "A vassal cannot attack its own overlord before independence");
            var independenceDiplomacy = new PrototypeDiplomacySystem();
            List<string> independenceEvents;
            bool peacefulIndependence = PrototypePoliticalTransitionSystem.TryReleaseVassal(
                independenceHierarchy, null, independenceDiplomacy, "AI_001", "PLAYER",
                7, out independenceEvents, out reason);
            Check(peacefulIndependence && independenceHierarchy.Find("PLAYER").IsIndependent &&
                independenceDiplomacy.GetRelationScore("PLAYER", "AI_001") == 10 &&
                independenceEvents.Count >= 2,
                "Independence dissolves vassalage and seeds a recoverable diplomatic relationship");
            for (int turn = 8; turn <= 85; turn++)
                independenceDiplomacy.AdvanceHour(turn, independenceTerritory,
                    independenceWars, independenceHierarchy);
            int formerVassalTreatyScore;
            bool formerVassalTreaty = independenceDiplomacy.TryOfferTreaty(
                independenceHierarchy, independenceTerritory, independenceWars,
                "PLAYER", "AI_001", PrototypeTreatyType.NonAggression, 85,
                out formerVassalTreatyScore, out reason);
            Check(formerVassalTreaty &&
                independenceDiplomacy.GetTreaty("PLAYER", "AI_001", 85) ==
                    PrototypeTreatyType.NonAggression &&
                independenceDiplomacy.GetRelationScore("PLAYER", "AI_001") > 0,
                "A newly independent former vassal can rebuild relations and negotiate a sovereign non-aggression pact with its former overlord");
            Check(independenceDiplomacy.BlocksWar("PLAYER", "AI_001", 85) &&
                independenceWars.GetActiveWar("PLAYER", "AI_001") == null,
                "The new sovereign treaty blocks the campaign war command path before any war record is created");
            int formerVassalRelationBeforeBreak =
                independenceDiplomacy.GetRelationScore("PLAYER", "AI_001");
            bool formerVassalTreatyBroken = independenceDiplomacy.BreakTreaty(
                "PLAYER", "AI_001", 85, out reason);
            int formerVassalRelationAfterBreak =
                independenceDiplomacy.GetRelationScore("PLAYER", "AI_001");
            Check(formerVassalTreatyBroken &&
                !independenceDiplomacy.BlocksWar("PLAYER", "AI_001", 85) &&
                formerVassalRelationAfterBreak == formerVassalRelationBeforeBreak - 30,
                "A former vassal can independently break its treaty and incur the normal -30 diplomatic penalty");
            bool independentWarDeclared = independenceWars.DeclareWar(
                independenceHierarchy, independenceTerritory, "PLAYER", "AI_001", 86, out reason);
            Check(independentWarDeclared,
                "An independent former vassal can declare war after ending its own treaty");
            int playerHoldingsBeforeVictory = independenceTerritory.CountOwnedTiles("PLAYER");
            int formerOverlordHoldingsBeforeVictory = independenceTerritory.CountOwnedTiles("AI_001");
            bool independentVictoryScored = independentWarDeclared &&
                independenceWars.AddWarScore("PLAYER", "AI_001", 25);
            bool independentBorderPeace = independentVictoryScored &&
                independenceWars.TryConcludeRealmPeaceWithBorderTransfer(
                    independenceHierarchy, "PLAYER", "AI_001",
                    independenceTerritory, 90, out reason);
            PrototypeWarRecord independentWarRecord = independenceWars.Wars.Count > 0
                ? independenceWars.Wars[independenceWars.Wars.Count - 1] : null;
            Check(independentBorderPeace && independentWarRecord != null &&
                !independentWarRecord.isActive &&
                independentWarRecord.outcome == PrototypeWarOutcome.AttackerVictory &&
                independentWarRecord.endedTurn == 90 &&
                independentWarRecord.warScore == 25 && independentWarRecord.battleCount == 1,
                "An independent former vassal can win a decisive war and close it with an attacker-victory peace record");
            Check(independenceHierarchy.Find("PLAYER").IsIndependent &&
                independenceTerritory.CountOwnedTiles("PLAYER") == playerHoldingsBeforeVictory + 1 &&
                independenceTerritory.CountOwnedTiles("AI_001") == formerOverlordHoldingsBeforeVictory - 1,
                "The independent former vassal receives one connected non-capital border holding from its former overlord");
            PrototypeDiplomacyRelation prePeaceRelation = null;
            for (int i = 0; i < independenceDiplomacy.Relations.Count; i++)
            {
                PrototypeDiplomacyRelation relation = independenceDiplomacy.Relations[i];
                if (relation != null &&
                    ((relation.factionA == "PLAYER" && relation.factionB == "AI_001") ||
                     (relation.factionA == "AI_001" && relation.factionB == "PLAYER")))
                { prePeaceRelation = relation; break; }
            }
            int relationBeforeWarConclusion = prePeaceRelation == null ? 0 : prePeaceRelation.relationScore;
            List<string> independentPeaceEvents =
                PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                    independenceHierarchy, independenceWars, independenceDiplomacy, 90);
            int relationAfterWarConclusion =
                independenceDiplomacy.GetRelationScore("PLAYER", "AI_001");
            Check(independentPeaceEvents.Count == 1 &&
                relationAfterWarConclusion == relationBeforeWarConclusion - 20 &&
                prePeaceRelation != null && prePeaceRelation.lastWarConclusionTurn == 90 &&
                prePeaceRelation.treaty == PrototypeTreatyType.None,
                "Postwar diplomacy records the costly peace penalty once and clears any expired treaty state");
            PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                independenceHierarchy, independenceWars, independenceDiplomacy, 90);
            Check(independenceDiplomacy.GetRelationScore("PLAYER", "AI_001") ==
                relationAfterWarConclusion && independenceDiplomacy.Relations.Count == 1,
                "Repeated reconciliation after the independent victory does not duplicate the diplomatic penalty");
            int lowScoreSubmission;
            bool lowScoreRejected = !independenceHierarchy.TryAcceptDefeatedVassal(
                "PLAYER", "AI_001", 25, true, out lowScoreSubmission, out reason);
            Check(lowScoreRejected && independenceHierarchy.Find("AI_001").IsIndependent,
                "A territorial victory below the decisive 35-point threshold does not force the former overlord into vassalage");

            independenceHierarchy.SetFactionProgress("PLAYER", 3, 1, 300, 2, 0);
            bool secondWarDeclared = independenceWars.DeclareWar(
                independenceHierarchy, independenceTerritory, "PLAYER", "AI_001", 91, out reason);
            bool secondVictoryScored = secondWarDeclared &&
                independenceWars.AddWarScore("PLAYER", "AI_001", 55);
            bool secondBorderPeace = secondVictoryScored &&
                independenceWars.TryConcludeRealmPeaceWithBorderTransfer(
                    independenceHierarchy, "PLAYER", "AI_001",
                    independenceTerritory, 95, out reason);
            bool sharesFrontierForSubmission = PrototypeWarSystem.HasSharedRealmFrontier(
                independenceHierarchy, independenceTerritory, "PLAYER", "AI_001");
            int submissionAcceptance = 0;
            List<string> submissionEvents = new List<string>();
            bool defeatedOverlordSubmitted = secondBorderPeace &&
                PrototypePoliticalTransitionSystem.TryAcceptDefeatedVassal(
                    independenceHierarchy, independenceWars, independenceDiplomacy,
                    "PLAYER", "AI_001", 55, sharesFrontierForSubmission, 95,
                    out submissionAcceptance, out submissionEvents, out reason);
            Check(defeatedOverlordSubmitted && submissionAcceptance >= 100 &&
                independenceHierarchy.Find("AI_001").overlordId == "PLAYER" &&
                independenceHierarchy.Find("AI_001").vassalTerms != null &&
                independenceHierarchy.Find("AI_001").vassalTerms.policy == PrototypeTributePolicy.Generous &&
                independenceHierarchy.GetPoliticalRoot("AI_001") == "PLAYER",
                "A later decisive victory can bring the former overlord into the player's realm through the canonical defeated-vassal transition");
            Check(independenceTerritory.CountOwnedTiles("PLAYER") >= playerHoldingsBeforeVictory + 2 &&
                independenceTerritory.CountOwnedTiles("AI_001") == formerOverlordHoldingsBeforeVictory - 2 &&
                independenceWars.CountActiveWars() == 0,
                "The second post-independence settlement preserves both border transfers and closes the sovereign war before vassal integration");
        }

        private static bool PrepareTransferFront(PrototypeTerritoryWorld world, string attacker, string defender)
        {
            return PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(world, attacker, defender);
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA WAR CHECK FAILED: " + label);
            else Debug.Log("ELDORIA WAR CHECK PASSED: " + label);
        }
    }
}
