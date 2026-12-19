using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public bool ShouldShowFirstFiveMinutesGuide { get; private set; }

        public void SetFirstFiveMinutesGuideVisible(bool visible)
        {
            ShouldShowFirstFiveMinutesGuide = visible;
        }

        public string GetPlayerCapitalLocationSummary()
        {
            if (territoryWorld == null || territoryWorld.tiles == null)
                return "수도 위치를 확인할 수 없습니다.";

            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile != null && tile.isLand && tile.ownerFactionId == "PLAYER" &&
                    tile.isCapital)
                    return "수도 위치: 지도 좌표 (" + (tile.x + 1) + ", " +
                        (tile.z + 1) + ")";
            }

            return "수도 위치: 현재 확인할 수 없습니다.";
        }
    }
}
