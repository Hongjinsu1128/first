using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class PrototypeSettlementHud
    {
        private static readonly Vector2[] DomesticBuildingAnchors =
        {
            new Vector2(0.50f, 0.13f),
            new Vector2(0.80f, 0.34f),
            new Vector2(0.80f, 0.69f),
            new Vector2(0.50f, 0.84f),
            new Vector2(0.20f, 0.69f),
            new Vector2(0.20f, 0.34f)
        };

        private void DrawDomesticVillagePanel(Rect rect)
        {
            float left = rect.x;
            float top = rect.y;
            float width = rect.width;
            float height = rect.height;
            GUI.Box(rect, GUIContent.none, panelStyle);

            DrawLabel(new Rect(left + 14f, top + 7f, width - 28f, 25f),
                "내정 UI  //  내정 마을현황", titleStyle);
            DrawSettlementNavigation(left, top, width);

            string settlementSummary = world.GetSelectedTerritorySummary();
            string economySummary = world.GetSelectedSettlementEconomySummary();
            DrawLabel(new Rect(left + 14f, top + 34f, width - 28f, 40f),
                settlementSummary + "\n" + economySummary, bodyStyle);

            string owner = world.GetSelectedTerritoryFactionId();
            bool playerSettlement = owner == "PLAYER";
            float mapLeft = left + 14f;
            float mapTop = top + 80f;
            float mapWidth = width * 0.43f - 18f;
            float mapHeight = height - 94f;

            Rect villageGround = new Rect(mapLeft, mapTop, mapWidth, mapHeight);
            Color previousColor = GUI.color;
            GUI.color = new Color(0.40f, 0.53f, 0.31f, 1f);
            GUI.Box(villageGround, GUIContent.none, panelStyle);
            GUI.color = new Color(0.72f, 0.65f, 0.48f, 1f);
            GUI.Box(new Rect(mapLeft + mapWidth * 0.46f, mapTop + 12f,
                mapWidth * 0.08f, mapHeight - 24f), GUIContent.none, panelStyle);
            GUI.Box(new Rect(mapLeft + 12f, mapTop + mapHeight * 0.45f,
                mapWidth - 24f, mapHeight * 0.09f), GUIContent.none, panelStyle);
            GUI.color = previousColor;

            Rect townHall = new Rect(mapLeft + mapWidth * 0.39f,
                mapTop + mapHeight * 0.39f, mapWidth * 0.22f, mapHeight * 0.22f);
            GUI.Box(townHall, playerSettlement ? "수도\n마을 중심" : "마을 중심", buttonStyle);

            float nodeWidth = Mathf.Min(94f, mapWidth * 0.34f);
            float nodeHeight = 43f;
            for (int i = 0; i < FacilityNames.Length; i++)
            {
                int level = world.GetSelectedFacilityLevel(i);
                Vector2 anchor = DomesticBuildingAnchors[i];
                Rect node = new Rect(
                    mapLeft + anchor.x * mapWidth - nodeWidth * 0.5f,
                    mapTop + anchor.y * mapHeight - nodeHeight * 0.5f,
                    nodeWidth, nodeHeight);
                string nodeLabel = level < 0
                    ? FacilityNames[i] + "\n미건설"
                    : FacilityNames[i] + "\nLv." + level;
                bool selected = selectedFacilityIndex == i;
                Color oldBackground = GUI.backgroundColor;
                GUI.backgroundColor = selected ? new Color(1f, 0.82f, 0.34f) :
                    (level < 0 ? new Color(0.68f, 0.68f, 0.65f) :
                    new Color(0.86f, 0.78f, 0.56f));
                GUI.enabled = playerSettlement && level >= 0;
                if (GUI.Button(node, nodeLabel, buttonStyle))
                {
                    selectedFacilityIndex = i;
                    world.SetSelectedFacilityForPresentation(i);
                }
                GUI.enabled = true;
                GUI.backgroundColor = oldBackground;
            }

            float listLeft = mapLeft + mapWidth + 14f;
            float listWidth = left + width - 14f - listLeft;
            DrawLabel(new Rect(listLeft, mapTop, listWidth, 22f),
                "보유 건물 및 현재 레벨", titleStyle);

            float rowTop = mapTop + 25f;
            float rowHeight = 30f;
            for (int i = 0; i < FacilityNames.Length; i++)
            {
                int level = world.GetSelectedFacilityLevel(i);
                bool selected = selectedFacilityIndex == i;
                string levelText = level < 0 ? "미건설" : "Lv." + level;
                string production = level < 0 ? "건물 없음" :
                    world.GetSelectedFacilityProductionSummary(i);
                Rect row = new Rect(listLeft, rowTop + i * rowHeight,
                    listWidth, rowHeight - 2f);
                Color oldBackground = GUI.backgroundColor;
                GUI.backgroundColor = selected ? new Color(0.91f, 0.78f, 0.48f) :
                    new Color(0.76f, 0.78f, 0.70f);
                GUI.enabled = playerSettlement && level >= 0;
                if (GUI.Button(row,
                    FacilityNames[i] + "   " + levelText + "   ·   " + production,
                    buttonStyle))
                {
                    selectedFacilityIndex = i;
                    world.SetSelectedFacilityForPresentation(i);
                }
                GUI.enabled = true;
                GUI.backgroundColor = oldBackground;
            }

            float detailTop = rowTop + FacilityNames.Length * rowHeight + 3f;
            int selectedLevel = world.GetSelectedFacilityLevel(selectedFacilityIndex);
            bool hasSelection = selectedFacilityIndex >= 0 &&
                selectedFacilityIndex < FacilityNames.Length && selectedLevel >= 0;
            bool canUpgrade = playerSettlement && hasSelection && selectedLevel < 5 &&
                world.CanUpgradeSelectedSettlementFacility(selectedFacilityIndex);
            string selectedText = hasSelection
                ? FacilityNames[selectedFacilityIndex] + "  Lv." + selectedLevel +
                    "  ·  " + world.GetSelectedFacilityConstructionStatus(selectedFacilityIndex)
                : "건물을 선택하세요.";
            DrawLabel(new Rect(listLeft, detailTop, listWidth, 24f),
                "선택한 건물  " + selectedText, bodyStyle);

            GUI.enabled = canUpgrade;
            if (DrawButton(new Rect(listLeft, detailTop + 25f,
                listWidth, 29f), "다음 레벨 건설 예약", campaignControlStyle))
            {
                bool queued = world.TryUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                feedback = queued ? FacilityNames[selectedFacilityIndex] +
                    " construction queued." : "Construction order failed: check resources and queue capacity.";
            }
            GUI.enabled = true;

            float footerTop = top + height - 62f;
            int wallLevel = world.GetSelectedWallLevel();
            int worksLevel = world.GetSelectedDefensiveBuildingLevel();
            bool canWall = playerSettlement && wallLevel >= 0 && wallLevel < 10 &&
                world.CanUpgradeSelectedDefense(true);
            bool canWorks = playerSettlement && worksLevel >= 0 && worksLevel < 10 &&
                world.CanUpgradeSelectedDefense(false);
            GUI.enabled = canWall;
            if (DrawButton(new Rect(mapLeft, footerTop, mapWidth * 0.48f, 28f),
                "성벽 Lv." + Mathf.Max(0, wallLevel) + " 강화", buttonStyle))
                feedback = world.TryUpgradeSelectedDefense(true)
                    ? "Settlement walls fortified." : "Wall upgrade failed.";
            GUI.enabled = canWorks;
            if (DrawButton(new Rect(mapLeft + mapWidth * 0.51f, footerTop,
                mapWidth * 0.49f, 28f),
                "방어시설 Lv." + Mathf.Max(0, worksLevel) + " 강화", buttonStyle))
                feedback = world.TryUpgradeSelectedDefense(false)
                    ? "Defensive works improved." : "Defensive upgrade failed.";
            GUI.enabled = true;

            int spearmen = world.GetSelectedSettlementGarrisonSpearmen();
            int archers = world.GetSelectedSettlementGarrisonArchers();
            int capacity = world.GetSelectedSettlementGarrisonCapacity();
            DrawLabel(new Rect(listLeft, footerTop, listWidth * 0.46f, 26f),
                "주둔군  창병 " + Mathf.Max(0, spearmen) + " / 궁병 " +
                Mathf.Max(0, archers) + "  (" + capacity + ")", bodyStyle);
            GUI.enabled = spearmen >= 0 && world.CanRecruitSelectedGarrison(false);
            if (DrawButton(new Rect(listLeft + listWidth * 0.48f, footerTop,
                listWidth * 0.24f, 28f), "창병 모집", buttonStyle))
            {
                int recruited;
                feedback = world.TryRecruitSelectedGarrison(false, out recruited)
                    ? recruited + " spearmen recruited." : "Recruitment unavailable.";
            }
            GUI.enabled = archers >= 0 && world.CanRecruitSelectedGarrison(true);
            if (DrawButton(new Rect(listLeft + listWidth * 0.74f, footerTop,
                listWidth * 0.26f, 28f), "궁병 모집", buttonStyle))
            {
                int recruited;
                feedback = world.TryRecruitSelectedGarrison(true, out recruited)
                    ? recruited + " archers recruited." : "Recruitment unavailable.";
            }
            GUI.enabled = true;

            DrawLabel(new Rect(left + 14f, top + height - 29f, width - 28f, 22f),
                world.GetSelectedConstructionQueueSummary() + "   " + feedback,
                bodyStyle);
        }
    }
}