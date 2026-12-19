using System;

namespace Eldoria
{
    public enum PrototypeAiStrategicGoal
    {
        EstablishEconomy, SecureFood, ExpandHoldings, BuildPrestige, StrengthenArmy
    }

    [Serializable]
    public sealed class PrototypeAiNationState
    {
        public string factionId;
        public int wood = 80, stone = 60, iron = 35, food = 180, gold = 90;
        public int farms, lumberyards, quarries, mines, markets;
        public int spearmen = 8, archers = 4, cavalry, rams, catapults;
        public int prestige;
        public int familyHeirlooms;
        public int imperialHeirlooms;
        public int settlementProjects;
        public int turnsOperated;
        public int nextExpansionTurn = 1;
        public PrototypeAiStrategicGoal currentGoal = PrototypeAiStrategicGoal.EstablishEconomy;
        public string lastDecision = "Founding administration";
        public int foodShortageHours;
        public int settlements = 1;
        public int regions = 1;
        public int ownedTiles = 1;

        public int MilitaryStrength
        {
            get
            {
                long strength = (long)(Math.Max(0, spearmen) + (long)Math.Max(0, archers)) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight) +
                    (long)Math.Max(0, cavalry) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryStrengthWeight) +
                    (long)Math.Max(0, rams) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamStrengthWeight) +
                    (long)Math.Max(0, catapults) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultStrengthWeight);
                return strength > int.MaxValue ? int.MaxValue : (int)strength;
            }
        }
    }
}
