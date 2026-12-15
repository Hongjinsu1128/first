using System;
using UnityEngine;

namespace Eldoria
{
    public enum PrototypeRulerRank { Lord, GrandLord, King }
    public enum PrototypeTributePolicy { Generous, Standard, Harsh }
    public enum PrototypeVassalState { Loyal, Restless, Disloyal, Rebellion }

    [Serializable]
    public class PrototypeRulerProfile
    {
        public int settlements;
        public int regionsControlled;
        public int prestige;
        public int familyHeirlooms;
        public int imperialHeirlooms;
    }

    [Serializable]
    public class PrototypeVassalRecord
    {
        public string vassalId;
        public PrototypeTributePolicy policy = PrototypeTributePolicy.Standard;
        [Range(0, 100)] public int discontent;
        public float powerRatio = 1f;
        public bool hasExistingOverlord;
        public bool overlordPrestigeHigher;
        public bool isAdjacent;
        public bool sharesEnemy;
        [Range(0, 50)] public float warPressure;
    }

    [Serializable]
    public class PrototypeResourceBundle
    {
        public int wood, stone, iron, food, gold;

        public static PrototypeResourceBundle FromFloats(float wood, float stone, float iron, float food, float gold)
        {
            return new PrototypeResourceBundle {
                wood = Mathf.Max(0, Mathf.FloorToInt(wood)),
                stone = Mathf.Max(0, Mathf.FloorToInt(stone)),
                iron = Mathf.Max(0, Mathf.FloorToInt(iron)),
                food = Mathf.Max(0, Mathf.FloorToInt(food)),
                gold = Mathf.Max(0, Mathf.FloorToInt(gold))
            };
        }

        public void Add(PrototypeResourceBundle other)
        {
            if (other == null) return;
            wood += other.wood; stone += other.stone; iron += other.iron;
            food += other.food; gold += other.gold;
        }
    }

    public struct PrototypeVassalTickResult
    {
        public int nextDiscontent;
        public PrototypeVassalState state;
        public PrototypeResourceBundle tribute;
        public float strikeRefusalChance;
        public float independenceCheckChance;
        public bool rebelsNow;
    }

    /// <summary>
    /// Direct C# port of the vassal rules in docs/eldoria_core_spec_v1.md.
    /// Random checks and campaign persistence intentionally remain caller-owned.
    /// </summary>
    public static class PrototypeVassalRules
    {
        public static PrototypeRulerRank GetRulerRank(PrototypeRulerProfile p)
        {
            if (p == null) return PrototypeRulerRank.Lord;
            if (p.settlements >= 8 && p.regionsControlled >= 2 && p.prestige >= 1200 &&
                p.familyHeirlooms >= 5 && p.imperialHeirlooms >= 2)
                return PrototypeRulerRank.King;
            if (p.settlements >= 3 && p.prestige >= 300 && p.familyHeirlooms >= 2)
                return PrototypeRulerRank.GrandLord;
            return PrototypeRulerRank.Lord;
        }

        public static int GetMaxVassals(PrototypeRulerRank rank)
        {
            switch (rank)
            {
                case PrototypeRulerRank.King: return 8;
                case PrototypeRulerRank.GrandLord: return 3;
                default: return 0;
            }
        }

        public static int CalculateAcceptanceScore(PrototypeRulerRank rank, PrototypeVassalRecord v)
        {
            if (v == null) return 0;
            float power = Mathf.Min(75f, Mathf.Max(0f, v.powerRatio * 25f));
            int rankBonus = rank == PrototypeRulerRank.King ? 45 :
                rank == PrototypeRulerRank.GrandLord ? 15 : 0;
            float war = Mathf.Min(50f, Mathf.Max(0f, v.warPressure));
            int geo = (v.isAdjacent ? 15 : 0) + (v.sharesEnemy ? 15 : 0);
            int overlordPenalty = v.hasExistingOverlord
                ? (v.overlordPrestigeHigher ? -20 : -40) : 0;
            return Mathf.RoundToInt(power + rankBonus + war + geo + overlordPenalty);
        }

        public static PrototypeVassalState GetVassalState(int discontent)
        {
            if (discontent >= 90) return PrototypeVassalState.Rebellion;
            if (discontent >= 70) return PrototypeVassalState.Disloyal;
            if (discontent >= 40) return PrototypeVassalState.Restless;
            return PrototypeVassalState.Loyal;
        }

        public static PrototypeVassalTickResult TickHour(PrototypeVassalRecord v, PrototypeResourceBundle hourlyProduction)
        {
            if (v == null) throw new ArgumentNullException(nameof(v));
            if (hourlyProduction == null) hourlyProduction = new PrototypeResourceBundle();

            int policyRate;
            int discontentDelta;
            float dispatchRate;
            switch (v.policy)
            {
                case PrototypeTributePolicy.Generous:
                    policyRate = 10; discontentDelta = -2; dispatchRate = 0.40f; break;
                case PrototypeTributePolicy.Harsh:
                    policyRate = 35; discontentDelta = 3; dispatchRate = 0.10f; break;
                default:
                    policyRate = 20; discontentDelta = 0; dispatchRate = 0.25f; break;
            }

            int next = Mathf.Clamp(v.discontent + discontentDelta, 0, 100);
            if (v.powerRatio < 1.5f) next = Mathf.Min(100, next + 4);
            PrototypeVassalState state = GetVassalState(next);
            int stateMultiplierPercent = state == PrototypeVassalState.Loyal ? 100 :
                state == PrototypeVassalState.Restless ? 75 : 0;

            // Tribute is a discrete resource transfer. Calculate it as an exact
            // integer ratio so binary floating-point representation can never
            // turn an exact 10% or 15% result into one unit less.
            var tribute = new PrototypeResourceBundle {
                wood = CalculateTribute(hourlyProduction.wood, policyRate, stateMultiplierPercent),
                stone = CalculateTribute(hourlyProduction.stone, policyRate, stateMultiplierPercent),
                iron = CalculateTribute(hourlyProduction.iron, policyRate, stateMultiplierPercent),
                food = CalculateTribute(hourlyProduction.food, policyRate, stateMultiplierPercent),
                gold = CalculateTribute(hourlyProduction.gold, policyRate, stateMultiplierPercent)
            };

            return new PrototypeVassalTickResult {
                nextDiscontent = next,
                state = state,
                tribute = tribute,
                strikeRefusalChance = state == PrototypeVassalState.Restless ? 0.30f : 0f,
                independenceCheckChance = state == PrototypeVassalState.Disloyal ? 0.15f : 0f,
                rebelsNow = state == PrototypeVassalState.Rebellion
            };
        }

        private static int CalculateTribute(int hourlyProduction, int policyRatePercent,
            int stateMultiplierPercent)
        {
            long production = Math.Max(0, hourlyProduction);
            long numerator = production * policyRatePercent * stateMultiplierPercent;
            long amount = numerator / 10000L;
            return amount >= int.MaxValue ? int.MaxValue : (int)amount;
        }

        public static bool CanAcceptVassal(PrototypeRulerRank rank, int currentVassals,
            PrototypeVassalRecord candidate)
        {
            return candidate != null && currentVassals < GetMaxVassals(rank) &&
                CalculateAcceptanceScore(rank, candidate) >= 100;
        }

        public static float GetStrikeDispatchRate(PrototypeTributePolicy policy)
        {
            switch (policy)
            {
                case PrototypeTributePolicy.Generous: return 0.40f;
                case PrototypeTributePolicy.Harsh: return 0.10f;
                default: return 0.25f;
            }
        }
    }
}
