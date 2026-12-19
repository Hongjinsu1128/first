using Eldoria.WorldPrototype;

namespace Eldoria
{
    /// <summary>
    /// Presentation-only screen ownership rules shared by HUD drawing and hit testing.
    /// These predicates never read or mutate campaign simulation or save state.
    /// </summary>
    public static class PrototypeScreenPresentation
    {
        public static bool IsDomestic(PrototypeScreenRouter router)
        {
            return router == null || router.IsDomestic;
        }

        public static bool ShouldShowSettlementPanel(PrototypeScreenRouter router)
        {
            return IsDomestic(router);
        }

        public static bool ShouldShowRealmCommandPanel(PrototypeScreenRouter router)
        {
            return router != null && router.IsWorldMap;
        }

        public static bool CanShowDomesticTab(string tab)
        {
            return tab == "Overview" || tab == "Economy";
        }

        public static bool CanShowWorldMapTab(string tab)
        {
            return tab == "Military" || tab == "Diplomacy";
        }
    }
}
