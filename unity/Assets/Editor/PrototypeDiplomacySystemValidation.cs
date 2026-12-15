using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeDiplomacySystemValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign Diplomacy Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 64, height = 64;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 61921, ids, land, terrain),
                "Diplomacy test world generates");
            Check(PrepareBorder(territory, "PLAYER", "AI_001"),
                "Player and AI sovereign share a frontier");

            var wars = new PrototypeWarSystem();
            var diplomacy = new PrototypeDiplomacySystem();
            int score;
            string reason;
            Check(!diplomacy.TryOfferTreaty(hierarchy, territory, wars, "PLAYER", "AI_001",
                PrototypeTreatyType.NonAggression, 0, out score, out reason),
                "Insufficient initial relations reject a treaty");
            for (int turn = 1; turn <= 13; turn++)
                diplomacy.AdvanceHour(turn, territory, wars, hierarchy);
            Check(diplomacy.TryOfferTreaty(hierarchy, territory, wars, "PLAYER", "AI_001",
                PrototypeTreatyType.NonAggression, 13, out score, out reason),
                "Peaceful frontier relations allow a non-aggression pact");
            Check(diplomacy.BlocksWar("PLAYER", "AI_001", 13),
                "Non-aggression pact blocks a war declaration");
            Check(diplomacy.BreakTreaty("PLAYER", "AI_001", 13, out reason) &&
                !diplomacy.BlocksWar("PLAYER", "AI_001", 13),
                "Breaking a treaty restores the possibility of war");

            for (int turn = 14; turn <= 68; turn++)
                diplomacy.AdvanceHour(turn, territory, wars, hierarchy);
            Check(diplomacy.TryOfferTreaty(hierarchy, territory, wars, "PLAYER", "AI_001",
                PrototypeTreatyType.TradePact, 68, out score, out reason),
                "Improved relations allow a trade pact");
            Check(diplomacy.GetTradeIncomeBonus("PLAYER", 68) == 2,
                "Trade pact grants recurring gold income");
            Check(diplomacy.GetTreaty("PLAYER", "AI_001", 68) == PrototypeTreatyType.TradePact,
                "Treaty type and duration are tracked");

            var saved = diplomacy.CreateSaveCopy();
            var restored = new PrototypeDiplomacySystem();
            Check(restored.Restore(saved, hierarchy) &&
                restored.GetTreaty("PLAYER", "AI_001", 68) == PrototypeTreatyType.TradePact,
                "Diplomatic relations persist through save and restore");
            saved[0].factionA = "UNKNOWN_FACTION";
            Check(!new PrototypeDiplomacySystem().Restore(saved, hierarchy),
                "Restore rejects treaties with unknown sovereigns");
        }

        private static bool PrepareBorder(PrototypeTerritoryWorld world, string attacker, string defender)
        {
            int ax = -1, az = -1;
            for (int z = 1; z < world.height - 2 && ax < 0; z++)
            for (int x = 1; x < world.width - 3 && ax < 0; x++)
            {
                PrototypeTerritoryTile anchor = world.GetTile(x, z);
                if (anchor == null || !anchor.isCapital || anchor.ownerFactionId != attacker) continue;
                bool clear = true;
                for (int dz = 0; dz <= 1; dz++)
                for (int dx = 0; dx <= 2; dx++)
                {
                    PrototypeTerritoryTile t = world.GetTile(x + dx, z + dz);
                    if (t == null || !t.isLand ||
                        (!string.IsNullOrEmpty(t.ownerFactionId) && t.ownerFactionId != attacker)) clear = false;
                }
                if (clear) { ax = x; az = z; }
            }
            if (ax < 0) return false;
            for (int i = 0; i < world.tiles.Count; i++)
            {
                PrototypeTerritoryTile t = world.tiles[i];
                if (t.ownerFactionId == defender && t.isCapital)
                { t.ownerFactionId = string.Empty; t.isCapital = false; break; }
            }
            PrototypeTerritoryTile capital = world.GetTile(ax + 1, az);
            capital.ownerFactionId = defender;
            capital.isCapital = true;
            capital.settlementId = "CAPITAL_" + defender;
            return true;
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA DIPLOMACY CHECK FAILED: " + label);
            else Debug.Log("ELDORIA DIPLOMACY CHECK PASSED: " + label);
        }
    }
}
