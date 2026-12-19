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

            DrawLabel(new Rect(left + 14f, top + 9f, width - 28f, 28f),
                "마을 관리", titleStyle);
            DrawSettlementNavigation(left + 8f, top + 38f, width - 16f);

            string settlementSummary = world.GetSelectedTerritorySummary();
            DrawLabel(new Rect(left + 14f, top + 72f, width - 28f, 42f),
                settlementSummary, bodyStyle);

            bool playerSettlement = world.GetSelectedTerritoryFactionId() == "PLAYER";
            float contentLeft = left + 14f;
            float contentWidth = width - 28f;
            float y = top + 119f;
            DrawLabel(new Rect(contentLeft, y, contentWidth, 25f),
                "건물 현황", titleStyle);
            y += 28f;

            const float rowHeight = 37f;
            for (int i = 0; i < FacilityNames.Length; i++)
            {
                int level = world.GetSelectedFacilityLevel(i);
                bool selected = selectedFacilityIndex == i;
                string levelText = level < 0 ? "미건설" : "레벨 " + level;
                string production = level < 0 ? "생산 없음" :
                    world.GetSelectedFacilityProductionSummary(i);
                Rect row = new Rect(contentLeft, y + i * rowHeight,
                    contentWidth, rowHeight - 3f);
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
                DrawLabel(new Rect(row.x + 9f, row.y + 2f,
                    row.width * 0.38f, row.height - 4f),
                    FacilityNames[i] + "  " + levelText, bodyStyle);
                DrawLabel(new Rect(row.x + row.width * 0.40f, row.y + 2f,
                    row.width * 0.58f - 8f, row.height - 4f),
                    production, bodyStyle);
            }

            y += FacilityNames.Length * rowHeight + 3f;
            int selectedLevel = world.GetSelectedFacilityLevel(selectedFacilityIndex);
            bool hasSelection = selectedFacilityIndex >= 0 &&
                selectedFacilityIndex < FacilityNames.Length && selectedLevel >= 0;
            bool canBuild = playerSettlement && hasSelection && selectedLevel < 5 &&
                world.CanUpgradeSelectedSettlementFacility(selectedFacilityIndex);
            string selectedText = hasSelection
                ? FacilityNames[selectedFacilityIndex] + "  ·  다음 레벨 " + (selectedLevel + 1)
                : "건설할 건물을 선택하세요.";
            DrawLabel(new Rect(contentLeft, y, contentWidth, 24f),
                selectedText, bodyStyle);
            y += 25f;
            GUI.enabled = canBuild;
            if (DrawButton(new Rect(contentLeft, y, contentWidth, 34f),
                "건설", campaignControlStyle))
            {
                bool queued = world.TryUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                feedback = queued ? FacilityNames[selectedFacilityIndex] +
                    " construction queued." : "Construction order failed: check resources and queue capacity.";
            }
            GUI.enabled = true;
            y += 43f;

            // The queue is its own panel, not a status string attached to the footer.
            Rect queueRect = new Rect(contentLeft, y, contentWidth,
                Mathf.Min(142f, Mathf.Max(104f, top + height - y - 112f)));
            Color queueBackground = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.15f, 0.17f, 0.16f, 1f);
            GUI.Box(queueRect, GUIContent.none, panelStyle);
            GUI.backgroundColor = queueBackground;
            DrawLabel(new Rect(queueRect.x + 9f, queueRect.y + 6f,
                queueRect.width - 18f, 22f), "건설 대기열", titleStyle);
            DrawLabel(new Rect(queueRect.x + 9f, queueRect.y + 30f,
                queueRect.width - 18f, queueRect.height - 36f),
                world.GetSelectedConstructionQueueSummary(), bodyStyle);
            y += queueRect.height + 8f;

            int wallLevel = world.GetSelectedWallLevel();
            int worksLevel = world.GetSelectedDefensiveBuildingLevel();
            bool canWall = playerSettlement && wallLevel >= 0 && wallLevel < 10 &&
                world.CanUpgradeSelectedDefense(true);
            bool canWorks = playerSettlement && worksLevel >= 0 && worksLevel < 10 &&
                world.CanUpgradeSelectedDefense(false);
            float half = (contentWidth - 6f) * 0.5f;
            GUI.enabled = canWall;
            if (DrawButton(new Rect(contentLeft, y, half, 30f),
                "성벽 강화  Lv." + Mathf.Max(0, wallLevel), buttonStyle))
                feedback = world.TryUpgradeSelectedDefense(true)
                    ? "Settlement walls fortified." : "Wall upgrade failed.";
            GUI.enabled = canWorks;
            if (DrawButton(new Rect(contentLeft + half + 6f, y, half, 30f),
                "방어시설 강화  Lv." + Mathf.Max(0, worksLevel), buttonStyle))
                feedback = world.TryUpgradeSelectedDefense(false)
                    ? "Defensive works improved." : "Defensive upgrade failed.";
            GUI.enabled = true;
            y += 34f;

            int spearmen = world.GetSelectedSettlementGarrisonSpearmen();
            int archers = world.GetSelectedSettlementGarrisonArchers();
            int capacity = world.GetSelectedSettlementGarrisonCapacity();
            DrawLabel(new Rect(contentLeft, y, contentWidth, 24f),
                "주둔군  창병 " + Mathf.Max(0, spearmen) + " · 궁병 " +
                Mathf.Max(0, archers) + "  /  수용 " + capacity, bodyStyle);
            DrawLabel(new Rect(contentLeft, top + height - 31f,
                contentWidth, 24f), feedback, bodyStyle);
        }
    }
}