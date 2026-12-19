using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        private Rect scenarioSetupWindow;

        private void OnGUI()
        {
            if (!scenarioSetupVisible || GUI.skin == null) return;

            Matrix4x4 previousMatrix = GUI.matrix;
            int previousDepth = GUI.depth;
            Color previousColor = GUI.color;
            GUI.depth = -1000;
            GUI.matrix = Matrix4x4.identity;

            GUI.color = new Color(0.035f, 0.045f, 0.055f, 0.94f);
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none);
            GUI.color = Color.white;

            float width = Mathf.Min(680f, Screen.width - 32f);
            float height = Mathf.Min(590f, Screen.height - 32f);
            scenarioSetupWindow = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);
            GUI.Window(7861, scenarioSetupWindow, DrawScenarioSetupWindow, GUIContent.none);

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }

        private void DrawScenarioSetupWindow(int windowId)
        {
            GUILayout.BeginVertical();
            GUILayout.Space(14f);
            GUILayout.Label("ELDORIA", ScenarioTitleStyle());
            GUILayout.Label("새로운 세계의 조건을 정합니다.", ScenarioSubtitleStyle());
            GUILayout.Space(20f);

            int minimumMapSize = Mathf.Clamp(
                24 + Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(2, startingFactionCount)) * 5f),
                32, 96);
            mapSize = Mathf.Clamp(mapSize, minimumMapSize, 128);
            GUILayout.Label("1. 대륙 크기", ScenarioSectionStyle());
            GUILayout.BeginHorizontal();
            GUILayout.Label(mapSize + " x " + mapSize + " 타일", ScenarioValueStyle(), GUILayout.Width(150f));
            mapSize = Mathf.RoundToInt(GUILayout.HorizontalSlider(mapSize, minimumMapSize, 128f));
            GUILayout.EndHorizontal();
            GUILayout.Label("작은 대륙은 이동 거리가 짧고, 큰 대륙은 탐험과 확장 공간이 넓습니다.",
                ScenarioHintStyle());

            GUILayout.Space(15f);
            GUILayout.Label("2. 세력 수", ScenarioSectionStyle());
            GUILayout.BeginHorizontal();
            GUILayout.Label(startingFactionCount + "개 세력", ScenarioValueStyle(), GUILayout.Width(150f));
            int nextFactionCount = Mathf.RoundToInt(GUILayout.HorizontalSlider(
                startingFactionCount, 2f, 100f));
            if (nextFactionCount != startingFactionCount)
            {
                startingFactionCount = nextFactionCount;
                int requiredMapSize = Mathf.Clamp(
                    24 + Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(2, startingFactionCount)) * 5f),
                    32, 96);
                mapSize = Mathf.Max(mapSize, requiredMapSize);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("모든 세력은 수도 1개와 동일한 시작 자원·초기 영토 조건으로 출발합니다.",
                ScenarioHintStyle());

            GUILayout.Space(15f);
            GUILayout.Label("3. 난이도", ScenarioSectionStyle());
            GUILayout.BeginHorizontal();
            DrawDifficultyButton(0, "쉬움");
            DrawDifficultyButton(1, "보통");
            DrawDifficultyButton(2, "어려움");
            GUILayout.EndHorizontal();
            GUILayout.Label(GetScenarioDifficultyDescription(), ScenarioHintStyle());

            GUILayout.Space(14f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("세계 시드  " + seed, ScenarioHintStyle());
            if (GUILayout.Button("시드 다시 뽑기", GUILayout.Width(130f), GUILayout.Height(30f)))
                seed = Random.Range(0, 100000);
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(scenarioSetupError))
            {
                GUILayout.Space(8f);
                GUILayout.Label(scenarioSetupError, ScenarioErrorStyle());
            }

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("시나리오 생성", GUILayout.Width(210f), GUILayout.Height(46f)))
                BeginScenarioGeneration();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(12f);
            GUILayout.EndVertical();
        }

        private void DrawDifficultyButton(int value, string label)
        {
            bool selected = scenarioDifficulty == value;
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = selected ? new Color(0.72f, 0.62f, 0.39f) : new Color(0.28f, 0.31f, 0.33f);
            if (GUILayout.Button(label, GUILayout.Height(38f)))
                scenarioDifficulty = value;
            GUI.backgroundColor = previous;
        }

        private string GetScenarioDifficultyDescription()
        {
            if (scenarioDifficulty == 0)
                return "쉬움: AI 세력의 확장 주기가 길어져 여유롭게 성장할 수 있습니다.";
            if (scenarioDifficulty == 2)
                return "어려움: AI 세력의 확장 주기가 짧아져 국경 경쟁이 치열해집니다.";
            return "보통: 기본 AI 확장 속도로 진행합니다.";
        }

        private void BeginScenarioGeneration()
        {
            scenarioSetupError = string.Empty;
            mapSize = Mathf.Clamp(mapSize, 32, 128);
            startingFactionCount = Mathf.Clamp(startingFactionCount, 2, 100);
            scenarioDifficulty = Mathf.Clamp(scenarioDifficulty, 0, 2);

            Generate();
            if (territoryWorld == null || territoryWorld.tiles == null ||
                territoryWorld.tiles.Count != mapSize * mapSize ||
                factionHierarchy == null || factionHierarchy.Factions.Count != startingFactionCount)
            {
                scenarioSetupError = "이 조건으로 세계를 만들지 못했습니다. 대륙 크기를 키우거나 세력 수를 줄여 주세요.";
                return;
            }

            scenarioSetupVisible = false;
            SetFirstFiveMinutesGuideVisible(true);
            if (!SavePrototypeWorld())
                Debug.LogWarning("ELDORIA: scenario generated, but the initial save could not be written.");
        }

        private static GUIStyle ScenarioTitleStyle()
        {
            return new GUIStyle(GUI.skin.label) {
                fontSize = 30, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.88f, 0.78f, 0.56f) }
            };
        }

        private static GUIStyle ScenarioSubtitleStyle()
        {
            return new GUIStyle(GUI.skin.label) {
                fontSize = 15, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.82f, 0.82f, 0.78f) }
            };
        }

        private static GUIStyle ScenarioSectionStyle()
        {
            return new GUIStyle(GUI.skin.label) {
                fontSize = 18, fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.88f, 0.78f, 0.56f) }
            };
        }

        private static GUIStyle ScenarioValueStyle()
        {
            return new GUIStyle(GUI.skin.label) {
                fontSize = 16, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }

        private static GUIStyle ScenarioHintStyle()
        {
            return new GUIStyle(GUI.skin.label) {
                fontSize = 12, wordWrap = true,
                normal = { textColor = new Color(0.72f, 0.75f, 0.75f) }
            };
        }

        private static GUIStyle ScenarioErrorStyle()
        {
            return new GUIStyle(GUI.skin.label) {
                fontSize = 13, wordWrap = true,
                normal = { textColor = new Color(1f, 0.55f, 0.42f) }
            };
        }
    }
}
