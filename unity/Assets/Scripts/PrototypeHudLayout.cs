using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Rectangles of every HUD panel in scaled GUI space. Drawing code and pointer
    /// hit-testing both read from here so panels can never overlap or drift apart.
    /// Columns: left campaign screen | centre settlement panel | right command/chronicle.
    /// </summary>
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
        public const float RightColumnWidth = 350f;
        public const float LeftColumnMaxWidth = 420f;
        public const float LeftColumnMinWidth = 340f;
        public const float SettlementPanelHeight = 430f;
        public const float SettlementPanelMinWidth = 740f;
        public const float SettlementPanelMaxWidth = 1160f;
        public const float CommandPanelHeight = 580f;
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
            return Compute(Screen.width, Screen.height, chronicleVisible);
        }

        public static PrototypeHudRects Compute(float screenWidth, float screenHeight, bool chronicleVisible)
        {
            float scale = GetScale(screenWidth);
            float w = screenWidth / scale;
            float h = screenHeight / scale;
            float top = Margin + TopBarHeight + Gap;
            float columnHeight = Mathf.Max(200f, h - top - Margin);

            float rightWidth = Mathf.Min(RightColumnWidth, w - 2f * Margin);
            float rightLeft = w - Margin - rightWidth;

            // The left column gives up width first so the settlement panel keeps room for its buttons.
            float leftWidth = Mathf.Clamp(
                w - 2f * Margin - rightWidth - 2f * Gap - SettlementPanelMinWidth,
                LeftColumnMinWidth, LeftColumnMaxWidth);
            float midLeft = Margin + leftWidth + Gap;
            float midWidth = Mathf.Max(200f, rightLeft - Gap - midLeft);

            var rects = new PrototypeHudRects();
            rects.scale = scale;
            rects.width = w;
            rects.height = h;
            rects.topBar = new Rect(Margin, Margin, w - 2f * Margin, TopBarHeight);
            rects.firstFiveMinutesGuide = new Rect((w - 560f) * 0.5f,
                (h - 250f) * 0.5f, 560f, 250f);
            rects.leftPanel = new Rect(Margin, top, leftWidth, columnHeight);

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