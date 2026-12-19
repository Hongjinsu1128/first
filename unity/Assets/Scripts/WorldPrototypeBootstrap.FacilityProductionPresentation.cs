namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        public string GetSelectedFacilityProductionSummary(int facilityType)
        {
            if (facilityType < 0 || facilityType > 10 || territoryWorld == null ||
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
            if (facilityType < 0 || facilityType > 10 || level < 0)
                return "건설되지 않음";

            switch (facilityType)
            {
                case 0: return "시간당 +" + (level * System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityFarmHourlyYield)) + " 식량";
                case 1: return "시간당 +" + (level * System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityLumberyardHourlyYield)) + " 목재";
                case 2: return "시간당 +" + (level * System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityQuarryHourlyYield)) + " 석재";
                case 3: return "시간당 +" + (level * System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityMineHourlyYield)) + " 철";
                case 4: return "시간당 +" + (level * System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityMarketHourlyYield)) + " 금화";
                case 5: return "시간당 +" + (level * System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.facilityPastureHourlyYield)) + " 식량";
                case 6: return "보병 모집 해금";
                case 7: return "기병 모집 해금";
                case 8: return "공성 병기 모집 해금";
                case 9: return "병력 공격력·방어력 +" +
                    (System.Math.Max(0, level) *
                     System.Math.Max(0, PrototypeCampaignBalanceSettings.Current.smithyCombatBonusPerLevel)) + "%";
                default:
                    PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.Current;
                    int castleBonus = System.Math.Min(
                        System.Math.Max(0, balance.lordCastleConstructionSpeedMaximum),
                        System.Math.Max(0, level) *
                            System.Math.Max(0, balance.lordCastleConstructionSpeedPerLevel));
                    return "건설 시간 -" + castleBonus + "% · 상위 건물 해금";
            }
        }
    }
}
