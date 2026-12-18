using System;
using Eldoria;

namespace Eldoria.WorldPrototype
{
    public struct PrototypeCombatResult
    {
        public string winner;
        public float attackerLoss, defenderLoss;
        public int wallReduction, buildingDamage, loyaltyDelta;
        public bool captured;
    }

    /// <summary>Pure campaign combat rules. Balance values remain specification-owned.</summary>
    public static class PrototypeCombatRules
    {
        public static PrototypeCombatResult Resolve(string command, PrototypeForce atk, PrototypeForce def,
            int wallLevel, int buildingLevel, int loyalty, string terrain = "plains",
            bool isDefenderGarrison = false, float skirmishCapRatio = 0.45f)
        {
            if (atk == null) atk = new PrototypeForce();
            if (def == null) def = new PrototypeForce();

            // Combat consumes immutable, non-negative snapshots. Invalid saved unit
            // counts cannot create negative power or mutate the caller's force data.
            int atkSpearman = SafeUnitCount(atk.spearman);
            int atkArcher = SafeUnitCount(atk.archer);
            int atkCavalry = SafeUnitCount(atk.cavalry);
            int atkRam = SafeUnitCount(atk.ram);
            int atkCatapult = SafeUnitCount(atk.catapult);
            int defSpearman = SafeUnitCount(def.spearman);
            int defArcher = SafeUnitCount(def.archer);
            int defCavalry = SafeUnitCount(def.cavalry);
            int defRam = SafeUnitCount(def.ram);
            int defCatapult = SafeUnitCount(def.catapult);

            float cavAtkMod = terrain == "plains" ? 1.12f : terrain == "highland" ? 0.88f : 1f;
            float archerAtkMod = terrain == "forest" ? 1.10f : 1f;
            float terrainDefenseMod = terrain == "highland" ? 1.12f : terrain == "snow" ? 1.10f : 1f;
            float total = (float)((long)defSpearman + defArcher + defCavalry + defRam + defCatapult);
            float cavShare = total > 0f ? defCavalry / total : 0.33f;
            float infShare = total > 0f ? defSpearman / total : 0.34f;
            float otherShare = PrototypeMathf.Max(0f, 1f - cavShare - infShare);
            float atkPower =
                atkSpearman * 35f * (cavShare * 1.35f + (1f - cavShare)) +
                atkArcher * 60f * archerAtkMod * (infShare * 1.30f + otherShare * 1.25f + cavShare) +
                atkCavalry * 95f * cavAtkMod * ((otherShare * 1.35f) + (otherShare * 1.50f) + cavShare + infShare) +
                atkRam * 30f * 0.60f +
                atkCatapult * 55f * (infShare * 1.20f + (1f - infShare));
            float archerDefenseMod = isDefenderGarrison ? 1.15f : 1f;
            float defPower = (defSpearman * 58f + defArcher * 28f * archerDefenseMod +
                defCavalry * 33f + defRam * 20f + defCatapult * 10f) *
                (1f + PrototypeMathf.Max(0, wallLevel) * 0.04f) * terrainDefenseMod;
            float ratio = atkPower / PrototypeMathf.Max(1f, defPower);
            float atkLoss = 0f, defLoss = 0f, siege = 0f;
            if (command == "raid")
            {
                atkLoss = RoundRatio(PrototypeMathf.Min(0.65f, 0.25f / PrototypeMathf.Max(0.4f, ratio)));
                defLoss = RoundRatio(PrototypeMathf.Min(0.65f, 0.25f * PrototypeMathf.Min(2.2f, ratio)));
            }
            else if (command == "skirmish")
            {
                float cap = PrototypeMathf.Clamp(skirmishCapRatio, 0.40f, 0.50f);
                if (ratio >= 1f) { defLoss = cap; atkLoss = RoundRatio(cap / PrototypeMathf.Min(2.5f, ratio)); }
                else { atkLoss = cap; defLoss = RoundRatio(cap * PrototypeMathf.Max(0.4f, ratio)); }
                siege = cap;
            }
            else
            {
                if (ratio >= 1f) { defLoss = 1f; atkLoss = RoundRatio(PrototypeMathf.Min(0.95f, 0.45f / (float)Math.Sqrt(ratio))); siege = 1f; }
                else { atkLoss = 1f; defLoss = RoundRatio(PrototypeMathf.Min(0.95f, 0.45f * (float)Math.Sqrt(ratio))); }
            }
            int wallDamage = wallLevel > 0 && siege > 0f
                ? PrototypeMathf.FloorToInt(atkRam * siege / (wallLevel * 4f)) : 0;
            int survivors = PrototypeMathf.FloorToInt(atkCatapult * (1f - atkLoss));
            int buildingDamage = buildingLevel > 0 && siege > 0f
                ? PrototypeMathf.FloorToInt(survivors * siege / (buildingLevel * 5f)) : 0;
            int loyaltyDelta = 0;
            if (command == "skirmish" && defLoss > atkLoss)
                loyaltyDelta = -PrototypeMathf.Max(3, PrototypeMathf.FloorToInt(10f * siege + buildingDamage * 4f));
            else if ((command == "assault" || command == "vassal_strike") && defLoss >= 1f)
                loyaltyDelta = SaturatingInt(-(20L +
                    PrototypeMathf.FloorToInt((1f - atkLoss) * 15f) +
                    (long)buildingDamage * 5L));
            long nextLoyalty = (long)loyalty + loyaltyDelta;
            string winner = defLoss > atkLoss ? "attacker" :
                atkLoss > defLoss ? "defender" : "draw";
            return new PrototypeCombatResult
            {
                winner = winner,
                attackerLoss = atkLoss, defenderLoss = defLoss, wallReduction = wallDamage,
                buildingDamage = buildingDamage, loyaltyDelta = loyaltyDelta,
                captured = command == "assault" && winner == "attacker" &&
                    defLoss >= 1f && nextLoyalty <= 0
            };
        }

        private static int SafeUnitCount(int count)
        {
            return Math.Max(0, count);
        }

        private static int SaturatingInt(long value)
        {
            if (value > int.MaxValue) return int.MaxValue;
            if (value < int.MinValue) return int.MinValue;
            return (int)value;
        }

        private static float RoundRatio(float value)
        {
            return PrototypeMathf.RoundToInt(value * 1000f) / 1000f;
        }
    }
}