#if UNITY_EDITOR
using Eldoria.WorldPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eldoria.Editor
{
    public static class EldoriaPrototypeSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/EldoriaWorldPrototype.unity";

        [MenuItem("ELDORIA/Setup World Prototype Scene")]
        public static void CreatePrototypeScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("ELDORIA — World Prototype");
            var world = root.AddComponent<WorldPrototypeBootstrap>();
            world.Generate();

            var target = new GameObject("Camera Target");
            target.transform.position = new Vector3(world.mapSize * world.cellSize * 0.5f, 0, world.mapSize * world.cellSize * 0.5f);
            var cameraObject = new GameObject("Strategy Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            cameraObject.AddComponent<AudioListener>();
            var controller = cameraObject.AddComponent<StrategyCameraController>();
            controller.target = target.transform;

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
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath);
            Selection.activeGameObject = root;
            Debug.Log("ELDORIA prototype scene created. Press Play to explore; WASD/arrows pan, middle mouse drag pans, right mouse rotates, wheel zooms.");
        }
    }
}
#endif
