using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public struct PrototypeHudRects
    {
        public float scale;
        public float width;
        public float height;
        public Rect topBar;
        public Rect leftPanel;
        public Rect settlementPanel;
        public Rect diagnosticsPanel;
        public Rect commandPanel;
        public Rect chroniclePanel;
        public Rect firstFiveMinutesGuide;
    }

    public static class PrototypeHudLayout
    {
        public const float Margin = 12f;
        public const float Gap = 8f;
        public const float TopBarHeight = 48f;
        public const float RightColumnWidth = 390f;
        public const float LeftColumnMaxWidth = 420f;
        public const float LeftColumnMinWidth = 340f;
        public const float SettlementPanelHeight = 430f;
        public const float SettlementPanelMinWidth = 740f;
        public const float SettlementPanelMaxWidth = 1160f;
        public const float CommandPanelHeight = 650f;
        public const float ChronicleMinHeight = 120f;
        public const float ChronicleMaxHeight = 180f;
        public const float DiagnosticsHeight = 184f;
        public const float DiagnosticsMaxWidth = 900f;

        public static float GetScale(float screenWidth)
        {
            return Mathf.Clamp(screenWidth / 1500f, 0.72f, 1.15f);
        }

        public static float Scale { get { return GetScale(Screen.width); } }

        public static PrototypeHudRects Current(bool chronicleVisible)
        {
            return Compute(Screen.width, Screen.height, chronicleVisible, false);
        }

        public static PrototypeHudRects Current(bool chronicleVisible, bool domesticScreen)
        {
            return Compute(Screen.width, Screen.height, chronicleVisible, domesticScreen);
        }

        public static PrototypeHudRects Compute(float screenWidth, float screenHeight, bool chronicleVisible)
        {
            return Compute(screenWidth, screenHeight, chronicleVisible, false);
        }

        public static PrototypeHudRects Compute(float screenWidth, float screenHeight,
            bool chronicleVisible, bool domesticScreen)
        {
            float scale = GetScale(screenWidth);
            float w = screenWidth / scale;
            float h = screenHeight / scale;
            float top = Margin + TopBarHeight + Gap;
            float columnHeight = Mathf.Max(200f, h - top - Margin);
            var rects = new PrototypeHudRects
            {
                scale = scale,
                width = w,
                height = h,
                topBar = new Rect(Margin, Margin, w - 2f * Margin, TopBarHeight),
                firstFiveMinutesGuide = new Rect((w - 560f) * 0.5f,
                    (h - 250f) * 0.5f, 560f, 250f)
            };

            if (domesticScreen)
            {
                // The village view owns the remaining right-hand area. Keep the
                // management column between 20–35% on normal desktop resolutions.
                float leftWidth = Mathf.Clamp(w * 0.34f, 320f, 520f);
                leftWidth = Mathf.Min(leftWidth, w - Margin * 2f);
                rects.leftPanel = new Rect(Margin, top, leftWidth, columnHeight);
                rects.settlementPanel = rects.leftPanel;
                rects.diagnosticsPanel = new Rect(Margin, top, 0f, 0f);
                rects.commandPanel = new Rect(0f, 0f, 0f, 0f);
                rects.chroniclePanel = new Rect(0f, 0f, 0f, 0f);
                return rects;
            }

            float rightWidth = Mathf.Min(RightColumnWidth, w - 2f * Margin);
            float rightLeft = w - Margin - rightWidth;
            float leftWidthWorld = Mathf.Clamp(
                w - 2f * Margin - rightWidth - 2f * Gap - SettlementPanelMinWidth,
                LeftColumnMinWidth, LeftColumnMaxWidth);
            float midLeft = Margin + leftWidthWorld + Gap;
            float midWidth = Mathf.Max(200f, rightLeft - Gap - midLeft);
            rects.leftPanel = new Rect(Margin, top, leftWidthWorld, columnHeight);
            float settlementHeight = Mathf.Min(SettlementPanelHeight, columnHeight);
            float settlementWidth = Mathf.Min(SettlementPanelMaxWidth, midWidth);
            rects.settlementPanel = new Rect(midLeft + (midWidth - settlementWidth) * 0.5f,
                h - Margin - settlementHeight, settlementWidth, settlementHeight);
            rects.diagnosticsPanel = new Rect(midLeft, top,
                Mathf.Min(DiagnosticsMaxWidth, midWidth), DiagnosticsHeight);
            float commandHeight = Mathf.Min(CommandPanelHeight, columnHeight);
            if (chronicleVisible)
                commandHeight = Mathf.Max(200f, Mathf.Min(commandHeight,
                    columnHeight - ChronicleMinHeight - Gap));
            rects.commandPanel = new Rect(rightLeft, top, rightWidth, commandHeight);
            float chronicleHeight = Mathf.Clamp(columnHeight - commandHeight - Gap,
                ChronicleMinHeight, ChronicleMaxHeight);
            rects.chroniclePanel = new Rect(rightLeft, top + columnHeight - chronicleHeight,
                rightWidth, chronicleHeight);
            return rects;
        }
    }
}