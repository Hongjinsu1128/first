using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeMarketExchangeValidation
    {
        [MenuItem("Eldoria/Validation/Run Market and Gold Income Checks")]
        public static void Run()
        {
            PrototypeCampaignBalanceSettings original = PrototypeCampaignBalanceSettings.Current;
            PrototypeCampaignBalanceSettings balance = PrototypeCampaignBalanceSettings.CreateDefaults();
            balance.goldIncomePopulationPerUnit = 1000;
            balance.goldIncomePerLordCastleLevel = 3;
            // A non-zero legacy yield must still have no effect on market gold income.
            balance.facilityMarketHourlyYield = 99;
            balance.marketGoldPerLot = 10;
            balance.marketWoodPerLot = 15;
            balance.marketStonePerLot = 12;
            balance.marketIronPerLot = 8;
            balance.marketFoodPerLot = 30;
            balance.marketLotsPerLevel = 5;
            PrototypeCampaignBalanceSettings.Current = balance;
            try
            {
                var treasury = new PrototypeResourceBundle { gold = 100 };
                int received; string reason;
                bool traded = PrototypeMarketExchangeRules.TryExchange(
                    treasury, 1, "wood", 1, out received, out reason);
                Check(traded && received == 15 && treasury.gold == 90 && treasury.wood == 15,
                    "A completed market exchanges gold for the requested resource at the configured rate");

                var insufficient = new PrototypeResourceBundle { gold = 9, wood = 4 };
                bool rejected = !PrototypeMarketExchangeRules.TryExchange(
                    insufficient, 1, "wood", 1, out received, out reason);
                Check(rejected && insufficient.gold == 9 && insufficient.wood == 4,
                    "A failed market trade leaves the treasury unchanged");
                Check(!PrototypeMarketExchangeRules.TryExchange(
                    new PrototypeResourceBundle { gold = 100 }, 0, "food", 1, out received, out reason),
                    "A faction without a completed market cannot trade");
                Check(!PrototypeMarketExchangeRules.TryExchange(
                    new PrototypeResourceBundle { gold = 100 }, 1, "food", 6, out received, out reason),
                    "Market level limits the maximum size of a single trade order");

                const int width = 64, height = 64;
                var land = new bool[width * height];
                var terrain = new int[land.Length];
                for (int i = 0; i < land.Length; i++) land[i] = true;
                var world = new PrototypeTerritoryWorld();
                bool generated = world.Generate(width, height, 424242,
                    new List<string> { "PLAYER", "AI_001" }, land, terrain);
                PrototypeTerritoryTile capital = null;
                if (generated)
                    for (int i = 0; i < world.tiles.Count; i++)
                        if (world.tiles[i] != null && world.tiles[i].ownerFactionId == "PLAYER" &&
                            world.tiles[i].isCapital) { capital = world.tiles[i]; break; }
                bool goldIncomeValid = capital != null;
                if (goldIncomeValid)
                {
                    PrototypeTerritoryTile extraSettlement = null;
                    PrototypeTerritoryTile[] adjacent = {
                        world.GetTile(capital.x - 1, capital.z), world.GetTile(capital.x + 1, capital.z),
                        world.GetTile(capital.x, capital.z - 1), world.GetTile(capital.x, capital.z + 1)
                    };
                    for (int i = 0; i < adjacent.Length; i++)
                    {
                        PrototypeTerritoryTile candidate = adjacent[i];
                        if (candidate == null || !candidate.isLand ||
                            !string.IsNullOrEmpty(candidate.ownerFactionId) ||
                            !string.IsNullOrEmpty(candidate.settlementId) ||
                            !string.IsNullOrEmpty(candidate.familyHeirloomId) ||
                            !string.IsNullOrEmpty(candidate.imperialHeirloomId)) continue;
                        if (world.TryClaimTile("PLAYER", candidate.x, candidate.z, world.turn))
                        { extraSettlement = candidate; break; }
                    }
                    if (extraSettlement != null)
                    {
                        extraSettlement.settlementId = "MARKET_TEST_TOWN";
                        extraSettlement.settlementPopulation = 500;
                    }
                    capital.settlementPopulation = 500;
                    capital.lordCastleLevel = 2;
                    capital.marketLevel = 2;
                    PrototypeResourceBundle production = world.GetHourlyProduction("PLAYER");
                    PrototypeResourceBundle facilityProduction = world.GetSettlementFacilityHourlyProduction(
                        "PLAYER", capital.x, capital.z);
                    var marketTreasury = new PrototypeResourceBundle { gold = 1000 };
                    bool realmMarketTrade = world.TryExchangeAtFactionMarket("PLAYER", marketTreasury,
                        "food", 6, out received, out reason);
                    goldIncomeValid = extraSettlement != null && production.gold == 7 && facilityProduction.gold == 0 &&
                        realmMarketTrade && received == 180 && marketTreasury.gold == 940;
                    capital.marketLevel = 0;
                    goldIncomeValid = goldIncomeValid && world.GetHourlyProduction("PLAYER").gold == 7;
                }
                Check(goldIncomeValid,
                    "Gold income comes from total owned population and lord castle levels, never market levels");
            }
            finally
            {
                PrototypeCampaignBalanceSettings.Current = original;
            }
        }

        private static void Check(bool condition, string description)
        {
            if (condition) Debug.Log("ELDORIA MARKET CHECK PASSED: " + description);
            else Debug.LogError("ELDORIA MARKET CHECK FAILED: " + description);
        }
    }
}
