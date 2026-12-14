using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eldoria.Editor
{
    public static class PrototypeWarSystemValidation
    {
        [MenuItem("Eldoria/Validation/Run Campaign War Checks")]
        public static void Run()
        {
            var hierarchy = new PrototypeFactionHierarchy();
            hierarchy.CreateStartingFactions(45);
            var ids = new List<string>();
            for (int i = 0; i < hierarchy.Factions.Count; i++) ids.Add(hierarchy.Factions[i].factionId);
            const int width = 8, height = 8;
            var land = new bool[width * height];
            var terrain = new int[land.Length];
            for (int i = 0; i < land.Length; i++) land[i] = true;
            var territory = new PrototypeTerritoryWorld();
            Check(territory.Generate(width, height, 7123, ids, land, terrain),
                "War test world generates with sovereign capitals");

            string attacker = null, defender = null;
            for (int i = 0; i < ids.Count && attacker == null; i++)
            for (int j = i + 1; j < ids.Count && attacker == null; j++)
                if (territory.AreFactionsAdjacent(ids[i], ids[j]))
                { attacker = ids[i]; defender = ids[j]; }
            Check(!string.IsNullOrEmpty(attacker), "Shared frontier identifies a valid war target");
            if (string.IsNullOrEmpty(attacker)) return;

            var wars = new PrototypeWarSystem();
            string reason;
            Check(wars.DeclareWar(hierarchy, territory, attacker, defender, 1, out reason),
                "Adjacent sovereigns can declare war");
            Check(!wars.DeclareWar(hierarchy, territory, attacker, defender, 1, out reason),
                "Duplicate active war declaration is rejected");
            Check(wars.AddWarScore(attacker, defender, 25),
                "Combat results can update attacker war score");
            PrototypeWarRecord active = wars.GetActiveWar(attacker, defender);
            Check(active != null && active.warScore == 25 && active.battleCount == 1,
                "War score and battle count are retained");

            Check(wars.TryConcludePeace(attacker, defender, territory, -1, -1, 4, out reason),
                "A war can conclude through a negotiated peace");
            Check(wars.GetActiveWar(attacker, defender) == null && wars.CountActiveWars() == 0,
                "Peace closes the active war without deleting its history");

            var saved = wars.CreateSaveCopy();
            var restored = new PrototypeWarSystem();
            Check(restored.Restore(saved, hierarchy) && restored.Wars.Count == 1,
                "War history persists through save and restore");
            saved[0].attackerId = "UNKNOWN_FACTION";
            Check(!new PrototypeWarSystem().Restore(saved, hierarchy),
                "Restore rejects unknown war participants");
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) Debug.LogError("ELDORIA WAR CHECK FAILED: " + label);
            else Debug.Log("ELDORIA WAR CHECK PASSED: " + label);
        }
    }
}
