using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class PrototypeSettlementHud
    {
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

            float contentLeft = left + 14f;
            float contentWidth = width - 28f;
            DrawLabel(new Rect(contentLeft, top + 9f, contentWidth, 28f),
                "마을 관리", titleStyle);
            DrawSettlementNavigation(left + 8f, top + 38f, width - 16f);
            DrawLabel(new Rect(contentLeft, top + 72f, contentWidth, 40f),
                world.GetSelectedTerritorySummary(), bodyStyle);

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
                GUI.enabled = playerSettlement && level >= 0;
                if (GUI.Button(row, GUIContent.none, buttonStyle))
                {
                    selectedFacilityIndex = i;
                    world.SetSelectedFacilityForPresentation(i);
                }
                GUI.enabled = true;
                GUI.backgroundColor = old;
                string levelText = level <= 0 ? "미건설" : "레벨 " + level;
                DrawLabel(new Rect(row.x + 9f, row.y + 2f,
                    row.width * 0.38f, row.height - 4f),
                    FacilityNames[i] + "  " + levelText, bodyStyle);
                DrawLabel(new Rect(row.x + row.width * 0.40f, row.y + 2f,
                    row.width * 0.58f - 8f, row.height - 4f),
                    level <= 0 ? "건설 필요" : world.GetSelectedFacilityProductionSummary(i),
                    bodyStyle);
            }
            y += (lastFacility - firstFacility + 1) * rowHeight + 2f;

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
                selectedLevel == 0 ? "건물 건설" : "건물 업그레이드", campaignControlStyle))
            {
                bool queued = world.TryUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                feedback = queued ? FacilityNames[selectedFacilityIndex] +
                    " 건설 대기열에 추가했습니다." : "건설 실패 · 자원, 영주성 레벨, 대기열을 확인하세요.";
            }
            GUI.enabled = true;
            y += 40f;

            if (hasSelection && selectedLevel > 0)
            {
                float halfRecruit = (contentWidth - 6f) * 0.5f;
                if (selectedFacilityIndex == 6)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 20f),
                        "병영 · 보병 모집", titleStyle);
                    y += 22f;
                    DrawDomesticRecruitButton(new Rect(contentLeft, y, halfRecruit, 30f),
                        "spearmen", "창병 모집");
                    DrawDomesticRecruitButton(new Rect(contentLeft + halfRecruit + 6f, y,
                        halfRecruit, 30f), "archers", "궁병 모집");
                    y += 34f;
                }
                else if (selectedFacilityIndex == 7)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 20f),
                        "기병대 · 기병 모집", titleStyle);
                    y += 22f;
                    DrawDomesticRecruitButton(new Rect(contentLeft, y, contentWidth, 30f),
                        "cavalry", "기병 모집");
                    y += 34f;
                }
                else if (selectedFacilityIndex == 8)
                {
                    DrawLabel(new Rect(contentLeft, y, contentWidth, 20f),
                        "공방 · 공성 병기 모집", titleStyle);
                    y += 22f;
                    DrawDomesticRecruitButton(new Rect(contentLeft, y, halfRecruit, 30f),
                        "ram", "공성추 제작");
                    DrawDomesticRecruitButton(new Rect(contentLeft + halfRecruit + 6f, y,
                        halfRecruit, 30f), "catapult", "투석기 제작");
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

            float remaining = top + height - y - 78f;
            float queueHeight = Mathf.Clamp(remaining, 82f, 126f);
            Rect queueRect = new Rect(contentLeft, y, contentWidth, queueHeight);
            Color queueBackground = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.15f, 0.17f, 0.16f, 1f);
            GUI.Box(queueRect, GUIContent.none, panelStyle);
            GUI.backgroundColor = queueBackground;
            DrawLabel(new Rect(queueRect.x + 9f, queueRect.y + 6f,
                queueRect.width - 18f, 22f), "건설 대기열", titleStyle);
            DrawLabel(new Rect(queueRect.x + 9f, queueRect.y + 30f,
                queueRect.width - 18f, queueRect.height - 36f),
                world.GetSelectedConstructionQueueSummary(), bodyStyle);
            DrawLabel(new Rect(contentLeft, top + height - 31f,
                contentWidth, 24f), feedback, bodyStyle);
        }

        private void DrawDomesticRecruitButton(Rect rect, string unitType, string label)
        {
            GUI.enabled = world.CanRecruitPlayerUnit(unitType);
            if (DrawButton(rect, label + "  ·  " +
                GetRecruitmentCostSummary(unitType), campaignControlStyle))
            {
                string reason;
                bool recruited = world.TryRecruitPlayerUnit(unitType, out reason);
                feedback = recruited ? reason : reason;
            }
            GUI.enabled = true;
        }
    }
}