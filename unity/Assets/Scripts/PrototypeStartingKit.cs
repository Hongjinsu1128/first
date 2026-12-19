using Eldoria.WorldPrototype;

namespace Eldoria
{
    /// <summary>
    /// Canonical new-campaign resource kit shared by the player and every AI sovereign.
    /// Saved campaigns keep their serialized treasury and do not reapply this kit.
    /// </summary>
    public static class PrototypeStartingKit
    {
        public static int Wood => PrototypeCampaignBalanceSettings.Current.startingWood;
        public static int Stone => PrototypeCampaignBalanceSettings.Current.startingStone;
        public static int Iron => PrototypeCampaignBalanceSettings.Current.startingIron;
        public static int Food => PrototypeCampaignBalanceSettings.Current.startingFood;
        public static int Gold => PrototypeCampaignBalanceSettings.Current.startingGold;

        public static PrototypeResourceBundle CreateResources()
        {
            return new PrototypeResourceBundle {
                wood = Wood,
                stone = Stone,
                iron = Iron,
                food = Food,
                gold = Gold
            };
        }
    }
}