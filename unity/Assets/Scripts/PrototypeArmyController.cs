using System.Collections.Generic;
using UnityEngine;
using Eldoria;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// First field-command prototype: select an army, then issue terrain-aware move orders.
    /// A* routes across the generated terrain and avoids water and excessively steep cells.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeArmyController : MonoBehaviour
    {
        [Min(1f)] public float moveSpeed = 8f;
        [Min(1f)] public float selectionRadius = 5.5f;
        [Range(24, 120)] public int pathGridResolution = 60;
        [Min(0f)] public float maxWalkableSlope = 0.82f;
        public Camera worldCamera;
        public WorldPrototypeBootstrap worldBootstrap;
        private PrototypeScreenRouter screenRouter;
        private PrototypeGameSession gameSession;

        private const float SeaLevel = 0.12f;
        private const float GroundClearance = 0.16f;
        private bool selected;
        private bool hasDestination;
        private bool hasPendingCampaignAttack;
        private int pendingCampaignAttackX;
        private int pendingCampaignAttackZ;
        // A save can be loaded before the generated terrain collider exists.
        // Keep the complete order until route reconstruction can safely run.
        private bool pendingSavedRouteRestore;
        private Vector3 pendingSavedRouteDestination;
        private bool pendingSavedRouteAttack;
        private int pendingSavedRouteTargetX;
        private int pendingSavedRouteTargetZ;
        private string status = "Select the army to begin.";
        private readonly List<Vector3> route = new List<Vector3>();
        private int routeIndex;
        private Collider terrainCollider;
        private string selectedCommand = "assault";
        private string selectedDiplomacyTarget = string.Empty;
        private enum CampaignScreenTab { Overview, Economy, Military, Diplomacy, Chronicle }
        private CampaignScreenTab activeCampaignTab = CampaignScreenTab.Overview;
        private Vector2 campaignScrollPosition;
        private float nextRealmRosterRefreshTime;
        private readonly Dictionary<string, int> realmRosterLand = new Dictionary<string, int>();
        private readonly Dictionary<string, int> realmRosterSettlements = new Dictionary<string, int>();
        private readonly Dictionary<string, int> realmRosterCapitals = new Dictionary<string, int>();
        private int realmRosterTotalOwnedLand;
        private static bool campaignStylesReady;
        private static Font campaignKoreanFont;
        private static Texture2D campaignPanelTexture, campaignAccentTexture, campaignButtonTexture, campaignButtonHoverTexture;
        private static GUIStyle campaignHeaderStyle, campaignSubheaderStyle, campaignSectionStyle;
        private static GUIStyle campaignBodyStyle, campaignMutedStyle, campaignStatusStyle;
        private static GUIStyle campaignButtonStyle, campaignTabStyle, campaignActiveTabStyle;
        private PrototypeForce playerForce = new PrototypeForce { spearman = 20, archer = 10, cavalry = 4, ram = 1, catapult = 1 };
        private readonly List<string> battleLog = new List<string>();
        private string lastBattleSummary = "No battles yet.";
        public bool IsDefeated => playerForce == null || playerForce.Total <= 0;

        public static string GetBattleRiskGuidance(string command,
            PrototypeCombatResult forecast)
        {
            string order = command ?? string.Empty;
            if (order == "raid")
                return "약탈은 자원 확보용이며 영토를 점령하지 않습니다. 점령하려면 강습을 선택하세요.";
            if (order == "skirmish")
                return "견제전은 전면 강습보다 피해를 제한하며, 수비대 사기 저하를 노립니다.";
            if (forecast.winner == "defender")
                return "위험: 현재 표시 전력 기준으로 수비 측 우세입니다. 병력을 보충하거나 견제전을 먼저 고려하세요.";
            if (forecast.attackerLoss >= 0.95f)
                return "위험: 공격군 전멸이 예상됩니다. 강습을 보류하고 병력을 보충하거나 견제전을 고려하세요.";
            if (forecast.attackerLoss >= 0.70f)
                return "주의: 공격군의 큰 피해가 예상됩니다. 공성 장비와 병력을 보강한 뒤 강습하는 편이 안전합니다.";
            if (order == "assault" && !forecast.captured)
                return "승리하더라도 현재 예상으로는 점령 조건이 충족되지 않습니다. 충성도를 낮춘 뒤 강습하세요.";
            return "현재 예상 전력으로 작전을 진행할 수 있습니다. 실제 결과는 도착 시점의 수비 상태에 따라 달라집니다.";
        }

        public static string GetPlayerNextActionGuidance(bool campaignRunning,
            bool armyDefeated, bool hasActiveWar, bool hasDiplomaticContact)
        {
            if (!campaignRunning)
                return "캠페인이 종료되었습니다. 연대기에서 최종 결과를 확인하세요.";
            if (armyDefeated)
                return "야전군이 전멸했습니다. 군사 탭에서 창병부터 모집해 군대를 재건하세요.";
            if (hasActiveWar)
                return "전쟁이 진행 중입니다. 군사 탭에서 인접 전선을 선택하고 병력 상태를 확인하세요.";
            if (hasDiplomaticContact)
                return "인접 세력과 접촉했습니다. 외교 탭에서 관계를 확인하고 전쟁 또는 협정을 결정하세요.";
            return "내정 탭에서 시설을 개선하고 자원을 확보한 뒤, 세계지도에서 인접 영토로 확장하세요.";
        }

        public bool TryIssueMoveOrder(Vector3 destination, out string reason)
        {
            if (worldBootstrap == null) worldBootstrap = FindFirstObjectByType<WorldPrototypeBootstrap>();
            if (worldBootstrap != null && !worldBootstrap.IsCampaignRunning())
            {
                reason = "The campaign has ended; field orders are disabled.";
                return false;
            }
            if (IsDefeated)
            {
                reason = "The field army has no surviving units.";
                return false;
            }
            if (float.IsNaN(destination.x) || float.IsNaN(destination.y) ||
                float.IsNaN(destination.z) || float.IsInfinity(destination.x) ||
                float.IsInfinity(destination.y) || float.IsInfinity(destination.z))
            {
                reason = "The selected destination is invalid.";
                return false;
            }
            if (terrainCollider == null) FindTerrain();
            if (terrainCollider == null || !BuildRoute(destination))
            {
                reason = "No safe land route to the selected tile.";
                return false;
            }
            pendingSavedRouteRestore = false;
            selected = true;
            hasPendingCampaignAttack = false;
            reason = "Marching to the selected friendly tile.";
            status = reason;
            return true;
        }

        public void SetCampaignPosition(Vector3 position)
        {
            transform.position = position;
            hasDestination = false;
            hasPendingCampaignAttack = false;
            pendingSavedRouteRestore = false;
            route.Clear();
            routeIndex = 0;
            status = "Army rallied at a friendly settlement.";
        }

        public void AddPlayerUnits(int spearmen, int archers, int cavalry, int rams, int catapults)
        {
            playerForce.spearman += Mathf.Max(0, spearmen);
            playerForce.archer += Mathf.Max(0, archers);
            playerForce.cavalry += Mathf.Max(0, cavalry);
            playerForce.ram += Mathf.Max(0, rams);
            playerForce.catapult += Mathf.Max(0, catapults);
        }

        public int GetStrategicMilitaryStrength()
        {
            return playerForce == null ? 0 :
                playerForce.spearman + playerForce.archer + playerForce.cavalry * 2 +
                playerForce.ram * 2 + playerForce.catapult * 3;
        }

        public PrototypeForce GetForceSnapshot()
        {
            return playerForce == null ? new PrototypeForce() : CopyForce(playerForce);
        }

        public void ApplyCampaignBattleLoss(float lossRatio, string battleSummary)
        {
            if (playerForce == null) return;
            playerForce.ApplyLoss(lossRatio);
            RecordCampaignDefenseResult((battleSummary ?? "Campaign defense resolved.") +
                " | YOUR SURVIVORS " + playerForce.Total);
        }

        public void RecordCampaignDefenseResult(string battleSummary)
        {
            lastBattleSummary = battleSummary ?? "Campaign defense resolved.";
            status = lastBattleSummary;
            battleLog.Insert(0, lastBattleSummary);
            if (battleLog.Count > 5) battleLog.RemoveAt(battleLog.Count - 1);
        }

        private void Start()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldBootstrap == null) worldBootstrap = FindFirstObjectByType<WorldPrototypeBootstrap>();
            gameSession = worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeGameSession>() : FindFirstObjectByType<PrototypeGameSession>();
            if (gameSession != null) gameSession.RefreshRuntimeReferences();
            screenRouter = gameSession != null ? gameSession.Screens : (worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeScreenRouter>() : FindFirstObjectByType<PrototypeScreenRouter>());
            FindTerrain();
        }

        public void WriteSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || playerForce == null) return;
            save.hasArmyState = true;
            save.armyPosition = transform.position;
            bool activeRoute = hasDestination && route.Count > 0 && routeIndex < route.Count;
            save.hasArmyDestination = activeRoute || pendingSavedRouteRestore;
            save.armyDestination = pendingSavedRouteRestore ? pendingSavedRouteDestination :
                activeRoute ? route[route.Count - 1] : transform.position;
            save.hasPendingCampaignAttack = save.hasArmyDestination &&
                (pendingSavedRouteRestore ? pendingSavedRouteAttack : hasPendingCampaignAttack);
            save.pendingCampaignAttackX = pendingSavedRouteRestore
                ? pendingSavedRouteTargetX : pendingCampaignAttackX;
            save.pendingCampaignAttackZ = pendingSavedRouteRestore
                ? pendingSavedRouteTargetZ : pendingCampaignAttackZ;
            save.playerSpearman = playerForce.spearman;
            save.playerArcher = playerForce.archer;
            save.playerCavalry = playerForce.cavalry;
            save.playerRam = playerForce.ram;
            save.playerCatapult = playerForce.catapult;
            save.selectedCommand = selectedCommand;
            save.lastBattleSummary = lastBattleSummary;
            save.battleLog = battleLog.ToArray();
        }

        public void ReadSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || !save.hasArmyState) return;
            playerForce = new PrototypeForce
            {
                spearman = Mathf.Max(0, save.playerSpearman),
                archer = Mathf.Max(0, save.playerArcher),
                cavalry = Mathf.Max(0, save.playerCavalry),
                ram = Mathf.Max(0, save.playerRam),
                catapult = Mathf.Max(0, save.playerCatapult)
            };
            transform.position = save.armyPosition;
            selectedCommand = save.selectedCommand == "raid" || save.selectedCommand == "skirmish" ||
                save.selectedCommand == "assault" || save.selectedCommand == "vassal_strike"
                ? save.selectedCommand : "assault";
            lastBattleSummary = string.IsNullOrEmpty(save.lastBattleSummary) ? "No battles yet." : save.lastBattleSummary;
            battleLog.Clear();
            if (save.battleLog != null)
            {
                for (int i = 0; i < save.battleLog.Length && i < 5; i++)
                    if (!string.IsNullOrEmpty(save.battleLog[i])) battleLog.Add(save.battleLog[i]);
            }
            hasDestination = false;
            hasPendingCampaignAttack = false;
            pendingSavedRouteRestore = false;
            route.Clear();
            routeIndex = 0;
            if (save.hasArmyDestination && !IsDefeated)
            {
                pendingSavedRouteRestore = true;
                pendingSavedRouteDestination = save.armyDestination;
                pendingSavedRouteAttack = save.hasPendingCampaignAttack;
                pendingSavedRouteTargetX = save.pendingCampaignAttackX;
                pendingSavedRouteTargetZ = save.pendingCampaignAttackZ;
                // Always defer until Update, after world generation and ownership
                // restoration have completed, even if a terrain collider is discoverable.
                status = "Saved army order is waiting for the world to finish loading.";
            }
        }

        private bool TryResumePendingSavedRouteRestore()
        {
            bool campaignReady = !Application.isPlaying ||
                (worldBootstrap != null && worldBootstrap.IsCampaignRunning());
            return TryResumePendingSavedRouteRestore(campaignReady);
        }

        // The readiness value is explicit so the editor validation can exercise
        // route reconstruction independently from the live-world loading gate.
        private bool TryResumePendingSavedRouteRestore(bool campaignReady)
        {
            if (!pendingSavedRouteRestore || !campaignReady) return false;
            if (terrainCollider == null) FindTerrain();
            if (terrainCollider == null) return false;

            Vector3 destination = pendingSavedRouteDestination;
            bool isAttack = pendingSavedRouteAttack;
            int targetX = pendingSavedRouteTargetX;
            int targetZ = pendingSavedRouteTargetZ;
            if (!BuildRoute(destination, isAttack))
            {
                pendingSavedRouteRestore = false;
                hasDestination = false;
                hasPendingCampaignAttack = false;
                status = "Saved army destination is no longer reachable; issue a new order.";
                return false;
            }

            // Consume the pending order only after route reconstruction succeeds.
            pendingSavedRouteRestore = false;
            hasPendingCampaignAttack = isAttack;
            pendingCampaignAttackX = targetX;
            pendingCampaignAttackZ = targetZ;
            status = hasPendingCampaignAttack
                ? "Saved frontier attack restored. Resuming march."
                : "Saved army order restored. Resuming march.";
            return true;
        }

        private void FindTerrain()
        {
            GameObject terrain = GameObject.Find("Continuous Terrain");
            terrainCollider = terrain != null ? terrain.GetComponent<Collider>() : null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                SetSimulationSpeed(Time.timeScale > 0f ? 0f : 1f);
                status = Time.timeScale > 0f ? "Simulation resumed." : "Simulation paused.";
            }
            if (Input.GetKeyDown(KeyCode.F5) ||
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) &&
                Input.GetKeyDown(KeyCode.S))
            {
                if (worldBootstrap == null) worldBootstrap = FindFirstObjectByType<WorldPrototypeBootstrap>();
                status = worldBootstrap != null && worldBootstrap.SavePrototypeWorld()
                    ? "Quick save completed."
                    : "Quick save failed; previous save preserved.";
            }
            if (worldBootstrap == null) worldBootstrap = FindFirstObjectByType<WorldPrototypeBootstrap>();
            if (gameSession == null) gameSession = worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeGameSession>() : FindFirstObjectByType<PrototypeGameSession>();
            if (screenRouter == null) screenRouter = gameSession != null ? gameSession.Screens : (worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeScreenRouter>() : FindFirstObjectByType<PrototypeScreenRouter>());
            if (worldBootstrap != null && playerForce != null)
                worldBootstrap.SetPlayerFoodUpkeep(playerForce.spearman + playerForce.archer + playerForce.cavalry * 2 + playerForce.ram * 2 + playerForce.catapult * 3);
            bool armyDefeated = IsDefeated;
            if (armyDefeated)
            {
                hasDestination = false;
                hasPendingCampaignAttack = false;
                selected = false;
                status = "Your field army has been defeated. Select a friendly settlement and recruit troops to reconstitute it.";
            }
            if (worldCamera == null) worldCamera = Camera.main;
            if (terrainCollider == null) FindTerrain();
            if (pendingSavedRouteRestore) TryResumePendingSavedRouteRestore();
            if (worldBootstrap != null && !worldBootstrap.IsCampaignRunning()) return;
            bool worldMapActive = screenRouter == null || screenRouter.IsWorldMap;
            if (worldMapActive && !armyDefeated)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) { selectedCommand = "raid"; status = "Command: Raid"; }
                if (Input.GetKeyDown(KeyCode.Alpha2)) { selectedCommand = "skirmish"; status = "Command: Skirmish"; }
                if (Input.GetKeyDown(KeyCode.Alpha3)) { selectedCommand = "assault"; status = "Command: Full assault"; }
                if (Input.GetKeyDown(KeyCode.Alpha4)) { selectedCommand = "vassal_strike"; status = "Command: Vassal strike"; }
            }
            if (!worldMapActive || worldCamera == null || !Input.GetMouseButtonDown(0)) return;
            Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            if (GetCampaignPanelRect().Contains(guiMouse / PrototypeHudLayout.Scale)) return;
            PrototypeSettlementHud settlementHud = FindFirstObjectByType<PrototypeSettlementHud>();
            if (settlementHud != null && settlementHud.IsPointerOverHud(guiMouse)) return;

            Ray ray = worldCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 1000f)) return;

            PrototypeEnemyGarrison enemy = hit.collider.GetComponentInParent<PrototypeEnemyGarrison>();
            if (enemy != null && selected)
            {
                if (worldBootstrap == null)
                {
                    status = "Campaign territory data is unavailable; the garrison cannot be engaged.";
                    return;
                }

                enemy.factionId = worldBootstrap.ResolveGarrisonFactionId(enemy.factionId);
                if (!worldBootstrap.IsPlayerAtWarWith(enemy.factionId))
                {
                    status = "Declare war on " + enemy.factionId + " in Diplomacy before attacking this garrison.";
                    return;
                }

                int enemyTileX = Mathf.Clamp(
                    Mathf.FloorToInt(enemy.transform.position.x / Mathf.Max(0.2f, worldBootstrap.cellSize)),
                    0, Mathf.Max(0, worldBootstrap.GetCampaignTileWidth() - 1));
                int enemyTileZ = Mathf.Clamp(
                    Mathf.FloorToInt(enemy.transform.position.z / Mathf.Max(0.2f, worldBootstrap.cellSize)),
                    0, Mathf.Max(0, worldBootstrap.GetCampaignTileHeight() - 1));
                if (!worldBootstrap.IsPlayerBorderTile(enemy.factionId, enemyTileX, enemyTileZ))
                {
                    status = "Advance to an adjacent enemy frontier before engaging this garrison.";
                    return;
                }

                Vector3 engagementDelta = enemy.transform.position - transform.position;
                engagementDelta.y = 0f;
                float engagementRange = Mathf.Max(selectionRadius, worldBootstrap.cellSize * 1.5f);
                if (engagementDelta.sqrMagnitude > engagementRange * engagementRange)
                {
                    status = "Move the field army to this enemy frontier before engaging its garrison.";
                    return;
                }

                ResolveEncounter(enemy);
                return;
            }

            if (hit.collider == terrainCollider)
            {
                Vector3 clickedGround = hit.point;
                if (worldBootstrap != null) worldBootstrap.SelectCampaignTile(clickedGround);
                int tileX = worldBootstrap == null ? -1 :
                    Mathf.Clamp(Mathf.FloorToInt(clickedGround.x / Mathf.Max(0.2f, worldBootstrap.cellSize)),
                        0, Mathf.Max(0, worldBootstrap.GetCampaignTileWidth() - 1));
                int tileZ = worldBootstrap == null ? -1 :
                    Mathf.Clamp(Mathf.FloorToInt(clickedGround.z / Mathf.Max(0.2f, worldBootstrap.cellSize)),
                        0, Mathf.Max(0, worldBootstrap.GetCampaignTileHeight() - 1));
                string tileOwner = worldBootstrap == null ? string.Empty :
                    worldBootstrap.GetSelectedTerritoryFactionId();

                // Defeat disables field-army orders, not map inspection or settlement recovery.
                if (armyDefeated)
                {
                    status = "Your field army has been defeated. Select a friendly settlement and recruit troops to reconstitute it.";
                    return;
                }

                if (selected && !string.IsNullOrEmpty(tileOwner) && tileOwner != "PLAYER")
                {
                    if (!worldBootstrap.IsPlayerAtWarWith(tileOwner))
                    {
                        hasPendingCampaignAttack = false;
                        status = "Declare war on " + tileOwner + " in Diplomacy before attacking.";
                        return;
                    }
                    if (!worldBootstrap.IsPlayerBorderTile(tileOwner, tileX, tileZ))
                    {
                        hasPendingCampaignAttack = false;
                        status = "Advance through adjacent frontier tiles before targeting this holding.";
                        return;
                    }
                    PrototypeTerritoryTile tile = worldBootstrap.GetCampaignTile(tileX, tileZ);
                    if (tile == null || tile.ownerFactionId != tileOwner)
                    {
                        hasPendingCampaignAttack = false;
                        status = "The selected frontier holding is no longer available.";
                        return;
                    }
                    pendingCampaignAttackX = tileX;
                    pendingCampaignAttackZ = tileZ;
                    string battlePreview = BuildCampaignBattlePreview(tile, tileOwner, tileX, tileZ);
                    int armyTileX = Mathf.FloorToInt(transform.position.x / Mathf.Max(0.2f, worldBootstrap.cellSize));
                    int armyTileZ = Mathf.FloorToInt(transform.position.z / Mathf.Max(0.2f, worldBootstrap.cellSize));
                    if (armyTileX == tileX && armyTileZ == tileZ)
                    {
                        hasPendingCampaignAttack = false;
                        ResolveCampaignTileEncounter(tileX, tileZ);
                        return;
                    }
                    hasPendingCampaignAttack = true;
                    if (BuildRoute(new Vector3((tileX + 0.5f) * worldBootstrap.cellSize,
                        clickedGround.y, (tileZ + 0.5f) * worldBootstrap.cellSize), true))
                        status = battlePreview + " | Marching to the enemy frontier. Battle resolves on arrival.";
                    else
                    {
                        hasPendingCampaignAttack = false;
                        status = "No safe land route to the enemy frontier.";
                    }
                    return;
                }

                if (!selected || Vector3.Distance(new Vector3(clickedGround.x, transform.position.y, clickedGround.z), transform.position) <= selectionRadius)
                {
                    if (Vector3.Distance(new Vector3(clickedGround.x, transform.position.y, clickedGround.z), transform.position) <= selectionRadius)
                    {
                        selected = true;
                        status = "Army selected. Click friendly land to move or a hostile frontier to attack.";
                    }
                    else if (!selected) status = "Click near your army to select it.";
                    return;
                }

                hasPendingCampaignAttack = false;
                if (BuildRoute(hit.point))
                    status = "A* route found. Moving to destination.";
                else
                    status = "No safe land route to that destination.";
                return;
            }

            if (selected) status = "Orders must target visible land terrain.";
        }

        private void ResolveEncounter(PrototypeEnemyGarrison enemy)
        {
            if (enemy == null || IsDefeated) return;
            if (enemy.captured)
            {
                status = "This outpost is already under your control.";
                return;
            }
            if (enemy.defeated || enemy.force == null || enemy.force.Total <= 0)
            {
                status = "The outpost garrison is already defeated; capture its legal frontier tile to claim the territory.";
                return;
            }
            if (worldBootstrap != null)
            {
                enemy.factionId = worldBootstrap.ResolveGarrisonFactionId(enemy.factionId);
                if (!worldBootstrap.IsPlayerAtWarWith(enemy.factionId))
                {
                    status = "Declare war on " + enemy.factionId + " in Diplomacy before attacking this garrison.";
                    return;
                }
            }
            string combatTerrain = worldBootstrap != null
                ? worldBootstrap.GetCombatTerrainAt(enemy.transform.position)
                : "plains";
            PrototypeForce attackingForce = CopyForce(playerForce);
            List<PrototypeVassalDispatchRecord> vassalDispatches = null;
            int supportingVassals = 0;
            if (selectedCommand == "vassal_strike")
            {
                if (worldBootstrap == null || !worldBootstrap.CanPlayerCallVassalStrike())
                {
                    status = "A Grand Lord or King with direct vassals is required for a vassal strike.";
                    return;
                }
                PrototypeForce support = worldBootstrap.PreparePlayerVassalStrike(enemy.factionId, out vassalDispatches);
                if (vassalDispatches == null || vassalDispatches.Count == 0)
                {
                    status = "No loyal vassals answered the strike request.";
                    return;
                }
                AddForce(attackingForce, support);
                supportingVassals = vassalDispatches.Count;
            }
            PrototypeCombatResult result = PrototypeCombatRules.Resolve(
                selectedCommand == "vassal_strike" ? "assault" : selectedCommand,
                attackingForce, enemy.force, enemy.wallLevel, enemy.buildingLevel,
                enemy.loyalty, combatTerrain, true);
            playerForce.ApplyLoss(result.attackerLoss);
            if (supportingVassals > 0)
                worldBootstrap.ApplyPlayerVassalStrikeLosses(vassalDispatches, result.attackerLoss);
            enemy.force.ApplyLoss(result.defenderLoss);
            if (worldBootstrap != null && !string.IsNullOrEmpty(enemy.factionId))
            {
                int warScore = result.winner == "attacker" ? 10 : result.winner == "defender" ? -10 : 0;
                worldBootstrap.AddFactionWarScore("PLAYER", enemy.factionId, warScore);
            }
            enemy.wallLevel = Mathf.Max(0, enemy.wallLevel - result.wallReduction);
            enemy.buildingLevel = Mathf.Max(0, enemy.buildingLevel - result.buildingDamage);
            enemy.loyalty = Mathf.Clamp(enemy.loyalty + result.loyaltyDelta, 0, 100);
            enemy.defeated = enemy.force.Total <= 0;
            bool territoryCaptured = false;
            if (result.captured)
            {
                // Do not visually mark an outpost as captured unless its actual
                // territory tile was transferred by the campaign ownership rules.
                territoryCaptured = worldBootstrap == null ||
                    worldBootstrap.TryCaptureEnemyTerritory(enemy.factionId, enemy.transform.position);
                if (territoryCaptured)
                {
                    enemy.captured = true;
                    enemy.name = "Captured Outpost";
                    enemy.SetCapturedAppearance();
                }
            }

            string captureText = territoryCaptured ? " | OUTPOST CAPTURED" :
                result.captured ? " | GARRISON DEFEATED; TERRITORY NOT TRANSFERRED" : "";
            status = selectedCommand.ToUpperInvariant() + ": " + result.winner +
                     " | Our losses " + result.attackerLoss.ToString("P0") +
                     " | Enemy losses " + result.defenderLoss.ToString("P0") + captureText;
            if (enemy.defeated) status += " | Garrison defeated";

            lastBattleSummary = (territoryCaptured ? "OUTPOST CAPTURED" :
                result.captured ? "GARRISON DEFEATED; TERRITORY NOT TRANSFERRED" : "Encounter resolved") +
                " — " + selectedCommand.ToUpperInvariant() + " / " + result.winner +
                (supportingVassals > 0 ? " | VASSALS " + supportingVassals : "") +
                " | Losses " + result.attackerLoss.ToString("P0") + " : " + result.defenderLoss.ToString("P0") +
                " | Loyalty " + enemy.loyalty + " | Wall " + enemy.wallLevel + " | Building " + enemy.buildingLevel;
            battleLog.Insert(0, lastBattleSummary);
            if (battleLog.Count > 5) battleLog.RemoveAt(battleLog.Count - 1);
        }

        public void ResolveEnemyContact(PrototypeEnemyGarrison enemy)
        {
            if (enemy == null || enemy.captured || enemy.force.Total <= 0 || IsDefeated) return;
            if (worldBootstrap != null)
                enemy.factionId = worldBootstrap.ResolveGarrisonFactionId(enemy.factionId);
            PrototypeForce defendingForce = CopyForce(playerForce);
            List<PrototypeVassalDispatchRecord> defensiveVassals = null;
            int supportingVassals = 0;
            if (worldBootstrap != null && worldBootstrap.CanPlayerCallVassalStrike())
            {
                PrototypeForce support = worldBootstrap.PreparePlayerVassalStrike(enemy.factionId, out defensiveVassals);
                if (defensiveVassals != null && defensiveVassals.Count > 0)
                {
                    AddForce(defendingForce, support);
                    supportingVassals = defensiveVassals.Count;
                }
            }
            PrototypeCombatResult result = PrototypeCombatRules.Resolve(
                "assault", enemy.force, defendingForce, 0, 0, 100,
                worldBootstrap != null ? worldBootstrap.GetCombatTerrainAt(transform.position) : "plains", true);
            enemy.force.ApplyLoss(result.attackerLoss);
            playerForce.ApplyLoss(result.defenderLoss);
            if (supportingVassals > 0)
                worldBootstrap.ApplyPlayerVassalStrikeLosses(defensiveVassals, result.defenderLoss);
            if (worldBootstrap != null && !string.IsNullOrEmpty(enemy.factionId))
            {
                int warScore = result.winner == "attacker" ? 10 : result.winner == "defender" ? -10 : 0;
                if (warScore != 0) worldBootstrap.AddFactionWarScore(enemy.factionId, "PLAYER", warScore);
            }
            enemy.defeated = enemy.force.Total <= 0;
            status = "ENEMY ATTACK: " + result.winner + " | Our losses " +
                result.defenderLoss.ToString("P0") + " | Enemy losses " + result.attackerLoss.ToString("P0") +
                (supportingVassals > 0 ? " | VASSAL DEFENSE " + supportingVassals : "");
            lastBattleSummary = status + " | Friendly survivors " + playerForce.Total;
            battleLog.Insert(0, lastBattleSummary);
            if (battleLog.Count > 5) battleLog.RemoveAt(battleLog.Count - 1);
        }

        private bool BuildRoute(Vector3 destination, bool allowEnemyFrontier = false)
        {
            if (terrainCollider == null) return false;
            Bounds bounds = terrainCollider.bounds;
            int resolution = Mathf.Clamp(pathGridResolution, 24, 120);
            float stepX = bounds.size.x / (resolution - 1);
            float stepZ = bounds.size.z / (resolution - 1);
            int count = resolution * resolution;
            var heights = new float[count];
            var walkable = new bool[count];
            var gCost = new float[count];
            var parent = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++) { heights[i] = float.NegativeInfinity; gCost[i] = float.PositiveInfinity; parent[i] = -1; }

            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int index = z * resolution + x;
                float wx = bounds.min.x + x * stepX;
                float wz = bounds.min.z + z * stepZ;
                if (SampleGround(wx, wz, out float groundY))
                {
                    heights[index] = groundY;
                    float dx = SampleHeight(wx + stepX, wz, groundY) - groundY;
                    float dz = SampleHeight(wx, wz + stepZ, groundY) - groundY;
                    float slope = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(0.01f, Mathf.Min(stepX, stepZ));
                    bool territoryAllowed = worldBootstrap == null ||
                        worldBootstrap.IsPlayerArmyRouteTileAllowedAtWorldPosition(
                            wx, wz, allowEnemyFrontier);
                    walkable[index] = groundY > SeaLevel &&
                        slope <= maxWalkableSlope && territoryAllowed;
                }
            }

            int start = WorldToCell(transform.position, bounds, resolution);
            int goal = WorldToCell(destination, bounds, resolution);
            if (start < 0 || goal < 0 || !walkable[goal]) return false;
            // Permit the army's current cell even if its footprint lies on a narrow slope.
            walkable[start] = true;
            var open = new List<int> { start };
            gCost[start] = 0f;

            while (open.Count > 0)
            {
                int bestAt = 0;
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < open.Count; i++)
                {
                    int candidate = open[i];
                    float score = gCost[candidate] + Heuristic(candidate, goal, resolution);
                    if (score < bestScore) { bestScore = score; bestAt = i; }
                }

                int current = open[bestAt];
                open.RemoveAt(bestAt);
                if (current == goal) break;
                if (closed[current]) continue;
                closed[current] = true;
                int cx = current % resolution;
                int cz = current / resolution;

                for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oz == 0) continue;
                    int nx = cx + ox, nz = cz + oz;
                    if (nx < 0 || nz < 0 || nx >= resolution || nz >= resolution) continue;
                    int next = nz * resolution + nx;
                    if (!walkable[next] || closed[next]) continue;
                    if (ox != 0 && oz != 0 &&
                        (!walkable[cz * resolution + nx] || !walkable[nz * resolution + cx])) continue;

                    float horizontal = (ox == 0 || oz == 0) ? 1f : 1.4142f;
                    float rise = Mathf.Abs(heights[next] - heights[current]) / Mathf.Max(0.01f, Mathf.Min(stepX, stepZ));
                    float cost = horizontal * (1f + rise * 2.4f);
                    float tentative = gCost[current] + cost;
                    if (tentative >= gCost[next]) continue;
                    gCost[next] = tentative;
                    parent[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }

            if (goal != start && parent[goal] < 0) return false;
            var reversed = new List<int>();
            int cursor = goal;
            reversed.Add(cursor);
            while (cursor != start)
            {
                cursor = parent[cursor];
                if (cursor < 0 || reversed.Count > count) return false;
                reversed.Add(cursor);
            }
            reversed.Reverse();

            route.Clear();
            for (int i = 0; i < reversed.Count; i++)
            {
                int cell = reversed[i];
                int x = cell % resolution, z = cell / resolution;
                Vector3 point = new Vector3(bounds.min.x + x * stepX, heights[cell] + GroundClearance,
                    bounds.min.z + z * stepZ);
                if (i == 0 || i == reversed.Count - 1 || Vector3.Distance(route[route.Count - 1], point) >= Mathf.Min(stepX, stepZ) * 2.2f)
                    route.Add(point);
            }
            // Saved destinations already include GroundClearance. Always derive the
            // final waypoint from the exact saved X/Z and sampled terrain height. A
            // nearby grid waypoint is not an acceptable substitute: it changes the
            // serialized destination on the next save even when the route is reachable.
            float destinationGroundY = SampleGround(destination.x, destination.z, out float sampledDestinationY)
                ? sampledDestinationY : destination.y - GroundClearance;
            Vector3 exactDestination = new Vector3(
                destination.x, destinationGroundY + GroundClearance, destination.z);
            if (route.Count == 0)
                route.Add(exactDestination);
            else if (Vector3.Distance(route[route.Count - 1], exactDestination) >
                Mathf.Min(stepX, stepZ) * 1.5f)
                route.Add(exactDestination);
            else
                route[route.Count - 1] = exactDestination;
            routeIndex = route.Count > 1 ? 1 : 0;
            hasDestination = true;
            return true;
        }

        private bool SampleGround(float x, float z, out float y)
        {
            Ray ray = new Ray(new Vector3(x, terrainCollider.bounds.max.y + 50f, z), Vector3.down);
            if (terrainCollider.Raycast(ray, out RaycastHit hit, terrainCollider.bounds.size.y + 100f))
            {
                y = hit.point.y;
                return true;
            }
            y = 0f;
            return false;
        }

        private float SampleHeight(float x, float z, float fallback)
        {
            return SampleGround(x, z, out float y) ? y : fallback;
        }

        private static int WorldToCell(Vector3 point, Bounds bounds, int resolution)
        {
            if (!bounds.Contains(new Vector3(point.x, bounds.center.y, point.z))) return -1;
            float nx = Mathf.Clamp01((point.x - bounds.min.x) / Mathf.Max(0.01f, bounds.size.x));
            float nz = Mathf.Clamp01((point.z - bounds.min.z) / Mathf.Max(0.01f, bounds.size.z));
            int x = Mathf.Clamp(Mathf.RoundToInt(nx * (resolution - 1)), 0, resolution - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(nz * (resolution - 1)), 0, resolution - 1);
            return z * resolution + x;
        }

        private static float Heuristic(int a, int b, int resolution)
        {
            int dx = Mathf.Abs(a % resolution - b % resolution);
            int dz = Mathf.Abs(a / resolution - b / resolution);
            return Mathf.Max(dx, dz) + (1.4142f - 1f) * Mathf.Min(dx, dz);
        }

        private void LateUpdate()
        {
            if (!hasDestination || route.Count == 0 || routeIndex >= route.Count) return;
            if (worldBootstrap != null && !worldBootstrap.IsCampaignRunning()) return;

            Vector3 target = route[routeIndex];
            if (worldBootstrap != null)
            {
                if (!worldBootstrap.IsPlayerArmyRouteTileAllowedAtWorldPosition(
                    target.x, target.z, hasPendingCampaignAttack))
                {
                    hasDestination = false;
                    hasPendingCampaignAttack = false;
                    route.Clear();
                    routeIndex = 0;
                    status = "March halted: the route is no longer inside friendly or legally contested territory.";
                    return;
                }
                if (hasPendingCampaignAttack)
                {
                    PrototypeTerritoryTile pendingTarget = worldBootstrap.GetCampaignTile(
                        pendingCampaignAttackX, pendingCampaignAttackZ);
                    if (pendingTarget == null || worldBootstrap.IsPlayerRealmFaction(pendingTarget.ownerFactionId) ||
                        !worldBootstrap.IsPlayerAtWarWith(pendingTarget.ownerFactionId) ||
                        !worldBootstrap.IsPlayerBorderTile(pendingTarget.ownerFactionId,
                            pendingCampaignAttackX, pendingCampaignAttackZ))
                    {
                        hasDestination = false;
                        hasPendingCampaignAttack = false;
                        route.Clear();
                        routeIndex = 0;
                        status = "Attack march cancelled: the frontier is no longer a valid war target.";
                        return;
                    }
                }
            }

            Vector3 next = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
            if (SampleGround(next.x, next.z, out float groundY)) next.y = groundY + GroundClearance;
            transform.position = next;
            Vector3 flatDelta = new Vector3(target.x - next.x, 0f, target.z - next.z);
            if (flatDelta.sqrMagnitude < 0.7f * 0.7f)
            {
                routeIndex++;
                if (routeIndex >= route.Count)
                {
                    hasDestination = false;
                    status = "Army arrived.";
                    if (hasPendingCampaignAttack)
                    {
                        int targetX = pendingCampaignAttackX, targetZ = pendingCampaignAttackZ;
                        hasPendingCampaignAttack = false;
                        ResolveCampaignTileEncounter(targetX, targetZ);
                    }
                }
            }
            Vector3 direction = new Vector3(target.x - transform.position.x, 0f, target.z - transform.position.z);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
        }

        private string BuildCampaignBattlePreview(PrototypeTerritoryTile tile,
            string targetFaction, int tileX, int tileZ)
        {
            if (tile == null || worldBootstrap == null || playerForce == null)
                return "Battle orders prepared.";

            PrototypeForce enemyFieldArmy = worldBootstrap.GetCampaignArmyForceSnapshot(
                targetFaction, tileX, tileZ);
            int enemyFieldStrength = enemyFieldArmy == null ? 0 :
                enemyFieldArmy.spearman + enemyFieldArmy.archer +
                enemyFieldArmy.cavalry * 2 + enemyFieldArmy.ram * 2 +
                enemyFieldArmy.catapult * 3;
            int garrisonSpearmen = Mathf.Max(0, tile.garrisonSpearmen);
            int garrisonArchers = Mathf.Max(0, tile.garrisonArchers);
            int garrisonStrength = garrisonSpearmen + garrisonArchers;
            int friendlyStrength = GetStrategicMilitaryStrength();
            int enemyStrength = enemyFieldStrength + garrisonStrength;
            int siegeEngines = Mathf.Max(0, playerForce.ram) +
                Mathf.Max(0, playerForce.catapult);
            string siegeReadiness = tile.wallLevel >= 4 && siegeEngines == 0
                ? "HEAVY WALLS: NO SIEGE ENGINES"
                : "SIEGE ENGINES " + siegeEngines;

            PrototypeForce defenderForce = new PrototypeForce
            {
                spearman = garrisonSpearmen + (enemyFieldArmy == null ? 0 : Mathf.Max(0, enemyFieldArmy.spearman)),
                archer = garrisonArchers + (enemyFieldArmy == null ? 0 : Mathf.Max(0, enemyFieldArmy.archer)),
                cavalry = enemyFieldArmy == null ? 0 : Mathf.Max(0, enemyFieldArmy.cavalry),
                ram = enemyFieldArmy == null ? 0 : Mathf.Max(0, enemyFieldArmy.ram),
                catapult = enemyFieldArmy == null ? 0 : Mathf.Max(0, enemyFieldArmy.catapult)
            };
            string combatOrder = selectedCommand == "vassal_strike" ? "assault" : selectedCommand;
            string terrain = worldBootstrap.GetCampaignTileCombatTerrain(tileX, tileZ);
            PrototypeCombatResult forecast = PrototypeCombatRules.Resolve(
                combatOrder, playerForce, defenderForce, tile.wallLevel,
                tile.buildingLevel, tile.loyalty, terrain, garrisonStrength > 0);
            string readiness = forecast.winner == "attacker"
                ? "FORECAST FAVORS ATTACKER"
                : forecast.winner == "defender" ? "FORECAST FAVORS DEFENDER" : "FORECAST EVEN";
            string captureForecast = forecast.captured
                ? "CAPTURE CONDITIONS MET"
                : combatOrder == "assault" ? "CAPTURE NOT CONFIRMED" : "NO CAPTURE ATTEMPT";
            return "BATTLE PLAN vs " + targetFaction + " [" + (tileX + 1) + "," +
                (tileZ + 1) + "] | OUR POWER " + friendlyStrength +
                " vs LOCAL DEFENSE " + enemyStrength + " (FIELD " + enemyFieldStrength +
                " / GARRISON " + garrisonStrength + ") | TERRAIN " + terrain.ToUpperInvariant() +
                " | WALL " + Mathf.Max(0, tile.wallLevel) + " / WORKS " +
                Mathf.Max(0, tile.buildingLevel) + " / LOYALTY " +
                Mathf.Clamp(tile.loyalty, 0, 100) + " | " + siegeReadiness +
                " | EST. LOSSES US " + Mathf.RoundToInt(forecast.attackerLoss * 100f) +
                "% / THEM " + Mathf.RoundToInt(forecast.defenderLoss * 100f) +
                "% | WALL DAMAGE " + forecast.wallReduction +
                " / BUILDING DAMAGE " + forecast.buildingDamage +
                " / LOYALTY " + forecast.loyaltyDelta +
                " | " + captureForecast + " | " + readiness +
                " | ORDER " + selectedCommand.ToUpperInvariant() +
                " | LOCAL FORCE ESTIMATE: VASSAL LEVIES EXCLUDED" +
                "\n전술 조언: " + GetBattleRiskGuidance(combatOrder, forecast);
        }

        private void ResolveCampaignTileEncounter(int tileX, int tileZ)
        {
            if (worldBootstrap == null || playerForce == null || IsDefeated) return;
            PrototypeTerritoryTile tile = worldBootstrap.GetCampaignTile(tileX, tileZ);
            if (tile == null || string.IsNullOrEmpty(tile.ownerFactionId) ||
                tile.ownerFactionId == "PLAYER" || !worldBootstrap.IsPlayerAtWarWith(tile.ownerFactionId) ||
                !worldBootstrap.IsPlayerBorderTile(tile.ownerFactionId, tileX, tileZ))
            {
                status = "The selected frontier is no longer a valid war target.";
                return;
            }

            string targetFaction = tile.ownerFactionId;
            PrototypeForce attackingForce = CopyForce(playerForce);
            List<PrototypeVassalDispatchRecord> vassalDispatches = null;
            int supportingVassals = 0;
            if (selectedCommand == "vassal_strike")
            {
                if (!worldBootstrap.CanPlayerCallVassalStrike())
                {
                    status = "A Grand Lord or King with direct vassals is required for a vassal strike.";
                    return;
                }
                PrototypeForce support = worldBootstrap.PreparePlayerVassalStrike(targetFaction, out vassalDispatches);
                if (vassalDispatches == null || vassalDispatches.Count == 0)
                {
                    status = "No loyal vassals answered the strike request.";
                    return;
                }
                AddForce(attackingForce, support);
                supportingVassals = vassalDispatches.Count;
            }

            PrototypeForce enemyArmyForce = worldBootstrap.GetCampaignArmyForceSnapshot(
                targetFaction, tileX, tileZ);
            PrototypeForce defenderForce = new PrototypeForce {
                spearman=tile.garrisonSpearmen + (enemyArmyForce == null ? 0 : enemyArmyForce.spearman),
                archer=tile.garrisonArchers + (enemyArmyForce == null ? 0 : enemyArmyForce.archer),
                cavalry=enemyArmyForce == null ? 0 : enemyArmyForce.cavalry,
                ram=enemyArmyForce == null ? 0 : enemyArmyForce.ram,
                catapult=enemyArmyForce == null ? 0 : enemyArmyForce.catapult
            };
            // Enemy vassals answer the sovereign's defensive war automatically,
            // matching the levy support already used in AI-vs-AI and AI-vs-player battles.
            List<PrototypeVassalDispatchRecord> enemyVassalDispatches;
            PrototypeForce enemyVassalSupport = worldBootstrap.PrepareEnemyVassalDefense(
                targetFaction, out enemyVassalDispatches);
            AddForce(defenderForce, enemyVassalSupport);
            string terrain = worldBootstrap.GetCampaignTileCombatTerrain(tileX, tileZ);
            bool assault = selectedCommand == "assault" || selectedCommand == "vassal_strike";
            PrototypeCombatResult result = PrototypeCombatRules.Resolve(
                selectedCommand == "vassal_strike" ? "assault" : selectedCommand,
                attackingForce, defenderForce, tile.wallLevel, tile.buildingLevel,
                tile.loyalty, terrain, tile.garrisonSpearmen + tile.garrisonArchers > 0);
            playerForce.ApplyLoss(result.attackerLoss);
            if (supportingVassals > 0)
                worldBootstrap.ApplyPlayerVassalStrikeLosses(vassalDispatches, result.attackerLoss);
            defenderForce.ApplyLoss(result.defenderLoss);
            int garrisonBefore = tile.garrisonSpearmen + tile.garrisonArchers;
            tile.garrisonSpearmen = Mathf.RoundToInt(tile.garrisonSpearmen * (1f - result.defenderLoss));
            tile.garrisonArchers = Mathf.RoundToInt(tile.garrisonArchers * (1f - result.defenderLoss));
            if (enemyArmyForce != null)
                worldBootstrap.ApplyCampaignArmyCasualties(targetFaction, result.defenderLoss);
            int enemyVassalCasualties = enemyVassalDispatches == null ||
                enemyVassalDispatches.Count == 0 ? 0 :
                worldBootstrap.ApplyEnemyVassalDefenseLosses(
                    enemyVassalDispatches, result.defenderLoss);
            int enemyVassalFoodSpent = 0;
            if (enemyVassalDispatches != null)
                for (int i = 0; i < enemyVassalDispatches.Count; i++)
                    if (enemyVassalDispatches[i] != null)
                        enemyVassalFoodSpent += Mathf.Max(0, enemyVassalDispatches[i].foodCost);

            int vassalSiegeWallDamage = supportingVassals > 0
                ? PrototypeCampaignArmySystem.GetSiegeWallDamage(
                    playerForce.ram, playerForce.catapult, vassalDispatches, result.attackerLoss)
                : 0;
            int vassalSiegeBuildingDamage = supportingVassals > 0
                ? PrototypeCampaignArmySystem.GetSiegeBuildingDamage(
                    playerForce.catapult, vassalDispatches, result.attackerLoss)
                : 0;
            int totalSiegeWallDamage = result.wallReduction + vassalSiegeWallDamage;
            int totalSiegeBuildingDamage = result.buildingDamage + vassalSiegeBuildingDamage;
            if (assault)
            {
                tile.wallLevel = Mathf.Max(0, tile.wallLevel - totalSiegeWallDamage);
                tile.buildingLevel = Mathf.Max(0, tile.buildingLevel - totalSiegeBuildingDamage);
            }
            if (assault || selectedCommand == "skirmish")
                tile.loyalty = Mathf.Clamp(tile.loyalty + result.loyaltyDelta, 0, 100);

            int campaignWarScore = result.winner == "attacker" ? 10 :
                result.winner == "defender" ? -10 : 0;
            worldBootstrap.AddFactionWarScore("PLAYER", targetFaction, campaignWarScore);

            string lootText = string.Empty;
            if (selectedCommand == "raid" && result.winner == "attacker")
            {
                PrototypeResourceBundle loot;
                if (worldBootstrap.TryPlunderFactionResources(targetFaction, 0.15f, out loot))
                    lootText = " | LOOT W" + loot.wood + " S" + loot.stone + " I" +
                        loot.iron + " F" + loot.food + " G" + loot.gold;
            }

            string captureText = string.Empty;
            bool captureSucceeded = false;
            if (assault && result.captured && result.winner == "attacker")
            {
                string captureMessage;
                captureSucceeded = worldBootstrap.TryCaptureCampaignTile(
                    targetFaction, tileX, tileZ, out captureMessage);
                captureText = " | " + (captureSucceeded
                    ? "CAPTURED: " : "CAPTURE BLOCKED: ") + captureMessage;
                if (captureSucceeded)
                {
                    hasDestination = false;
                    hasPendingCampaignAttack = false;
                    route.Clear();
                    routeIndex = 0;
                    float rallyX = (tileX + 0.5f) * worldBootstrap.cellSize;
                    float rallyZ = (tileZ + 0.5f) * worldBootstrap.cellSize;
                    float rallyY = SampleGround(rallyX, rallyZ, out float capturedGroundY)
                        ? capturedGroundY + GroundClearance : transform.position.y;
                    // The march already reached the captured tile. Snap the final
                    // sub-metre arrival offset to its center so the army is visibly
                    // deployed inside the new holding and can issue the next order.
                    transform.position = new Vector3(rallyX, rallyY, rallyZ);
                    selected = true;
                }
            }

            worldBootstrap.SelectCampaignTile(transform.position);
            int garrisonSurvivors = tile.garrisonSpearmen + tile.garrisonArchers;
            int garrisonCasualties = Mathf.Max(0, garrisonBefore - garrisonSurvivors);
            string summary = selectedCommand.ToUpperInvariant() + " vs " + targetFaction +
                " — " + result.winner.ToUpperInvariant() +
                " / OUR LOSSES " + result.attackerLoss.ToString("P0") +
                " / GARRISON -" + garrisonCasualties + " (" + garrisonSurvivors + " REMAIN)" +
                " / GARRISON LOSSES " + result.defenderLoss.ToString("P0") +
                (totalSiegeWallDamage > 0 || totalSiegeBuildingDamage > 0
                    ? " / SIEGE -W" + totalSiegeWallDamage +
                        " -WORKS" + totalSiegeBuildingDamage +
                        (supportingVassals > 0
                            ? " (VASSAL +" + vassalSiegeWallDamage + "/+" +
                                vassalSiegeBuildingDamage + ")" : string.Empty)
                    : string.Empty) +
                (enemyVassalDispatches != null && enemyVassalDispatches.Count > 0
                    ? " / ENEMY VASSAL LEVIES " + enemyVassalDispatches.Count +
                        " / RATIONS -" + enemyVassalFoodSpent +
                        " / LEVY LOSSES -" + enemyVassalCasualties : string.Empty) +
                " / TERRAIN " + terrain.ToUpperInvariant() +
                " / LOYALTY " + tile.loyalty + lootText + captureText;
            status = summary;
            RecordCampaignDefenseResult(summary);
            worldBootstrap.RecordPlayerCampaignEvent(summary);

            if (!captureSucceeded && !IsDefeated)
            {
                hasDestination = false;
                route.Clear();
                routeIndex = 0;
                Vector3 retreat = worldBootstrap.GetNearestPlayerOwnedWorldPosition(transform.position);
                if (Vector3.Distance(retreat, transform.position) > worldBootstrap.cellSize * 0.5f && BuildRoute(retreat))
                    status += " / WITHDRAWING TO FRIENDLY LAND";
            }
        }

        private void SetCommand(string command)
        {
            selectedCommand = command;
            status = "Command selected: " + command.ToUpperInvariant() + ". Select a hostile frontier tile or garrison.";
        }

        private static PrototypeForce CopyForce(PrototypeForce source)
        {
            return new PrototypeForce {
                spearman=source.spearman, archer=source.archer, cavalry=source.cavalry,
                ram=source.ram, catapult=source.catapult
            };
        }

        private static void AddForce(PrototypeForce target, PrototypeForce addition)
        {
            if (target == null || addition == null) return;
            target.spearman += addition.spearman;
            target.archer += addition.archer;
            target.cavalry += addition.cavalry;
            target.ram += addition.ram;
            target.catapult += addition.catapult;
        }

        private void BuildIndustry(string industry)
        {
            if (worldBootstrap == null) return;
            int facilityType;
            switch (industry)
            {
                case "farm": facilityType = 0; break;
                case "lumber": facilityType = 1; break;
                case "quarry": facilityType = 2; break;
                case "mine": facilityType = 3; break;
                case "market": facilityType = 4; break;
                default: status = "Unknown settlement facility."; return;
            }
            string reason;
            bool queued = worldBootstrap.TryQueuePlayerFacilityAtSelectedSettlement(facilityType, out reason);
            status = queued ? "Construction order queued. " + reason : reason;
        }

        // Left column below the top bar, in the same scaled GUI space as PrototypeSettlementHud.
        private Rect GetCampaignPanelRect()
        {
            return PrototypeHudLayout.Current(false).leftPanel;
        }

        private static Texture2D MakeCampaignTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private static void EnsureCampaignStyles()
        {
            if (campaignStylesReady || GUI.skin == null) return;
            campaignKoreanFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 14);
            campaignPanelTexture = MakeCampaignTexture(new Color(0.035f, 0.052f, 0.068f, 0.96f));
            campaignAccentTexture = MakeCampaignTexture(new Color(0.72f, 0.54f, 0.27f, 1f));
            campaignButtonTexture = MakeCampaignTexture(new Color(0.105f, 0.14f, 0.16f, 1f));
            campaignButtonHoverTexture = MakeCampaignTexture(new Color(0.19f, 0.23f, 0.22f, 1f));
            campaignHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize=23, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleLeft };
            campaignHeaderStyle.normal.textColor = new Color(0.91f, 0.84f, 0.68f);
            campaignSubheaderStyle = new GUIStyle(GUI.skin.label) { fontSize=10, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleLeft };
            campaignSubheaderStyle.normal.textColor = new Color(0.55f, 0.65f, 0.66f);
            campaignSectionStyle = new GUIStyle(GUI.skin.label) { fontSize=14, fontStyle=FontStyle.Bold, wordWrap=true, margin=new RectOffset(0,0,10,4) };
            campaignSectionStyle.normal.textColor = new Color(0.84f, 0.72f, 0.48f);
            campaignBodyStyle = new GUIStyle(GUI.skin.label) { fontSize=12, wordWrap=true, richText=true, margin=new RectOffset(2,2,3,4) };
            campaignBodyStyle.normal.textColor = new Color(0.83f, 0.87f, 0.86f);
            campaignMutedStyle = new GUIStyle(campaignBodyStyle) { fontSize=10 };
            campaignMutedStyle.normal.textColor = new Color(0.55f, 0.65f, 0.66f);
            campaignStatusStyle = new GUIStyle(campaignBodyStyle) { fontSize=11, wordWrap=true, padding=new RectOffset(9,9,7,7) };
            campaignStatusStyle.normal.background = campaignButtonTexture;
            campaignStatusStyle.normal.textColor = new Color(0.93f, 0.86f, 0.68f);
            campaignButtonStyle = new GUIStyle(GUI.skin.button) { fontSize=11, fontStyle=FontStyle.Bold, wordWrap=true, fixedHeight=34, padding=new RectOffset(5,5,3,3) };
            campaignButtonStyle.normal.background = campaignButtonTexture;
            campaignButtonStyle.hover.background = campaignButtonHoverTexture;
            campaignButtonStyle.active.background = campaignAccentTexture;
            campaignButtonStyle.normal.textColor = new Color(0.88f, 0.90f, 0.86f);
            campaignButtonStyle.hover.textColor = Color.white;
            campaignTabStyle = new GUIStyle(campaignButtonStyle) { fixedHeight=34, fontSize=10 };
            campaignActiveTabStyle = new GUIStyle(campaignTabStyle);
            campaignActiveTabStyle.normal.background = campaignAccentTexture;
            campaignActiveTabStyle.normal.textColor = new Color(0.08f, 0.09f, 0.08f);
            if (campaignKoreanFont != null)
            {
                campaignHeaderStyle.font = campaignKoreanFont;
                campaignSubheaderStyle.font = campaignKoreanFont;
                campaignSectionStyle.font = campaignKoreanFont;
                campaignBodyStyle.font = campaignKoreanFont;
                campaignMutedStyle.font = campaignKoreanFont;
                campaignStatusStyle.font = campaignKoreanFont;
                campaignButtonStyle.font = campaignKoreanFont;
                campaignTabStyle.font = campaignKoreanFont;
                campaignActiveTabStyle.font = campaignKoreanFont;
            }
            campaignStylesReady = true;
        }

        private static void CampaignLabel(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            GUILayout.Label(PrototypeSettlementHud.LocalizeUiText(text), style, options);
        }

        private static bool CampaignButton(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            return GUILayout.Button(PrototypeSettlementHud.LocalizeUiText(text), style, options);
        }

        private void OnGUI()
        {
            if (GUI.skin == null) return;
            EnsureCampaignStyles();
            if (gameSession == null) gameSession = worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeGameSession>() : FindFirstObjectByType<PrototypeGameSession>();
            if (screenRouter == null)
                screenRouter = gameSession != null ? gameSession.Screens : (worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeScreenRouter>() : FindFirstObjectByType<PrototypeScreenRouter>());
            float guiScale = PrototypeHudLayout.Scale;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(guiScale, guiScale, 1f));
            if (screenRouter != null && screenRouter.IsWorldMap)
            {
                DrawWorldMapPanel();
                GUI.matrix = previousMatrix;
                return;
            }
            Rect panel = GetCampaignPanelRect();
            GUI.BeginGroup(panel);
            GUI.DrawTexture(new Rect(0, 0, panel.width, panel.height), campaignPanelTexture);
            GUI.DrawTexture(new Rect(0, 0, 4, panel.height), campaignAccentTexture);
            GUILayout.BeginArea(new Rect(18, 12, panel.width - 34, panel.height - 24));
            GUILayout.BeginVertical();
            CampaignLabel("내정", campaignHeaderStyle, GUILayout.Height(30));
            CampaignLabel("정착지 · 건설 · 생산 · 주둔군", campaignSubheaderStyle, GUILayout.Height(17));
            GUILayout.Space(7);
            GUI.DrawTexture(new Rect(0, 56, panel.width - 54, 2), campaignAccentTexture);
            GUILayout.Space(8);
            if (worldBootstrap != null)
            {
                CampaignLabel(worldBootstrap.GetPlayerCampaignStatusSummary(),
                    campaignStatusStyle, GUILayout.MinHeight(24));
                CampaignLabel(worldBootstrap.GetFactionHierarchySummary().Replace("\n", "   •   "),
                    campaignMutedStyle, GUILayout.MinHeight(24));
            }
            CampaignLabel(status, campaignStatusStyle, GUILayout.MinHeight(34));
            GUILayout.Space(7);
            GUILayout.BeginHorizontal();
            if (PrototypeScreenPresentation.IsDomestic(screenRouter))
            {
                if (!PrototypeScreenPresentation.CanShowDomesticTab(activeCampaignTab.ToString()))
                    activeCampaignTab = CampaignScreenTab.Overview;
                DrawCampaignTabButton("개요", CampaignScreenTab.Overview);
                DrawCampaignTabButton("경제", CampaignScreenTab.Economy);
            }
            else
            {
                if (!PrototypeScreenPresentation.CanShowWorldMapTab(activeCampaignTab.ToString()))
                    activeCampaignTab = CampaignScreenTab.Military;
                DrawCampaignTabButton("야전군", CampaignScreenTab.Military);
                DrawCampaignTabButton("외교", CampaignScreenTab.Diplomacy);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(7);
            float scrollHeight = Mathf.Max(170f, panel.height - 230f);
            campaignScrollPosition = GUILayout.BeginScrollView(campaignScrollPosition, false, true, GUILayout.Height(scrollHeight));
            switch (activeCampaignTab)
            {
                case CampaignScreenTab.Overview: DrawOverviewTab(); break;
                case CampaignScreenTab.Economy: DrawEconomyTab(); break;
                case CampaignScreenTab.Military: DrawMilitaryTab(); break;
                case CampaignScreenTab.Diplomacy: DrawDiplomacyTab(); break;
                case CampaignScreenTab.Chronicle: DrawChronicleTab(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.Space(8);
            GUI.DrawTexture(new Rect(0, 0, panel.width - 54, 1), campaignAccentTexture);
            GUILayout.Space(5);
            GUILayout.BeginHorizontal();
            CampaignLabel("WORLD  " + (Time.timeScale <= 0f ? "PAUSED" : Time.timeScale.ToString("0.#") + "x"),
                campaignMutedStyle, GUILayout.Width(95));
            if (CampaignButton("Ⅱ", campaignButtonStyle, GUILayout.Width(42))) SetSimulationSpeed(0f);
            if (CampaignButton("1x", campaignButtonStyle, GUILayout.Width(42))) SetSimulationSpeed(1f);
            if (CampaignButton("2x", campaignButtonStyle, GUILayout.Width(42))) SetSimulationSpeed(2f);
            if (CampaignButton("3x", campaignButtonStyle, GUILayout.Width(42))) SetSimulationSpeed(3f);
            // The key hint only fits in a wide panel; the top bar already carries the same controls.
            if (panel.width >= 520f)
            {
                GUILayout.FlexibleSpace();
                CampaignLabel("SPACE  PAUSE   /   F5  QUICK SAVE", campaignMutedStyle, GUILayout.Width(190));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.EndArea();
            GUI.EndGroup();
            GUI.matrix = previousMatrix;
        }

        private void DrawWorldMapPanel()
        {
            Rect panel = GetCampaignPanelRect();
            GUI.BeginGroup(panel);
            GUI.DrawTexture(new Rect(0, 0, panel.width, panel.height), campaignPanelTexture);
            GUI.DrawTexture(new Rect(0, 0, 4, panel.height), campaignAccentTexture);
            GUILayout.BeginArea(new Rect(18, 14, panel.width - 34, panel.height - 28));
            GUILayout.BeginVertical();
            CampaignLabel("세계지도", campaignHeaderStyle, GUILayout.Height(32));
            CampaignLabel("영토 · 야전군 · 전선 · 외교", campaignSubheaderStyle, GUILayout.Height(18));
            GUILayout.Space(8);
            if (worldBootstrap != null)
            {
                CampaignLabel("선택한 영토", campaignSectionStyle);
                CampaignLabel(worldBootstrap.GetSelectedTerritorySummary(), campaignBodyStyle);
                bool ownSettlement = worldBootstrap.IsPlayerRealmFaction(
                    worldBootstrap.GetSelectedTerritoryFactionId()) &&
                    worldBootstrap.GetSelectedFacilityLevel(0) >= 0;
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && ownSettlement;
                if (CampaignButton("선택한 정착지 내정 보기", campaignButtonStyle,
                    GUILayout.Height(32)))
                {
                    if (screenRouter != null) screenRouter.ShowDomestic();
                }
                GUI.enabled = previousEnabled;
            }
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            DrawCampaignTabButton("야전군", CampaignScreenTab.Military);
            DrawCampaignTabButton("외교", CampaignScreenTab.Diplomacy);
            GUILayout.EndHorizontal();
            float contentHeight = Mathf.Max(180f, panel.height - 210f);
            campaignScrollPosition = GUILayout.BeginScrollView(campaignScrollPosition,
                false, true, GUILayout.Height(contentHeight));
            if (activeCampaignTab == CampaignScreenTab.Diplomacy)
                DrawDiplomacyTab();
            else
                DrawMilitaryTab();
            GUILayout.EndScrollView();
            GUILayout.Space(6);
            CampaignLabel("지도 클릭: 영토 선택 · 아군 영토: 행군 · 적 전선: 선전포고 후 공격",
                campaignMutedStyle);
            GUILayout.EndVertical();
            GUILayout.EndArea();
            GUI.EndGroup();
        }

        private void DrawCampaignTabButton(string label, CampaignScreenTab tab)
        {
            GUIStyle style = activeCampaignTab == tab ? campaignActiveTabStyle : campaignTabStyle;
            if (CampaignButton(label, style, GUILayout.ExpandWidth(true)))
            {
                activeCampaignTab = tab;
                campaignScrollPosition = Vector2.zero;
            }
        }

        private void ShowWorldMapTab(CampaignScreenTab tab)
        {
            activeCampaignTab = tab;
            campaignScrollPosition = Vector2.zero;
            if (screenRouter != null) screenRouter.ShowWorldMap();
        }

        private void DrawOverviewTab()
        {
            CampaignLabel("처음 시작하기", campaignSectionStyle);
            if (worldBootstrap == null) { CampaignLabel("Campaign world is unavailable.", campaignBodyStyle); return; }
            List<string> activePlayerWars = worldBootstrap.GetPlayerActiveWarTargets();
            List<string> diplomaticContacts = worldBootstrap.GetPlayerAdjacentFactionIds();
            CampaignLabel("다음 행동", campaignSectionStyle);
            CampaignLabel(GetPlayerNextActionGuidance(worldBootstrap.IsCampaignRunning(),
                IsDefeated, activePlayerWars != null && activePlayerWars.Count > 0,
                diplomaticContacts != null && diplomaticContacts.Count > 0), campaignStatusStyle);
            GUILayout.BeginHorizontal();
            if (IsDefeated)
            {
                if (CampaignButton("군사 탭 · 야전군 재건", campaignButtonStyle))
                {
                    ShowWorldMapTab(CampaignScreenTab.Military);
                }
            }
            else if (activePlayerWars != null && activePlayerWars.Count > 0)
            {
                if (CampaignButton("군사 탭 · 전선 확인", campaignButtonStyle))
                {
                    ShowWorldMapTab(CampaignScreenTab.Military);
                }
            }
            else if (diplomaticContacts != null && diplomaticContacts.Count > 0)
            {
                if (CampaignButton("외교 탭 · 인접 세력", campaignButtonStyle))
                {
                    ShowWorldMapTab(CampaignScreenTab.Diplomacy);
                }
            }
            else if (CampaignButton("내정 탭 · 시설 개선", campaignButtonStyle))
            {
                activeCampaignTab = CampaignScreenTab.Economy;
                campaignScrollPosition = Vector2.zero;
            }
            if (CampaignButton("군사 탭", campaignButtonStyle))
            {
                ShowWorldMapTab(CampaignScreenTab.Military);
            }
            GUILayout.EndHorizontal();
            CampaignLabel("① 내정에서 시설을 개선하고 자원을 확보하세요. ② 외교에서 전쟁을 결정하세요. ③ 군사에서 병력을 모집·이동해 전선을 공략하세요. ④ 점령과 정착을 반복해 승리 목표를 달성하세요.", campaignMutedStyle);
            CampaignLabel("REALM STATUS", campaignSectionStyle);
            CampaignLabel(worldBootstrap.GetCampaignEndgameSummary(), campaignStatusStyle);
            CampaignLabel(worldBootstrap.GetPlayerCampaignObjectiveSummary(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetPlayerClimateCoverage(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetTerritoryWorldSummary(), campaignBodyStyle);
            CampaignLabel("SELECTED LAND  /  " + worldBootstrap.GetSelectedTerritorySummary(), campaignBodyStyle);
            CampaignLabel("MAP KEY  /  Castle: capital  •  House: settlement  •  Banner: field army  •  Colored frontier: faction border", campaignMutedStyle);
            CampaignLabel(worldBootstrap.GetFactionHierarchySummary(), campaignBodyStyle);
            DrawRealmRoster();
            CampaignLabel(worldBootstrap.GetAiNationSummary(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetWarSystemSummary() + "  •  " + worldBootstrap.GetPlayerWarSummary(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetCampaignDiagnosticsSummary(), campaignMutedStyle);
            CampaignLabel(worldBootstrap.GetPlayerVassalSummary(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetPlayerDiplomacySummary(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetCampaignArmySummary(), campaignBodyStyle);
            CampaignLabel("YOUR FIELD FORCE", campaignSectionStyle);
            CampaignLabel("Spearmen " + playerForce.spearman + "   Archers " + playerForce.archer +
                "   Cavalry " + playerForce.cavalry + "\nRams " + playerForce.ram + "   Catapults " + playerForce.catapult, campaignBodyStyle);
            CampaignLabel("SELECTED ORDER  " + selectedCommand.ToUpperInvariant(), campaignMutedStyle);
        }

        private void DrawRealmRoster()
        {
            if (worldBootstrap == null) return;
            PrototypeFactionHierarchy hierarchy = worldBootstrap.GetFactionHierarchy();
            if (hierarchy == null) return;

            if (Time.unscaledTime >= nextRealmRosterRefreshTime)
            {
                realmRosterLand.Clear();
                realmRosterSettlements.Clear();
                realmRosterCapitals.Clear();
                realmRosterTotalOwnedLand = 0;
                IReadOnlyList<PrototypeFaction> rosterFactions = hierarchy.Factions;
                for (int i = 0; i < rosterFactions.Count; i++)
                {
                    PrototypeFaction rosterFaction = rosterFactions[i];
                    if (rosterFaction == null) continue;
                    int land, settlements, capitals;
                    worldBootstrap.GetCampaignFactionTerritoryCounts(
                        rosterFaction.factionId, out land, out settlements, out capitals);
                    realmRosterLand[rosterFaction.factionId] = land;
                    realmRosterSettlements[rosterFaction.factionId] = settlements;
                    realmRosterCapitals[rosterFaction.factionId] = capitals;
                    realmRosterTotalOwnedLand += land;
                }
                nextRealmRosterRefreshTime = Time.unscaledTime + 0.5f;
            }

            GUILayout.Space(5);
            CampaignLabel("REALM ROSTER  /  LIVE TERRITORY  |  OWNED " +
                realmRosterTotalOwnedLand + " / " + worldBootstrap.GetCampaignOwnedLandCount(),
                campaignSectionStyle);
            GUILayout.BeginHorizontal();
            CampaignLabel("FACTION", campaignMutedStyle, GUILayout.Width(105f));
            CampaignLabel("RANK", campaignMutedStyle, GUILayout.Width(72f));
            CampaignLabel("POLITICAL STATUS", campaignMutedStyle, GUILayout.Width(145f));
            CampaignLabel("LAND", campaignMutedStyle, GUILayout.Width(38f));
            CampaignLabel("SITES", campaignMutedStyle, GUILayout.Width(42f));
            CampaignLabel("CAP", campaignMutedStyle, GUILayout.Width(32f));
            GUILayout.EndHorizontal();
            IReadOnlyList<PrototypeFaction> factions = hierarchy.Factions;
            for (int i = 0; i < factions.Count; i++)
            {
                PrototypeFaction faction = factions[i];
                if (faction == null) continue;
                int land, settlements, capitals;
                realmRosterLand.TryGetValue(faction.factionId, out land);
                realmRosterSettlements.TryGetValue(faction.factionId, out settlements);
                realmRosterCapitals.TryGetValue(faction.factionId, out capitals);
                string politicalStatus = faction.isEliminated ? "ELIMINATED" :
                    string.IsNullOrEmpty(faction.overlordId) ? "INDEPENDENT" : "VASSAL OF " + faction.overlordId;
                string identity = faction.isPlayer ? "★ PLAYER" : faction.factionId;
                GUIStyle rowStyle = faction.isEliminated ? campaignMutedStyle :
                    faction.isPlayer ? campaignStatusStyle : campaignBodyStyle;
                GUILayout.BeginHorizontal();
                CampaignLabel(identity, rowStyle, GUILayout.Width(105f));
                CampaignLabel(faction.rank.ToString().ToUpperInvariant(), rowStyle, GUILayout.Width(72f));
                CampaignLabel(politicalStatus, rowStyle, GUILayout.Width(145f));
                CampaignLabel(land.ToString(), rowStyle, GUILayout.Width(38f));
                CampaignLabel(settlements.ToString(), rowStyle, GUILayout.Width(42f));
                CampaignLabel(capitals.ToString(), rowStyle, GUILayout.Width(32f));
                GUILayout.EndHorizontal();
            }
            CampaignLabel("LAND = owned map tiles  /  SITES = placed settlements  /  CAP = capital sites",
                campaignMutedStyle);
        }

        private bool CanAffordPlayerCampaignCost(Eldoria.PrototypeResourceBundle cost, out string reason)
        {
            if (gameSession == null)
            {
                gameSession = worldBootstrap != null ? worldBootstrap.GetComponent<PrototypeGameSession>() :
                    FindFirstObjectByType<PrototypeGameSession>();
            }
            if (gameSession == null || !gameSession.PlayerEconomy.StocksInitialized)
            {
                reason = "국고 정보를 불러오는 중입니다.";
                return false;
            }
            var treasury = gameSession.PlayerEconomy;
            reason = PrototypeSettlementHud.GetResourceShortageSummary(cost,
                treasury.Wood, treasury.Stone, treasury.Iron, treasury.Food, treasury.Gold);
            return string.IsNullOrEmpty(reason);
        }

        private void DrawEconomyTab()
        {
            if (worldBootstrap == null) return;
            CampaignLabel("TREASURY & PRODUCTION", campaignSectionStyle);
            CampaignLabel(worldBootstrap.GetPrototypeEconomySummary(), campaignBodyStyle);
            CampaignLabel("SELECTED SETTLEMENT", campaignSectionStyle);
            CampaignLabel(worldBootstrap.GetSelectedTerritorySummary(), campaignBodyStyle);
            CampaignLabel("지도에서 우리 정착지를 선택한 뒤 시설 개선을 예약하세요. 건설 비용과 작업 시간은 시설별 설정을 따릅니다. 작업 시간: " + PrototypeCampaignFacilityRules.ConstructionWorkHours + "시간.", campaignMutedStyle);
            CampaignLabel("SETTLEMENT WORKS", campaignSectionStyle);
            CampaignLabel("연결된 우리 영토의 미개발 타일에 정착지를 세웁니다. " + PrototypeSettlementHud.GetSettlementFoundationCostSummary(), campaignMutedStyle);
            PrototypeTerritoryTile foundingSite;
            string foundingSiteSummary;
            bool hasFoundingSite = worldBootstrap.TryGetPlayerSettlementFoundingSite(
                out foundingSite, out foundingSiteSummary);
            CampaignLabel(foundingSiteSummary, hasFoundingSite ? campaignStatusStyle : campaignMutedStyle);
            var settlementCost = new Eldoria.PrototypeResourceBundle {
                wood = Eldoria.PrototypeCampaignCommandExecutor.SettlementProjectWoodCost * 2,
                stone = Eldoria.PrototypeCampaignCommandExecutor.SettlementProjectStoneCost * 2,
                gold = Eldoria.PrototypeCampaignCommandExecutor.SettlementProjectGoldCost * 2
            };
            string settlementShortage;
            bool canFundSettlement = CanAffordPlayerCampaignCost(settlementCost, out settlementShortage);
            bool previousGuiEnabled = GUI.enabled;
            GUI.enabled = previousGuiEnabled && canFundSettlement && hasFoundingSite &&
                worldBootstrap.IsCampaignRunning();
            if (CampaignButton("정착지 건설", campaignButtonStyle))
            {
                string reason;
                worldBootstrap.TryEstablishPlayerSettlement(out reason);
                status = reason;
            }
            GUI.enabled = previousGuiEnabled;
            if (!canFundSettlement)
                CampaignLabel("건설 불가 · " + settlementShortage, campaignStatusStyle);
            else if (!hasFoundingSite)
                CampaignLabel("건설 불가 · " + foundingSiteSummary, campaignMutedStyle);
            CampaignLabel("DEVELOPMENT", campaignSectionStyle);
            GUILayout.BeginHorizontal();
            if (CampaignButton("Farm", campaignButtonStyle)) BuildIndustry("farm");
            if (CampaignButton("Lumber", campaignButtonStyle)) BuildIndustry("lumber");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (CampaignButton("Quarry", campaignButtonStyle)) BuildIndustry("quarry");
            if (CampaignButton("Mine", campaignButtonStyle)) BuildIndustry("mine");
            if (CampaignButton("Market", campaignButtonStyle)) BuildIndustry("market");
            GUILayout.EndHorizontal();
            CampaignLabel("Orders enter the same settlement construction queue used by AI factions. Production begins after completion.", campaignMutedStyle);
            CampaignLabel("CAMPAIGN SAVE", campaignSectionStyle);
            GUILayout.BeginHorizontal();
            if (CampaignButton("Save World", campaignButtonStyle))
            {
                status = worldBootstrap.SavePrototypeWorld()
                    ? "Campaign saved to this device."
                    : "Save failed. The previous campaign file was preserved.";
            }
            if (CampaignButton("Load World", campaignButtonStyle))
                status = worldBootstrap.LoadPrototypeWorld() ? "Saved world loaded." : "No valid saved world found.";
            GUILayout.EndHorizontal();
        }

        private void DrawAdjacentWarFrontierOrders()
        {
            if (worldBootstrap == null) return;
            int selectedX, selectedZ;
            if (!worldBootstrap.TryGetSelectedTerritoryCoordinates(out selectedX, out selectedZ))
                return;
            PrototypeTerritoryTile selectedTile = worldBootstrap.GetCampaignTile(selectedX, selectedZ);
            if (selectedTile == null || !worldBootstrap.IsPlayerRealmFaction(selectedTile.ownerFactionId))
                return;

            int[,] offsets = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
            var targets = new List<PrototypeTerritoryTile>(4);
            for (int i = 0; i < 4; i++)
            {
                int x = selectedX + offsets[i, 0];
                int z = selectedZ + offsets[i, 1];
                PrototypeTerritoryTile neighbor = worldBootstrap.GetCampaignTile(x, z);
                if (neighbor == null || string.IsNullOrEmpty(neighbor.ownerFactionId) ||
                    worldBootstrap.IsPlayerRealmFaction(neighbor.ownerFactionId) ||
                    !worldBootstrap.IsPlayerAtWarWith(neighbor.ownerFactionId) ||
                    !worldBootstrap.IsPlayerBorderTile(neighbor.ownerFactionId, x, z))
                    continue;
                targets.Add(neighbor);
            }

            if (targets.Count == 0) return;
            CampaignLabel("NEXT HOSTILE FRONTIER", campaignSectionStyle);
            CampaignLabel("Adjacent war targets reachable from this realm holding:", campaignMutedStyle);
            for (int i = 0; i < targets.Count; i++)
            {
                PrototypeTerritoryTile target = targets[i];
                GUILayout.BeginHorizontal();
                CampaignLabel(target.ownerFactionId + "  /  TILE " +
                    (target.x + 1) + "," + (target.z + 1), campaignBodyStyle);
                if (CampaignButton("Select", campaignButtonStyle, GUILayout.Width(82f)))
                    worldBootstrap.SelectCampaignTile(new Vector3(
                        (target.x + 0.5f) * worldBootstrap.cellSize, 0f,
                        (target.z + 0.5f) * worldBootstrap.cellSize));
                GUILayout.EndHorizontal();
            }
        }

        private void DrawRecruitmentButton(string unitType, string label)
        {
            Eldoria.PrototypeResourceBundle cost;
            int amount;
            if (!PrototypeRecruitmentRules.TryGetTerms(unitType, out cost, out amount))
                return;
            string shortage;
            bool affordable = CanAffordPlayerCampaignCost(cost, out shortage);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && affordable && worldBootstrap != null &&
                worldBootstrap.IsCampaignRunning();
            if (CampaignButton(label + " +" + amount, campaignButtonStyle))
            {
                string reason;
                worldBootstrap.TryRecruitPlayerUnit(unitType, out reason);
                status = reason;
            }
            GUI.enabled = previousEnabled;
        }

        private string GetRecruitmentAvailabilitySummary()
        {
            string[] types = { "spearmen", "archers", "cavalry", "ram", "catapult" };
            string[] names = { "창병", "궁병", "기병", "공성추", "투석기" };
            var unavailable = new List<string>();
            for (int i = 0; i < types.Length; i++)
            {
                Eldoria.PrototypeResourceBundle cost;
                int amount;
                if (!PrototypeRecruitmentRules.TryGetTerms(types[i], out cost, out amount)) continue;
                string shortage;
                if (!CanAffordPlayerCampaignCost(cost, out shortage))
                    unavailable.Add(names[i] + ": " + shortage);
            }
            return unavailable.Count == 0 ? "모든 병종 모집 비용을 충당할 수 있습니다." :
                "모집 대기 · " + string.Join("  /  ", unavailable.ToArray());
        }

        private void DrawMilitaryTab()
        {
            CampaignLabel("FIELD COMMAND", campaignSectionStyle);
            CampaignLabel("Select a tile on the map, then issue a march order here. For hostile territory, declare war first and click a bordering enemy tile.", campaignMutedStyle);
            if (worldBootstrap != null)
            {
                GUILayout.BeginHorizontal();
                string selectedOwner = worldBootstrap.GetSelectedTerritoryFactionId();
                bool validMarchTarget = worldBootstrap.IsCampaignRunning() &&
                    !IsDefeated && worldBootstrap.IsPlayerRealmFaction(selectedOwner);
                bool previousMoveEnabled = GUI.enabled;
                GUI.enabled = previousMoveEnabled && validMarchTarget;
                if (CampaignButton("선택한 아군 영토로 행군", campaignButtonStyle))
                {
                    string reason;
                    worldBootstrap.TryMovePlayerArmyToSelectedTile(out reason);
                    status = reason;
                }
                GUI.enabled = previousMoveEnabled;
                if (CampaignButton("야전군 위치 선택", campaignButtonStyle))
                {
                    string reason;
                    bool located = worldBootstrap.TrySelectPlayerArmyPosition(out reason);
                    if (located) selected = true;
                    status = reason;
                }
                GUILayout.EndHorizontal();
                if (!validMarchTarget)
                    CampaignLabel("행군 목적지: 플레이어 왕국 또는 봉신의 육지 타일을 지도에서 선택하세요.",
                        campaignMutedStyle);
                else
                    CampaignLabel("행군 목적지 확인 · " + worldBootstrap.GetSelectedTerritorySummary(),
                        campaignStatusStyle);
                DrawAdjacentWarFrontierOrders();
            }
            CampaignLabel("YOUR FIELD ARMY  S:" + playerForce.spearman + "  A:" + playerForce.archer +
                "  C:" + playerForce.cavalry + "  R:" + playerForce.ram + "  T:" + playerForce.catapult, campaignBodyStyle);
            if (worldBootstrap != null)
            {
                float cell = Mathf.Max(0.2f, worldBootstrap.cellSize);
                int armyX = Mathf.FloorToInt(transform.position.x / cell);
                int armyZ = Mathf.FloorToInt(transform.position.z / cell);
                PrototypeTerritoryTile armyTile = worldBootstrap.GetCampaignTile(armyX, armyZ);
                string armyOwner = armyTile == null || string.IsNullOrEmpty(armyTile.ownerFactionId)
                    ? "UNCLAIMED" : armyTile.ownerFactionId;
                string deployment = "DEPLOYED  /  TILE " + (armyX + 1) + "," + (armyZ + 1) +
                    "  /  " + armyOwner;
                if (hasDestination && route.Count > 0 && routeIndex < route.Count)
                {
                    Vector3 destination = route[route.Count - 1];
                    int destinationX = Mathf.FloorToInt(destination.x / cell);
                    int destinationZ = Mathf.FloorToInt(destination.z / cell);
                    PrototypeTerritoryTile destinationTile =
                        worldBootstrap.GetCampaignTile(destinationX, destinationZ);
                    string destinationOwner = destinationTile == null ||
                        string.IsNullOrEmpty(destinationTile.ownerFactionId)
                        ? "UNCLAIMED" : destinationTile.ownerFactionId;
                    deployment = (hasPendingCampaignAttack ? "ATTACK MARCH" : "MARCHING") +
                        "  /  " + (destinationX + 1) + "," + (destinationZ + 1) +
                        "  /  " + destinationOwner;
                }
                CampaignLabel("FIELD ARMY POSITION  /  " + deployment, campaignStatusStyle);
            }
            if (worldBootstrap != null)
            {
                CampaignLabel("REALM MILITARY POWER  " + worldBootstrap.GetPlayerTotalMilitaryStrength() +
                    "  |  GARRISON " + worldBootstrap.GetPlayerGarrisonMilitaryStrength() +
                    "  |  FORTIFICATIONS " + worldBootstrap.GetPlayerFortificationRating(), campaignBodyStyle);
                CampaignLabel(worldBootstrap.GetPlayerSettlementDefenseOverviewSummary(), campaignBodyStyle);
                CampaignLabel("Garrisons defend their own settlements; only the field army marches and campaigns.", campaignMutedStyle);
                CampaignLabel(worldBootstrap.GetFactionMilitaryComparisonSummary(12), campaignBodyStyle);

                int garrisonSpearmen = worldBootstrap.GetSelectedSettlementGarrisonSpearmen();
                int garrisonArchers = worldBootstrap.GetSelectedSettlementGarrisonArchers();
                if (garrisonSpearmen >= 0 && garrisonArchers >= 0)
                {
                    int garrisonCapacity = worldBootstrap.GetSelectedSettlementGarrisonCapacity();
                    CampaignLabel("선택 정착지 수비대  /  창병 " + garrisonSpearmen +
                        " · 궁병 " + garrisonArchers + "  /  수용 " +
                        (garrisonSpearmen + garrisonArchers) + " / " + garrisonCapacity,
                        campaignStatusStyle);
                    CampaignLabel("수비대는 해당 정착지를 방어합니다. 야전군과 별개로 편성되며 이동하지 않습니다.",
                        campaignMutedStyle);
                    PrototypeCampaignBalanceSettings garrisonBalance =
                        PrototypeCampaignBalanceSettings.Current;
                    CampaignLabel("창병 증원 비용  /  식량 " +
                        Mathf.Max(0, garrisonBalance.garrisonSpearmenFood) + " · 철 " +
                        Mathf.Max(0, garrisonBalance.garrisonSpearmenIron) + " · 금화 " +
                        Mathf.Max(0, garrisonBalance.garrisonSpearmenGold) +
                        "    |    궁병 증원 비용  /  식량 " +
                        Mathf.Max(0, garrisonBalance.garrisonArchersFood) + " · 철 " +
                        Mathf.Max(0, garrisonBalance.garrisonArchersIron) + " · 금화 " +
                        Mathf.Max(0, garrisonBalance.garrisonArchersGold), campaignMutedStyle);
                    GUILayout.BeginHorizontal();
                    bool previousGarrisonEnabled = GUI.enabled;
                    GUI.enabled = previousGarrisonEnabled && worldBootstrap.CanRecruitSelectedGarrison(false);
                    if (CampaignButton("정착지 창병 증원 +" +
                        worldBootstrap.GetSelectedGarrisonRecruitmentAmount(false), campaignButtonStyle))
                    {
                        int recruited;
                        status = worldBootstrap.TryRecruitSelectedGarrison(false, out recruited)
                            ? "정착지 창병 " + recruited + "명 증원 완료"
                            : "창병 증원 실패 · 자원 또는 수용 공간을 확인하세요.";
                    }
                    GUI.enabled = previousGarrisonEnabled && worldBootstrap.CanRecruitSelectedGarrison(true);
                    if (CampaignButton("정착지 궁병 증원 +" +
                        worldBootstrap.GetSelectedGarrisonRecruitmentAmount(true), campaignButtonStyle))
                    {
                        int recruited;
                        status = worldBootstrap.TryRecruitSelectedGarrison(true, out recruited)
                            ? "정착지 궁병 " + recruited + "명 증원 완료"
                            : "궁병 증원 실패 · 자원 또는 수용 공간을 확인하세요.";
                    }
                    GUI.enabled = previousGarrisonEnabled;
                    GUILayout.EndHorizontal();
                    if (!worldBootstrap.CanRecruitSelectedGarrison(false) &&
                        !worldBootstrap.CanRecruitSelectedGarrison(true))
                        CampaignLabel("증원 불가 · 수용 한도, 식량, 철 또는 금화를 확인하세요.",
                            campaignMutedStyle);
                }

                int defenseX, defenseZ;
                if (worldBootstrap.TryGetSelectedTerritoryCoordinates(out defenseX, out defenseZ))
                {
                    PrototypeTerritoryTile defenseTile =
                        worldBootstrap.GetCampaignTile(defenseX, defenseZ);
                    if (defenseTile != null && defenseTile.ownerFactionId == "PLAYER" &&
                        !string.IsNullOrEmpty(defenseTile.settlementId))
                    {
                        CampaignLabel("정착지 방어 시설", campaignSectionStyle);
                        CampaignLabel("성벽 " + Mathf.Max(0, defenseTile.wallLevel) +
                            "단계  ·  방어 시설 " + Mathf.Max(0, defenseTile.buildingLevel) +
                            "단계  ·  방어력 등급 " +
                            (Mathf.Max(0, defenseTile.wallLevel) * 3 +
                             Mathf.Max(0, defenseTile.buildingLevel) * 4),
                            campaignStatusStyle);

                        PrototypeResourceBundle wallCost;
                        int wallLevel = Mathf.Max(0, defenseTile.wallLevel);
                        if (PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                            true, wallLevel, out wallCost))
                        {
                            CampaignLabel("성벽 다음 단계 비용  /  " +
                                PrototypeSettlementHud.FormatCampaignResourceCost(
                                    wallCost.wood, wallCost.stone, wallCost.iron,
                                    wallCost.food, wallCost.gold), campaignMutedStyle);
                            bool oldWallEnabled = GUI.enabled;
                            GUI.enabled = oldWallEnabled && worldBootstrap.CanUpgradeSelectedDefense(true);
                            if (CampaignButton("성벽 강화  " + wallLevel + " → " +
                                (wallLevel + 1), campaignButtonStyle))
                                status = worldBootstrap.TryUpgradeSelectedDefense(true)
                                    ? "성벽을 " + (wallLevel + 1) + "단계로 강화했습니다."
                                    : "성벽 강화 실패 · 자원을 확인하세요.";
                            GUI.enabled = oldWallEnabled;
                        }
                        else CampaignLabel("성벽은 최대 단계입니다.", campaignMutedStyle);

                        PrototypeResourceBundle worksCost;
                        int worksLevel = Mathf.Max(0, defenseTile.buildingLevel);
                        if (PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                            false, worksLevel, out worksCost))
                        {
                            CampaignLabel("방어 시설 다음 단계 비용  /  " +
                                PrototypeSettlementHud.FormatCampaignResourceCost(
                                    worksCost.wood, worksCost.stone, worksCost.iron,
                                    worksCost.food, worksCost.gold), campaignMutedStyle);
                            bool oldWorksEnabled = GUI.enabled;
                            GUI.enabled = oldWorksEnabled && worldBootstrap.CanUpgradeSelectedDefense(false);
                            if (CampaignButton("방어 시설 강화  " + worksLevel + " → " +
                                (worksLevel + 1), campaignButtonStyle))
                                status = worldBootstrap.TryUpgradeSelectedDefense(false)
                                    ? "방어 시설을 " + (worksLevel + 1) + "단계로 강화했습니다."
                                    : "방어 시설 강화 실패 · 자원을 확인하세요.";
                            GUI.enabled = oldWorksEnabled;
                        }
                        else CampaignLabel("방어 시설은 최대 단계입니다.", campaignMutedStyle);
                    }
                }
            }
            if (worldBootstrap != null)
            {
                int selectedX, selectedZ;
                if (worldBootstrap.TryGetSelectedTerritoryCoordinates(out selectedX, out selectedZ))
                {
                    PrototypeTerritoryTile selectedTile = worldBootstrap.GetCampaignTile(selectedX, selectedZ);
                    string selectedOwner = selectedTile == null ? string.Empty : selectedTile.ownerFactionId;
                    if (selectedTile != null && !string.IsNullOrEmpty(selectedOwner) &&
                        selectedOwner != "PLAYER" && worldBootstrap.IsPlayerAtWarWith(selectedOwner))
                    {
                        CampaignLabel("FRONTIER INTELLIGENCE", campaignSectionStyle);
                        if (worldBootstrap.IsPlayerBorderTile(selectedOwner, selectedX, selectedZ))
                            CampaignLabel(BuildCampaignBattlePreview(selectedTile, selectedOwner,
                                selectedX, selectedZ), campaignStatusStyle);
                        else
                            CampaignLabel("This holding is behind the enemy frontier. Capture an adjacent border tile before planning an attack.",
                                campaignMutedStyle);
                    }
                }
            }
            CampaignLabel("BATTLE ORDER", campaignSectionStyle);
            GUILayout.BeginHorizontal();
            if (CampaignButton(selectedCommand == "raid" ? "Raid ✓" : "1 Raid", campaignButtonStyle)) SetCommand("raid");
            if (CampaignButton(selectedCommand == "skirmish" ? "Skirmish ✓" : "2 Skirmish", campaignButtonStyle)) SetCommand("skirmish");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (CampaignButton(selectedCommand == "assault" ? "Assault ✓" : "3 Assault", campaignButtonStyle)) SetCommand("assault");
            GUI.enabled = worldBootstrap != null && worldBootstrap.CanPlayerCallVassalStrike();
            if (CampaignButton(selectedCommand == "vassal_strike" ? "Vassal Strike ✓" : "4 Vassal Strike", campaignButtonStyle))
                SetCommand("vassal_strike");
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (worldBootstrap != null)
            {
                CampaignLabel("RECRUITMENT  /  RESOURCES", campaignSectionStyle);
                GUILayout.BeginHorizontal();
                DrawRecruitmentButton("spearmen", "Spearmen");
                DrawRecruitmentButton("archers", "Archers");
                DrawRecruitmentButton("cavalry", "Cavalry");
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                DrawRecruitmentButton("ram", "Battering Ram");
                DrawRecruitmentButton("catapult", "Trebuchet");
                GUILayout.EndHorizontal();
                CampaignLabel(GetRecruitmentAvailabilitySummary(), campaignStatusStyle);

                CampaignLabel("모집 비용  /   " + PrototypeSettlementHud.GetRecruitmentCostSummary("spearmen") + "  ·  " +
                    PrototypeSettlementHud.GetRecruitmentCostSummary("archers"), campaignMutedStyle);
                CampaignLabel(PrototypeSettlementHud.GetRecruitmentCostSummary("cavalry") + "  ·  " +
                    PrototypeSettlementHud.GetRecruitmentCostSummary("ram") + "  ·  " +
                    PrototypeSettlementHud.GetRecruitmentCostSummary("catapult"), campaignMutedStyle);
                CampaignLabel("Recruitment consumes food and materials; food upkeep is charged each campaign hour.", campaignMutedStyle);
                CampaignLabel(worldBootstrap.GetCampaignArmySummary(), campaignBodyStyle);
                var claimCost = new Eldoria.PrototypeResourceBundle {
                    wood = Eldoria.PrototypeCampaignCommandExecutor.FrontierClaimWoodCost,
                    food = Eldoria.PrototypeCampaignCommandExecutor.FrontierClaimFoodCost,
                    gold = Eldoria.PrototypeCampaignCommandExecutor.FrontierClaimGoldCost
                };
                string claimShortage;
                bool canAffordClaim = CanAffordPlayerCampaignCost(claimCost, out claimShortage);
                GUILayout.BeginHorizontal();
                bool claimGuiEnabled = GUI.enabled;
                GUI.enabled = claimGuiEnabled && canAffordClaim && worldBootstrap.IsCampaignRunning();
                if (CampaignButton("변경 영토 점령 · " + PrototypeSettlementHud.GetFrontierClaimCostSummary(), campaignButtonStyle))
                    status = worldBootstrap.TryPlayerClaimAdjacent() ? "Adjacent frontier claimed." : "인접한 점령 가능 영토와 자원이 필요합니다.";
                GUI.enabled = claimGuiEnabled;
                if (CampaignButton("Save", campaignButtonStyle))
                {
                    status = worldBootstrap.SavePrototypeWorld()
                        ? "Campaign saved to this device."
                        : "Save failed. The previous campaign file was preserved.";
                }
                if (CampaignButton("Load", campaignButtonStyle))
                    status = worldBootstrap.LoadPrototypeWorld() ? "Saved world loaded." : "No valid saved world found.";
                GUILayout.EndHorizontal();
                if (!canAffordClaim)
                    CampaignLabel("영토 확장 불가 · " + claimShortage, campaignStatusStyle);
            }

            CampaignLabel("LATEST ENCOUNTER", campaignSectionStyle);
            CampaignLabel(lastBattleSummary, campaignBodyStyle);
            CampaignLabel("BATTLE LOG", campaignSectionStyle);
            if (battleLog.Count == 0) CampaignLabel("No battles recorded.", campaignMutedStyle);
            for (int i = 0; i < battleLog.Count; i++) CampaignLabel((i + 1) + ". " + battleLog[i], campaignBodyStyle);
        }

        private void DrawDiplomacyTab()
        {
            if (worldBootstrap == null) return;
            List<string> adjacent = worldBootstrap.GetPlayerAdjacentFactionIds();
            List<string> vassals = worldBootstrap.GetPlayerVassalIds();
            for (int i = 0; i < vassals.Count; i++) if (!adjacent.Contains(vassals[i])) adjacent.Add(vassals[i]);
            adjacent.Sort(System.StringComparer.Ordinal);
            string mapSelectedFaction = worldBootstrap.GetSelectedTerritoryFactionId();
            if (adjacent.Contains(mapSelectedFaction)) selectedDiplomacyTarget = mapSelectedFaction;
            CampaignLabel("SOVEREIGN RELATIONS", campaignSectionStyle);
            string playerOverlord = worldBootstrap.GetPlayerOverlordId();
            if (!string.IsNullOrEmpty(playerOverlord))
            {
                CampaignLabel("YOUR OVERLORD  " + playerOverlord, campaignBodyStyle);
                if (CampaignButton("Declare Independence", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerDeclareIndependence(out reason); status = reason;
                }
            }
            if (adjacent.Count > 0)
            {
                if (!adjacent.Contains(selectedDiplomacyTarget)) selectedDiplomacyTarget = adjacent[0];
                var visible = new string[adjacent.Count];
                var visibleLabels = new GUIContent[adjacent.Count];
                for (int i = 0; i < visible.Length; i++)
                {
                    visible[i] = adjacent[i];
                    visibleLabels[i] = new GUIContent(PrototypeSettlementHud.LocalizeUiText(adjacent[i]));
                }
                int selectedIndex = Mathf.Clamp(VisibleIndex(selectedDiplomacyTarget, visible), 0, visible.Length - 1);
                selectedIndex = GUILayout.SelectionGrid(selectedIndex, visibleLabels, 3, campaignButtonStyle,
                    GUILayout.Height(Mathf.Ceil(visible.Length / 3f) * 32f));
                selectedDiplomacyTarget = visible[selectedIndex];
                CampaignLabel("TARGET  " + selectedDiplomacyTarget + "  •  RELATION " +
                    worldBootstrap.GetPlayerRelationScore(selectedDiplomacyTarget) + "  •  " +
                    worldBootstrap.GetPlayerTreaty(selectedDiplomacyTarget), campaignBodyStyle);
                GUILayout.BeginHorizontal();
                if (CampaignButton("Declare War", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerDeclareWar(selectedDiplomacyTarget, out reason); status = reason;
                }
                if (CampaignButton("Offer Vassalage", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerOfferVassalage(selectedDiplomacyTarget, out reason); status = reason;
                }
                if (vassals.Contains(selectedDiplomacyTarget) && CampaignButton("Tribute Policy", campaignButtonStyle))
                {
                    string reason; worldBootstrap.CyclePlayerVassalPolicy(selectedDiplomacyTarget, out reason); status = reason;
                }
                if (vassals.Contains(selectedDiplomacyTarget) && CampaignButton("Release Vassal", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerReleaseVassal(selectedDiplomacyTarget, out reason); status = reason;
                }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (CampaignButton("Non-Aggression", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerOfferTreaty(selectedDiplomacyTarget, PrototypeTreatyType.NonAggression, out reason); status = reason;
                }
                if (CampaignButton("Trade Pact", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerOfferTreaty(selectedDiplomacyTarget, PrototypeTreatyType.TradePact, out reason); status = reason;
                }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (CampaignButton("Alliance", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerOfferTreaty(selectedDiplomacyTarget, PrototypeTreatyType.Alliance, out reason); status = reason;
                }
                if (worldBootstrap.GetPlayerTreaty(selectedDiplomacyTarget) != PrototypeTreatyType.None &&
                    CampaignButton("Break Treaty", campaignButtonStyle))
                {
                    string reason; worldBootstrap.TryPlayerBreakTreaty(selectedDiplomacyTarget, out reason); status = reason;
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                selectedDiplomacyTarget = string.Empty;
                CampaignLabel("No neighboring sovereigns. Expand your frontier to establish contact.", campaignMutedStyle);
            }
            List<string> activeWars = worldBootstrap.GetPlayerActiveWarTargets();
            CampaignLabel("ACTIVE WARS", campaignSectionStyle);
            if (activeWars.Count == 0) CampaignLabel("No active wars.", campaignMutedStyle);
            for (int i = 0; i < activeWars.Count; i++)
            {
                GUILayout.BeginHorizontal();
                CampaignLabel(activeWars[i], campaignBodyStyle);
                if (CampaignButton("White Peace", campaignButtonStyle, GUILayout.Width(105)))
                {
                    string reason; worldBootstrap.TryPlayerMakePeace(activeWars[i], out reason); status = reason;
                }
                if (CampaignButton("Peace + Land", campaignButtonStyle, GUILayout.Width(115)))
                {
                    string reason; worldBootstrap.TryPlayerMakePeaceWithBorderTransfer(activeWars[i], out reason); status = reason;
                }
                GUILayout.EndHorizontal();
            }
            CampaignLabel(worldBootstrap.GetPlayerVassalSummary(), campaignBodyStyle);
            CampaignLabel(worldBootstrap.GetPlayerDiplomacySummary(), campaignBodyStyle);
            DrawRealmRoster();
        }

        private static int VisibleIndex(string value, string[] values)
        {
            for (int i = 0; i < values.Length; i++) if (values[i] == value) return i;
            return 0;
        }

        private void DrawChronicleTab()
        {
            if (worldBootstrap != null)
            {
                CampaignLabel("CAMPAIGN CHRONICLE", campaignSectionStyle);
                CampaignLabel(worldBootstrap.GetFactionHierarchySummary(), campaignBodyStyle);
                CampaignLabel(worldBootstrap.GetTerritoryWorldSummary(), campaignBodyStyle);
                CampaignLabel(worldBootstrap.GetAiNationSummary(), campaignBodyStyle);
                CampaignLabel(worldBootstrap.GetWarSystemSummary(), campaignBodyStyle);
                CampaignLabel(worldBootstrap.GetCampaignArmySummary(), campaignBodyStyle);
                CampaignLabel("WORLD EVENTS", campaignSectionStyle);
                IReadOnlyList<string> events = worldBootstrap.GetCampaignChronicle();
                if (events == null || events.Count == 0)
                    CampaignLabel("No campaign events have been recorded yet.", campaignMutedStyle);
                else
                    for (int i = 0; i < Mathf.Min(16, events.Count); i++)
                        CampaignLabel(events[i], campaignBodyStyle);
            }
            CampaignLabel("RECENT BATTLES", campaignSectionStyle);
            if (battleLog.Count == 0) CampaignLabel("The chronicle has no recorded battles yet.", campaignMutedStyle);
            for (int i = 0; i < battleLog.Count; i++) CampaignLabel((i + 1) + ". " + battleLog[i], campaignBodyStyle);
        }

        private void SetSimulationSpeed(float scale)
        {
            if (worldBootstrap != null && !worldBootstrap.IsCampaignRunning())
            {
                Time.timeScale = 0f;
                return;
            }
            Time.timeScale = Mathf.Clamp(scale, 0f, 3f);
        }
    }

    public sealed class PrototypeEnemyGarrison : MonoBehaviour
    {
        public string factionId;
        public PrototypeForce force = new PrototypeForce { spearman = 45, archer = 20, cavalry = 8, ram = 1, catapult = 0 };
        public int wallLevel = 2;
        public int buildingLevel = 2;
        [Range(0, 100)] public int loyalty = 55;
        public bool defeated;
        public bool captured;
        [Min(0.5f)] public float advanceSpeed = 3.2f;
        [Min(4f)] public float detectionRange = 46f;
        [Min(2f)] public float attackRange = 6f;
        [Min(1f)] public float attackCooldown = 5f;
        private PrototypeArmyController targetArmy;
        private WorldPrototypeBootstrap world;
        private float nextAttackTime;
        private float initialY;
        private readonly List<Vector3> pursuitRoute = new List<Vector3>();
        private int pursuitRouteIndex;
        private float nextRepathTime;
        private Vector3 lastPursuitTarget;
        private const int PursuitGrid = 48;
        private const float PursuitMaxSlope = 0.95f;
        [Range(0.1f, 0.8f)] public float retreatForceThreshold = 0.35f;
        [Min(8f)] public float retreatDistance = 28f;
        private int initialForceTotal;
        private bool retreating;
        private bool hasRetreatDestination;
        private Vector3 retreatDestination;

        public void WriteSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || force == null) return;
            save.hasGarrisonState = true;
            save.garrisonPosition = transform.position;
            save.enemySpearman = force.spearman;
            save.enemyArcher = force.archer;
            save.enemyCavalry = force.cavalry;
            save.enemyRam = force.ram;
            save.enemyCatapult = force.catapult;
            save.enemyWallLevel = wallLevel;
            save.enemyBuildingLevel = buildingLevel;
            save.enemyLoyalty = loyalty;
            save.enemyDefeated = defeated;
            save.enemyCaptured = captured;
            save.enemyInitialForceTotal = initialForceTotal > 0 ? initialForceTotal : force.Total;
            save.enemyFactionId = factionId;
            save.enemyRetreating = retreating;
            save.enemyHasRetreatDestination = hasRetreatDestination;
            save.retreatDestination = retreatDestination;
        }

        public void ReadSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || !save.hasGarrisonState) return;
            force = new PrototypeForce
            {
                spearman = Mathf.Max(0, save.enemySpearman),
                archer = Mathf.Max(0, save.enemyArcher),
                cavalry = Mathf.Max(0, save.enemyCavalry),
                ram = Mathf.Max(0, save.enemyRam),
                catapult = Mathf.Max(0, save.enemyCatapult)
            };
            transform.position = save.garrisonPosition;
            wallLevel = Mathf.Max(0, save.enemyWallLevel);
            buildingLevel = Mathf.Max(0, save.enemyBuildingLevel);
            loyalty = Mathf.Clamp(save.enemyLoyalty, 0, 100);
            defeated = save.enemyDefeated;
            captured = save.enemyCaptured;
            initialForceTotal = Mathf.Max(0, save.enemyInitialForceTotal);
            factionId = save.enemyFactionId ?? string.Empty;
            retreating = save.enemyRetreating;
            hasRetreatDestination = save.enemyHasRetreatDestination;
            retreatDestination = save.retreatDestination;
            pursuitRoute.Clear();
            pursuitRouteIndex = 0;
            nextRepathTime = 0f;
            if (captured) SetCapturedAppearance();
        }

        private void Start()
        {
            initialY = transform.position.y;
            if (initialForceTotal <= 0) initialForceTotal = force != null ? force.Total : 0;
            targetArmy = FindFirstObjectByType<PrototypeArmyController>();
            world = FindFirstObjectByType<WorldPrototypeBootstrap>();
        }

        private void Update()
        {
            if (captured || defeated || force.Total <= 0) return;
            if (targetArmy == null) targetArmy = FindFirstObjectByType<PrototypeArmyController>();
            if (world == null) world = FindFirstObjectByType<WorldPrototypeBootstrap>();
            if (targetArmy == null || targetArmy.IsDefeated) return;

            Vector3 delta = targetArmy.transform.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (!retreating && initialForceTotal > 0 && force.Total <= Mathf.CeilToInt(initialForceTotal * retreatForceThreshold))
            {
                retreating = true;
                hasRetreatDestination = FindRetreatDestination(targetArmy.transform.position, out retreatDestination);
                pursuitRoute.Clear();
                pursuitRouteIndex = 0;
                nextRepathTime = 0f;
            }
            if (retreating)
            {
                if (!hasRetreatDestination) return;
                if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(retreatDestination.x, retreatDestination.z)) <= 2.5f)
                {
                    pursuitRoute.Clear();
                    pursuitRouteIndex = 0;
                    return;
                }
                if (Time.time >= nextRepathTime || pursuitRouteIndex >= pursuitRoute.Count)
                {
                    nextRepathTime = Time.time + 3f;
                    BuildPursuitRoute(retreatDestination);
                }
                FollowPursuitWaypoint();
                return;
            }
            if (distance > detectionRange) return;
            if (distance > attackRange)
            {
                if (world == null) return;
                if (Time.time >= nextRepathTime || Vector3.Distance(lastPursuitTarget, targetArmy.transform.position) > 5f ||
                    pursuitRouteIndex >= pursuitRoute.Count)
                {
                    nextRepathTime = Time.time + 2.0f;
                    lastPursuitTarget = targetArmy.transform.position;
                    BuildPursuitRoute(targetArmy.transform.position);
                }

                FollowPursuitWaypoint();
            }
            else if (!retreating && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                targetArmy.ResolveEnemyContact(this);
            }
        }

        private void FollowPursuitWaypoint()
        {
            if (world == null || pursuitRouteIndex >= pursuitRoute.Count) return;
            Vector3 waypoint = pursuitRoute[pursuitRouteIndex];
            Vector3 next = Vector3.MoveTowards(transform.position, waypoint, advanceSpeed * Time.deltaTime);
            next.y = world.GetSurfaceHeightAt(next.x, next.z);
            transform.position = next;
            Vector3 facing = waypoint - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), Time.deltaTime * 3f);
            if (Vector2.Distance(new Vector2(next.x, next.z), new Vector2(waypoint.x, waypoint.z)) < 0.65f)
                pursuitRouteIndex++;
        }

        private bool FindRetreatDestination(Vector3 threat, out Vector3 destination)
        {
            destination = transform.position;
            if (world == null) return false;
            Vector3 away = transform.position - threat;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            away.Normalize();
            float size = world.mapSize * world.cellSize;
            float bestScore = float.NegativeInfinity;
            bool found = false;
            for (int ring = 1; ring <= 5; ring++)
            {
                float distance = retreatDistance * ring / 5f;
                for (int angle = -4; angle <= 4; angle++)
                {
                    Vector3 candidate = transform.position + Quaternion.Euler(0f, angle * 15f, 0f) * away * distance;
                    candidate.x = Mathf.Clamp(candidate.x, 1f, size - 1f);
                    candidate.z = Mathf.Clamp(candidate.z, 1f, size - 1f);
                    if (!world.IsLandAt(candidate.x, candidate.z)) continue;
                    float score = Vector3.Distance(candidate, threat) - Mathf.Abs(distance - retreatDistance) * 0.25f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    candidate.y = world.GetSurfaceHeightAt(candidate.x, candidate.z);
                    destination = candidate;
                    found = true;
                }
            }
            return found;
        }

        private void BuildPursuitRoute(Vector3 target)
        {
            pursuitRoute.Clear();
            pursuitRouteIndex = 0;
            if (world == null) return;

            float size = world.mapSize * world.cellSize;
            float step = size / (PursuitGrid - 1);
            int count = PursuitGrid * PursuitGrid;
            var heights = new float[count];
            var land = new bool[count];
            var costs = new float[count];
            var parents = new int[count];
            var closed = new bool[count];

            for (int i = 0; i < count; i++)
            {
                costs[i] = float.PositiveInfinity;
                parents[i] = -1;
            }

            for (int z = 0; z < PursuitGrid; z++)
            for (int x = 0; x < PursuitGrid; x++)
            {
                int index = z * PursuitGrid + x;
                float wx = x * step;
                float wz = z * step;
                if (!world.IsLandAt(wx, wz)) continue;
                heights[index] = world.GetSurfaceHeightAt(wx, wz);
                land[index] = true;
            }

            int start = PursuitCell(transform.position, size);
            int goal = PursuitCell(target, size);
            if (start < 0 || goal < 0 || !land[goal]) return;
            land[start] = true;
            if (float.IsNaN(heights[start]) || float.IsInfinity(heights[start])) heights[start] = transform.position.y;

            var open = new List<int> { start };
            costs[start] = 0f;
            while (open.Count > 0)
            {
                int bestAt = 0;
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < open.Count; i++)
                {
                    int node = open[i];
                    float score = costs[node] + PursuitHeuristic(node, goal);
                    if (score < bestScore) { bestScore = score; bestAt = i; }
                }

                int current = open[bestAt];
                open.RemoveAt(bestAt);
                if (current == goal) break;
                if (closed[current]) continue;
                closed[current] = true;
                int cx = current % PursuitGrid;
                int cz = current / PursuitGrid;

                for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oz == 0) continue;
                    int nx = cx + ox, nz = cz + oz;
                    if (nx < 0 || nz < 0 || nx >= PursuitGrid || nz >= PursuitGrid) continue;
                    int next = nz * PursuitGrid + nx;
                    if (!land[next] || closed[next]) continue;
                    if (ox != 0 && oz != 0 &&
                        (!land[cz * PursuitGrid + nx] || !land[nz * PursuitGrid + cx])) continue;

                    float rise = Mathf.Abs(heights[next] - heights[current]) / Mathf.Max(0.01f, step);
                    if (rise > PursuitMaxSlope) continue;
                    float horizontal = ox == 0 || oz == 0 ? 1f : 1.4142f;
                    float tentative = costs[current] + horizontal * (1f + rise * 2.2f);
                    if (tentative >= costs[next]) continue;
                    costs[next] = tentative;
                    parents[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }

            if (goal != start && parents[goal] < 0) return;
            var reversed = new List<int> { goal };
            int cursor = goal;
            while (cursor != start)
            {
                cursor = parents[cursor];
                if (cursor < 0 || reversed.Count > count) return;
                reversed.Add(cursor);
            }
            reversed.Reverse();

            for (int i = 0; i < reversed.Count; i++)
            {
                int cell = reversed[i];
                Vector3 point = new Vector3((cell % PursuitGrid) * step, heights[cell],
                    (cell / PursuitGrid) * step);
                if (i == 0 || i == reversed.Count - 1 ||
                    Vector3.Distance(pursuitRoute[pursuitRoute.Count - 1], point) >= step * 2.1f)
                    pursuitRoute.Add(point);
            }
            if (pursuitRoute.Count > 1) pursuitRouteIndex = 1;
        }

        private static int PursuitCell(Vector3 point, float size)
        {
            if (point.x < 0f || point.z < 0f || point.x > size || point.z > size) return -1;
            int x = Mathf.Clamp(Mathf.RoundToInt(point.x / size * (PursuitGrid - 1)), 0, PursuitGrid - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(point.z / size * (PursuitGrid - 1)), 0, PursuitGrid - 1);
            return z * PursuitGrid + x;
        }

        private static float PursuitHeuristic(int a, int b)
        {
            int dx = Mathf.Abs(a % PursuitGrid - b % PursuitGrid);
            int dz = Mathf.Abs(a / PursuitGrid - b / PursuitGrid);
            return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
        }

        public void SetCapturedAppearance()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].material;
                if (material == null) continue;
                Color capturedColor = material.HasProperty("_BaseColor")
                    ? material.GetColor("_BaseColor")
                    : material.color;
                if (renderers[i].name.Contains("Standard"))
                    capturedColor = new Color(0.18f, 0.38f, 0.68f);
                else if (renderers[i].name.Contains("Crimson Armor"))
                    capturedColor = new Color(0.30f, 0.43f, 0.58f);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", capturedColor);
                if (material.HasProperty("_Color")) material.SetColor("_Color", capturedColor);
            }
        }
    }

}