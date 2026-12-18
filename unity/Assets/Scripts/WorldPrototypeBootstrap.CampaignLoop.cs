using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        /// <summary>
        /// Advances exactly one campaign hour. The phase ordering is intentionally
        /// preserved from the original Update loop: economy, vassals, AI, diplomacy,
        /// wars, field armies, peace, elimination, endgame and persistence.
        /// </summary>
        private void AdvanceCampaignHour()
        {
            List<PrototypeCompletedSettlementConstruction> completedConstructionOrders =
                aiNationSimulation == null ? null : new List<PrototypeCompletedSettlementConstruction>();
            int completedConstruction = territoryWorld == null
                ? 0 : territoryWorld.AdvanceSettlementConstruction(1, completedConstructionOrders);
            if (completedConstruction > 0)
            {
                if (aiNationSimulation != null)
                {
                    for (int i = 0; i < completedConstructionOrders.Count; i++)
                    {
                        PrototypeCompletedSettlementConstruction completedOrder = completedConstructionOrders[i];
                        if (completedOrder != null &&
                            PrototypeCampaignConstructionRewards.ApplyCompletedFacility(
                                completedOrder.factionId, completedOrder.facilityType,
                                factionHierarchy, aiNationSimulation))
                        {
                            if (completedOrder.factionId == "PLAYER") SyncPlayerFactionProgress();
                            RecordCampaignEvent(completedOrder.factionId +
                                " completed a market and gained 20 prestige.");
                        }
                    }
                }
                BuildCampaignSettlementMarkers();
                RecordCampaignEvent(completedConstruction + " settlement construction project(s) completed.");
            }
            PrototypeResourceBundle playerProduction = GetPlayerHourlyProduction();
            TickPrototypeEconomy();
            if (territoryWorld != null) territoryWorld.turn++;
            if (territoryWorld != null && territoryWorld.turn % 24 == 0 &&
                territoryWorld.AdvanceSettlementGrowth())
                BuildCampaignSettlementMarkers();
            ProcessPlayerVassalHour(playerProduction);
            if (aiNationSimulation != null && territoryWorld != null)
            {
                PrototypeArmyController playerArmy = FindFirstObjectByType<PrototypeArmyController>();
                int playerFieldStrength = playerArmy == null ? 0 : playerArmy.GetStrategicMilitaryStrength();
                int playerStrength = Mathf.Max(1, playerFieldStrength +
                    territoryWorld.GetFactionGarrisonMilitaryStrength("PLAYER"));
                List<PrototypeAiTurnResult> results = aiNationSimulation.AdvanceHour(
                    territoryWorld, factionHierarchy, territoryWorld.turn, seed, warSystem, playerStrength, diplomacySystem);
                bool territoryChanged = false;
                for (int i = 0; i < results.Count; i++)
                {
                    PrototypeAiTurnResult result = results[i];
                    if (result.territoryClaimed || result.settlementFounded) territoryChanged = true;
                    if (result.territoryClaimed)
                        RecordCampaignEvent(result.factionId + " claimed frontier tile " +
                            (result.claimedX + 1) + "," + (result.claimedZ + 1) + ".");
                    if (result.settlementFounded)
                        RecordCampaignEvent(result.factionId + " founded a new settlement.");
                    if (result.rebelled)
                        RecordCampaignEvent(result.factionId + " rebelled against " + result.overlordId +
                            " | loyalty " + (result.vassalPreviousDiscontent < 0 ? 100 :
                            100 - result.vassalPreviousDiscontent) + "→" +
                            (100 - result.vassalDiscontent) + " | REBELLION.");
                    else if (result.strikeRefused)
                        RecordCampaignEvent(result.factionId + " refused tribute to " + result.overlordId +
                            " during a vassal strike | loyalty " +
                            (result.vassalPreviousDiscontent < 0 ? 100 : 100 - result.vassalPreviousDiscontent) +
                            "→" + (100 - result.vassalDiscontent) + " | RESTLESS.");
                    if (result.tributePaid && result.tribute != null)
                    {
                        if (result.overlordId == "PLAYER") AddPlayerResources(result.tribute);
                        else aiNationSimulation.AddResources(result.overlordId, result.tribute);
                        PrototypeFaction tributeFaction = factionHierarchy == null ? null :
                            factionHierarchy.Find(result.factionId);
                        PrototypeTributePolicy policy = tributeFaction == null ||
                            tributeFaction.vassalTerms == null ? PrototypeTributePolicy.Standard :
                            tributeFaction.vassalTerms.policy;
                        RecordCampaignEvent(FormatVassalChronicleEntry(result.factionId, result.overlordId,
                            result.tribute, result.vassalPreviousDiscontent, result.vassalDiscontent, policy));
                    }
                    if (result.rebelled && warSystem != null)
                    {
                        string ignored;
                        warSystem.DeclareWar(factionHierarchy, territoryWorld, result.factionId,
                            result.overlordId, territoryWorld.turn, out ignored);
                    }
                }
                SyncAiFactionProgress();
                if (factionHierarchy != null)
                {
                    List<string> releasedVassals = factionHierarchy.ReconcileVassalCapacity();
                    for (int i = 0; i < releasedVassals.Count; i++)
                        RecordCampaignEvent(releasedVassals[i] +
                            " regained independence after its overlord's ruler rank and vassal capacity declined.");
                    List<string> realmStability = factionHierarchy.ReconcileAiRealmStability();
                    for (int i = 0; i < realmStability.Count; i++)
                        RecordCampaignEvent(realmStability[i]);
                    if (warSystem != null)
                    {
                        List<string> realmWarChanges = warSystem.ReconcileSovereignWars(
                            factionHierarchy, territoryWorld.turn);
                        for (int i = 0; i < realmWarChanges.Count; i++)
                            RecordCampaignEvent(realmWarChanges[i]);
                    }
                }
                List<string> politicalDiplomacyChanges =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                for (int i = 0; i < politicalDiplomacyChanges.Count; i++)
                    RecordCampaignEvent(politicalDiplomacyChanges[i]);
                if (diplomacySystem != null)
                    diplomacySystem.AdvanceHour(territoryWorld.turn, territoryWorld, warSystem, factionHierarchy);
                if (warSystem != null)
                {
                    List<PrototypeAiWarDecision> warDecisions = warSystem.EvaluateAiBorderWars(
                        factionHierarchy, territoryWorld, aiNationSimulation.Nations,
                        playerStrength, territoryWorld.turn, diplomacySystem);
                    for (int i = 0; i < warDecisions.Count; i++)
                        if (warDecisions[i].declared)
                            RecordCampaignEvent(warDecisions[i].attackerId + " declared war on " +
                                warDecisions[i].defenderId + ". " + warDecisions[i].reason);
                }
                List<PrototypeAiDiplomacyDecision> vassalDecisions =
                    PrototypeFactionDiplomacy.EvaluateAutonomousVassalOffers(
                        factionHierarchy, territoryWorld, aiNationSimulation.Nations, warSystem);
                bool hierarchyChangedByVassalOffers = false;
                for (int i = 0; i < vassalDecisions.Count; i++)
                    if (vassalDecisions[i].accepted)
                    {
                        hierarchyChangedByVassalOffers = true;
                        RecordCampaignEvent(vassalDecisions[i].candidateId + " became a vassal of " +
                            vassalDecisions[i].overlordId + ".");
                    }
                if (hierarchyChangedByVassalOffers && warSystem != null)
                {
                    List<string> postOfferWarChanges = warSystem.ReconcileSovereignWars(
                        factionHierarchy, territoryWorld.turn);
                    for (int i = 0; i < postOfferWarChanges.Count; i++)
                        RecordCampaignEvent(postOfferWarChanges[i]);
                }
                List<string> postVassalDiplomacy =
                    PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                        factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                for (int i = 0; i < postVassalDiplomacy.Count; i++)
                    RecordCampaignEvent(postVassalDiplomacy[i]);
                List<PrototypeCampaignBattleResult> campaignBattles = campaignArmySystem.AdvanceHour(
                    factionHierarchy, territoryWorld, aiNationSimulation.Nations, warSystem,
                    territoryWorld.turn, diplomacySystem);
                for (int i = 0; i < campaignBattles.Count; i++)
                {
                    PrototypeCampaignBattleResult battle = campaignBattles[i];
                    if (battle.territoryCaptured) territoryChanged = true;
                    if (battle.armyRetreated)
                    {
                        RecordCampaignEvent(battle.attackerId + " withdrew from " + battle.defenderId +
                            " and regrouped at a fortified friendly settlement.");
                    }
                    else
                    {
                        RecordCampaignEvent(battle.attackerId + " fought " + battle.defenderId +
                            "; " + battle.winner +
                            (battle.supportingVassals > 0 ? " / VASSAL LEVIES " + battle.supportingVassalIds +
                                " / LEVY RATIONS -" + battle.vassalFoodSpent +
                                " / VASSAL LOSSES -" + battle.vassalCasualties : string.Empty) +
                            " / LOCAL GARRISON -" + battle.garrisonCasualties +
                            " (" + battle.garrisonSurvivors + " remain)" +
                            (battle.siegeWallDamage > 0 || battle.siegeBuildingDamage > 0
                                ? " / SIEGE WALL -" + battle.siegeWallDamage +
                                    " / WORKS -" + battle.siegeBuildingDamage : string.Empty) +
                            (battle.territoryCaptured ? " and captured a holding." : " at the frontier."));
                    }
                }
                // A player-declared war must draw the AI sovereign's field army
                // toward the threatened frontier; otherwise only static garrisons
                // answer the player's attacks.
                campaignArmySystem.MobilizeAgainstPlayer(factionHierarchy, territoryWorld,
                    aiNationSimulation.Nations, warSystem, territoryWorld.turn);

                int playerTileX = playerArmy == null ? 0 :
                    Mathf.Clamp(Mathf.FloorToInt(playerArmy.transform.position.x / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.width - 1);
                int playerTileZ = playerArmy == null ? 0 :
                    Mathf.Clamp(Mathf.FloorToInt(playerArmy.transform.position.z / Mathf.Max(0.2f, cellSize)), 0, territoryWorld.height - 1);
                List<PrototypeCampaignBattleResult> playerBattles = campaignArmySystem.AdvancePlayerDefenseHour(
                    factionHierarchy, territoryWorld, aiNationSimulation.Nations, warSystem,
                    territoryWorld.turn, playerArmy == null ? null : playerArmy.GetForceSnapshot(),
                    playerTileX, playerTileZ, diplomacySystem);
                for (int i = 0; i < playerBattles.Count; i++)
                {
                    PrototypeCampaignBattleResult battle = playerBattles[i];
                    if (playerArmy != null)
                    {
                        string summary = "BORDER DEFENSE vs " + battle.attackerId + " — " +
                            battle.winner.ToUpperInvariant() +
                            (battle.playerArmyEngaged ? " / FIELD ARMY" : " / LOCAL GARRISON") +
                            " / GARRISON -" + battle.garrisonCasualties +
                            " (" + battle.garrisonSurvivors + " REMAIN)" +
                            (battle.siegeWallDamage > 0 || battle.siegeBuildingDamage > 0
                                ? " / WALL -" + battle.siegeWallDamage +
                                    " / WORKS -" + battle.siegeBuildingDamage : string.Empty) +
                            (battle.territoryCaptured ? " / TILE LOST" : string.Empty);
                        if (battle.playerArmyEngaged)
                            playerArmy.ApplyCampaignBattleLoss(battle.defenderLoss, summary);
                        else playerArmy.RecordCampaignDefenseResult(summary);
                    }
                    RecordCampaignEvent(battle.attackerId + " attacked the PLAYER realm's frontier; " +
                        battle.winner +
                        (battle.supportingVassals > 0 ? " / VASSAL LEVIES " + battle.supportingVassalIds +
                            " / LEVY RATIONS -" + battle.vassalFoodSpent +
                            " / VASSAL LOSSES -" + battle.vassalCasualties : string.Empty) +
                        " / GARRISON -" + battle.garrisonCasualties +
                        " (" + battle.garrisonSurvivors + " remain)" +
                        (battle.siegeWallDamage > 0 || battle.siegeBuildingDamage > 0
                            ? " / SIEGE WALL -" + battle.siegeWallDamage +
                                " / WORKS -" + battle.siegeBuildingDamage : string.Empty) +
                        (battle.territoryCaptured ? " and seized a tile." : "."));
                    if (battle.territoryCaptured) territoryChanged = true;
                }
                List<string> aiPeace = warSystem.EvaluateAiPeace(factionHierarchy, territoryWorld, territoryWorld.turn, diplomacySystem);
                if (aiPeace.Count > 0)
                {
                    for (int i = 0; i < aiPeace.Count; i++) RecordCampaignEvent(aiPeace[i]);
                    List<string> postPeaceWarChanges = warSystem.ReconcileSovereignWars(
                        factionHierarchy, territoryWorld.turn);
                    for (int i = 0; i < postPeaceWarChanges.Count; i++)
                        RecordCampaignEvent(postPeaceWarChanges[i]);
                    List<string> peaceDiplomacyChanges =
                        PrototypePoliticalTransitionSystem.ReconcileWarDiplomacy(
                            factionHierarchy, warSystem, diplomacySystem, territoryWorld.turn);
                    for (int i = 0; i < peaceDiplomacyChanges.Count; i++)
                        RecordCampaignEvent(peaceDiplomacyChanges[i]);
                    territoryChanged = true;
                    // Peace can promote a queued sovereign front or invalidate the
                    // previous target. Reconcile political orders immediately so
                    // army markers and the next simulation phase share one state.
                    ReconcileCampaignArmyPolitics();
                }
                ReconcileEliminatedAiFactions();
                if (campaignBattles.Count > 0 || playerBattles.Count > 0 || aiPeace.Count > 0)
                {
                    SyncAiFactionProgress();
                    SyncPlayerFactionProgress();
                }
                if (territoryChanged) BuildTerritoryBorders();
                UpdateCampaignArmyMarkers();
            }
            if (PrototypeCampaignEndgameRules.Evaluate(territoryWorld, factionHierarchy,
                campaignArmySystem, campaignEndgame, territoryWorld == null ? 0 : territoryWorld.turn))
            {
                Time.timeScale = 0f;
                RecordCampaignEvent(campaignEndgame.message);
                Debug.Log(campaignEndgame.message);
                // Endgame can occur between daily autosaves. Persist the terminal
                // outcome immediately so loading cannot silently resume a finished war.
                SavePrototypeWorld();
            }

            // Persist the complete campaign once per in-game day. The turn guard prevents
            // repeated writes while paused or when the hour accumulator catches up.
            // Retry a failed daily save on subsequent hours until a checkpoint succeeds.
            // Comparing day numbers also avoids missing the checkpoint after loading a save
            // made partway through a day.
            if (territoryWorld != null && territoryWorld.turn >= 24 &&
                territoryWorld.turn / 24 > lastAutosavedTurn / 24)
                SavePrototypeWorld();
        }
    }
}
