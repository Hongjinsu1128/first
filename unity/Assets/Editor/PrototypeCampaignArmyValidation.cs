using System.Collections.Generic;
using System.Reflection;
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeCampaignArmyValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Army Checks")]
        public static void Run()
        {
            string reason;
            Check(PrototypeCampaignArmySystem.SaturatingAdd(int.MaxValue, 1) == int.MaxValue &&
                PrototypeCampaignArmySystem.SaturatingAdd(int.MaxValue - 4, 4) == int.MaxValue &&
                PrototypeCampaignArmySystem.SaturatingAdd(12, 8) == 20,
                "Campaign battle accounting saturates extreme positive garrison and support totals");
            Check(PrototypeCampaignArmySystem.SaturatingAdd(-8, 3) == -5 &&
                PrototypeCampaignArmySystem.SaturatingAdd(int.MinValue, -1) == int.MinValue,
                "Campaign battle accounting preserves signed sums without integer underflow");
            var movementProbe = new GameObject("Eldoria Army Movement Validation");
            PrototypeArmyController movementController = movementProbe.AddComponent<PrototypeArmyController>();
            bool invalidMoveAccepted = movementController.TryIssueMoveOrder(
                new Vector3(float.NaN, 0f, 0f), out string invalidMoveReason);
            Check(!invalidMoveAccepted && !string.IsNullOrEmpty(invalidMoveReason),
                "Army movement rejects invalid destinations before changing its active order");
            Object.DestroyImmediate(movementProbe);

            var armySaveProbe = new GameObject("Eldoria Army Save Validation");
            PrototypeArmyController armySaveController =
                armySaveProbe.AddComponent<PrototypeArmyController>();
            Vector3 savedArmyPosition = new Vector3(12.5f, 3.25f, 18.5f);
            armySaveController.SetCampaignPosition(savedArmyPosition);
            armySaveController.AddPlayerUnits(3, 2, 1, 0, 1);
            var armySave = new PrototypeWorldSaveData();
            armySaveController.WriteSaveData(armySave);

            var armyRestoreProbe = new GameObject("Eldoria Army Restore Validation");
            PrototypeArmyController armyRestoreController =
                armyRestoreProbe.AddComponent<PrototypeArmyController>();
            armyRestoreController.ReadSaveData(armySave);
            PrototypeForce restoredPlayerForce = armyRestoreController.GetForceSnapshot();
            Check(armySave.hasArmyState && armySave.armyPosition == savedArmyPosition &&
                armySave.playerSpearman == 23 && armySave.playerArcher == 12 &&
                armySave.playerCavalry == 5 && armySave.playerRam == 1 &&
                armySave.playerCatapult == 2 &&
                armyRestoreProbe.transform.position == savedArmyPosition &&
                restoredPlayerForce.spearman == 23 && restoredPlayerForce.archer == 12 &&
                restoredPlayerForce.cavalry == 5 && restoredPlayerForce.ram == 1 &&
                restoredPlayerForce.catapult == 2,
                "Player field-army roster and deployment position survive save-data capture and restore");
            Object.DestroyImmediate(armySaveProbe);
            Object.DestroyImmediate(armyRestoreProbe);

            // Rebuild an in-flight march from the same save DTO used by the real
            // campaign loader. A flat collider keeps this deterministic in Edit Mode.
            var routeTerrain = GameObject.CreatePrimitive(PrimitiveType.Cube);
            routeTerrain.name = "Eldoria Army Route Validation Terrain";
            routeTerrain.transform.position = new Vector3(0f, 0.9f, 0f);
            routeTerrain.transform.localScale = new Vector3(10f, 0.2f, 10f);
            Physics.SyncTransforms();
            var routeRestoreProbe = new GameObject("Eldoria Army Route Restore Validation");
            try
            {
                PrototypeArmyController routeRestoreController =
                    routeRestoreProbe.AddComponent<PrototypeArmyController>();
                routeRestoreProbe.transform.position = new Vector3(0f, 1.16f, 0f);
                FieldInfo terrainField = typeof(PrototypeArmyController).GetField(
                    "terrainCollider", BindingFlags.Instance | BindingFlags.NonPublic);
                if (terrainField != null)
                    terrainField.SetValue(routeRestoreController, null);
                routeRestoreController.pathGridResolution = 24;
                routeRestoreController.worldBootstrap = null;
                var inFlightSave = new PrototypeWorldSaveData
                {
                    hasArmyState = true,
                    armyPosition = routeRestoreProbe.transform.position,
                    hasArmyDestination = true,
                    armyDestination = new Vector3(3f, 1f, 3f),
                    hasPendingCampaignAttack = true,
                    pendingCampaignAttackX = 7,
                    pendingCampaignAttackZ = 9,
                    playerSpearman = 20,
                    selectedCommand = "assault"
                };
                routeRestoreController.worldBootstrap = null;
                routeRestoreController.ReadSaveData(inFlightSave);
                FieldInfo destinationField = typeof(PrototypeArmyController).GetField(
                    "hasDestination", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo pendingField = typeof(PrototypeArmyController).GetField(
                    "hasPendingCampaignAttack", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo pendingRestoreField = typeof(PrototypeArmyController).GetField(
                    "pendingSavedRouteRestore", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo routeField = typeof(PrototypeArmyController).GetField(
                    "route", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo routeIndexField = typeof(PrototypeArmyController).GetField(
                    "routeIndex", BindingFlags.Instance | BindingFlags.NonPublic);
                var deferredRestoreSave = new PrototypeWorldSaveData();
                routeRestoreController.WriteSaveData(deferredRestoreSave);
                bool deferredOrderPreserved = pendingRestoreField != null &&
                    (bool)pendingRestoreField.GetValue(routeRestoreController) &&
                    deferredRestoreSave.hasArmyDestination && deferredRestoreSave.hasPendingCampaignAttack &&
                    deferredRestoreSave.pendingCampaignAttackX == 7 &&
                    deferredRestoreSave.pendingCampaignAttackZ == 9;
                if (terrainField != null)
                    terrainField.SetValue(routeRestoreController, routeTerrain.GetComponent<Collider>());
                MethodInfo resumeMethod = typeof(PrototypeArmyController).GetMethod(
                    "TryResumePendingSavedRouteRestore", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(bool) }, null);
                bool readinessGateDeferred = resumeMethod != null &&
                    !(bool)resumeMethod.Invoke(routeRestoreController, new object[] { false }) &&
                    pendingRestoreField != null && (bool)pendingRestoreField.GetValue(routeRestoreController);
                bool resumedAfterTerrainReady = resumeMethod != null &&
                    (bool)resumeMethod.Invoke(routeRestoreController, new object[] { true });
                bool routeRebuilt = destinationField != null &&
                    (bool)destinationField.GetValue(routeRestoreController) &&
                    routeField != null && routeField.GetValue(routeRestoreController) is List<Vector3> &&
                    ((List<Vector3>)routeField.GetValue(routeRestoreController)).Count > 0;
                Debug.Log("ELDORIA ARMY ROUTE RESTORE DIAGNOSTIC: deferred=" + deferredOrderPreserved +
                    ", terrain=" + (terrainField != null && terrainField.GetValue(routeRestoreController) != null) +
                    ", gateDeferred=" + readinessGateDeferred + ", resumed=" + resumedAfterTerrainReady + ", destination=" + routeRebuilt +
                    ", pending=" + (pendingField != null && (bool)pendingField.GetValue(routeRestoreController)) +
                    ", routeCount=" + (routeField != null && routeField.GetValue(routeRestoreController) is List<Vector3>
                        ? ((List<Vector3>)routeField.GetValue(routeRestoreController)).Count : -1) +
                    ", routeIndex=" + (routeIndexField != null ? routeIndexField.GetValue(routeRestoreController) : null) +
                    ", status=" + typeof(PrototypeArmyController).GetField(
                        "status", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(routeRestoreController));
                var resumedMarchSave = new PrototypeWorldSaveData();
                routeRestoreController.WriteSaveData(resumedMarchSave);
                routeRestoreController.ReadSaveData(resumedMarchSave);
                bool secondRouteRebuilt = resumeMethod != null &&
                    (bool)resumeMethod.Invoke(routeRestoreController, new object[] { true });
                var secondRoundTripSave = new PrototypeWorldSaveData();
                routeRestoreController.WriteSaveData(secondRoundTripSave);
                Debug.Log("ELDORIA ARMY ROUTE ROUND-TRIP DIAGNOSTIC: secondResume=" + secondRouteRebuilt +
                    ", firstSave=" + resumedMarchSave.hasArmyDestination + "/" +
                    resumedMarchSave.hasPendingCampaignAttack + "/" + resumedMarchSave.armyDestination +
                    ", secondSave=" + secondRoundTripSave.hasArmyDestination + "/" +
                    secondRoundTripSave.hasPendingCampaignAttack + "/" + secondRoundTripSave.armyDestination +
                    ", finalPendingRestore=" + (pendingRestoreField != null &&
                        (bool)pendingRestoreField.GetValue(routeRestoreController)) +
                    ", finalHasDestination=" + (destinationField != null &&
                        (bool)destinationField.GetValue(routeRestoreController)));
                bool firstDestinationStable = Mathf.Abs(resumedMarchSave.armyDestination.x - 3f) < 0.01f &&
                    Mathf.Abs(resumedMarchSave.armyDestination.z - 3f) < 0.01f;
                bool secondDestinationStable = secondRoundTripSave.hasArmyDestination &&
                    secondRoundTripSave.hasPendingCampaignAttack &&
                    Mathf.Abs(secondRoundTripSave.armyDestination.y - resumedMarchSave.armyDestination.y) < 0.001f;
                Debug.Log("ELDORIA ARMY ROUTE ASSERTION DETAIL: deferred=" + deferredOrderPreserved +
                    ", resumed=" + resumedAfterTerrainReady + ", rebuilt=" + routeRebuilt +
                    ", secondRebuilt=" + secondRouteRebuilt + ", terrainFound=" +
                    (terrainField != null && terrainField.GetValue(routeRestoreController) != null) +
                    ", firstSave=" + resumedMarchSave.hasArmyDestination + "/" +
                    resumedMarchSave.hasPendingCampaignAttack + "/" + resumedMarchSave.pendingCampaignAttackX +
                    "," + resumedMarchSave.pendingCampaignAttackZ + "/" + resumedMarchSave.armyDestination +
                    ", secondSave=" + secondRoundTripSave.hasArmyDestination + "/" +
                    secondRoundTripSave.hasPendingCampaignAttack + "/" + secondRoundTripSave.armyDestination +
                    ", firstXY=" + firstDestinationStable + ", secondYStable=" + secondDestinationStable +
                    ", applicationPlaying=" + Application.isPlaying +
                    ", campaignReady=" + (routeRestoreController.worldBootstrap != null &&
                        routeRestoreController.worldBootstrap.IsCampaignRunning()));
                Check(deferredOrderPreserved && readinessGateDeferred && resumedAfterTerrainReady && secondRouteRebuilt &&
                    terrainField != null && routeRebuilt && resumedMarchSave.hasArmyDestination &&
                    resumedMarchSave.hasPendingCampaignAttack &&
                    resumedMarchSave.pendingCampaignAttackX == 7 &&
                    resumedMarchSave.pendingCampaignAttackZ == 9 &&
                    firstDestinationStable && secondDestinationStable,
                    "An in-flight frontier attack route and its target survive repeated save/load without vertical drift");
            }
            finally
            {
                Object.DestroyImmediate(routeRestoreProbe);
                Object.DestroyImmediate(routeTerrain);
            }

            var realmHierarchy = new PrototypeFactionHierarchy();
            realmHierarchy.CreateStartingFactions(45);
            realmHierarchy.Find("AI_001").overlordId = "PLAYER";
            realmHierarchy.Find("AI_002").overlordId = "AI_001";
            realmHierarchy.Find("AI_003").overlordId = "AI_099";
            realmHierarchy.Find("AI_004").overlordId = "PLAYER";
            realmHierarchy.Find("AI_004").isEliminated = true;
            Check(WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "PLAYER") &&
                WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_001") &&
                WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_002"),
                "Player army territory access includes the player, direct vassals, and nested vassals");
            Check(!WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_003") &&
                !WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_004") &&
                !WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, "AI_099") &&
                !WorldPrototypeBootstrap.IsFactionInPlayerRealm(realmHierarchy, string.Empty),
                "Player realm territory access rejects foreign, eliminated, missing, and invalid factions");

            Check(WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "AI_005"),
                "Diplomacy accepts a living independent foreign sovereign");
            Check(!WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "AI_003"),
                "Diplomacy rejects an orphaned faction whose overlord reference is missing");
            Check(!WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "PLAYER") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "PLAYER", "AI_001") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "PLAYER", "AI_002"),
                "Diplomacy rejects self, direct vassals, and nested vassals");
            Check(!WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                realmHierarchy, "PLAYER", "AI_004") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "PLAYER", "AI_099") &&
                !WorldPrototypeBootstrap.IsValidExternalSovereignTarget(
                    realmHierarchy, "AI_099", "PLAYER"),
                "Diplomacy rejects eliminated, missing, and missing-actor factions");

            Check(PrototypeAiNationSimulation.AddCampaignTurns(int.MaxValue - 2, 8) == int.MaxValue,
                "AI expansion deadlines saturate instead of overflowing at the campaign-turn limit");
            Check(PrototypeAiNationSimulation.AddCampaignTurns(12, -5) == 12 &&
                PrototypeAiNationSimulation.AddCampaignTurns(-4, 3) == -1,
                "AI turn arithmetic ignores negative durations and preserves signed starting turns");
            Check(PrototypeAiNationSimulation.AddCampaignTurns(int.MaxValue, 1) == int.MaxValue &&
                PrototypeAiNationSimulation.AddCampaignTurns(0, 1) == 1,
                "AI operated-turn counters remain stable at both ordinary and maximum values");
            var extremeForceState = new PrototypeAiNationState {
                spearmen=int.MaxValue, archers=int.MaxValue, cavalry=int.MaxValue,
                rams=int.MaxValue, catapults=int.MaxValue
            };
            Check(extremeForceState.MilitaryStrength == int.MaxValue,
                "AI military strength saturates instead of wrapping for extreme saved rosters");
            var siegeAttacker = new PrototypeForce { spearman=200, archer=20, ram=8, catapult=4 };
            var siegeDefender = new PrototypeForce { spearman=12, archer=6 };
            int siegeLoyalty = 100, siegeWalls = 2, siegeBuildings = 2, siegeRounds = 0;
            bool siegeCaptured = false;
            for (int round = 0; round < 6 && !siegeCaptured; round++)
            {
                PrototypeCombatResult assault = PrototypeCombatRules.Resolve("assault",
                    siegeAttacker, siegeDefender, siegeWalls, siegeBuildings,
                    siegeLoyalty, "plains", true);
                siegeAttacker.ApplyLoss(assault.attackerLoss);
                siegeDefender.ApplyLoss(assault.defenderLoss);
                siegeWalls = Mathf.Max(0, siegeWalls - assault.wallReduction);
                siegeBuildings = Mathf.Max(0, siegeBuildings - assault.buildingDamage);
                siegeLoyalty = Mathf.Clamp(siegeLoyalty + assault.loyaltyDelta, 0, 100);
                siegeCaptured = assault.captured;
                siegeRounds++;
            }
            Check(siegeCaptured && siegeRounds >= 2 && siegeLoyalty == 0,
                "Repeated assaults can reduce a defended capital's loyalty to zero and capture it");
            var supportingSiegeDispatches = new List<PrototypeVassalDispatchRecord>
            {
                new PrototypeVassalDispatchRecord { factionId="AI_003", rams=1, catapults=3 }
            };
            Check(PrototypeCampaignArmySystem.GetSiegeWallDamage(0, 0,
                supportingSiegeDispatches, 0f) == 3 &&
                PrototypeCampaignArmySystem.GetSiegeBuildingDamage(0,
                    supportingSiegeDispatches, 0f) == 1,
                "Surviving vassal rams and catapults contribute to wall and building siege damage");
            Check(PrototypeCampaignArmySystem.GetSiegeWallDamage(0, 0,
                supportingSiegeDispatches, 1f) == 0 &&
                PrototypeCampaignArmySystem.GetSiegeBuildingDamage(0,
                    supportingSiegeDispatches, 1f) == 0,
                "Destroyed vassal siege engines contribute no post-battle siege damage");
            Check(PrototypeCampaignArmySystem.GetSiegeWallDamage(1, 1,
                supportingSiegeDispatches, 0f) == 3 &&
                PrototypeCampaignArmySystem.GetSiegeBuildingDamage(1,
                    supportingSiegeDispatches, 0f) == 2,
                "Player survivors and dispatched vassal siege engines share the campaign siege damage rules");
            Check(PrototypeCampaignArmySystem.GetSiegeWallDamage(1, 1,
                supportingSiegeDispatches, 1f) == 2 &&
                PrototypeCampaignArmySystem.GetSiegeBuildingDamage(1,
                    supportingSiegeDispatches, 1f) == 1,
                "Player siege damage retains own surviving engines but excludes destroyed vassal engines");
            PrototypeCampaignBalanceSettings originalArmyBalance = PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings armyBalanceProbe = PrototypeCampaignBalanceSettings.CreateDefaults();
            armyBalanceProbe.aiPostBattleRecoveryBase = 4;
            armyBalanceProbe.aiPostBattleCasualtyRecoveryMultiplier = 2;
            armyBalanceProbe.aiPostBattleSiegeRecoveryHours = 3;
            armyBalanceProbe.aiPostBattleRecoveryMinimum = 4;
            armyBalanceProbe.aiPostBattleRecoveryMaximum = 10;
            PrototypeCampaignBalanceSettings.Current = armyBalanceProbe;
            bool configurableRecovery = PrototypeCampaignArmySystem.GetPostBattleRecoveryCooldown(0.5f, 1) == 8;
            PrototypeCampaignBalanceSettings.Current = originalArmyBalance;
            Check(configurableRecovery,
                "AI post-battle recovery duration responds to editable campaign balance settings");
            Check(PrototypeCampaignArmySystem.GetPostBattleRecoveryCooldown(0f, 0) == 2 &&
                PrototypeCampaignArmySystem.GetPostBattleRecoveryCooldown(0f, 1) == 3 &&
                PrototypeCampaignArmySystem.GetPostBattleRecoveryCooldown(0.5f, 2) == 5,
                "Post-battle recovery accounts for base and vassal siege damage as well as casualties");
            PrototypeCombatResult raid = PrototypeCombatRules.Resolve("raid",
                siegeAttacker, new PrototypeForce { spearman=8, archer=4 },
                1, 1, 100, "forest", true);
            Check(!raid.captured && raid.attackerLoss <= 0.65f && raid.defenderLoss <= 0.65f,
                "Raids inflict limited losses without capturing or reducing settlement loyalty");
            PrototypeCombatResult skirmish = PrototypeCombatRules.Resolve("skirmish",
                siegeAttacker, new PrototypeForce { spearman=8, archer=4 },
                1, 1, 100, "plains", true);
            Check(!skirmish.captured, "Skirmishes cannot capture territory outright");
            PrototypeCombatResult exhaustedGarrison = PrototypeCombatRules.Resolve(
                "assault", new PrototypeForce(),
                new PrototypeForce { spearman = 100, archer = 30 },
                0, 0, 0, "plains", true);
            Check(exhaustedGarrison.winner == "defender" &&
                exhaustedGarrison.defenderLoss < 1f && !exhaustedGarrison.captured,
                "A zero-loyalty holding cannot be captured while its defenders still win the assault");

            var malformedAttacker = new PrototypeForce { spearman = -500, archer = 12,
                cavalry = -3, ram = -2, catapult = 1 };
            var sanitizedAttacker = new PrototypeForce { archer = 12, catapult = 1 };
            var combatDefender = new PrototypeForce { spearman = 8, archer = 4 };
            PrototypeCombatResult malformedCombat = PrototypeCombatRules.Resolve(
                "assault", malformedAttacker, combatDefender, 1, 1, 100, "plains", true);
            PrototypeCombatResult sanitizedCombat = PrototypeCombatRules.Resolve(
                "assault", sanitizedAttacker, combatDefender, 1, 1, 100, "plains", true);
            Check(Mathf.Abs(malformedCombat.attackerLoss - sanitizedCombat.attackerLoss) < 0.0001f &&
                Mathf.Abs(malformedCombat.defenderLoss - sanitizedCombat.defenderLoss) < 0.0001f &&
                malformedAttacker.spearman == -500 && malformedAttacker.cavalry == -3,
                "Combat ignores negative unit counts without mutating the original force snapshot");

            PrototypeCombatResult extremeLoyalty = PrototypeCombatRules.Resolve(
                "assault", new PrototypeForce { spearman = 200 },
                new PrototypeForce { spearman = 1 }, 0, 0, int.MaxValue, "plains");
            Check(!extremeLoyalty.captured && extremeLoyalty.loyaltyDelta <= 0,
                "Combat loyalty arithmetic cannot wrap at the signed integer boundary");

            var maximumCombatForce = new PrototypeForce {
                spearman = int.MaxValue, archer = int.MaxValue,
                cavalry = int.MaxValue, ram = int.MaxValue, catapult = int.MaxValue
            };
            PrototypeCombatResult maximumBattle = PrototypeCombatRules.Resolve(
                "assault", maximumCombatForce, maximumCombatForce,
                int.MaxValue, int.MaxValue, 100, "highland", true);
            Check(!float.IsNaN(maximumBattle.attackerLoss) &&
                !float.IsInfinity(maximumBattle.attackerLoss) &&
                !float.IsNaN(maximumBattle.defenderLoss) &&
                !float.IsInfinity(maximumBattle.defenderLoss) &&
                maximumBattle.attackerLoss >= 0f && maximumBattle.attackerLoss <= 1f &&
                maximumBattle.defenderLoss >= 0f && maximumBattle.defenderLoss <= 1f,
                "Maximum saved rosters and siege levels produce bounded finite casualty ratios");

            var maxRosterHierarchy = new PrototypeFactionHierarchy();
            maxRosterHierarchy.CreateStartingFactions(54);
            var maxRosterAi = new PrototypeAiNationSimulation();
            maxRosterAi.Initialize(maxRosterHierarchy);
            var maxRosterAiRestore = new PrototypeAiNationSimulation();
            Check(maxRosterAi.Nations.Count == 53 &&
                maxRosterAiRestore.Restore(maxRosterAi.CreateSaveCopy(), maxRosterHierarchy),
                "AI initialization and save restore support the maximum 54-faction campaign roster");

            var overflowAi = new PrototypeAiNationSimulation();
            overflowAi.Initialize(maxRosterHierarchy);
            PrototypeAiNationState overflowNation = null;
            for (int i = 0; i < overflowAi.Nations.Count; i++)
                if (overflowAi.Nations[i] != null && overflowAi.Nations[i].factionId == "AI_001")
                    overflowNation = overflowAi.Nations[i];
            if (overflowNation != null)
            {
                overflowNation.wood = overflowNation.stone = overflowNation.iron =
                    overflowNation.food = overflowNation.gold = int.MaxValue;
                overflowNation.farms = overflowNation.lumberyards = overflowNation.quarries =
                    overflowNation.mines = overflowNation.markets = int.MaxValue;
                overflowNation.settlements = overflowNation.ownedTiles = int.MaxValue;
                overflowNation.turnsOperated = int.MaxValue;
                overflowNation.nextExpansionTurn = int.MaxValue;
            }
            overflowAi.AdvanceHour(null, maxRosterHierarchy, int.MaxValue, 271828);
            Check(overflowNation != null && overflowNation.wood >= 0 &&
                overflowNation.stone >= 0 && overflowNation.iron >= 0 &&
                overflowNation.food == int.MaxValue - (Mathf.Max(0, overflowNation.spearmen) +
                    Mathf.Max(0, overflowNation.archers) +
                    Mathf.Max(0, overflowNation.cavalry) * 2 +
                    Mathf.Max(0, overflowNation.rams) * 2 +
                    Mathf.Max(0, overflowNation.catapults) * 3) && overflowNation.gold >= 0 &&
                overflowNation.turnsOperated == int.MaxValue &&
                overflowNation.foodShortageHours >= 0,
                "AI fallback production, upkeep, and operated-turn counters remain safe at maximum values");

            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            bool campaignWorldGenerated = territory.Generate(width, height, 77391, ids, land, terrain);
            Check(campaignWorldGenerated, "Campaign army test world generates");
            if (!campaignWorldGenerated) return;
            bool campaignFrontPrepared = PrepareBorder(territory, "AI_001", "AI_002");
            Check(campaignFrontPrepared, "Two AI sovereigns receive a connected non-capital frontier");
            if (!campaignFrontPrepared) return;

            // Full recovery loop: a zero-strength AI sovereign recruits through its
            // wartime administration, keeps its existing campaign-army record, marches
            // after the recovery cooldown, and re-enters the shared battle resolver.
            var recoveryHierarchy = new PrototypeFactionHierarchy();
            recoveryHierarchy.CreateStartingFactions(45);
            var recoveryIds = new List<string>();
            for (int i = 0; i < recoveryHierarchy.Factions.Count; i++)
                recoveryIds.Add(recoveryHierarchy.Factions[i].factionId);
            var recoveryTerritory = new PrototypeTerritoryWorld();
            bool recoveryWorldReady = recoveryTerritory.Generate(
                width, height, 77397, recoveryIds, land, terrain) &&
                PrepareBorder(recoveryTerritory, "AI_001", "AI_002");
            Check(recoveryWorldReady,
                "AI field-army recovery fixture creates a legal sovereign war frontier");
            if (recoveryWorldReady)
            {
                // The recovery assertion isolates wartime recruitment and army-record
                // reconciliation; the required barracks is already completed in this fixture.
                for (int tileIndex = 0; tileIndex < recoveryTerritory.tiles.Count; tileIndex++)
                {
                    PrototypeTerritoryTile candidate = recoveryTerritory.tiles[tileIndex];
                    if (candidate != null && candidate.ownerFactionId == "AI_001" &&
                        candidate.isCapital && !string.IsNullOrEmpty(candidate.settlementId))
                    { candidate.barracksLevel = 1; break; }
                }
                var recoveryAi = new PrototypeAiNationSimulation();
                recoveryAi.Initialize(recoveryHierarchy);
                PrototypeAiNationState recoveryAttacker = null;
                PrototypeAiNationState recoveryDefender = null;
                for (int i = 0; i < recoveryAi.Nations.Count; i++)
                {
                    if (recoveryAi.Nations[i].factionId == "AI_001")
                        recoveryAttacker = recoveryAi.Nations[i];
                    else if (recoveryAi.Nations[i].factionId == "AI_002")
                        recoveryDefender = recoveryAi.Nations[i];
                }
                if (recoveryAttacker != null && recoveryDefender != null)
                {
                    recoveryAttacker.spearmen = 0;
                    recoveryAttacker.archers = 0;
                    recoveryAttacker.cavalry = 0;
                    recoveryAttacker.rams = 0;
                    recoveryAttacker.catapults = 0;
                    recoveryAttacker.food = 500;
                    recoveryAttacker.wood = 100;
                    recoveryAttacker.iron = 50;
                    recoveryAttacker.gold = 100;
                    recoveryDefender.spearmen = 1;
                    recoveryDefender.archers = 0;
                    recoveryDefender.cavalry = 0;
                    recoveryDefender.rams = 0;
                    recoveryDefender.catapults = 0;

                    var recoveryWars = new PrototypeWarSystem();
                    bool recoveryWarDeclared = recoveryWars.DeclareWar(
                        recoveryHierarchy, recoveryTerritory, "AI_001", "AI_002",
                        0, out reason);
                    var recoveryArmies = new PrototypeCampaignArmySystem();
                    recoveryArmies.Initialize(recoveryHierarchy, recoveryTerritory);
                    PrototypeCampaignArmyState existingRecoveryArmy =
                        recoveryArmies.FindArmy("AI_001");
                    int initialRecoveryArmyCount = recoveryArmies.Armies.Count;
                    recoveryAi.AdvanceHour(recoveryTerritory, recoveryHierarchy, 1,
                        recoveryTerritory.seed, recoveryWars, 0);
                    bool recoveredThroughSharedRules = recoveryWarDeclared &&
                        recoveryAttacker.MilitaryStrength > 0 &&
                        recoveryAttacker.currentGoal == PrototypeAiStrategicGoal.StrengthenArmy &&
                        recoveryAttacker.lastDecision.Contains("Recruited a spear company");
                    bool armyRecordPreserved = existingRecoveryArmy != null &&
                        recoveryArmies.FindArmy("AI_001") == existingRecoveryArmy &&
                        recoveryArmies.Armies.Count == initialRecoveryArmyCount;
                    Check(recoveredThroughSharedRules && armyRecordPreserved,
                        "A defeated AI rebuilds through wartime recruitment without duplicating its campaign army");

                    bool recoveryBattleResolved = false;
                    for (int turn = 1; turn <= 24 && !recoveryBattleResolved; turn++)
                    {
                        List<PrototypeCampaignBattleResult> recoveryBattles =
                            recoveryArmies.AdvanceHour(recoveryHierarchy, recoveryTerritory,
                                recoveryAi.Nations, recoveryWars, turn);
                        for (int battle = 0; battle < recoveryBattles.Count; battle++)
                            if (recoveryBattles[battle].attackerId == "AI_001" &&
                                recoveryBattles[battle].defenderId == "AI_002")
                            { recoveryBattleResolved = true; break; }
                    }
                    Check(recoveryBattleResolved && existingRecoveryArmy != null &&
                        recoveryArmies.FindArmy("AI_001") == existingRecoveryArmy &&
                        recoveryArmies.GetArmyIntegrityIssues(
                            recoveryHierarchy, recoveryTerritory).Count == 0,
                        "A reconstituted AI field army returns to the frontier and participates in campaign combat");
                }
                else Check(false,
                    "AI field-army recovery fixture resolves both sovereign administration records");
            }

            // A player-led invasion must cause the defending sovereign's field army
            // to leave its capital and occupy a legal frontier tile.
            var playerWarHierarchy = new PrototypeFactionHierarchy();
            playerWarHierarchy.CreateStartingFactions(45);
            var playerWarIds = new List<string>();
            for (int i = 0; i < playerWarHierarchy.Factions.Count; i++)
                playerWarIds.Add(playerWarHierarchy.Factions[i].factionId);
            var playerWarTerritory = new PrototypeTerritoryWorld();
            bool playerWarWorldReady = playerWarTerritory.Generate(width, height, 77393,
                playerWarIds, land, terrain) &&
                PrepareBorder(playerWarTerritory, "PLAYER", "AI_001");
            var playerWarAi = new PrototypeAiNationSimulation();
            playerWarAi.Initialize(playerWarHierarchy);
            var playerWarSystem = new PrototypeWarSystem();
            string playerWarReason;
            bool playerWarDeclared = playerWarWorldReady && playerWarSystem.DeclareWar(
                playerWarHierarchy, playerWarTerritory, "PLAYER", "AI_001", 0, out playerWarReason);
            var playerWarArmies = new PrototypeCampaignArmySystem();
            if (playerWarWorldReady) playerWarArmies.Initialize(playerWarHierarchy, playerWarTerritory);
            PrototypeCampaignArmyState playerWarDefender = playerWarArmies.FindArmy("AI_001");
            PrototypeTerritoryTile playerWarCapital = FindCapital(playerWarTerritory, "AI_001");
            bool playerWarMobilized = false;
            if (playerWarDeclared && playerWarDefender != null && playerWarCapital != null)
            {
                playerWarArmies.MobilizeAgainstPlayer(playerWarHierarchy, playerWarTerritory,
                    playerWarAi.Nations, playerWarSystem, 1);
                PrototypeTerritoryTile mobilizedTile = playerWarTerritory.GetTile(
                    playerWarDefender.tileX, playerWarDefender.tileZ);
                playerWarMobilized = playerWarDefender.targetFactionId == "PLAYER" &&
                    mobilizedTile != null && mobilizedTile.ownerFactionId == "AI_001" &&
                    playerWarTerritory.IsTileBorderingFaction("AI_001", "PLAYER",
                        playerWarDefender.tileX, playerWarDefender.tileZ);
            }
            Check(playerWarMobilized,
                "An AI sovereign mobilizes its field army to a legal frontier when the player declares war");
            bool vassalOwnedFrontUsesSovereignArmy = false;
            bool vassalBattleUpdatesRealmWarScore = false;
            bool enemyVassalAnswered = false;
            bool enemyVassalLossesApplied = false;
            if (playerWarDeclared && playerWarDefender != null)
            {
                PrototypeFaction enemyVassal = playerWarHierarchy.Find("AI_002");
                if (enemyVassal != null)
                {
                    enemyVassal.overlordId = "AI_001";
                    PrototypeCampaignArmyState resolvedArmy =
                        playerWarArmies.FindArmyForPoliticalFaction(playerWarHierarchy, "AI_002");
                    PrototypeWarRecord playerRealmWar =
                        playerWarSystem.GetActiveWar("PLAYER", "AI_001");
                    int scoreBeforeVassalBattle = playerRealmWar == null ? int.MinValue : playerRealmWar.warScore;
                    bool scoreUpdated = playerWarSystem.AddRealmWarScore(
                        playerWarHierarchy, "PLAYER", "AI_002", 7);
                    vassalOwnedFrontUsesSovereignArmy = resolvedArmy == playerWarDefender;
                    vassalBattleUpdatesRealmWarScore = scoreUpdated && playerRealmWar != null &&
                        playerRealmWar.warScore == scoreBeforeVassalBattle + 7;
                    playerWarDefender.cooldownUntilTurn = 5;
                    bool recoveringArmyUnavailable = !playerWarArmies.IsArmyAvailableForBattle(
                        playerWarHierarchy, "AI_002", playerWarDefender.tileX,
                        playerWarDefender.tileZ, 4);
                    bool recoveredArmyAvailable = playerWarArmies.IsArmyAvailableForBattle(
                        playerWarHierarchy, "AI_002", playerWarDefender.tileX,
                        playerWarDefender.tileZ, 5);
                    vassalOwnedFrontUsesSovereignArmy = vassalOwnedFrontUsesSovereignArmy &&
                        recoveringArmyUnavailable && recoveredArmyAvailable;
                    playerWarDefender.cooldownUntilTurn = 0;
                    PrototypeAiNationState enemyVassalNation = null;
                    for (int i = 0; i < playerWarAi.Nations.Count; i++)
                        if (playerWarAi.Nations[i] != null &&
                            playerWarAi.Nations[i].factionId == "AI_002")
                            enemyVassalNation = playerWarAi.Nations[i];
                    if (enemyVassalNation != null)
                    {
                        enemyVassalNation.spearmen = 40;
                        enemyVassalNation.archers = 20;
                        enemyVassalNation.food = 500;
                        List<PrototypeVassalDispatchRecord> defensiveLevies;
                        PrototypeForce defensiveSupport = playerWarArmies.PrepareVassalStrike(
                            playerWarHierarchy, playerWarAi.Nations, playerWarSystem,
                            "AI_001", "PLAYER", 1, playerWarTerritory.seed, out defensiveLevies);
                        PrototypeCampaignArmyState defensiveVassalArmy =
                            playerWarArmies.FindArmy("AI_002");
                        enemyVassalAnswered = defensiveLevies.Count == 1 &&
                            defensiveLevies[0].factionId == "AI_002" &&
                            defensiveSupport.Total > 0 && defensiveVassalArmy != null &&
                            defensiveVassalArmy.order == PrototypeCampaignArmyOrder.Support &&
                            string.IsNullOrEmpty(defensiveVassalArmy.targetFactionId);
                        if (enemyVassalAnswered)
                        {
                            int foodBeforeLevies = enemyVassalNation.food;
                            int levyCasualties = playerWarArmies.ApplyVassalStrikeLosses(
                                defensiveLevies, playerWarAi.Nations, playerWarHierarchy, 0.25f);
                            enemyVassalLossesApplied = levyCasualties > 0 &&
                                enemyVassalNation.food < foodBeforeLevies;
                        }
                    }
                    enemyVassal.overlordId = string.Empty;
                }
            }
            Check(vassalOwnedFrontUsesSovereignArmy,
                "Battles on enemy-vassal territory resolve against the sovereign field army");
            Check(vassalBattleUpdatesRealmWarScore,
                "Battles against enemy vassals award war score to the sovereign realm");
            Check(enemyVassalAnswered && enemyVassalLossesApplied,
                "Loyal enemy vassals dispatch defensive levies, spend food, and record battle casualties");
            Check(playerWarHierarchy.Find("AI_002") != null &&
                playerWarHierarchy.Find("AI_002").overlordId == string.Empty,
                "Enemy vassal fixture restores independent status after defensive levy validation");

            var nestedCommandHierarchy = new PrototypeFactionHierarchy();
            nestedCommandHierarchy.CreateStartingFactions(45);
            nestedCommandHierarchy.Find("PLAYER").overlordId = "AI_003";
            nestedCommandHierarchy.Find("AI_002").overlordId = "PLAYER";
            nestedCommandHierarchy.Find("AI_004").overlordId = "AI_003";
            var nestedCommandTerritory = new PrototypeTerritoryWorld();
            bool nestedCommandFront = nestedCommandTerritory.Generate(
                width, height, 77395, ids, land, terrain) &&
                PrepareBorder(nestedCommandTerritory, "AI_003", "AI_001");
            var nestedCommandAi = new PrototypeAiNationSimulation();
            nestedCommandAi.Initialize(nestedCommandHierarchy);
            for (int i = 0; i < nestedCommandAi.Nations.Count; i++)
            {
                PrototypeAiNationState state = nestedCommandAi.Nations[i];
                if (state == null || (state.factionId != "AI_002" && state.factionId != "AI_004"))
                    continue;
                state.spearmen = 100;
                state.archers = 40;
                state.food = 500;
                state.settlements = 3;
            }
            var nestedCommandWars = new PrototypeWarSystem();
            bool nestedRealmWar = nestedCommandFront && nestedCommandWars.DeclareWar(
                nestedCommandHierarchy, nestedCommandTerritory, "AI_003", "AI_001", 0, out reason);
            var nestedCommandArmies = new PrototypeCampaignArmySystem();
            if (nestedCommandFront)
                nestedCommandArmies.Initialize(nestedCommandHierarchy, nestedCommandTerritory);
            List<PrototypeVassalDispatchRecord> directCommandDispatches;
            PrototypeForce directCommandSupport = nestedCommandArmies.PrepareVassalStrike(
                nestedCommandHierarchy, nestedCommandAi.Nations, nestedCommandWars,
                "PLAYER", "AI_001", 1, nestedCommandTerritory.seed,
                out directCommandDispatches, true);
            bool directCommandScope = nestedRealmWar && directCommandDispatches.Count == 1 &&
                directCommandDispatches[0].factionId == "AI_002" &&
                directCommandSupport.Total > 0;
            List<PrototypeVassalDispatchRecord> sovereignCommandDispatches;
            PrototypeForce sovereignCommandSupport = nestedCommandArmies.PrepareVassalStrike(
                nestedCommandHierarchy, nestedCommandAi.Nations, nestedCommandWars,
                "AI_003", "AI_001", 1, nestedCommandTerritory.seed,
                out sovereignCommandDispatches);
            bool sovereignCommandScope = sovereignCommandDispatches.Count == 2 &&
                sovereignCommandSupport.Total > directCommandSupport.Total;
            List<string> nestedArmyIntegrity = nestedCommandArmies.GetArmyIntegrityIssues(
                nestedCommandHierarchy, nestedCommandTerritory);
            bool supportOrderRemainsSaveable = nestedArmyIntegrity.Count == 0;
            Check(directCommandScope && sovereignCommandScope && supportOrderRemainsSaveable,
                "A vassal ruler commands only direct sub-vassals while the sovereign can summon the whole nested realm");

            // A player may declare several wars, but only the oldest deterministic
            // primary front may mobilize an AI army or accept player tile attacks.
            var queuedHierarchy = new PrototypeFactionHierarchy();
            queuedHierarchy.CreateStartingFactions(45);
            var queuedIds = new List<string>();
            for (int i = 0; i < queuedHierarchy.Factions.Count; i++)
                queuedIds.Add(queuedHierarchy.Factions[i].factionId);
            var queuedTerritory = new PrototypeTerritoryWorld();
            bool queuedWorldReady = false;
            // Both wars share one real map. Prepare the primary capital frontier once,
            // then extend AI_002 through connected neutral land to a second legal frontier.
            // This keeps both sovereign territories connected without requiring a peace transfer.
            for (int seedOffset = 0; seedOffset < 128 && !queuedWorldReady; seedOffset++)
            {
                queuedWorldReady = queuedTerritory.Generate(width, height, 77394 + seedOffset,
                    queuedIds, land, terrain) &&
                    PrepareBorder(queuedTerritory, "PLAYER", "AI_001") &&
                    PrepareConnectedFrontier(queuedTerritory, "AI_002", "PLAYER") &&
                    HasSharedNonCapitalFrontier(queuedTerritory, "PLAYER", "AI_001") &&
                    HasSharedNonCapitalFrontier(queuedTerritory, "PLAYER", "AI_002");
            }
            var queuedWars = new PrototypeWarSystem();
            string queuedReason;
            bool primaryDeclared = queuedWorldReady && queuedWars.DeclareWar(
                queuedHierarchy, queuedTerritory, "PLAYER", "AI_001", 0, out queuedReason);
            bool secondaryDeclared = primaryDeclared && queuedWars.DeclareWar(
                queuedHierarchy, queuedTerritory, "PLAYER", "AI_002", 0, out queuedReason);
            var queuedArmies = new PrototypeCampaignArmySystem();
            if (queuedWorldReady) queuedArmies.Initialize(queuedHierarchy, queuedTerritory);
            PrototypeCampaignArmyState primaryDefender = queuedArmies.FindArmy("AI_001");
            PrototypeCampaignArmyState queuedDefender = queuedArmies.FindArmy("AI_002");
            int queuedStartX = queuedDefender == null ? -1 : queuedDefender.tileX;
            int queuedStartZ = queuedDefender == null ? -1 : queuedDefender.tileZ;
            if (secondaryDeclared)
                queuedArmies.MobilizeAgainstPlayer(queuedHierarchy, queuedTerritory,
                    playerWarAi.Nations, queuedWars, 1);
            bool onlyPrimaryMobilized = secondaryDeclared && primaryDefender != null &&
                queuedDefender != null &&
                queuedWars.GetActiveWarForFaction(queuedHierarchy, "PLAYER") ==
                    queuedWars.GetActiveWar("PLAYER", "AI_001") &&
                primaryDefender.targetFactionId == "PLAYER" &&
                string.IsNullOrEmpty(queuedDefender.targetFactionId) &&
                queuedDefender.tileX == queuedStartX && queuedDefender.tileZ == queuedStartZ;
            string queuedSummary = queuedWars.GetFactionWarSummary(queuedHierarchy, "PLAYER");
            bool queuedWarClearlyLabeled = queuedSummary.Contains("AI_001") &&
                queuedSummary.Contains("AI_002") && queuedSummary.Contains("QUEUED");
            bool queuedOpponentHasNoActiveFront =
                queuedWars.GetActiveWarForFaction(queuedHierarchy, "AI_002") == null;
            bool primaryOpponentHasPrimaryFront =
                queuedWars.GetActiveWarForFaction(queuedHierarchy, "AI_001") ==
                    queuedWars.GetActiveWar("PLAYER", "AI_001");
            Check(onlyPrimaryMobilized && queuedWarClearlyLabeled &&
                queuedOpponentHasNoActiveFront && primaryOpponentHasPrimaryFront,
                "Queued player wars stay inactive for both sides and are clearly labeled in the diplomacy summary");
            bool queuedFrontPromoted = false;
            if (secondaryDeclared)
            {
                PrototypeWarRecord firstPlayerWar = queuedWars.GetActiveWar("PLAYER", "AI_001");
                if (firstPlayerWar != null)
                {
                    firstPlayerWar.isActive = false;
                    firstPlayerWar.outcome = PrototypeWarOutcome.WhitePeace;
                    firstPlayerWar.endedTurn = 2;
                    queuedArmies.ReconcilePoliticalOrders(queuedHierarchy, queuedWars, 3);
                    queuedArmies.MobilizeAgainstPlayer(queuedHierarchy, queuedTerritory,
                        playerWarAi.Nations, queuedWars, 3);
                    PrototypeWarRecord promotedWar =
                        queuedWars.GetActiveWar("PLAYER", "AI_002");
                    queuedFrontPromoted = primaryDefender != null && promotedWar != null &&
                        queuedWars.GetActiveWarForFaction(queuedHierarchy, "PLAYER") == promotedWar &&
                        queuedWars.GetActiveWarForFaction(queuedHierarchy, "AI_002") == promotedWar &&
                        queuedDefender.targetFactionId == "PLAYER" &&
                        HasSharedNonCapitalFrontier(queuedTerritory, "PLAYER", "AI_002");
                }
            }
            Check(queuedFrontPromoted,
                "A queued player war becomes the mobilized front immediately after the primary war concludes");

            var queuedDefenseWars = new PrototypeWarSystem();
            string queuedDefenseReason;
            bool aiPrimaryWar = queuedDefenseWars.DeclareWar(
                queuedHierarchy, queuedTerritory, "AI_001", "PLAYER", 4, out queuedDefenseReason);
            bool aiSecondaryWar = aiPrimaryWar && queuedDefenseWars.DeclareWar(
                queuedHierarchy, queuedTerritory, "AI_002", "PLAYER", 4, out queuedDefenseReason);
            var queuedDefenseArmies = new PrototypeCampaignArmySystem();
            if (queuedWorldReady) queuedDefenseArmies.Initialize(queuedHierarchy, queuedTerritory);
            PrototypeCampaignArmyState queuedSecondaryAttacker = queuedDefenseArmies.FindArmy("AI_002");
            int secondaryAttackStartX = queuedSecondaryAttacker == null ? -1 : queuedSecondaryAttacker.tileX;
            int secondaryAttackStartZ = queuedSecondaryAttacker == null ? -1 : queuedSecondaryAttacker.tileZ;
            PrototypeTerritoryTile queuedPlayerCapital = FindCapital(queuedTerritory, "PLAYER");
            bool onlyPrimaryAttacked = aiSecondaryWar && queuedSecondaryAttacker != null &&
                queuedPlayerCapital != null &&
                queuedDefenseWars.GetActiveWarForFaction(queuedHierarchy, "PLAYER") ==
                    queuedDefenseWars.GetActiveWar("AI_001", "PLAYER");
            bool secondaryAttackStayedQueued = true;
            PrototypeWarRecord primaryDefenseWar =
                queuedDefenseWars.GetActiveWar("AI_001", "PLAYER");
            for (int turn = 1; turn <= 64 && onlyPrimaryAttacked &&
                primaryDefenseWar != null && primaryDefenseWar.isActive; turn++)
            {
                List<PrototypeCampaignBattleResult> defenseBattles =
                    queuedDefenseArmies.AdvancePlayerDefenseHour(queuedHierarchy,
                        queuedTerritory, playerWarAi.Nations, queuedDefenseWars, turn, null,
                        queuedPlayerCapital.x, queuedPlayerCapital.z);
                for (int i = 0; i < defenseBattles.Count; i++)
                    if (defenseBattles[i].attackerId != "AI_001")
                        secondaryAttackStayedQueued = false;
            }
            onlyPrimaryAttacked = onlyPrimaryAttacked && secondaryAttackStayedQueued &&
                string.IsNullOrEmpty(queuedSecondaryAttacker.targetFactionId) &&
                queuedSecondaryAttacker.tileX == secondaryAttackStartX &&
                queuedSecondaryAttacker.tileZ == secondaryAttackStartZ;
            Check(onlyPrimaryAttacked,
                "Queued AI invasions wait until the player's primary war is concluded");

            bool vassalFrontierRecognized = false;
            if (playerWarDeclared && playerWarDefender != null && playerWarCapital != null)
            {
                PrototypeFaction playerVassal = playerWarHierarchy.Find("AI_002");
                var convertedBorderTiles = new List<PrototypeTerritoryTile>();
                if (playerVassal != null)
                {
                    playerVassal.overlordId = "PLAYER";
                    for (int i = 0; i < playerWarTerritory.tiles.Count; i++)
                    {
                        PrototypeTerritoryTile candidate = playerWarTerritory.tiles[i];
                        if (candidate == null || candidate.ownerFactionId != "AI_001" ||
                            candidate.isCapital) continue;
                        PrototypeTerritoryTile[] neighbors = {
                            playerWarTerritory.GetTile(candidate.x - 1, candidate.z),
                            playerWarTerritory.GetTile(candidate.x + 1, candidate.z),
                            playerWarTerritory.GetTile(candidate.x, candidate.z - 1),
                            playerWarTerritory.GetTile(candidate.x, candidate.z + 1)
                        };
                        for (int n = 0; n < neighbors.Length; n++)
                        {
                            PrototypeTerritoryTile neighbor = neighbors[n];
                            if (neighbor == null || neighbor.ownerFactionId != "PLAYER" ||
                                neighbor.isCapital) continue;
                            neighbor.ownerFactionId = "AI_002";
                            convertedBorderTiles.Add(neighbor);
                        }
                    }
                    playerWarDefender.tileX = playerWarCapital.x;
                    playerWarDefender.tileZ = playerWarCapital.z;
                    playerWarDefender.cooldownUntilTurn = 0;
                    playerWarArmies.MobilizeAgainstPlayer(playerWarHierarchy, playerWarTerritory,
                        playerWarAi.Nations, playerWarSystem, 20);
                    PrototypeTerritoryTile vassalFrontierArmyTile = playerWarTerritory.GetTile(
                        playerWarDefender.tileX, playerWarDefender.tileZ);
                    bool politicalBorderQueryPassed = false;
                    for (int i = 0; i < playerWarTerritory.tiles.Count; i++)
                    {
                        PrototypeTerritoryTile candidate = playerWarTerritory.tiles[i];
                        if (candidate == null || candidate.ownerFactionId != "AI_001") continue;
                        if (PrototypeCampaignArmySystem.IsTileBorderingPoliticalRealm(
                            playerWarTerritory, playerWarHierarchy, "PLAYER",
                            candidate.x, candidate.z))
                        {
                            PrototypeTerritoryTile left = playerWarTerritory.GetTile(candidate.x - 1, candidate.z);
                            PrototypeTerritoryTile right = playerWarTerritory.GetTile(candidate.x + 1, candidate.z);
                            PrototypeTerritoryTile up = playerWarTerritory.GetTile(candidate.x, candidate.z - 1);
                            PrototypeTerritoryTile down = playerWarTerritory.GetTile(candidate.x, candidate.z + 1);
                            if ((left != null && left.ownerFactionId == "AI_002") ||
                                (right != null && right.ownerFactionId == "AI_002") ||
                                (up != null && up.ownerFactionId == "AI_002") ||
                                (down != null && down.ownerFactionId == "AI_002"))
                            { politicalBorderQueryPassed = true; break; }
                        }
                    }
                    bool sharedRealmWarFrontier = PrototypeWarSystem.HasSharedRealmFrontier(
                        playerWarHierarchy, playerWarTerritory, "PLAYER", "AI_001");
                    var vassalFrontierWarProbe = new PrototypeWarSystem();
                    string vassalFrontierWarReason;
                    bool warDeclaredThroughVassal = vassalFrontierWarProbe.DeclareWar(
                        playerWarHierarchy, playerWarTerritory, "PLAYER", "AI_001", 20,
                        out vassalFrontierWarReason);
                    vassalFrontierRecognized = convertedBorderTiles.Count > 0 &&
                        politicalBorderQueryPassed && sharedRealmWarFrontier &&
                        warDeclaredThroughVassal && vassalFrontierArmyTile != null &&
                        vassalFrontierArmyTile.ownerFactionId == "AI_001" &&
                        playerWarDefender.targetFactionId == "PLAYER";
                    for (int i = 0; i < convertedBorderTiles.Count; i++)
                        convertedBorderTiles[i].ownerFactionId = "PLAYER";
                    playerVassal.overlordId = string.Empty;
                }
            }
            Check(vassalFrontierRecognized,
                "An AI defender recognizes borders shared with the player's vassal realm");
            bool recoveryRespected = false;
            if (playerWarDeclared && playerWarDefender != null && playerWarCapital != null)
            {
                playerWarDefender.tileX = playerWarCapital.x;
                playerWarDefender.tileZ = playerWarCapital.z;
                playerWarArmies.RecordPlayerBattleResult("AI_001", 0.5f, 2);
                int recoveryTurn = playerWarDefender.cooldownUntilTurn;
                bool battleRecorded = playerWarDefender.lastBattleTurn == 2 &&
                    playerWarDefender.order == PrototypeCampaignArmyOrder.Regroup &&
                    recoveryTurn > 2;
                playerWarArmies.MobilizeAgainstPlayer(playerWarHierarchy, playerWarTerritory,
                    playerWarAi.Nations, playerWarSystem, 3);
                recoveryRespected = battleRecorded &&
                    playerWarDefender.tileX == playerWarCapital.x &&
                    playerWarDefender.tileZ == playerWarCapital.z &&
                    playerWarDefender.order == PrototypeCampaignArmyOrder.Regroup;
            }
            Check(recoveryRespected,
                "A defending field army respects post-battle recovery before marching to the player frontier");
            bool resumedAfterRecovery = false;
            if (playerWarDeclared && playerWarDefender != null)
            {
                playerWarArmies.MobilizeAgainstPlayer(playerWarHierarchy, playerWarTerritory,
                    playerWarAi.Nations, playerWarSystem, playerWarDefender.cooldownUntilTurn);
                PrototypeTerritoryTile resumedTile = playerWarTerritory.GetTile(
                    playerWarDefender.tileX, playerWarDefender.tileZ);
                resumedAfterRecovery = resumedTile != null &&
                    resumedTile.ownerFactionId == "AI_001" &&
                    playerWarTerritory.IsTileBorderingFaction("AI_001", "PLAYER",
                        playerWarDefender.tileX, playerWarDefender.tileZ) &&
                    playerWarDefender.order != PrototypeCampaignArmyOrder.Regroup;
            }
            Check(resumedAfterRecovery,
                "A defending field army resumes frontier deployment when its recovery window expires");
            bool capturedFrontierRecovery = false;
            if (playerWarDeclared && playerWarDefender != null && playerWarCapital != null)
            {
                PrototypeTerritoryTile displacedTile = null;
                for (int i = 0; i < playerWarTerritory.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = playerWarTerritory.tiles[i];
                    if (candidate == null || candidate.ownerFactionId != "AI_001" ||
                        candidate.isCapital ||
                        !playerWarTerritory.IsTileBorderingFaction("AI_001", "PLAYER",
                            candidate.x, candidate.z) ||
                        !playerWarTerritory.CanTransferBorderTile("AI_001", "PLAYER",
                            candidate.x, candidate.z)) continue;
                    displacedTile = candidate;
                    break;
                }
                if (displacedTile != null)
                {
                    playerWarDefender.tileX = playerWarCapital.x;
                    playerWarDefender.tileZ = playerWarCapital.z;
                    playerWarArmies.RetreatArmyFromCapturedTile(playerWarTerritory, playerWarHierarchy,
                        "AI_001", displacedTile.x, displacedTile.z);
                    bool remoteArmyStayedPut = playerWarDefender.tileX == playerWarCapital.x &&
                        playerWarDefender.tileZ == playerWarCapital.z;
                    playerWarDefender.tileX = displacedTile.x;
                    playerWarDefender.tileZ = displacedTile.z;
                    bool tileCaptured = playerWarTerritory.TryTransferBorderTile(
                        "AI_001", "PLAYER", displacedTile.x, displacedTile.z);
                    if (tileCaptured)
                    {
                        playerWarArmies.RetreatArmyFromCapturedTile(playerWarTerritory,
                            playerWarHierarchy, "AI_001", displacedTile.x, displacedTile.z);
                        PrototypeTerritoryTile retreatTile = playerWarTerritory.GetTile(
                            playerWarDefender.tileX, playerWarDefender.tileZ);
                        capturedFrontierRecovery = remoteArmyStayedPut &&
                            retreatTile != null && retreatTile.ownerFactionId == "AI_001" &&
                            playerWarDefender.order == PrototypeCampaignArmyOrder.Regroup &&
                            playerWarDefender.lastBattleTurn == playerWarTerritory.turn &&
                            playerWarDefender.cooldownUntilTurn > playerWarTerritory.turn;
                    }
                }
            }
            Check(capturedFrontierRecovery,
                "An AI field army retreats to friendly land and recovers after the player captures its position");

            bool capturedVassalFrontierRecovery = false;
            if (playerWarDeclared && playerWarDefender != null)
            {
                PrototypeFaction capturedVassal = playerWarHierarchy.Find("AI_002");
                PrototypeTerritoryTile vassalFrontier = null;
                for (int i = 0; i < playerWarTerritory.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = playerWarTerritory.tiles[i];
                    if (candidate == null || candidate.ownerFactionId != "AI_001" ||
                        candidate.isCapital ||
                        !playerWarTerritory.IsTileBorderingFaction("AI_001", "PLAYER",
                            candidate.x, candidate.z)) continue;
                    vassalFrontier = candidate;
                    break;
                }
                if (capturedVassal != null && vassalFrontier != null)
                {
                    string oldOverlord = capturedVassal.overlordId;
                    string oldOwner = vassalFrontier.ownerFactionId;
                    int oldX = playerWarDefender.tileX, oldZ = playerWarDefender.tileZ;
                    int oldCooldown = playerWarDefender.cooldownUntilTurn;
                    int oldBattleTurn = playerWarDefender.lastBattleTurn;
                    PrototypeCampaignArmyOrder oldOrder = playerWarDefender.order;
                    capturedVassal.overlordId = "AI_001";
                    vassalFrontier.ownerFactionId = "AI_002";
                    playerWarDefender.tileX = vassalFrontier.x;
                    playerWarDefender.tileZ = vassalFrontier.z;
                    vassalFrontier.ownerFactionId = "PLAYER";
                    playerWarArmies.RetreatArmyFromCapturedTile(playerWarTerritory,
                        playerWarHierarchy, "AI_002", vassalFrontier.x, vassalFrontier.z);
                    PrototypeTerritoryTile sovereignRetreatTile = playerWarTerritory.GetTile(
                        playerWarDefender.tileX, playerWarDefender.tileZ);
                    capturedVassalFrontierRecovery = sovereignRetreatTile != null &&
                        !string.IsNullOrEmpty(sovereignRetreatTile.ownerFactionId) &&
                        playerWarHierarchy.GetPoliticalRoot(sovereignRetreatTile.ownerFactionId) == "AI_001" &&
                        playerWarDefender.order == PrototypeCampaignArmyOrder.Regroup &&
                        playerWarDefender.cooldownUntilTurn > playerWarTerritory.turn;
                    vassalFrontier.ownerFactionId = oldOwner;
                    capturedVassal.overlordId = oldOverlord;
                    playerWarDefender.tileX = oldX;
                    playerWarDefender.tileZ = oldZ;
                    playerWarDefender.cooldownUntilTurn = oldCooldown;
                    playerWarDefender.lastBattleTurn = oldBattleTurn;
                    playerWarDefender.order = oldOrder;
                }
            }
            Check(capturedVassalFrontierRecovery,
                "Capturing a vassal-held frontier retreats the sovereign field army within the remaining realm");

            var simulation = new PrototypeAiNationSimulation();
            simulation.Initialize(hierarchy);
            PrototypeAiNationState resourceProbe = null;
            for (int i = 0; i < simulation.Nations.Count; i++)
                if (simulation.Nations[i] != null && simulation.Nations[i].factionId == "AI_001")
                    resourceProbe = simulation.Nations[i];
            if (resourceProbe != null) resourceProbe.wood = int.MaxValue - 2;
            bool treasurySaturates = resourceProbe != null && simulation.AddResources("AI_001",
                new PrototypeResourceBundle { wood = 10 }) && resourceProbe.wood == int.MaxValue;
            Check(treasurySaturates,
                "AI treasury transfers saturate at the resource limit without wrapping negative");
            if (!treasurySaturates) return;
            for (int i = 0; i < simulation.Nations.Count; i++)
            {
                PrototypeAiNationState nation = simulation.Nations[i];
                nation.spearmen = nation.factionId == "AI_001" ? 100 : 10;
                nation.archers = 0;
                nation.cavalry = 0;
            }
            var wars = new PrototypeWarSystem();
            bool campaignWarDeclared = wars.DeclareWar(
                hierarchy, territory, "AI_001", "AI_002", 0, out reason);
            Check(campaignWarDeclared, "Adjacent sovereigns can enter a campaign war");
            if (!campaignWarDeclared) return;

            var armies = new PrototypeCampaignArmySystem();
            armies.Initialize(hierarchy, territory);
            List<PrototypeCampaignBattleResult> battles = new List<PrototypeCampaignBattleResult>();
            int firstBattleTurn = 0;
            // Armies begin at their capital settlement, not magically on the border.
            // Advance the campaign clock until the deterministic march reaches contact.
            for (int turn = 1; turn <= 24 && firstBattleTurn == 0; turn++)
            {
                List<PrototypeCampaignBattleResult> hourly = armies.AdvanceHour(
                    hierarchy, territory, simulation.Nations, wars, turn);
                bool attackerWonThisHour = false;
                for (int battleIndex = 0; battleIndex < hourly.Count; battleIndex++)
                    if (hourly[battleIndex].winner == "attacker")
                    { attackerWonThisHour = true; break; }
                if (!attackerWonThisHour) continue;
                battles = hourly;
                firstBattleTurn = turn;
            }
            bool battleResolved = battles.Count == 1 && battles[0].winner == "attacker";
            Check(battleResolved, "AI armies march from their capital to the frontier and resolve a deterministic battle");
            if (!battleResolved) return;
            bool frontierCaptured = false;
            int capturedX = -1, capturedZ = -1;
            int assaultBattles = battles.Count;
            for (int turn = firstBattleTurn + 1; turn <= 100 && !frontierCaptured; turn++)
            {
                List<PrototypeCampaignBattleResult> hourlyBattles = armies.AdvanceHour(
                    hierarchy, territory, simulation.Nations, wars, turn);
                assaultBattles += hourlyBattles.Count;
                for (int battle = 0; battle < hourlyBattles.Count; battle++)
                {
                    if (!hourlyBattles[battle].territoryCaptured) continue;
                    frontierCaptured = true;
                    capturedX = hourlyBattles[battle].capturedX;
                    capturedZ = hourlyBattles[battle].capturedZ;
                    break;
                }
            }
            PrototypeTerritoryTile capturedTile = frontierCaptured
                ? territory.GetTile(capturedX, capturedZ) : null;
            Check(frontierCaptured && capturedTile != null &&
                capturedTile.ownerFactionId == "AI_001" && !capturedTile.isCapital &&
                territory.HasValidTerritoryOwnership(),
                "A victorious army completes the assault, breaks the garrison and captures a connected non-capital border tile after loyalty reaches zero (battles " +
                assaultBattles + ", captured " + frontierCaptured + ")");
            PrototypeWarRecord campaignWar = wars.GetActiveWar("AI_001", "AI_002");
            Check(campaignWar != null && campaignWar.warScore >= 10,
                "Campaign battle and territorial results accumulate war score");
            if (campaignWar == null) return;

            // Advance the front once more after the first successful capture. The
            // attacker must remain on realm-owned land and the displaced defender
            // must be repositioned inside its remaining realm before the next front
            // movement/battle cycle can continue.
            armies.AdvanceHour(hierarchy, territory, simulation.Nations, wars, 101);
            PrototypeCampaignArmyState attackerAfterCapture = armies.FindArmy("AI_001");
            PrototypeCampaignArmyState defenderAfterCapture = armies.FindArmy("AI_002");
            PrototypeTerritoryTile attackerStation = attackerAfterCapture == null ? null :
                territory.GetTile(attackerAfterCapture.tileX, attackerAfterCapture.tileZ);
            PrototypeTerritoryTile defenderStation = defenderAfterCapture == null ? null :
                territory.GetTile(defenderAfterCapture.tileX, defenderAfterCapture.tileZ);
            bool attackerRemainsInRealm = attackerStation != null &&
                hierarchy.GetPoliticalRoot(attackerStation.ownerFactionId) == "AI_001";
            bool defenderRetreatsWithinRealm = defenderStation != null &&
                hierarchy.GetPoliticalRoot(defenderStation.ownerFactionId) == "AI_002" &&
                (defenderAfterCapture.tileX != capturedX || defenderAfterCapture.tileZ != capturedZ);
            Check(attackerRemainsInRealm && defenderRetreatsWithinRealm &&
                armies.GetArmyIntegrityIssues(hierarchy, territory).Count == 0,
                "After a frontier capture, the attacker continues from its new border and the defender retreats to valid remaining realm territory");

            var saved = armies.CreateSaveCopy();
            var restored = new PrototypeCampaignArmySystem();
            Check(restored.Restore(saved, hierarchy, territory) &&
                restored.Armies.Count == hierarchy.Factions.Count - 1,
                "AI army positions and orders survive save and restore");

            var supportHierarchy = new PrototypeFactionHierarchy();
            supportHierarchy.CreateStartingFactions(45);
            var supportIds = new List<string>();
            for (int i = 0; i < supportHierarchy.Factions.Count; i++)
                supportIds.Add(supportHierarchy.Factions[i].factionId);
            var supportTerritory = new PrototypeTerritoryWorld();
            bool supportFrontPrepared = supportTerritory.Generate(width, height, 77392, supportIds, land, terrain) &&
                PrepareBorder(supportTerritory, "AI_001", "AI_002");
            Check(supportFrontPrepared, "Joint-attack test frontier generates with connected realms");
            if (!supportFrontPrepared) return;
            supportHierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            int score;
            var vassalTerms = new PrototypeVassalRecord {
                vassalId="AI_003", policy=PrototypeTributePolicy.Generous, discontent=0,
                powerRatio=10f, hasExistingOverlord=false, overlordPrestigeHigher=true,
                isAdjacent=true, sharesEnemy=false, warPressure=0f
            };
            bool supportVassalAccepted = supportHierarchy.TryAcceptVassal(
                "AI_001", "AI_003", vassalTerms, out score, out reason);
            Check(supportVassalAccepted, "Grand Lord accepts a direct vassal for joint operations");
            if (!supportVassalAccepted) return;
            var supportSimulation = new PrototypeAiNationSimulation();
            supportSimulation.Initialize(supportHierarchy);
            for (int i = 0; i < supportSimulation.Nations.Count; i++)
            {
                PrototypeAiNationState nation = supportSimulation.Nations[i];
                nation.spearmen = nation.factionId == "AI_001" ? 10 :
                    nation.factionId == "AI_002" ? 20 : nation.factionId == "AI_003" ? 100 : 10;
                nation.archers = 0; nation.cavalry = 0;
                nation.rams = nation.factionId == "AI_003" ? 30 : 0;
                nation.catapults = nation.factionId == "AI_003" ? 20 : 0;
            }
            var supportWars = new PrototypeWarSystem();
            bool supportWarDeclared = supportWars.DeclareWar(supportHierarchy, supportTerritory,
                "AI_001", "AI_002", 0, out reason);
            Check(supportWarDeclared, "Overlord can open a border war");
            if (!supportWarDeclared) return;
            var supportArmies = new PrototypeCampaignArmySystem();
            supportArmies.Initialize(supportHierarchy, supportTerritory);
            PrototypeAiNationState dispatchedVassalNation = supportSimulation.Nations[2];
            int vassalTroopsBeforeBattle = dispatchedVassalNation.spearmen +
                dispatchedVassalNation.archers + dispatchedVassalNation.cavalry +
                dispatchedVassalNation.rams + dispatchedVassalNation.catapults;
            List<PrototypeCampaignBattleResult> supportBattles =
                new List<PrototypeCampaignBattleResult>();
            int supportBattleTurn = 0;
            // Both sovereign armies begin at their own capitals. Advance the campaign
            // clock until they reach the prepared frontier instead of expecting a
            // battle before either army has marched.
            for (int turn = 1; turn <= 24 && supportBattleTurn == 0; turn++)
            {
                List<PrototypeCampaignBattleResult> hourlySupportBattles =
                    supportArmies.AdvanceHour(supportHierarchy, supportTerritory,
                        supportSimulation.Nations, supportWars, turn);
                for (int battleIndex = 0; battleIndex < hourlySupportBattles.Count; battleIndex++)
                {
                    PrototypeCampaignBattleResult hourlyBattle = hourlySupportBattles[battleIndex];
                    if (hourlyBattle.winner != "attacker" ||
                        hourlyBattle.supportingVassals != 1) continue;
                    supportBattles = hourlySupportBattles;
                    supportBattleTurn = turn;
                    break;
                }
            }
            PrototypeCampaignArmyState vassalArmy = supportArmies.FindArmy("AI_003");
            bool vassalDispatched = supportBattleTurn > 0 && supportBattles.Count == 1 &&
                supportBattles[0].winner == "attacker" &&
                supportBattles[0].supportingVassals == 1 && vassalArmy != null &&
                vassalArmy.order == PrototypeCampaignArmyOrder.Support;
            Check(vassalDispatched, "Vassal dispatch joins the overlord's campaign battle");
            if (!vassalDispatched) return;
            Check(supportSimulation.Nations[2].spearmen < 100 &&
                supportSimulation.Nations[2].rams < 30 &&
                supportSimulation.Nations[2].catapults < 20,
                "Dispatched infantry and siege troops take proportional battle casualties");
            int vassalTroopsAfterBattle = dispatchedVassalNation.spearmen +
                dispatchedVassalNation.archers + dispatchedVassalNation.cavalry +
                dispatchedVassalNation.rams + dispatchedVassalNation.catapults;
            Check(supportBattles[0].vassalCasualties ==
                vassalTroopsBeforeBattle - vassalTroopsAfterBattle,
                "Vassal casualty report exactly matches the troops removed from the vassal's army ledger");
            Check(supportArmies.Armies.Count == supportHierarchy.Factions.Count - 1 &&
                supportArmies.GetArmyIntegrityIssues(supportHierarchy, supportTerritory).Count == 0,
                "A vassal keeps its own valid field army while serving under an overlord");
            var vassalArmySave = supportArmies.CreateSaveCopy();
            var restoredVassalArmies = new PrototypeCampaignArmySystem();
            Check(restoredVassalArmies.Restore(vassalArmySave, supportHierarchy, supportTerritory) &&
                restoredVassalArmies.FindArmy("AI_003") != null &&
                restoredVassalArmies.FindArmy("AI_003").order == PrototypeCampaignArmyOrder.Support,
                "Vassal field army and its supporting campaign order survive save and restore");

            var playerHierarchy = new PrototypeFactionHierarchy();
            playerHierarchy.CreateStartingFactions(45);
            playerHierarchy.SetFactionProgress("PLAYER", 3, 1, 300, 2, 0);
            var playerTerms = new PrototypeVassalRecord {
                vassalId="AI_001", policy=PrototypeTributePolicy.Standard, discontent=0,
                powerRatio=10f, isAdjacent=true, overlordPrestigeHigher=true
            };
            int playerAcceptance;
            bool playerVassalAccepted = playerHierarchy.TryAcceptVassal(
                "PLAYER", "AI_001", playerTerms, out playerAcceptance, out reason);
            Check(playerVassalAccepted, "Player Grand Lord can bind an AI sovereign as vassal");
            if (!playerVassalAccepted) return;
            var playerAi = new PrototypeAiNationSimulation();
            playerAi.Initialize(playerHierarchy);
            playerAi.Nations[0].spearmen = 100;
            playerAi.Nations[0].archers = 20;
            playerAi.Nations[0].cavalry = 10;
            playerAi.Nations[0].rams = 20;
            playerAi.Nations[0].catapults = 10;
            var playerArmySystem = new PrototypeCampaignArmySystem();
            playerArmySystem.Initialize(playerHierarchy, supportTerritory);
            var playerStrikeTerritory = new PrototypeTerritoryWorld();
            bool playerStrikeFrontPrepared = playerStrikeTerritory.Generate(
                width, height, 77393, ids, land, terrain) &&
                PrepareBorder(playerStrikeTerritory, "PLAYER", "AI_002");
            Check(playerStrikeFrontPrepared,
                "Player vassal-strike validation prepares a legal sovereign war frontier");
            if (!playerStrikeFrontPrepared) return;
            var playerWars = new PrototypeWarSystem();
            bool playerStrikeWarDeclared = playerWars.DeclareWar(
                playerHierarchy, playerStrikeTerritory, "PLAYER", "AI_002", 0, out reason);
            Check(playerStrikeWarDeclared,
                "Player sovereign declares the war that authorizes vassal strike support");
            if (!playerStrikeWarDeclared) return;
            List<PrototypeVassalDispatchRecord> playerDispatches;
            PrototypeForce playerSupport = playerArmySystem.PrepareVassalStrike(
                playerHierarchy, playerAi.Nations, playerWars, "PLAYER", "AI_002",
                1, supportTerritory.seed, out playerDispatches);
            Check(playerDispatches.Count == 1 && playerSupport.spearman == 25 &&
                playerSupport.ram == 5 && playerSupport.catapult == 2,
                "Player vassal strike assembles policy-scaled infantry and siege support");
            playerArmySystem.ApplyVassalStrikeLosses(playerDispatches, playerAi.Nations, playerHierarchy, 0.5f);
            Check(playerAi.Nations[0].spearmen == 87 && playerAi.Nations[0].rams == 18 &&
                playerAi.Nations[0].catapults == 9,
                "Player vassal strike casualties return to the vassal's own army");
            playerHierarchy.Find("AI_001").vassalTerms.discontent = 75;
            PrototypeForce disloyalSupport = playerArmySystem.PrepareVassalStrike(
                playerHierarchy, playerAi.Nations, playerWars, "PLAYER", "AI_002",
                2, supportTerritory.seed, out playerDispatches);
            Check(playerDispatches.Count == 0 && disloyalSupport.Total == 0,
                "Disloyal vassals refuse a player joint-strike order");

            var collapseHierarchy = new PrototypeFactionHierarchy();
            collapseHierarchy.CreateStartingFactions(45);
            collapseHierarchy.SetFactionProgress("AI_001", 3, 1, 300, 2, 0);
            collapseHierarchy.SetFactionProgress("AI_003", 3, 1, 300, 2, 0);
            PrototypeFaction directSuccessor = collapseHierarchy.Find("AI_003");
            directSuccessor.overlordId = "AI_001";
            directSuccessor.vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_003", policy = PrototypeTributePolicy.Standard,
                discontent = 12, powerRatio = 1.8f, warPressure = 10f
            };
            PrototypeFaction nestedSuccessor = collapseHierarchy.Find("AI_004");
            nestedSuccessor.overlordId = "AI_003";
            nestedSuccessor.vassalTerms = new PrototypeVassalRecord {
                vassalId = "AI_004", policy = PrototypeTributePolicy.Generous,
                discontent = 8, powerRatio = 2f, warPressure = 5f
            };
            var collapseTerritory = new PrototypeTerritoryWorld();
            bool collapseWorldReady = collapseTerritory.Generate(width, height, 99173, ids, land, terrain) &&
                PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(
                    collapseTerritory, "AI_002", "AI_001");
            Check(collapseWorldReady,
                "Faction-collapse fixture starts from a canonical world with adjacent connected realms");
            if (!collapseWorldReady) return;
            PrototypeTerritoryTile targetCapital = FindCapital(collapseTerritory, "AI_001");
            for (int i = 0; i < collapseTerritory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = collapseTerritory.tiles[i];
                if (tile == null || tile.ownerFactionId != "AI_001" || tile == targetCapital) continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
                tile.settlementId = string.Empty;
                tile.settlementTier = tile.settlementPopulation = 0;
                tile.garrisonSpearmen = tile.garrisonArchers = 0;
                tile.wallLevel = tile.buildingLevel = 0;
                tile.heirloomOwnerFactionId = string.Empty;
                tile.imperialHeirloomOwnerFactionId = string.Empty;
            }
            bool collapseSetup = targetCapital != null && collapseTerritory.HasValidTerritoryOwnership();
            Check(collapseSetup, "Defeated realm is reduced to one connected final capital");
            if (!collapseSetup) return;
            var collapseWar = new PrototypeWarSystem();
            string collapseWarReason;
            bool collapseWarDeclared = collapseWar.DeclareWar(
                collapseHierarchy, collapseTerritory, "AI_002", "AI_001", 5, out collapseWarReason);
            Check(collapseWarDeclared, "Final-capital war is declared along the connected frontier");
            if (!collapseWarDeclared) return;
            var collapseArmies = new PrototypeCampaignArmySystem();
            collapseArmies.Initialize(collapseHierarchy, collapseTerritory);
            int directVassalTilesBeforeCollapse = collapseTerritory.CountOwnedTiles("AI_003");
            int nestedVassalTilesBeforeCollapse = collapseTerritory.CountOwnedTiles("AI_004");
            bool defeatedArmyExistedBeforeCapture = collapseArmies.FindArmy("AI_001") != null;
            bool successorArmiesExistedBeforeCapture =
                collapseArmies.FindArmy("AI_003") != null &&
                collapseArmies.FindArmy("AI_004") != null;
            Check(defeatedArmyExistedBeforeCapture && successorArmiesExistedBeforeCapture,
                "The final-capital collapse fixture begins with the defeated sovereign and both vassal successor armies");
            if (!defeatedArmyExistedBeforeCapture) return;
            bool eliminatedByCapture = false;
            bool capitalCaptured = false;
            capitalCaptured = collapseTerritory.TryCaptureCapital(
                "AI_001", "AI_002", targetCapital.x, targetCapital.z, out eliminatedByCapture);
            Check(capitalCaptured && eliminatedByCapture &&
                collapseTerritory.IsFactionEliminated("AI_001") &&
                collapseTerritory.CountOwnedTiles("AI_001") == 0,
                "Capturing the last capital eliminates the sovereign without deleting its identity");
            if (!capitalCaptured || !eliminatedByCapture) return;
            var collapseDiplomacy = new PrototypeDiplomacySystem();
            List<string> collapseEvents;
            string collapseReason;
            bool politicalElimination = PrototypePoliticalTransitionSystem.TryFinalizeElimination(
                collapseHierarchy, collapseTerritory, collapseWar, collapseDiplomacy,
                collapseArmies, "AI_001", 6, out collapseEvents, out collapseReason) &&
                collapseHierarchy.Find("AI_001").isEliminated &&
                collapseTerritory.IsFactionEliminated("AI_001");
            Check(politicalElimination, "One political transition commits territorial and sovereign elimination");
            if (!politicalElimination) return;
            bool eliminatedWarClosed = collapseWar.GetActiveWar("AI_002", "AI_001") == null &&
                collapseWar.GetActiveWarForFaction(collapseHierarchy, "AI_002") == null &&
                collapseWar.CountActiveWars() == 0 &&
                collapseWar.Wars.Count == 1 &&
                collapseWar.Wars[0].outcome == PrototypeWarOutcome.AttackerVictory &&
                collapseWar.Wars[0].endedTurn == 6;
            Check(eliminatedWarClosed,
                "Faction collapse concludes the historical front, removes it from sovereign war queues, and records the elimination turn");
            Check(collapseArmies.FindArmy("AI_001") == null &&
                collapseHierarchy.Find("AI_001").overlordId == string.Empty &&
                collapseTerritory.HasValidTerritoryOwnership() &&
                collapseArmies.GetArmyIntegrityIssues(collapseHierarchy, collapseTerritory).Count == 0,
                "Faction collapse removes the pre-existing field army, releases political subordination, and leaves territory and army records valid");
            bool directVassalSucceeded = directSuccessor.IsIndependent &&
                collapseHierarchy.IsSovereign("AI_003") &&
                directSuccessor.vassalTerms == null &&
                collapseHierarchy.CountVassals("AI_003") == 1 &&
                nestedSuccessor.overlordId == "AI_003" &&
                nestedSuccessor.vassalTerms != null;
            bool successorTerritoryPreserved =
                collapseTerritory.CountOwnedTiles("AI_003") == directVassalTilesBeforeCollapse &&
                collapseTerritory.CountOwnedTiles("AI_004") == nestedVassalTilesBeforeCollapse &&
                collapseTerritory.HasValidFactionTerritory("AI_003") &&
                collapseTerritory.HasValidFactionTerritory("AI_004");
            bool successorArmiesPreserved =
                collapseArmies.FindArmy("AI_003") != null &&
                collapseArmies.FindArmy("AI_004") != null &&
                collapseArmies.GetArmyIntegrityIssues(collapseHierarchy, collapseTerritory).Count == 0;
            Check(directVassalSucceeded && successorTerritoryPreserved && successorArmiesPreserved,
                "Overlord elimination releases direct vassals as sovereigns while preserving nested vassalage, each successor realm's territory, and both campaign armies");

            var siegeHierarchy = new PrototypeFactionHierarchy();
            siegeHierarchy.CreateStartingFactions(45);
            var siegeTerritory = new PrototypeTerritoryWorld();
            bool siegeFrontPrepared = false;
            // Capital adjacency depends on the generated coastline and nearby land
            // topology. Search deterministic seeds rather than relying on one map
            // whose best connected-realm fallback may place the capitals apart.
            for (int seedOffset = 0; seedOffset < 128 && !siegeFrontPrepared; seedOffset++)
            {
                siegeFrontPrepared = siegeTerritory.Generate(
                    width, height, 99174 + seedOffset, ids, land, terrain) &&
                    PrepareCapitalFrontier(siegeTerritory, "AI_001", "AI_002");
            }
            Check(siegeFrontPrepared, "Capital siege frontier is prepared with adjacent sovereign capitals");
            if (!siegeFrontPrepared) return;
            var siegeSimulation = new PrototypeAiNationSimulation();
            siegeSimulation.Initialize(siegeHierarchy);
            for (int i = 0; i < siegeSimulation.Nations.Count; i++)
            {
                siegeSimulation.Nations[i].spearmen =
                    siegeSimulation.Nations[i].factionId == "AI_001" ? 200 : 1;
                siegeSimulation.Nations[i].archers = 0;
                siegeSimulation.Nations[i].cavalry = 0;
                siegeSimulation.Nations[i].rams =
                    siegeSimulation.Nations[i].factionId == "AI_001" ? 20 : 0;
                siegeSimulation.Nations[i].catapults =
                    siegeSimulation.Nations[i].factionId == "AI_001" ? 10 : 0;
            }
            var siegeWars = new PrototypeWarSystem();
            bool siegeWarDeclared = siegeWars.DeclareWar(
                siegeHierarchy, siegeTerritory, "AI_001", "AI_002", 0, out reason);
            Check(siegeWarDeclared, "AI can declare a capital-frontier war");
            if (!siegeWarDeclared) return;
            var siegeArmies = new PrototypeCampaignArmySystem();
            siegeArmies.Initialize(siegeHierarchy, siegeTerritory);
            int siegeCaptures = 0;
            int siegeBattlesResolved = 0;
            for (int turn = 1; turn <= 240 && !siegeTerritory.IsFactionEliminated("AI_002"); turn++)
            {
                List<PrototypeCampaignBattleResult> siegeBattles = siegeArmies.AdvanceHour(
                    siegeHierarchy, siegeTerritory, siegeSimulation.Nations, siegeWars, turn);
                siegeBattlesResolved += siegeBattles.Count;
                for (int battle = 0; battle < siegeBattles.Count; battle++)
                    if (siegeBattles[battle].territoryCaptured) siegeCaptures++;
            }
            PrototypeTerritoryTile siegeCapital = FindCapital(siegeTerritory, "AI_002");
            PrototypeCampaignArmyState siegeAttackerArmy = siegeArmies.FindArmy("AI_001");
            PrototypeCampaignArmyState siegeDefenderArmy = siegeArmies.FindArmy("AI_002");
            string siegeDiagnostic = " | captures=" + siegeCaptures +
                ", battles=" + siegeBattlesResolved +
                ", defenderTiles=" + siegeTerritory.CountOwnedTiles("AI_002") +
                ", eliminated=" + siegeTerritory.IsFactionEliminated("AI_002") +
                ", capital=" + (siegeCapital == null ? "captured/missing" :
                    siegeCapital.x + "," + siegeCapital.z + " loyalty=" + siegeCapital.loyalty +
                    " garrison=" + (siegeCapital.garrisonSpearmen + siegeCapital.garrisonArchers)) +
                ", attackerArmy=" + (siegeAttackerArmy == null ? "missing" :
                    siegeAttackerArmy.tileX + "," + siegeAttackerArmy.tileZ +
                    " cooldown=" + siegeAttackerArmy.cooldownUntilTurn) +
                ", defenderArmy=" + (siegeDefenderArmy == null ? "missing" :
                    siegeDefenderArmy.tileX + "," + siegeDefenderArmy.tileZ +
                    " cooldown=" + siegeDefenderArmy.cooldownUntilTurn);
            Check(siegeCaptures >= 4 && siegeTerritory.IsFactionEliminated("AI_002") &&
                siegeHierarchy.Find("AI_002").isEliminated &&
                siegeArmies.FindArmy("AI_002") == null &&
                siegeWars.GetActiveWar("AI_001", "AI_002") == null,
                "AI siege warfare must break garrisons, reduce capital loyalty, and conquer the entire realm" +
                siegeDiagnostic);

            var playerDefenseHierarchy = new PrototypeFactionHierarchy();
            playerDefenseHierarchy.CreateStartingFactions(45);
            var playerDefenseTerritory = new PrototypeTerritoryWorld();
            bool playerDefenseFrontPrepared = false;
            for (int seedOffset = 0; seedOffset < 128 && !playerDefenseFrontPrepared; seedOffset++)
            {
                playerDefenseFrontPrepared = playerDefenseTerritory.Generate(
                    width, height, 99175 + seedOffset, ids, land, terrain) &&
                    PrepareCapitalFrontier(playerDefenseTerritory, "AI_001", "PLAYER") &&
                    PrepareConnectedFrontier(playerDefenseTerritory, "AI_002", "AI_001") &&
                    HasSharedNonCapitalFrontier(playerDefenseTerritory, "AI_002", "AI_001");
            }
            Check(playerDefenseFrontPrepared, "AI invasion frontier is prepared against the player's capital");
            if (!playerDefenseFrontPrepared) return;
            PrototypeFaction playerDefenseVassal = playerDefenseHierarchy.Find("AI_002");
            if (playerDefenseVassal != null)
            {
                playerDefenseVassal.overlordId = "PLAYER";
                playerDefenseVassal.vassalTerms = new PrototypeVassalRecord {
                    vassalId = "AI_002"
                };
            }
            var playerDefenseAi = new PrototypeAiNationSimulation();
            playerDefenseAi.Initialize(playerDefenseHierarchy);
            playerDefenseAi.Nations[0].spearmen = 200;
            playerDefenseAi.Nations[0].archers = 0;
            playerDefenseAi.Nations[0].cavalry = 0;
            playerDefenseAi.Nations[0].rams = 20;
            playerDefenseAi.Nations[0].catapults = 10;
            var playerDefenseWars = new PrototypeWarSystem();
            bool playerDefenseWarDeclared = playerDefenseWars.DeclareWar(
                playerDefenseHierarchy, playerDefenseTerritory, "AI_001", "PLAYER", 0, out reason);
            Check(playerDefenseWarDeclared, "AI can declare a border war against the player");
            if (!playerDefenseWarDeclared) return;
            var playerDefenseArmies = new PrototypeCampaignArmySystem();
            playerDefenseArmies.Initialize(playerDefenseHierarchy, playerDefenseTerritory);
            PrototypeTerritoryTile playerDefenseCapital = FindCapital(playerDefenseTerritory, "PLAYER");
            PrototypeTerritoryTile playerFrontier = FindNearestBorderTile(
                playerDefenseTerritory, "AI_002", "AI_001", FindCapital(playerDefenseTerritory, "AI_002"));
            if (playerFrontier != null)
            {
                playerFrontier.wallLevel = 3;
                playerFrontier.buildingLevel = 2;
            }
            if (playerDefenseCapital == null || playerFrontier == null || playerDefenseVassal == null)
            {
                Check(false, "Player capital and a legal vassal frontier exist after frontier preparation");
                return;
            }
            var weakPlayerForce = new PrototypeForce { spearman=1 };
            PrototypeCampaignArmyState playerDefenseInvader = playerDefenseArmies.FindArmy("AI_001");
            int minimumFrontierMarchSteps = int.MaxValue;
            int invaderOwnedTiles = playerDefenseTerritory.CountOwnedTiles("AI_001");
            if (playerDefenseInvader != null)
            {
                for (int i = 0; i < playerDefenseTerritory.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = playerDefenseTerritory.tiles[i];
                    if (candidate == null || candidate.ownerFactionId != "AI_001" ||
                        (candidate.isCapital && invaderOwnedTiles > 1) ||
                        !PrototypeCampaignArmySystem.IsTileBorderingPoliticalRealm(
                            playerDefenseTerritory, playerDefenseHierarchy, "PLAYER",
                            candidate.x, candidate.z)) continue;
                    int distance = Mathf.Abs(candidate.x - playerDefenseInvader.tileX) +
                        Mathf.Abs(candidate.z - playerDefenseInvader.tileZ);
                    minimumFrontierMarchSteps = Mathf.Min(minimumFrontierMarchSteps, distance);
                }
            }
            List<PrototypeCampaignBattleResult> playerDefenseBattles =
                new List<PrototypeCampaignBattleResult>();
            int firstDefenseBattleTurn = -1;
            for (int turn = 1; turn <= 64; turn++)
            {
                playerDefenseBattles = playerDefenseArmies.AdvancePlayerDefenseHour(
                    playerDefenseHierarchy, playerDefenseTerritory, playerDefenseAi.Nations,
                    playerDefenseWars, turn, weakPlayerForce,
                    playerFrontier.x, playerFrontier.z);
                if (playerDefenseBattles.Count > 0)
                {
                    firstDefenseBattleTurn = turn;
                    break;
                }
            }
            bool frontlineGarrisonDamaged = HasDamagedBorderTile(
                playerDefenseTerritory, "AI_002", "AI_001");
            PrototypeTerritoryTile invaderFrontTile = playerDefenseInvader == null ? null :
                playerDefenseTerritory.GetTile(playerDefenseInvader.tileX, playerDefenseInvader.tileZ);
            bool invaderReachedFront = invaderFrontTile != null &&
                invaderFrontTile.ownerFactionId == "AI_001" &&
                PrototypeCampaignArmySystem.IsTileBorderingPoliticalRealm(
                    playerDefenseTerritory, playerDefenseHierarchy, "PLAYER",
                    playerDefenseInvader.tileX, playerDefenseInvader.tileZ);
            bool firstDefenseBattleValid = firstDefenseBattleTurn > 0 &&
                firstDefenseBattleTurn >= minimumFrontierMarchSteps &&
                playerDefenseBattles.Count == 1 && playerDefenseBattles[0].playerArmyEngaged &&
                !playerDefenseBattles[0].territoryCaptured && invaderReachedFront &&
                frontlineGarrisonDamaged &&
                !playerDefenseTerritory.IsFactionEliminated("PLAYER") &&
                (playerDefenseBattles[0].siegeWallDamage > 0 ||
                 playerDefenseBattles[0].siegeBuildingDamage > 0);
            Check(firstDefenseBattleValid,
                "An invading army marches to a player's vassal frontier before engaging its garrison");
            if (!firstDefenseBattleValid) return;

            if (playerDefenseBattles.Count > 0)
                weakPlayerForce.ApplyLoss(playerDefenseBattles[0].defenderLoss);
            int localGarrisonBattles = 0;
            for (int turn = firstDefenseBattleTurn + 1; turn <= 160 &&
                !playerDefenseTerritory.IsFactionEliminated("PLAYER"); turn++)
            {
                List<PrototypeCampaignBattleResult> siege = playerDefenseArmies.AdvancePlayerDefenseHour(
                    playerDefenseHierarchy, playerDefenseTerritory, playerDefenseAi.Nations,
                    playerDefenseWars, turn, weakPlayerForce,
                    playerDefenseCapital.x, playerDefenseCapital.z);
                for (int battle = 0; battle < siege.Count; battle++)
                {
                    if (!siege[battle].playerArmyEngaged) localGarrisonBattles++;
                    else weakPlayerForce.ApplyLoss(siege[battle].defenderLoss);
                }
            }
            Check(localGarrisonBattles > 0 &&
                playerDefenseTerritory.IsFactionEliminated("PLAYER") &&
                playerDefenseHierarchy.Find("PLAYER").isEliminated &&
                playerDefenseWars.GetActiveWar("AI_001", "PLAYER") == null,
                "AI armies can march, reduce local settlement garrisons, and eventually eliminate a realm");
            var positionHierarchy = new PrototypeFactionHierarchy();
            positionHierarchy.CreateStartingFactions(45);
            var positionTerritory = new PrototypeTerritoryWorld();
            bool positionWorldReady = positionTerritory.Generate(width, height, 99176, ids, land, terrain);
            Check(positionWorldReady, "Army-position reconciliation fixture creates a valid campaign world");
            if (!positionWorldReady) return;
            var positionArmies = new PrototypeCampaignArmySystem();
            positionArmies.Initialize(positionHierarchy, positionTerritory);
            PrototypeCampaignArmyState displacedArmy = positionArmies.FindArmy("AI_001");
            PrototypeTerritoryTile foreignTile = FindCapital(positionTerritory, "AI_002");
            if (displacedArmy == null || foreignTile == null)
            {
                Check(false, "Army-position reconciliation fixture has both sovereign armies");
                return;
            }
            displacedArmy.tileX = foreignTile.x;
            displacedArmy.tileZ = foreignTile.z;
            displacedArmy.targetFactionId = "AI_002";
            displacedArmy.order = PrototypeCampaignArmyOrder.March;
            positionArmies.ReconcilePositions(positionTerritory);
            PrototypeTerritoryTile recoveredArmyTile = positionTerritory.GetTile(
                displacedArmy.tileX, displacedArmy.tileZ);
            Check(recoveredArmyTile != null && recoveredArmyTile.ownerFactionId == "AI_001" &&
                displacedArmy.targetFactionId == string.Empty &&
                displacedArmy.order == PrototypeCampaignArmyOrder.Defend,
                "Displaced campaign army returns to nearest owned tile and clears stale orders");

            displacedArmy.targetFactionId = "AI_002";
            displacedArmy.order = PrototypeCampaignArmyOrder.March;
            positionHierarchy.Find("AI_002").overlordId = "AI_001";
            positionArmies.ReconcilePoliticalOrders(positionHierarchy,
                new PrototypeWarSystem(), positionTerritory.turn);
            PrototypeCampaignArmyState positionVassalArmy = positionArmies.FindArmy("AI_002");
            Check(displacedArmy.targetFactionId == string.Empty &&
                displacedArmy.order == PrototypeCampaignArmyOrder.Defend &&
                positionVassalArmy != null &&
                positionTerritory.GetTile(positionVassalArmy.tileX, positionVassalArmy.tileZ).ownerFactionId == "AI_002",
                "Vassalization clears sovereign war orders while preserving the vassal's own field army");

            // A sovereign field army may use a vassal's territory as a valid
            // realm station; reconciliation must not eject it merely because
            // the physical tile owner differs from the sovereign ID.
            displacedArmy.tileX = foreignTile.x;
            displacedArmy.tileZ = foreignTile.z;
            positionArmies.ReconcilePositions(positionTerritory, positionHierarchy);
            PrototypeTerritoryTile realmStation = positionTerritory.GetTile(
                displacedArmy.tileX, displacedArmy.tileZ);
            Check(realmStation != null && realmStation.ownerFactionId == "AI_002" &&
                positionHierarchy.GetPoliticalRoot(realmStation.ownerFactionId) == "AI_001",
                "Sovereign field army remains stationed on valid vassal-held realm territory");

            positionHierarchy.Find("AI_002").overlordId = string.Empty;
            for (int tileIndex = 0; tileIndex < positionTerritory.tiles.Count; tileIndex++)
            {
                PrototypeTerritoryTile tile = positionTerritory.tiles[tileIndex];
                if (tile == null || tile.ownerFactionId != "AI_001") continue;
                tile.ownerFactionId = string.Empty;
                tile.isCapital = false;
            }
            positionArmies.ReconcilePositions(positionTerritory, positionHierarchy);
            Check(positionArmies.FindArmy("AI_001") == null,
                "Campaign army with no remaining owned territory is removed instead of remaining orphaned");

            var collapseRestore = new PrototypeTerritoryWorld();
            Check(collapseRestore.Restore(collapseTerritory.width, collapseTerritory.height,
                collapseTerritory.seed, collapseTerritory.turn, collapseTerritory.factionIds,
                collapseTerritory.CreateSaveCopy(), collapseTerritory.CreateEliminatedFactionSaveCopy()) &&
                collapseRestore.IsFactionEliminated("AI_001"),
                "Elimination state survives territory save and restore");
            var hierarchyRestore = new PrototypeFactionHierarchy();
            Check(hierarchyRestore.Restore(collapseHierarchy.CreateSaveCopy()) &&
                hierarchyRestore.Find("AI_001").isEliminated,
                "Elimination state survives political save and restore");
        }

        private static PrototypeTerritoryTile FindNearestBorderTile(
            PrototypeTerritoryWorld world, string factionId, string enemyId,
            PrototypeTerritoryTile origin)
        {
            if (world == null || origin == null) return null;
            PrototypeTerritoryTile best = null;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId || tile.isCapital ||
                    !tile.isLand) continue;
                bool bordersEnemy =
                    (world.GetTile(tile.x - 1, tile.z) != null &&
                        world.GetTile(tile.x - 1, tile.z).ownerFactionId == enemyId) ||
                    (world.GetTile(tile.x + 1, tile.z) != null &&
                        world.GetTile(tile.x + 1, tile.z).ownerFactionId == enemyId) ||
                    (world.GetTile(tile.x, tile.z - 1) != null &&
                        world.GetTile(tile.x, tile.z - 1).ownerFactionId == enemyId) ||
                    (world.GetTile(tile.x, tile.z + 1) != null &&
                        world.GetTile(tile.x, tile.z + 1).ownerFactionId == enemyId);
                if (!bordersEnemy) continue;
                int distance = Mathf.Abs(tile.x - origin.x) + Mathf.Abs(tile.z - origin.z);
                if (distance >= bestDistance) continue;
                best = tile;
                bestDistance = distance;
            }
            return best;
        }

        private static bool HasDamagedBorderTile(
            PrototypeTerritoryWorld world, string defenderId, string attackerId)
        {
            if (world == null) return false;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile.ownerFactionId != defenderId || tile.isCapital ||
                    tile.loyalty >= 100 ||
                    tile.garrisonSpearmen + tile.garrisonArchers > 0) continue;
                bool bordersAttacker =
                    (world.GetTile(tile.x - 1, tile.z) != null &&
                        world.GetTile(tile.x - 1, tile.z).ownerFactionId == attackerId) ||
                    (world.GetTile(tile.x + 1, tile.z) != null &&
                        world.GetTile(tile.x + 1, tile.z).ownerFactionId == attackerId) ||
                    (world.GetTile(tile.x, tile.z - 1) != null &&
                        world.GetTile(tile.x, tile.z - 1).ownerFactionId == attackerId) ||
                    (world.GetTile(tile.x, tile.z + 1) != null &&
                        world.GetTile(tile.x, tile.z + 1).ownerFactionId == attackerId);
                if (bordersAttacker) return true;
            }
            return false;
        }

        private static bool HasSharedNonCapitalFrontier(PrototypeTerritoryWorld world,
            string factionA, string factionB)
        {
            if (world == null || world.tiles == null) return false;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || !tile.isLand || tile.isCapital ||
                    tile.ownerFactionId != factionA) continue;
                PrototypeTerritoryTile[] neighbors = {
                    world.GetTile(tile.x - 1, tile.z),
                    world.GetTile(tile.x + 1, tile.z),
                    world.GetTile(tile.x, tile.z - 1),
                    world.GetTile(tile.x, tile.z + 1)
                };
                for (int n = 0; n < neighbors.Length; n++)
                {
                    PrototypeTerritoryTile neighbor = neighbors[n];
                    if (neighbor != null && neighbor.isLand && !neighbor.isCapital &&
                        neighbor.ownerFactionId == factionB) return true;
                }
            }
            return false;
        }

        // Adds a connected neutral-land corridor from a faction's existing realm
        // to a non-capital tile bordering the opposing realm. Military frontiers
        // are not required to be immediately transferable as peace concessions.
        private static bool PrepareConnectedFrontier(PrototypeTerritoryWorld world,
            string factionId, string enemyId)
        {
            if (world == null || world.tiles == null ||
                string.IsNullOrEmpty(factionId) || string.IsNullOrEmpty(enemyId) ||
                factionId == enemyId) return false;

            int count = world.tiles.Count;
            var visited = new bool[count];
            var previous = new int[count];
            for (int i = 0; i < count; i++) previous[i] = -2;
            var queue = new Queue<int>();

            for (int i = 0; i < count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                visited[i] = true;
                previous[i] = -1;
                queue.Enqueue(i);
            }
            if (queue.Count == 0) return false;

            int goal = -1;
            while (queue.Count > 0 && goal < 0)
            {
                int index = queue.Dequeue();
                PrototypeTerritoryTile current = world.tiles[index];
                PrototypeTerritoryTile[] neighbors = {
                    world.GetTile(current.x - 1, current.z),
                    world.GetTile(current.x + 1, current.z),
                    world.GetTile(current.x, current.z - 1),
                    world.GetTile(current.x, current.z + 1)
                };
                for (int n = 0; n < neighbors.Length; n++)
                {
                    PrototypeTerritoryTile candidate = neighbors[n];
                    if (candidate == null) continue;
                    int next = candidate.z * world.width + candidate.x;
                    if (visited[next] || !candidate.isLand ||
                        !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                        candidate.isCapital) continue;

                    visited[next] = true;
                    previous[next] = index;
                    if (BordersFaction(world, candidate, enemyId))
                    {
                        goal = next;
                        break;
                    }
                    queue.Enqueue(next);
                }
            }
            if (goal < 0) return false;

            int cursor = goal;
            while (cursor >= 0 && previous[cursor] != -1)
            {
                PrototypeTerritoryTile tile = world.tiles[cursor];
                tile.ownerFactionId = factionId;
                tile.claimedTurn = world.turn;
                tile.loyalty = 100;
                cursor = previous[cursor];
            }
            return HasSharedNonCapitalFrontier(world, factionId, enemyId) &&
                world.HasValidTerritoryOwnership();
        }

        private static bool BordersFaction(PrototypeTerritoryWorld world,
            PrototypeTerritoryTile tile, string factionId)
        {
            if (world == null || tile == null) return false;
            PrototypeTerritoryTile neighbor;
            neighbor = world.GetTile(tile.x - 1, tile.z);
            if (neighbor != null && neighbor.isLand && !neighbor.isCapital &&
                neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x + 1, tile.z);
            if (neighbor != null && neighbor.isLand && !neighbor.isCapital &&
                neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x, tile.z - 1);
            if (neighbor != null && neighbor.isLand && !neighbor.isCapital &&
                neighbor.ownerFactionId == factionId) return true;
            neighbor = world.GetTile(tile.x, tile.z + 1);
            return neighbor != null && neighbor.isLand && !neighbor.isCapital &&
                neighbor.ownerFactionId == factionId;
        }

        private static bool PrepareCapitalFrontier(PrototypeTerritoryWorld world,
            string attacker, string defender)
        {
            if (world == null ||
                !PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(world, attacker, defender))
                return false;

            // The world generator intentionally spaces sovereign capitals apart.
            // A siege regression needs an adjacent capital pair, so promote a legal
            // adjacent border settlement pair in this isolated fixture rather than
            // relying on a rare random seed to place the generated capitals together.
            PrototypeTerritoryTile attackerBorder = null;
            PrototypeTerritoryTile defenderBorder = null;
            for (int i = 0; i < world.tiles.Count && attackerBorder == null; i++)
            {
                PrototypeTerritoryTile a = world.tiles[i];
                if (a == null || a.ownerFactionId != attacker || !a.isLand) continue;
                for (int j = 0; j < world.tiles.Count; j++)
                {
                    PrototypeTerritoryTile d = world.tiles[j];
                    if (d == null || d.ownerFactionId != defender || !d.isLand) continue;
                    if (Mathf.Abs(a.x - d.x) + Mathf.Abs(a.z - d.z) != 1) continue;
                    attackerBorder = a;
                    defenderBorder = d;
                    break;
                }
            }
            if (attackerBorder == null || defenderBorder == null) return false;

            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = world.tiles[i];
                if (tile == null) continue;
                if (tile.ownerFactionId == attacker || tile.ownerFactionId == defender)
                    tile.isCapital = false;
            }
            attackerBorder.isCapital = true;
            defenderBorder.isCapital = true;
            if (string.IsNullOrEmpty(attackerBorder.settlementId))
                attackerBorder.settlementId = "SIEGE_CAPITAL_" + attacker;
            if (string.IsNullOrEmpty(defenderBorder.settlementId))
                defenderBorder.settlementId = "SIEGE_CAPITAL_" + defender;
            return true;
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld world, string factionId)
        {
            for (int i = 0; i < world.tiles.Count; i++)
                if (world.tiles[i] != null && world.tiles[i].isCapital &&
                    world.tiles[i].ownerFactionId == factionId) return world.tiles[i];
            return null;
        }

        private static bool PrepareBorder(PrototypeTerritoryWorld world, string attacker, string defender)
        {
            return PrototypeValidationTerritoryFactory.PrepareAdjacentRealm(world, attacker, defender);
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA CAMPAIGN ARMY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA CAMPAIGN ARMY CHECK PASSED: " + label);
        }
    }
}
