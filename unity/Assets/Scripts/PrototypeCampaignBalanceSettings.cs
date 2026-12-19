using UnityEngine;

namespace Eldoria
{
    /// <summary>
    /// Single editable source of truth for campaign economy and pacing.
    /// Create or edit the Resources asset; campaign systems read Current.
    /// </summary>
    [CreateAssetMenu(fileName = "PrototypeCampaignBalance", menuName = "Eldoria/Campaign Balance Settings")]
    public sealed class PrototypeCampaignBalanceSettings : ScriptableObject
    {
        private static PrototypeCampaignBalanceSettings current;
        public static PrototypeCampaignBalanceSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<PrototypeCampaignBalanceSettings>("PrototypeCampaignBalance");
                    if (current == null) current = CreateDefaults();
                }
                return current;
            }
            set { current = value != null ? value : CreateDefaults(); }
        }

        [Header("Construction")]
        [Min(1)] [Tooltip("Campaign hours required for normal facility construction. At the default 60 real seconds per campaign hour, 1 = about 1 minute.")]
        public int constructionWorkHours = 1;

        [Header("Facility costs")]
        public int farmWood = 20, farmGold = 15;
        public int lumberyardWood = 30, lumberyardGold = 25;
        public int quarryWood = 25, quarryGold = 25;
        public int mineWood = 35, mineStone = 15, mineGold = 30;
        public int marketWood = 25, marketStone = 25, marketGold = 35;
        public int pastureWood = 30, pastureStone = 15, pastureGold = 25;

        [Header("Field army recruitment")]
        public int spearmenWood = 10, spearmenIron = 5, spearmenFood = 30, spearmenGold = 15, spearmenAmount = 5;
        public int archersWood = 15, archersIron = 3, archersFood = 30, archersGold = 15, archersAmount = 5;
        public int cavalryWood = 10, cavalryIron = 15, cavalryFood = 50, cavalryGold = 35, cavalryAmount = 2;
        public int ramWood = 30, ramIron = 10, ramFood = 30, ramGold = 25, ramAmount = 1;
        public int catapultWood = 40, catapultIron = 15, catapultFood = 40, catapultGold = 35, catapultAmount = 1;

        [Header("Settlement garrison recruitment")]
        public int garrisonSpearmenFood = 20, garrisonSpearmenIron = 6, garrisonSpearmenGold = 14, garrisonSpearmenAmount = 4;
        public int garrisonArchersFood = 24, garrisonArchersIron = 9, garrisonArchersGold = 18, garrisonArchersAmount = 3;

        [Header("Settlement projects")]
        public int settlementProjectWood = 30, settlementProjectStone = 15, settlementProjectGold = 20;

        [Header("Walls and defenses")]
        public int wallWoodBase = 18, wallWoodPerLevel = 12, wallStoneBase = 22, wallStonePerLevel = 14;
        public int wallIronBase = 2, wallIronPerLevel = 2;
        public int defenseWoodBase = 24, defenseWoodPerLevel = 15, defenseStoneBase = 14, defenseStonePerLevel = 10;
        public int defenseIronBase = 5, defenseIronPerLevel = 4;
        public int fortificationGoldBase = 12, fortificationGoldPerLevel = 10;

        public static PrototypeCampaignBalanceSettings CreateDefaults()
        {
            return CreateInstance<PrototypeCampaignBalanceSettings>();
        }
    }
}
