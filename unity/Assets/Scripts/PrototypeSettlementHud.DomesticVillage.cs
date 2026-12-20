using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class PrototypeSettlementHud
    {
        private static GUIStyle domesticStockValueStyle;
        private int marketDestinationIndex;
        private string marketWoodInput = "0";
        private string marketStoneInput = "0";
        private string marketIronInput = "0";
        private string marketFoodInput = "0";
        private string domesticRecruitmentCountText = "1";
        private Vector2 domesticVillageScrollPosition;

        private void DrawDomesticResourceCards(float resourceAreaWidth)
        {
            string[] cards = world.GetPrototypeResourceCardDetails();
            float gap = 5f;
            float cardWidth = (resourceAreaWidth - gap * 4f) / 5f;
            if (domesticStockValueStyle == null && titleStyle != null)
            {
                domesticStockValueStyle = new GUIStyle(titleStyle);
                domesticStockValueStyle.fontSize = 16;
                domesticStockValueStyle.alignment = TextAnchor.MiddleCenter;
                domesticStockValueStyle.clipping = TextClipping.Clip;
            }

            for (int i = 0; i < cards.Length && i < 5; i++)
            {
                string[] parts = cards[i].Split('|');
                if (parts.Length != 3) continue;
                Rect card = new Rect(24f + i * (cardWidth + gap), 16f, cardWidth, 40f);
                GUI.Box(card, GUIContent.none, panelStyle);
                DrawLabel(new Rect(card.x + 5f, card.y + 1f, card.width - 10f, 10f),
                    parts[0], bodyStyle);
                DrawLabel(new Rect(card.x + 5f, card.y + 10f, card.width - 10f, 19f),
                    parts[1], domesticStockValueStyle ?? titleStyle);
                if (i == 3)
                    GUI.Label(new Rect(card.x + 5f, card.y + 28f, card.width - 10f, 10f),
                        new GUIContent(parts[2], world.GetPrototypeFoodFlowTooltip()), bodyStyle);
                else
                    DrawLabel(new Rect(card.x + 5f, card.y + 28f, card.width - 10f, 10f),
                        parts[2], bodyStyle);
            }
        }

        private void DrawDomesticMilitaryOverview(float screenWidth, float scale)
        {
            // Keep this panel inside the visible screen at every supported resolution.
            // The previous fixed 20px text rows clipped wrapped Korean labels.
            float panelWidth = Mathf.Clamp(screenWidth * 0.25f, 330f, 390f);
            panelWidth = Mathf.Min(panelWidth, screenWidth - 28f);
            float xLeft = screenWidth - panelWidth - 14f;
            float yTop = PrototypeHudLayout.Margin + PrototypeHudLayout.TopBarHeight + 14f;
            float innerWidth = panelWidth - 24f;
            float line = 22f;
            float y = yTop + 9f;

            PrototypeForce garrison = world.GetPlayerGarrisonForceSnapshot();
            PrototypeArmyController army = FindFirstObjectByType<PrototypeArmyController>();
            PrototypeForce field = army == null ? new PrototypeForce() : army.GetForceSnapshot();
            int total = garrison.Total + field.Total;

            GUIStyle wrapped = new GUIStyle(bodyStyle);
            wrapped.wordWrap = true;
            wrapped.clipping = TextClipping.Overflow;

            float contentHeight = 0f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, 25f), "왕국 병력 현황", titleStyle);
            y += 28f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "총 보유 병력  " + total.ToString("N0") + "명", bodyStyle);
            y += line + 3f;

            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "야전군 · " + field.Total.ToString("N0") + "명", titleStyle);
            y += line;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line),
                "창병 " + field.spearman.ToString("N0") + "  ·  궁병 " + field.archer.ToString("N0"), wrapped);
            y += line;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line),
                "기병 " + field.cavalry.ToString("N0") + "  ·  공성추 " + field.ram.ToString("N0"), wrapped);
            y += line;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line),
                "투석기 " + field.catapult.ToString("N0"), wrapped);
            y += line + 4f;

            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "이동 상태", titleStyle);
            y += line + 1f;
            string movement = army == null ? "야전군 정보 없음" : army.GetDomesticMovementSummary();
            float movementHeight = Mathf.Max(34f, wrapped.CalcHeight(new GUIContent(movement), innerWidth));
            GUI.Label(new Rect(xLeft + 12f, y, innerWidth, movementHeight), movement, wrapped);
            y += movementHeight + 5f;

            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line),
                "영토 주둔군 · " + garrison.Total.ToString("N0") + "명", titleStyle);
            y += line + 1f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line),
                "창병 " + garrison.spearman.ToString("N0") +
                "  ·  궁병 " + garrison.archer.ToString("N0"), wrapped);
            y += line + 1f;
            string note = "왕국 내 모든 영토의 주둔 병력 합계";
            float noteHeight = Mathf.Max(28f, wrapped.CalcHeight(new GUIContent(note), innerWidth));
            GUI.Label(new Rect(xLeft + 12f, y, innerWidth, noteHeight), note, wrapped);
            contentHeight = y + noteHeight + 10f;

            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.10f, 0.12f, 0.11f, 0.96f);
            GUI.Box(new Rect(xLeft, yTop, panelWidth, contentHeight), GUIContent.none, panelStyle);
            GUI.backgroundColor = previous;
            // Draw the text after the panel background so the panel never covers labels.
            // Re-enter the same layout once, with a background-free pass.
            y = yTop + 9f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, 25f), "왕국 병력 현황", titleStyle);
            y += 28f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "총 보유 병력  " + total.ToString("N0") + "명", bodyStyle);
            y += line + 3f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "야전군 · " + field.Total.ToString("N0") + "명", titleStyle);
            y += line;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "창병 " + field.spearman.ToString("N0") + "  ·  궁병 " + field.archer.ToString("N0"), wrapped);
            y += line;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "기병 " + field.cavalry.ToString("N0") + "  ·  공성추 " + field.ram.ToString("N0"), wrapped);
            y += line;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "투석기 " + field.catapult.ToString("N0"), wrapped);
            y += line + 4f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "이동 상태", titleStyle);
            y += line + 1f;
            GUI.Label(new Rect(xLeft + 12f, y, innerWidth, movementHeight), movement, wrapped);
            y += movementHeight + 5f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "영토 주둔군 · " + garrison.Total.ToString("N0") + "명", titleStyle);
            y += line + 1f;
            DrawLabel(new Rect(xLeft + 12f, y, innerWidth, line), "창병 " + garrison.spearman.ToString("N0") + "  ·  궁병 " + garrison.archer.ToString("N0"), wrapped);
            y += line + 1f;
            GUI.Label(new Rect(xLeft + 12f, y, innerWidth, noteHeight), note, wrapped);
        }

        private void DrawDomesticVillagePanel(Rect rect)
        {
            float left = rect.x;
            float top = rect.y;
            float width = rect.width;
            float height = rect.height;
            Color oldBackground = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.10f, 0.12f, 0.11f, 0.98f);
            GUI.Box(rect, GUIContent.none, panelStyle);
            GUI.backgroundColor = oldBackground;

            Rect viewport = new Rect(left + 5f, top + 5f, width - 10f, height - 10f);
            const float contentHeight = 1800f;
            // Disable horizontal scrolling: it steals width from the controls and can
            // leave the right edge of buttons underneath the vertical scrollbar.
            float scrollContentWidth = Mathf.Max(180f, viewport.width - 22f);
            domesticVillageScrollPosition = GUI.BeginScrollView(viewport,
                domesticVillageScrollPosition,
                new Rect(0f, 0f, scrollContentWidth, contentHeight), false, true);
            float contentLeft = 8f;
            float contentWidth = Mathf.Max(160f, scrollContentWidth - 16f);
            top = 0f;
            DrawLabel(new Rect(contentLeft, top + 9f, contentWidth, 28f),
                "마을 관리", titleStyle);
            DrawSettlementNavigation(contentLeft, top + 38f, contentWidth);
            DrawLabel(new Rect(contentLeft, top + 72f, contentWidth * 0.62f, 40f),
                world.GetSelectedTerritorySummary(), bodyStyle);
            string heraldrySummary = world.GetPlayerCapitalHeraldrySummary();
            DrawLabel(new Rect(contentLeft + contentWidth * 0.63f, top + 72f,
                contentWidth * 0.37f, 20f), heraldrySummary, bodyStyle);
            GUI.enabled = !heraldrySummary.Contains("미발견");
            if (DrawButton(new Rect(contentLeft + contentWidth * 0.63f, top + 94f,
                contentWidth * 0.37f, 25f), "가문 문양 선택", campaignControlStyle))
            {
                if (world.TryCyclePlayerCapitalHeraldry())
                    feedback = "수도 배너의 가문 문양을 변경했습니다.";
            }
            GUI.enabled = true;

            bool playerSettlement = world.GetSelectedTerritoryFactionId() == "PLAYER";
            float y = top + 118f;
            float tabGap = 5f;
            float tabWidth = (contentWidth - tabGap * 2f) / 3f;
            string[] categories = { "경제 시설", "군사 시설", "왕권 시설" };
            for (int i = 0; i < categories.Length; i++)
            {
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = selectedBuildingCategory == i
                    ? new Color(0.48f, 0.38f, 0.20f, 1f)
                    : new Color(0.22f, 0.25f, 0.22f, 1f);
                if (DrawButton(new Rect(contentLeft + i * (tabWidth + tabGap),
                    y, tabWidth, 30f), categories[i], campaignControlStyle))
                {
                    selectedBuildingCategory = i;
                    selectedFacilityIndex = i == 0 ? 0 : i == 1 ? 6 : 10;
                }
                GUI.backgroundColor = old;
            }
            y += 36f;

            int firstFacility = selectedBuildingCategory == 0 ? 0 :
                selectedBuildingCategory == 1 ? 6 : 10;
            int lastFacility = selectedBuildingCategory == 0 ? 5 :
                selectedBuildingCategory == 1 ? 9 : 10;
            DrawLabel(new Rect(contentLeft, y, contentWidth, 24f),
                selectedBuildingCategory == 0 ? "자원 생산 기반" :
                selectedBuildingCategory == 1 ? "병종 모집과 장비 연구" :
                "왕국 발전과 건설 해금", titleStyle);
            y += 27f;

            const float rowHeight = 36f;
            for (int i = firstFacility; i <= lastFacility; i++)
            {
                int level = world.GetSelectedFacilityLevel(i);
                bool selected = selectedFacilityIndex == i;
                Rect row = new Rect(contentLeft, y, contentWidth, rowHeight - 3f);
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = selected
                    ? new Color(0.48f, 0.38f, 0.20f, 1f)
                    : new Color(0.22f, 0.25f, 0.22f, 1f);
                // Facility rows are navigation/inspection controls, not build commands.
                // They must remain selectable even when inspecting a neutral or enemy
                // settlement; ownership is enforced by the construction/recruitment actions.
                bool previousEnabled = GUI.enabled;
                GUI.enabled = true;
                if (GUI.Button(row, GUIContent.none, buttonStyle))
                {
                    selectedFacilityIndex = i;
                    world.SetSelectedFacilityForPresentation(i);
                }
                GUI.enabled = previousEnabled;
                GUI.backgroundColor = old;
                string levelText = level <= 0 ? "미건설" : "레벨 " + level;
                DrawLabel(new Rect(row.x + 9f, row.y + 2f,
                    row.width * 0.38f, row.height - 4f),
                    FacilityNames[i] + "  " + levelText, bodyStyle);
                DrawLabel(new Rect(row.x + row.width * 0.40f, row.y + 2f,
                    row.width * 0.58f - 8f, row.height - 4f),
                    level <= 0 ? "건설 필요" : world.GetSelectedFacilityProductionSummary(i),
                    bodyStyle);

                // Advance the row cursor inside the loop. Without this, every facility
                // receives the same Rect and the final item (for example, the ranch)
                // is the only row visible/clickable.
                y += rowHeight;
            }
            y += 2f;

            int selectedLevel = world.GetSelectedFacilityLevel(selectedFacilityIndex);
            int queuedLevel = world.GetSelectedFacilityQueuedLevel(selectedFacilityIndex);
            bool hasSelection = selectedFacilityIndex >= 0 &&
                selectedFacilityIndex < FacilityNames.Length && selectedLevel >= 0;
            bool canBuild = playerSettlement && hasSelection && selectedLevel < 5 &&
                world.CanUpgradeSelectedSettlementFacility(selectedFacilityIndex);
            string selectedText = hasSelection
                ? FacilityNames[selectedFacilityIndex] + "  ·  " +
                    (queuedLevel == 0 ? "첫 건설" : "다음 예약 레벨 " + (queuedLevel + 1))
                : "건설할 건물을 선택하세요.";
            DrawLabel(new Rect(contentLeft, y, contentWidth, 22f),
                selectedText, bodyStyle);
            y += 23f;
            if (hasSelection)
            {
                DrawLabel(new Rect(contentLeft, y, contentWidth, 22f),
                    "비용  " + GetFacilityConstructionCostSummary(selectedFacilityIndex) +
                    "  ·  " + world.GetSelectedFacilityConstructionStatus(selectedFacilityIndex),
                    bodyStyle);
            }
            y += 23f;
            GUI.enabled = canBuild;
            if (DrawButton(new Rect(contentLeft, y, contentWidth, 34f),
                queuedLevel == 0 ? "건물 건설" : "건물 업그레이드", campaignControlStyle))
            {
                bool queued = world.TryUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                feedback = queued ? FacilityNames[selectedFacilityIndex] +
                    " 건설 대기열에 추가했습니다." : "건설 실패 · 자원, 건물 해금 조건, 대기열을 확인하세요.";
            }
            GUI.enabled = true;
            y += 40f;

            if (hasSelection && selectedLevel > 0)
            {
                DrawLabel(new Rect(contentLeft, y, 104f, 26f), "모집 인원", bodyStyle);
                Rect countRect = new Rect(contentLeft + 108f, y, 76f, 26f);
                domesticRecruitmentCountText = GUI.TextField(countRect,
                    domesticRecruitmentCountText ?? "1", 4);
                int recruitCount;
                bool validRecruitCount = int.TryParse(domesticRecruitmentCountText,
                    out recruitCount) && recruitCount >= 1 && recruitCount <= 999;
                DrawLabel(new Rect(countRect.xMax + 8f, y,
                    contentWidth - (countRect.xMax - contentLeft) - 8f, 26f),
                    validRecruitCount ? "입력한 인원만큼 모집" : "1~999 사이 숫자를 입력하세요.",
                    bodyStyle);
                y += 30f;
                float halfRecruit = (contentWidth - 6f) * 0.5f;
                if (selectedFacilityIndex == 6)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 20f),
                        "병영 · 보병 모집", titleStyle);
                    y += 22f;
                    DrawDomesticRecruitButton(new Rect(contentLeft, y, halfRecruit, 30f),
                        "spearmen", "창병 모집", recruitCount, validRecruitCount);
                    DrawDomesticRecruitButton(new Rect(contentLeft + halfRecruit + 6f, y,
                        halfRecruit, 30f), "archers", "궁병 모집", recruitCount, validRecruitCount);
                    y += 34f;
                }
                else if (selectedFacilityIndex == 7)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 20f),
                        "기병대 · 기병 모집", titleStyle);
                    y += 22f;
                    DrawDomesticRecruitButton(new Rect(contentLeft, y, contentWidth, 30f),
                        "cavalry", "기병 모집", recruitCount, validRecruitCount);
                    y += 34f;
                }
                else if (selectedFacilityIndex == 8)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 20f),
                        "공방 · 공성 병기 모집", titleStyle);
                    y += 22f;
                    DrawDomesticRecruitButton(new Rect(contentLeft, y, halfRecruit, 30f),
                        "ram", "공성추 제작", recruitCount, validRecruitCount);
                    DrawDomesticRecruitButton(new Rect(contentLeft + halfRecruit + 6f, y,
                        halfRecruit, 30f), "catapult", "투석기 제작", recruitCount, validRecruitCount);
                    y += 34f;
                }
                else if (selectedFacilityIndex == 9)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 36f),
                        "대장간 · 레벨 " + selectedLevel +
                        "  /  병력 공격력·방어력 +" +
                        (selectedLevel * Mathf.Max(0, PrototypeCampaignBalanceSettings.Current.smithyCombatBonusPerLevel)) + "%", bodyStyle);
                    y += 38f;
                }
                else if (selectedFacilityIndex == 10)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 36f),
                        "영주성 · 건설 시간 단축 " +
                        Mathf.Min(
                            Mathf.Max(0, PrototypeCampaignBalanceSettings.Current.lordCastleConstructionSpeedMaximum),
                            selectedLevel * Mathf.Max(0, PrototypeCampaignBalanceSettings.Current.lordCastleConstructionSpeedPerLevel)) +
                        "%  /  상위 건물 레벨 해금",
                        bodyStyle);
                    y += 38f;
                }
            }

            if (selectedFacilityIndex == 4 && selectedLevel > 0)
            {
                DrawLabel(new Rect(contentLeft, y, contentWidth, 20f), "시장 · 마을 간 자원 수송", titleStyle);
                y += 21f;
                string[] destinations = world.GetPlayerSettlementOptionLabels();
                int[] coordinates = world.GetPlayerSettlementOptionCoordinates();
                if (destinations.Length > 1 && coordinates.Length == destinations.Length * 2)
                {
                    marketDestinationIndex = Mathf.Clamp(marketDestinationIndex, 0, destinations.Length - 1);
                    float destinationButtonWidth = contentWidth * 0.48f;
                    if (DrawButton(new Rect(contentLeft, y, destinationButtonWidth, 25f),
                        "도착지  " + destinations[marketDestinationIndex], campaignControlStyle))
                        marketDestinationIndex = (marketDestinationIndex + 1) % destinations.Length;
                    DrawLabel(new Rect(contentLeft + destinationButtonWidth + 5f, y,
                        contentWidth - destinationButtonWidth - 5f, 25f),
                        "운송량 " + (selectedLevel * 1000).ToString("N0"), bodyStyle);
                    y += 28f;
                    float fieldGap = 4f;
                    float fieldWidth = (contentWidth - fieldGap * 3f) / 4f;
                    marketWoodInput = GUI.TextField(new Rect(contentLeft, y, fieldWidth, 23f), marketWoodInput);
                    marketStoneInput = GUI.TextField(new Rect(contentLeft + fieldWidth + fieldGap, y, fieldWidth, 23f), marketStoneInput);
                    marketIronInput = GUI.TextField(new Rect(contentLeft + (fieldWidth + fieldGap) * 2f, y, fieldWidth, 23f), marketIronInput);
                    marketFoodInput = GUI.TextField(new Rect(contentLeft + (fieldWidth + fieldGap) * 3f, y, fieldWidth, 23f), marketFoodInput);
                    y += 25f;
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 16f), "목재      석재      철        식량", bodyStyle);
                    y += 17f;
                    int wood = 0, stone = 0, iron = 0, food = 0;
                    bool validCargo = int.TryParse(marketWoodInput, out wood) &&
                        int.TryParse(marketStoneInput, out stone) && int.TryParse(marketIronInput, out iron) &&
                        int.TryParse(marketFoodInput, out food) && wood >= 0 && stone >= 0 && iron >= 0 && food >= 0 &&
                        (long)wood + stone + iron + food > 0;
                    GUI.enabled = validCargo;
                    if (DrawButton(new Rect(contentLeft, y, contentWidth, 27f), "상인 수송 출발", campaignControlStyle))
                    {
                        string reason;
                        bool sent = world.TryDispatchSelectedSettlementResources(coordinates[marketDestinationIndex * 2],
                            coordinates[marketDestinationIndex * 2 + 1], wood, stone, iron, food, out reason);
                        feedback = sent ? "상인 수송을 출발시켰습니다." : reason;
                        if (sent) marketWoodInput = marketStoneInput = marketIronInput = marketFoodInput = "0";
                    }
                    GUI.enabled = true;
                    y += 29f;
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 32f), world.GetSelectedSettlementTransportSummary(), bodyStyle);
                    y += 34f;
                }
                else
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 32f), "수송할 다른 마을이 없습니다. 먼저 영토를 확장하세요.", bodyStyle);
                    y += 34f;
                }
            }
            DrawLabel(new Rect(contentLeft, y + 4f,
                contentWidth, 54f), feedback, bodyStyle);
            GUI.EndScrollView();
        }

        private void DrawDomesticConstructionQueueBar(float screenWidth, float screenHeight)
        {
            PrototypeHudRects layout = PrototypeHudLayout.Current(showChronicle, true);
            float availableLeft = layout.settlementPanel.xMax + 12f;
            float availableWidth = Mathf.Max(220f, screenWidth - availableLeft - 14f);
            float barWidth = Mathf.Min(720f, availableWidth);
            const float barHeight = 66f;
            Rect bar = new Rect(availableLeft + (availableWidth - barWidth) * 0.5f,
                screenHeight - barHeight - 14f, barWidth, barHeight);
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.10f, 0.12f, 0.11f, 0.97f);
            GUI.Box(bar, GUIContent.none, panelStyle);
            GUI.backgroundColor = previous;
            DrawLabel(new Rect(bar.x + 12f, bar.y + 6f, 116f, 22f),
                "건설 대기열", titleStyle);
            DrawLabel(new Rect(bar.x + 132f, bar.y + 7f,
                bar.width - 144f, 50f),
                world.GetSelectedConstructionQueueSummary(), bodyStyle);
        }

        private void DrawDomesticRecruitButton(Rect rect, string unitType, string label,
            int recruitmentCount, bool validRecruitmentCount)
        {
            bool canRecruit = validRecruitmentCount &&
                world.CanRecruitPlayerUnit(unitType, recruitmentCount);
            GUI.enabled = canRecruit;
            string costSummary = GetDomesticRecruitmentCostSummary(unitType, recruitmentCount);
            if (DrawButton(rect, label + " " + recruitmentCount + "명  ·  " +
                costSummary, campaignControlStyle))
            {
                string reason;
                world.TryRecruitPlayerUnit(unitType, recruitmentCount, out reason);
                feedback = reason;
            }
            GUI.enabled = true;
        }

        private static string GetDomesticRecruitmentCostSummary(string unitType, int count)
        {
            PrototypeResourceBundle unitCost;
            int unitAmount;
            if (!PrototypeRecruitmentRules.TryGetTerms(unitType, out unitCost, out unitAmount))
                return "비용 정보 없음";
            long wood = ((long)unitCost.wood * count + unitAmount - 1L) / unitAmount;
            long iron = ((long)unitCost.iron * count + unitAmount - 1L) / unitAmount;
            long food = ((long)unitCost.food * count + unitAmount - 1L) / unitAmount;
            long gold = ((long)unitCost.gold * count + unitAmount - 1L) / unitAmount;
            return "총 비용: " +
                FormatCampaignResourceCost((int)wood, 0, (int)iron,
                    (int)food, (int)gold);
        }
    }
}