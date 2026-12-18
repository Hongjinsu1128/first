#if UNITY_EDITOR
using UnityEngine;
using Eldoria.WorldPrototype;

namespace Eldoria.Editor
{
    public static class PrototypeScreenRouterValidation
    {
        public static void Run()
        {
            float originalTimeScale = Time.timeScale;
            GameObject host = new GameObject("Screen Router Validation");
            try
            {
                PrototypeScreenRouter router = host.AddComponent<PrototypeScreenRouter>();
                int changeEvents = 0;
                PrototypeScreenRouter.Screen lastScreen = PrototypeScreenRouter.Screen.Domestic;
                System.Action<PrototypeScreenRouter.Screen> listener = screen =>
                {
                    changeEvents++;
                    lastScreen = screen;
                };
                router.ScreenChanged += listener;

                Check(router.CurrentScreen == PrototypeScreenRouter.Screen.Domestic,
                    "New campaign screen routers default to Domestic");
                router.ShowWorldMap();
                Check(router.IsWorldMap && changeEvents == 1 &&
                    lastScreen == PrototypeScreenRouter.Screen.WorldMap,
                    "World Map navigation changes presentation state and raises one event");
                router.ShowWorldMap();
                Check(changeEvents == 1,
                    "Selecting the active screen does not emit duplicate change events");
                router.ShowDomestic();
                Check(router.IsDomestic && changeEvents == 2 &&
                    lastScreen == PrototypeScreenRouter.Screen.Domestic,
                    "Returning to Domestic preserves a deterministic two-transition event sequence");
                router.SetScreen((PrototypeScreenRouter.Screen)99);
                Check(router.IsDomestic && changeEvents == 2,
                    "Invalid screen values are rejected without changing presentation state");
                Check(Mathf.Approximately(Time.timeScale, originalTimeScale),
                    "Screen navigation does not pause or accelerate the campaign clock");

                router.ScreenChanged -= listener;
                router.ShowWorldMap();
                Check(changeEvents == 2,
                    "Unsubscribed screen listeners receive no further events");

                PrototypeGameSession session = host.AddComponent<PrototypeGameSession>();
                session.Selection.SelectTile(12, 8, "Shared selected settlement");
                router.ShowDomestic();
                router.ShowWorldMap();
                Check(session.Selection.HasTile && session.Selection.TileX == 12 &&
                    session.Selection.TileZ == 8 &&
                    session.Selection.Summary == "Shared selected settlement",
                    "Shared campaign selection survives switching between independent screens");
                Check(session.Screens == router,
                    "Campaign screens resolve the same router through their shared game session");
                session.Selection.Clear();
                Check(!session.Selection.HasTile && session.Selection.TileX == -1 &&
                    session.Selection.TileZ == -1,
                    "Selection state can be cleared without altering campaign world state");
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                Object.DestroyImmediate(host);
            }
        }

        private static void Check(bool condition, string label)
        {
            if (condition) Debug.Log("ELDORIA SCREEN CHECK PASSED: " + label);
            else Debug.LogError("ELDORIA SCREEN CHECK FAILED: " + label);
        }
    }
}
#endif
