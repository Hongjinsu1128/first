#if UNITY_EDITOR
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Eldoria.Editor
{
    [InitializeOnLoad]
    public static class EldoriaPrototypeSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/EldoriaWorldPrototype.unity";

        static EldoriaPrototypeSceneSetup()
        {
            // A fresh checkout has no serialized scene yet. Build the playable
            // prototype scene after the editor finishes importing and compiling.
            EditorApplication.delayCall += EnsurePrototypeSceneExists;
        }

        private static void EnsurePrototypeSceneExists()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EnsureSceneRegisteredInBuildSettings();
                return;
            }
            CreatePrototypeScene();
        }

        private static void EnsureSceneRegisteredInBuildSettings()
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            for (int i = 0; i < current.Length; i++)
                if (current[i].path == ScenePath)
                {
                    if (!current[i].enabled)
                    {
                        current[i].enabled = true;
                        EditorBuildSettings.scenes = current;
                    }
                    return;
                }

            var updated = new EditorBuildSettingsScene[current.Length + 1];
            for (int i = 0; i < current.Length; i++) updated[i] = current[i];
            updated[current.Length] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = updated;
        }

        [MenuItem("ELDORIA/Setup World Prototype Scene")]
        public static void CreatePrototypeScene()
        {
            // Scene creation/opening is an editor-only operation. Unity rejects
            // EditorSceneManager.NewScene/OpenScene while entering or in Play Mode.
            // Keep the current runtime scene untouched and ask the user to retry
            // after stopping Play Mode.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("ELDORIA scene setup was skipped because Unity is entering or currently in Play Mode. Stop Play Mode, then run ELDORIA > Setup World Prototype Scene again.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EnsureSceneRegisteredInBuildSettings();
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log("ELDORIA prototype scene already exists; opened it without replacing the scene or other build settings.");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            const string pipelinePath = "Assets/Settings/Eldoria_URP.asset";
            const string rendererPath = "Assets/Settings/Eldoria_ForwardRenderer.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "Eldoria Forward Renderer";
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "Eldoria URP";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("ELDORIA — World Prototype");
            var world = root.AddComponent<WorldPrototypeBootstrap>();
            // Explicit fixture values ensure regenerated scenes use the expanded continent view.
            world.mapSize = 60;
            world.treeCount = 720;

            var target = new GameObject("Camera Target");
            target.transform.position = new Vector3(world.mapSize * world.cellSize * 0.5f, 0, world.mapSize * world.cellSize * 0.5f);
            var cameraObject = new GameObject("Strategy Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            cameraObject.AddComponent<AudioListener>();
            var controller = cameraObject.AddComponent<StrategyCameraController>();
            controller.target = target.transform;
            controller.distance = 145f;
            controller.maxDistance = 280f;
            controller.pitch = 54f;

            var lightObject = new GameObject("Fantasy Key Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.88f, 0.72f);
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.47f, 0.55f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.39f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.19f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.55f, 0.61f, 0.63f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0025f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneRegisteredInBuildSettings();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath);
            Selection.activeGameObject = root;
            Debug.Log("ELDORIA prototype scene created. Press Play to explore; WASD/arrows pan, middle mouse drag pans, right mouse rotates, wheel zooms.");
        }
    }
}
#endif
