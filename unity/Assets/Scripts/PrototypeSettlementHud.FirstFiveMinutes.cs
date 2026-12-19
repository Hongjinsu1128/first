using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class PrototypeSettlementHud
    {
        private bool firstFiveMinutesGuideDismissed;

        private void DrawFirstFiveMinutesGuide(PrototypeHudRects rects)
        {
            Rect guide = rects.firstFiveMinutesGuide;
            GUI.Box(guide, GUIContent.none, panelStyle);
            DrawLabel(new Rect(guide.x + 20f, guide.y + 14f,
                guide.width - 40f, 30f), "엘도리아 첫 지휘 안내", titleStyle);
            DrawLabel(new Rect(guide.x + 20f, guide.y + 50f,
                guide.width - 40f, 34f),
                "목표: 수도를 발전시키고 주변 세력과 경쟁해 대륙을 통일하세요.",
                bodyStyle);
            DrawLabel(new Rect(guide.x + 20f, guide.y + 86f,
                guide.width - 40f, 24f), world.GetPlayerCapitalLocationSummary(),
                bodyStyle);
            DrawLabel(new Rect(guide.x + 20f, guide.y + 112f,
                guide.width - 40f, 28f),
                "카메라가 멀어졌다면 H 키를 눌러 수도 위치로 돌아오세요.",
                bodyStyle);
            DrawLabel(new Rect(guide.x + 20f, guide.y + 144f,
                guide.width - 40f, 42f),
                "첫 행동: 내정 화면에서 건설을 예약하거나 병력을 모집하세요. 세계지도에서는 야전군을 선택한 뒤 아군 영토를 클릭해 이동할 수 있습니다.",
                bodyStyle);
            if (DrawButton(new Rect(guide.x + guide.width - 164f,
                guide.y + guide.height - 48f, 144f, 34f),
                "안내 닫기", campaignControlStyle))
                firstFiveMinutesGuideDismissed = true;
        }
    }
}
