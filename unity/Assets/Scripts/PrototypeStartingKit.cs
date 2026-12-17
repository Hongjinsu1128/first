using Eldoria.WorldPrototype;

namespace Eldoria
{
    /// <summary>
    /// Canonical new-campaign resource kit shared by the player and every AI sovereign.
    /// Saved campaigns keep their serialized treasury and do not reapply this kit.
    /// </summary>
    public static class PrototypeStartingKit
    {
        public const int Wood = 100;
        public const int Stone = 80;
        public const int Iron = 50;
        public const int Food = 1000;
        public const int Gold = 100;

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