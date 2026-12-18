using System;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Routes campaign presentation between the domestic and world-map screens.
    /// This component is presentation state only; it never pauses or owns simulation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeScreenRouter : MonoBehaviour
    {
        public enum Screen
        {
            Domestic = 0,
            WorldMap = 1
        }

        public Screen CurrentScreen { get; private set; } = Screen.Domestic;
        public event Action<Screen> ScreenChanged;

        public bool IsDomestic => CurrentScreen == Screen.Domestic;
        public bool IsWorldMap => CurrentScreen == Screen.WorldMap;

        public void ShowDomestic()
        {
            SetScreen(Screen.Domestic);
        }

        public void ShowWorldMap()
        {
            SetScreen(Screen.WorldMap);
        }

        public void SetScreen(Screen screen)
        {
            if (screen != Screen.Domestic && screen != Screen.WorldMap)
                return;
            if (CurrentScreen == screen)
                return;

            CurrentScreen = screen;
            ScreenChanged?.Invoke(CurrentScreen);
        }
    }
}
