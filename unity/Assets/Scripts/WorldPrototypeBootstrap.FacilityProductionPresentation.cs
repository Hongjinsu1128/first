namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public string GetSelectedFacilityProductionSummary(int facilityType)
        {
            if (facilityType < 0 || facilityType > 5 || territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return "생산 정보 없음";

            PrototypeTerritoryTile tile = territoryWorld.GetTile(
                selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" ||
                string.IsNullOrEmpty(tile.settlementId))
                return "생산 정보 없음";

            int level = GetSelectedFacilityLevel(facilityType);
            return FormatFacilityProductionSummary(facilityType, level);
        }

        public static string FormatFacilityProductionSummary(int facilityType, int level)
        {
            if (facilityType < 0 || facilityType > 5 || level < 0)
                return "생산 없음";

            switch (facilityType)
            {
                case 0: return "시간당 +" + (level * 2) + " 식량";
                case 1: return "시간당 +" + (level * 2) + " 목재";
                case 2: return "시간당 +" + level + " 석재";
                case 3: return "시간당 +" + level + " 철";
                case 4: return "시간당 +" + (level * 2) + " 금화";
                default: return "시간당 +" + level + " 식량";
            }
        }
    }
}
