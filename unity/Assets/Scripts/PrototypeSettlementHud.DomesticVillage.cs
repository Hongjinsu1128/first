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

            const float rowHeight = 42f;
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
            bool hasSelection = selectedFacilityIndex >= 0 &&
                selectedFacilityIndex < FacilityNames.Length && selectedLevel >= 0;
            bool canBuild = playerSettlement && hasSelection && selectedLevel < 5 &&
                world.CanUpgradeSelectedSettlementFacility(selectedFacilityIndex);
            string selectedText = hasSelection
                ? FacilityNames[selectedFacilityIndex] + "  ·  " +
                    (selectedLevel == 0 ? "첫 건설" : "다음 레벨 " + (selectedLevel + 1))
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
            y += 42f;

            float remaining = top + height - y - 104f;
            float queueHeight = Mathf.Clamp(remaining, 92f, 142f);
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
            y += queueRect.height + 7f;

            int wallLevel = world.GetSelectedWallLevel();
            int worksLevel = world.GetSelectedDefensiveBuildingLevel();
            bool canWall = playerSettlement && wallLevel >= 0 && wallLevel < 10 &&
                world.CanUpgradeSelectedDefense(true);
            bool canWorks = playerSettlement && worksLevel >= 0 && worksLevel < 10 &&
                world.CanUpgradeSelectedDefense(false);
            float half = (contentWidth - 6f) * 0.5f;
            GUI.enabled = canWall;
            if (DrawButton(new Rect(contentLeft, y, half, 29f),
                "성벽 강화", buttonStyle))
                feedback = world.TryUpgradeSelectedDefense(true)
                    ? "성벽을 강화했습니다." : "성벽 강화 실패 · 자원을 확인하세요.";
            GUI.enabled = canWorks;
            if (DrawButton(new Rect(contentLeft + half + 6f, y, half, 29f),
                "방어시설 강화", buttonStyle))
                feedback = world.TryUpgradeSelectedDefense(false)
                    ? "방어시설을 강화했습니다." : "방어시설 강화 실패 · 자원을 확인하세요.";
            GUI.enabled = true;

            DrawLabel(new Rect(contentLeft, top + height - 31f,
                contentWidth, 24f), feedback, bodyStyle);
        }
    }
}