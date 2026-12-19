#if UNITY_EDITOR
using UnityEngine;
using Eldoria;
using Eldoria.WorldPrototype;

namespace Eldoria.Editor
{
    public static class PrototypeScreenRouterValidation
    {
        public static void Run()
        {
            float originalTimeScale = Time.timeScale;
            GameObject host = new GameObject("Screen Router Validation");
            try
            {
                PrototypeScreenRouter router = host.AddComponent<PrototypeScreenRouter>();
                int changeEvents = 0;
                PrototypeScreenRouter.Screen lastScreen = PrototypeScreenRouter.Screen.Domestic;
                System.Action<PrototypeScreenRouter.Screen> listener = screen =>
                {
                    changeEvents++;
                    lastScreen = screen;
                };
                router.ScreenChanged += listener;

                Check(router.CurrentScreen == PrototypeScreenRouter.Screen.Domestic,
                    "New campaign screen routers default to Domestic");
                router.ShowWorldMap();
                Check(router.IsWorldMap && changeEvents == 1 &&
                    lastScreen == PrototypeScreenRouter.Screen.WorldMap,
                    "World Map navigation changes presentation state and raises one event");
                router.ShowWorldMap();
                Check(changeEvents == 1,
                    "Selecting the active screen does not emit duplicate change events");
                router.ShowDomestic();
                Check(router.IsDomestic && changeEvents == 2 &&
                    lastScreen == PrototypeScreenRouter.Screen.Domestic,
                    "Returning to Domestic preserves a deterministic two-transition event sequence");
                router.SetScreen((PrototypeScreenRouter.Screen)99);
                Check(router.IsDomestic && changeEvents == 2,
                    "Invalid screen values are rejected without changing presentation state");
                Check(PrototypeScreenPresentation.IsDomestic(router) &&
                    PrototypeScreenPresentation.ShouldShowSettlementPanel(router) &&
                    !PrototypeScreenPresentation.ShouldShowRealmCommandPanel(router) &&
                    PrototypeScreenPresentation.CanShowDomesticTab("Overview") &&
                    PrototypeScreenPresentation.CanShowDomesticTab("Economy") &&
                    !PrototypeScreenPresentation.CanShowDomesticTab("Military"),
                    "Domestic screen owns settlement management and only overview/economy tabs");
                router.ShowWorldMap();
                Check(!PrototypeScreenPresentation.IsDomestic(router) &&
                    !PrototypeScreenPresentation.ShouldShowSettlementPanel(router) &&
                    PrototypeScreenPresentation.ShouldShowRealmCommandPanel(router) &&
                    PrototypeScreenPresentation.CanShowWorldMapTab("Military") &&
                    PrototypeScreenPresentation.CanShowWorldMapTab("Diplomacy") &&
                    !PrototypeScreenPresentation.CanShowWorldMapTab("Economy"),
                    "World map owns realm commands, field-army and diplomacy tabs");
                router.ShowDomestic();
                bool layoutRangesValid = true;
                float[,] supportedSizes = { { 1190f, 670f }, { 2560f, 1440f } };
                for (int sizeIndex = 0; sizeIndex < supportedSizes.GetLength(0); sizeIndex++)
                {
                    PrototypeHudRects domesticRects = PrototypeHudLayout.Compute(
                        supportedSizes[sizeIndex, 0], supportedSizes[sizeIndex, 1], false);
                    PrototypeHudRects domesticViewRects = PrototypeHudLayout.Compute(
                        supportedSizes[sizeIndex, 0], supportedSizes[sizeIndex, 1], false, true);
                    PrototypeHudRects chronicleRects = PrototypeHudLayout.Compute(
                        supportedSizes[sizeIndex, 0], supportedSizes[sizeIndex, 1], true);
                    float domesticPanelRatio = domesticViewRects.settlementPanel.width /
                        domesticViewRects.width;
                    layoutRangesValid &= domesticRects.firstFiveMinutesGuide.xMin >= 0f &&
                        domesticRects.firstFiveMinutesGuide.yMin >= 0f &&
                        domesticRects.firstFiveMinutesGuide.xMax <= domesticRects.width &&
                        domesticRects.firstFiveMinutesGuide.yMax <= domesticRects.height &&
                        !domesticRects.topBar.Overlaps(domesticRects.leftPanel) &&
                        !domesticRects.leftPanel.Overlaps(domesticRects.settlementPanel) &&
                        !domesticRects.settlementPanel.Overlaps(domesticRects.commandPanel) &&
                        !domesticRects.leftPanel.Overlaps(domesticRects.commandPanel) &&
                        domesticPanelRatio >= 0.20f && domesticPanelRatio <= 0.35f &&
                        domesticViewRects.settlementPanel.yMin >= domesticViewRects.topBar.yMax &&
                        domesticViewRects.settlementPanel.yMax <= domesticViewRects.height &&
                        domesticViewRects.commandPanel.width == 0f &&
                        !chronicleRects.commandPanel.Overlaps(chronicleRects.chroniclePanel);
                }
                Check(layoutRangesValid,
                    "Domestic, world-map command, and chronicle panel geometry remains separated at supported screen extremes");
                Check(Mathf.Approximately(Time.timeScale, originalTimeScale),
                    "Screen navigation does not pause or accelerate the campaign clock");

                Check(PrototypeSettlementHud.LocalizeUiText("REALM STATUS") == "왕국 현황" &&
                    PrototypeSettlementHud.LocalizeUiText("TREASURY & PRODUCTION") == "국고 및 생산",
                    "Player campaign section headings are presented in Korean");
                Check(PrototypeArmyController.GetPlayerNextActionGuidance(true, true, false, true)
                        .Contains("야전군이 전멸") &&
                    PrototypeArmyController.GetPlayerNextActionGuidance(true, false, true, true)
                        .Contains("전쟁이 진행 중") &&
                    PrototypeArmyController.GetPlayerNextActionGuidance(true, false, false, true)
                        .Contains("외교 탭") &&
                    PrototypeArmyController.GetPlayerNextActionGuidance(false, false, false, false)
                        .Contains("캠페인이 종료"),
                    "Overview onboarding recommends the next player action from live campaign state");
                Check(PrototypeSettlementHud.LocalizeUiText("VASSAL OF AI_003") == "종주국: 세력 003" &&
                    PrototypeSettlementHud.LocalizeUiText("Spearmen 12   Archers 8") == "창병 12   궁병 8",
                    "Legacy field-army overview labels remain localized during the military architecture migration");
                Check(PrototypeArmyController.GetBattlePlanForceCountSummary(43, 18) ==
                        "우리 야전군 병력 43명 / 적 주둔군 18명" &&
                    PrototypeSettlementHud.LocalizeUiText(
                        "Your field army has been defeated. Select a friendly settlement and recruit troops to reconstitute it.")
                        .Contains("아군 정착지에서 병사를 모집하면 야전군이 재편성됩니다"),
                    "Legacy field-army guidance remains localized until the village-garrison interface replaces it");
                Check(PrototypeSettlementHud.LocalizeUiText(
                    "The campaign simulation continues while this screen is open.") ==
                    "이 화면을 열어 두어도 캠페인 시간은 계속 흐릅니다.",
                    "World-map help text is fully localized rather than exposing English instructions");
                Check(PrototypeArmyController.GetBattleRiskGuidance("assault",
                        new Eldoria.WorldPrototype.PrototypeCombatResult {
                            winner = "defender", attackerLoss = 1f, defenderLoss = 0f
                        }).Contains("수비 측 우세") &&
                    PrototypeArmyController.GetBattleRiskGuidance("assault",
                        new Eldoria.WorldPrototype.PrototypeCombatResult {
                            winner = "attacker", attackerLoss = 0.8f, defenderLoss = 1f
                        }).Contains("큰 피해") &&
                    PrototypeArmyController.GetBattleRiskGuidance("raid",
                        new Eldoria.WorldPrototype.PrototypeCombatResult {
                            winner = "attacker"
                        }).Contains("영토를 점령하지 않습니다") &&
                    PrototypeArmyController.GetBattleRiskGuidance("skirmish",
                        new Eldoria.WorldPrototype.PrototypeCombatResult {
                            winner = "attacker"
                        }).Contains("견제전"),
                    "Battle preview gives command-specific Korean risk and capture guidance");

                Eldoria.PrototypeCampaignBalanceSettings previousBalance =
                    Eldoria.PrototypeCampaignBalanceSettings.Current;
                Eldoria.PrototypeCampaignBalanceSettings.Current =
                    Eldoria.PrototypeCampaignBalanceSettings.CreateDefaults();
                try
                {
                    var shortageFixture = new Eldoria.PrototypeResourceBundle {
                        wood = 10, stone = 5, iron = 3, food = 30, gold = 15
                    };
                    Check(PrototypeSettlementHud.GetResourceShortageSummary(shortageFixture,
                        4, 5, 1, 12, 15) == "목재 6 부족 · 철 2 부족 · 식량 18 부족" &&
                        PrototypeSettlementHud.GetResourceShortageSummary(shortageFixture,
                            10, 5, 3, 30, 15) == string.Empty,
                        "Player command availability reports exact missing resources and clears when affordable");
                    Check(PrototypeSettlementHud.GetRecruitmentCostSummary("spearmen") ==
                        "창병 5명 모집 · 비용: 목재 10 · 철 5 · 식량 30 · 금화 15" &&
                        PrototypeSettlementHud.GetFrontierClaimCostSummary() ==
                        "목재 10 · 식량 5 · 금화 5" &&
                        PrototypeSettlementHud.GetSettlementFoundationCostSummary() ==
                        "정착지 건설 총비용: 목재 60 · 석재 30 · 금화 40",
                        "Player-facing recruitment, frontier, and settlement costs match canonical campaign rules");
                    Eldoria.PrototypeCampaignBalanceSettings balance =
                        Eldoria.PrototypeCampaignBalanceSettings.Current;
                    // Pin the production fixture explicitly so this assertion verifies the
                    // per-level formula, independent of the live campaign balance asset.
                    balance.facilityFarmHourlyYield = 2;
                    balance.facilityLumberyardHourlyYield = 2;
                    balance.facilityQuarryHourlyYield = 1;
                    balance.facilityMineHourlyYield = 1;
                    balance.facilityMarketHourlyYield = 0; // Legacy field is intentionally inactive.
                    balance.facilityPastureHourlyYield = 1;
                    balance.constructionWorkHours = 36;
                    balance.farmWood = 27;
                    Check(PrototypeSettlementHud.GetFacilityConstructionCostSummary(0) ==
                        "목재 27 · 금화 15 · 작업 36시간",
                        "Facility cost and work-hour presentation follows live campaign balance settings");
                    balance.constructionLevel2WorkHours = 48;
                    Check(PrototypeCampaignFacilityRules.GetConstructionWorkHours(1) == 36 &&
                        PrototypeCampaignFacilityRules.GetConstructionWorkHours(2) == 48,
                        "Facility construction duration follows the configured target level without a first-upgrade exception");
                }
                finally
                {
                    Eldoria.PrototypeCampaignBalanceSettings.Current = previousBalance;
                }

                var playerConstructionTile = new PrototypeTerritoryTile {
                    isLand = true, ownerFactionId = "PLAYER",
                    settlementId = "Validation Capital", x = 0, z = 0
                };
                var aiConstructionTile = new PrototypeTerritoryTile {
                    isLand = true, ownerFactionId = "AI_001",
                    settlementId = "AI Validation Town", x = 1, z = 0
                };
                var constructionWorld = new PrototypeTerritoryWorld {
                    width = 2, height = 1,
                    factionIds = new System.Collections.Generic.List<string> { "PLAYER", "AI_001" },
                    tiles = new System.Collections.Generic.List<PrototypeTerritoryTile> {
                        playerConstructionTile, aiConstructionTile
                    }
                };
                string constructionReason;
                var completedConstruction = new System.Collections.Generic.List<PrototypeCompletedSettlementConstruction>();
                bool playerUpgradeQueued = constructionWorld.TryEnqueueFacilityConstruction(
                    "PLAYER", 0, 0, 0, 24, out constructionReason);
                bool aiUpgradeQueued = constructionWorld.TryEnqueueFacilityConstruction(
                    "AI_001", 1, 0, 0, 24, out constructionReason);
                Check(playerUpgradeQueued && aiUpgradeQueued &&
                    playerConstructionTile.constructionQueue[0].remainingWorkHours == 24 &&
                    aiConstructionTile.constructionQueue[0].remainingWorkHours == 24,
                    "Player and AI facility construction use the same campaign-hour duration");
                constructionWorld.AdvanceSettlementConstruction(1, completedConstruction);
                Check(playerConstructionTile.constructionQueue[0].remainingWorkHours == 23 &&
                    aiConstructionTile.constructionQueue[0].remainingWorkHours == 23 &&
                    completedConstruction.Count == 0,
                    "Campaign-hour advancement reduces player and AI construction queues equally");
                constructionWorld.AdvanceSettlementConstruction(23, completedConstruction);
                Check(playerConstructionTile.farmLevel == 1 &&
                    aiConstructionTile.farmLevel == 1 &&
                    completedConstruction.Count == 2,
                    "Player and AI facility construction complete after the same 24 campaign hours");
                Check(constructionWorld.TryEnqueueFacilityConstruction(
                        "PLAYER", 0, 0, 1, 24, out constructionReason) &&
                    playerConstructionTile.constructionQueue[0].remainingWorkHours == 24,
                    "Subsequent facility upgrades retain the configured campaign-hour duration");
                Check(WorldPrototypeBootstrap.FormatFacilityConstructionStatus(24, 0, 60) ==
                        "건설 중 · 24 캠페인 시간 · 실제 약 24분 남음" &&
                    WorldPrototypeBootstrap.FormatFacilityConstructionStatus(24, 1, 60) ==
                        "건설 대기 2번째 · 24 캠페인 시간 · 실제 약 24분",
                    "Domestic facility status displays campaign-hour work and estimated real time without a first-upgrade exception");
                Eldoria.PrototypeCampaignBalanceSettings productionBalance =
                    Eldoria.PrototypeCampaignBalanceSettings.Current;
                Check(WorldPrototypeBootstrap.FormatFacilityProductionSummary(0, 1) ==
                        "시간당 +" + System.Math.Max(0, productionBalance.facilityFarmHourlyYield) + " 식량" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(1, 3) ==
                        "시간당 +" + (3 * System.Math.Max(0, productionBalance.facilityLumberyardHourlyYield)) + " 목재" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(2, 2) ==
                        "시간당 +" + (2 * System.Math.Max(0, productionBalance.facilityQuarryHourlyYield)) + " 석재" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(3, 4) ==
                        "시간당 +" + (4 * System.Math.Max(0, productionBalance.facilityMineHourlyYield)) + " 철" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(4, 2) == "금화로 자원 교환 가능" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(4, 0) == "시장 건설 필요" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(5, 3) ==
                        "시간당 +" + (3 * System.Math.Max(0, productionBalance.facilityPastureHourlyYield)) + " 식량" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(5, 0) == "시간당 +0 식량" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(6, 1) == "보병 모집 해금" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(7, 1) == "기병 모집 해금" &&
                    WorldPrototypeBootstrap.FormatFacilityProductionSummary(8, 1) == "공성 병기 모집 해금",
                    "Domestic facility cards show production for productive facilities and exchange access for markets");
                Check(WorldPrototypeBootstrap.FormatSettlementEconomySummary(
                    28, 14, 6, 4, 3) ==
                    "정착지 시간당 생산  식량 +28 · 목재 +14 · 석재 +6 · 철 +4 · 금화 +3",
                    "Domestic settlement overview formats all five hourly production totals in a single Korean summary");
                Check(WorldPrototypeBootstrap.FormatPlayerSettlementPortfolioSummary(
                    3, 45000, 28, 14, 6, 4, 3, 2, 17) ==
                    "왕국 전체 3곳 · 인구 45,000 · 시간당 식량 +28 목재 +14 석재 +6 철 +4 금화 +3 · 건설 대기 2건 · 시설 레벨 합계 17" &&
                    WorldPrototypeBootstrap.FormatPlayerSettlementPortfolioSummary(
                        0, 0, 0, 0, 0, 0, 0, 0, 0) == "우리 왕국 정착지 없음",
                    "Domestic portfolio overview formats aggregate population, five-resource production, construction queue, and facility levels");

                var exposedSettlement = new PrototypeTerritoryTile {
                    settlementId = "Frontier Hold", x = 3, z = 5,
                    garrisonSpearmen = 8, garrisonArchers = 4,
                    wallLevel = 2, buildingLevel = 1
                };
                var undefendedSettlement = new PrototypeTerritoryTile {
                    settlementId = "Quiet Village", x = 1, z = 2
                };
                Check(WorldPrototypeBootstrap.FormatSettlementDefenseOverviewEntry(
                    1, exposedSettlement, 30, true) ==
                    "1. Frontier Hold [4,6] · 전선 · 주둔 12/30 · 성벽 2 · 방어 시설 1" &&
                    WorldPrototypeBootstrap.FormatSettlementDefenseOverviewEntry(
                    2, undefendedSettlement, 12, false) ==
                    "2. Quiet Village [2,3] · 방어 취약 · 주둔 0/12 · 성벽 0 · 방어 시설 0",
                    "Settlement defense overview clearly distinguishes exposed and undefended holdings");

                int eventsBeforeUnsubscribe = changeEvents;
                router.ScreenChanged -= listener;
                router.ShowWorldMap();
                Check(changeEvents == eventsBeforeUnsubscribe,
                    "Unsubscribed screen listeners receive no further events");

                PrototypeGameSession session = host.AddComponent<PrototypeGameSession>();
                session.RefreshRuntimeReferences();
                Check(Mathf.Approximately(session.CampaignHourAccumulator, 0f),
                    "A new game session starts with an empty campaign-hour accumulator");
                Check(!session.TryConsumeCampaignHour(29f, 60f) &&
                    Mathf.Approximately(session.CampaignHourAccumulator, 29f),
                    "The shared session retains elapsed time until a full campaign hour is due");
                Check(session.TryConsumeCampaignHour(31f, 60f) &&
                    Mathf.Approximately(session.CampaignHourAccumulator, 0f),
                    "The shared session consumes exactly one fixed campaign hour");
                session.TryConsumeCampaignHour(17f, 60f);
                session.ResetCampaignClock();
                Check(Mathf.Approximately(session.CampaignHourAccumulator, 0f),
                    "New campaigns and restored saves can reset the session-owned clock backlog");

                session.PlayerEconomy.InitializeStocks(125, 90, 65, 1200, 175);
                Check(session.PlayerEconomy.Wood == 125 && session.PlayerEconomy.Stone == 90 &&
                    session.PlayerEconomy.Iron == 65 && session.PlayerEconomy.Food == 1200 &&
                    session.PlayerEconomy.Gold == 175,
                    "The session initializes all five resource stocks from serialized campaign defaults");
                session.PlayerEconomy.InitializeStocks(1, 1, 1, 1, 1);
                Check(session.PlayerEconomy.Wood == 125 && session.PlayerEconomy.Stone == 90 &&
                    session.PlayerEconomy.Iron == 65 && session.PlayerEconomy.Food == 1200 &&
                    session.PlayerEconomy.Gold == 175,
                    "Serialized stock initialization cannot overwrite an active session economy");
                var treasurySnapshot = new PrototypeResourceBundle
                {
                    wood = session.PlayerEconomy.Wood,
                    stone = session.PlayerEconomy.Stone,
                    iron = session.PlayerEconomy.Iron,
                    food = session.PlayerEconomy.Food,
                    gold = session.PlayerEconomy.Gold
                };
                treasurySnapshot.gold -= 25;
                Debug.Log("ELDORIA TREASURY SNAPSHOT DIAGNOSTIC: live=" +
                    session.PlayerEconomy.Gold + ", snapshot=" + treasurySnapshot.gold);
                Check(session.PlayerEconomy.Gold == 175 && treasurySnapshot.gold == 150,
                    "Command treasury snapshots cannot mutate live session stocks before successful execution");
                var validCost = new PrototypeResourceBundle { wood = 10, iron = 5, gold = 20 };
                string spendReason;
                bool spendSucceeded = session.TrySpendPlayerResources(validCost, out spendReason, "Validation order");
                Debug.Log("ELDORIA TREASURY RECEIPT DIAGNOSTIC: success=" + spendSucceeded +
                    ", reason=" + spendReason + ", wood=" + session.PlayerEconomy.Wood +
                    ", iron=" + session.PlayerEconomy.Iron + ", gold=" + session.PlayerEconomy.Gold +
                    ", receipt=" + session.LastResourceTransactionSummary);
                Check(spendSucceeded && session.PlayerEconomy.Wood == 115 &&
                    session.PlayerEconomy.Iron == 60 && session.PlayerEconomy.Gold == 155 &&
                    session.LastResourceTransactionSummary ==
                    "Validation order cost: W10 S0 I5 F0 G20",
                    "Successful treasury transactions deduct costs and publish an exact resource receipt");
                var excessiveCost = new PrototypeResourceBundle { food = 2000 };
                int goldBeforeRejectedSpend = session.PlayerEconomy.Gold;
                Check(!session.TrySpendPlayerResources(excessiveCost, out spendReason) &&
                    session.PlayerEconomy.Food == 1200 &&
                    session.PlayerEconomy.Gold == goldBeforeRejectedSpend,
                    "Rejected treasury costs leave every resource stock unchanged");
                var negativeCost = new PrototypeResourceBundle { wood = -1 };
                Check(!session.TrySpendPlayerResources(negativeCost, out spendReason) &&
                    session.PlayerEconomy.Wood == 115,
                    "Negative resource costs are rejected without changing the treasury");

                session.PlayerEconomy.FractionalProduction[0] = 0.75f;
                session.PlayerEconomy.FractionalProduction[3] = 0.5f;
                session.PlayerEconomy.FractionalFoodUpkeep = 0.25f;
                session.PlayerEconomy.FoodUpkeepPerHour = 7;
                Check(session.PlayerEconomy.FractionalProduction.Length == 5 &&
                    Mathf.Approximately(session.PlayerEconomy.FractionalProduction[0], 0.75f) &&
                    Mathf.Approximately(session.PlayerEconomy.FractionalProduction[3], 0.5f) &&
                    Mathf.Approximately(session.PlayerEconomy.FractionalFoodUpkeep, 0.25f) &&
                    session.PlayerEconomy.FoodUpkeepPerHour == 7,
                    "The shared session retains all five fractional production streams and food upkeep carry");
                session.PlayerEconomy.Reset();
                Check(Mathf.Approximately(session.PlayerEconomy.FractionalProduction[0], 0f) &&
                    Mathf.Approximately(session.PlayerEconomy.FractionalProduction[3], 0f) &&
                    Mathf.Approximately(session.PlayerEconomy.FractionalFoodUpkeep, 0f) &&
                    session.PlayerEconomy.FoodUpkeepPerHour == 0,
                    "The session resets transient player-economy carry for a new campaign");

                session.Selection.SelectTile(12, 8, "Shared selected settlement");
                router.ShowDomestic();
                router.ShowWorldMap();
                Check(session.Selection.HasTile && session.Selection.TileX == 12 &&
                    session.Selection.TileZ == 8 &&
                    session.Selection.Summary == "Shared selected settlement",
                    "Shared campaign selection survives switching between independent screens");
                Check(session.Screens == router,
                    "Campaign screens resolve the same router through their shared game session");

                var movementHierarchy = new PrototypeFactionHierarchy();
                movementHierarchy.CreateStartingFactions(45);
                movementHierarchy.Find("AI_001").overlordId = "PLAYER";
                var playerRealmTile = new PrototypeTerritoryTile {
                    isLand = true, ownerFactionId = "PLAYER"
                };
                var vassalRealmTile = new PrototypeTerritoryTile {
                    isLand = true, ownerFactionId = "AI_001"
                };
                var hostileTile = new PrototypeTerritoryTile {
                    isLand = true, ownerFactionId = "AI_002"
                };
                var unclaimedTile = new PrototypeTerritoryTile { isLand = true };
                var waterTile = new PrototypeTerritoryTile {
                    isLand = false, ownerFactionId = "PLAYER"
                };
                Check(WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    playerRealmTile, movementHierarchy) &&
                    WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    vassalRealmTile, movementHierarchy) &&
                    !WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    hostileTile, movementHierarchy) &&
                    !WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    unclaimedTile, movementHierarchy) &&
                    !WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    waterTile, movementHierarchy) &&
                    !WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    null, movementHierarchy),
                    "Army reposition destinations accept player and vassal land only");
                movementHierarchy.Find("AI_001").isEliminated = true;
                Check(!WorldPrototypeBootstrap.IsLegalPlayerArmyDestination(
                    vassalRealmTile, movementHierarchy),
                    "Army reposition destinations reject eliminated vassal holdings");
                session.Selection.Clear();
                Check(!session.Selection.HasTile && session.Selection.TileX == -1 &&
                    session.Selection.TileZ == -1,
                    "Selection state can be cleared without altering campaign world state");
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                Object.DestroyImmediate(host);
            }
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA SCREEN CHECK PASSED: " + label);
            else Debug.LogError("ELDORIA SCREEN CHECK FAILED: " + label);
        }
    }
}
#endif
