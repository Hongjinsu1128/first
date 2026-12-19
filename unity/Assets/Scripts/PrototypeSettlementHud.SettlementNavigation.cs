using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class PrototypeSettlementHud
    {
        private void DrawSettlementNavigation(float panelLeft, float panelTop, float panelWidth)
        {
            float buttonWidth = 82f;
            float buttonY = panelTop + 7f;
            float nextX = panelLeft + panelWidth - 14f - buttonWidth;
            float previousX = nextX - 6f - buttonWidth;
            if (DrawButton(new Rect(previousX, buttonY, buttonWidth, 26f),
                "◀ 이전", campaignControlStyle))
                TrySelectPlayerSettlement(-1);
            if (DrawButton(new Rect(nextX, buttonY, buttonWidth, 26f),
                "다음 ▶", campaignControlStyle))
                TrySelectPlayerSettlement(1);
        }

        private bool TrySelectPlayerSettlement(int direction)
        {
            if (world == null || direction == 0) return false;
            int width = world.GetCampaignTileWidth();
            int height = world.GetCampaignTileHeight();
            int total = width * height;
            if (width <= 0 || height <= 0 || total <= 0) return false;

            int selectedX;
            int selectedZ;
            bool hasSelection = world.TryGetSelectedTerritoryCoordinates(out selectedX, out selectedZ);
            int currentIndex = hasSelection ? selectedZ * width + selectedX :
                (direction > 0 ? -1 : 0);

            for (int step = 1; step <= total; step++)
            {
                int candidateIndex = (currentIndex + direction * step) % total;
                if (candidateIndex < 0) candidateIndex += total;
                int x = candidateIndex % width;
                int z = candidateIndex / width;
                PrototypeTerritoryTile tile = world.GetCampaignTile(x, z);
                if (tile == null || string.IsNullOrEmpty(tile.settlementId) ||
                    tile.ownerFactionId != "PLAYER")
                    continue;

                float cell = Mathf.Max(0.2f, world.cellSize);
                world.SelectCampaignTile(new Vector3((x + 0.5f) * cell, 0f,
                    (z + 0.5f) * cell));
                FocusDomesticSettlementCamera();
                return true;
            }
            return false;
        }
    }
}
