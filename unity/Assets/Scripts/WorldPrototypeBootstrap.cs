using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Builds a deterministic, art-direction test landscape. This is presentation-only:
    /// it does not own campaign rules, map dimensions, or save data.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldPrototypeBootstrap : MonoBehaviour
    {
        [Header("Prototype fixture only")]
        [Min(8)] public int mapSize = 30;
        [Min(0.2f)] public float cellSize = 2f;
        [Min(0f)] public float heightScale = 5.5f;
        [Min(0.001f)] public float noiseScale = 0.075f;
        [Range(0, 99999)] public int seed = 271828;
        [Min(0)] public int treeCount = 190;

        [Header("Visual palette")]
        public Color lowland = new Color(0.28f, 0.43f, 0.27f);
        public Color meadow = new Color(0.48f, 0.57f, 0.31f);
        public Color highland = new Color(0.43f, 0.42f, 0.34f);
        public Color rock = new Color(0.48f, 0.48f, 0.46f);
        public Color riverColor = new Color(0.20f, 0.43f, 0.56f);

        private Transform generatedRoot;
        private static readonly Dictionary<Color32, Material> MaterialCache = new Dictionary<Color32, Material>();

        private void Start()
        {
            Generate();
        }

        [ContextMenu("Generate Prototype World")]
        public void Generate()
        {
            ClearGenerated();
            generatedRoot = new GameObject("Generated World").transform;
            generatedRoot.SetParent(transform, false);

            BuildOcean();
            BuildTerrain();
            BuildRiver();
            BuildForests();
            BuildSettlement();
            BuildArmy();
        }

        private void ClearGenerated()
        {
            Transform old = transform.Find("Generated World");
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
        }

        private float HeightAt(float x, float z)
        {
            float offsetX = seed * 0.0137f;
            float offsetZ = seed * 0.0271f;
            float broad = Mathf.PerlinNoise((x + offsetX) * noiseScale, (z + offsetZ) * noiseScale);
            float detail = Mathf.PerlinNoise((x + offsetX + 173f) * noiseScale * 2.7f, (z + offsetZ - 91f) * noiseScale * 2.7f);
            float ridge = 1f - Mathf.Abs(2f * Mathf.PerlinNoise((x + offsetX - 63f) * noiseScale * 0.55f, (z + offsetZ + 211f) * noiseScale * 0.55f) - 1f);
            float landform = Mathf.Max(0f, (broad * 0.68f + detail * 0.17f + ridge * 0.15f - 0.28f) * heightScale);
            float edgeDistance = Mathf.Min(Mathf.Min(x, z), Mathf.Min(mapSize * cellSize - x, mapSize * cellSize - z));
            float shorelineNoise = Mathf.PerlinNoise((x + offsetX + 419f) * 0.11f, (z + offsetZ - 307f) * 0.11f) * cellSize * 2.8f;
            float landMask = Mathf.SmoothStep(0f, cellSize * 3.5f + shorelineNoise, edgeDistance);
            return Mathf.Lerp(0.04f, landform, landMask);
        }

        private void BuildOcean()
        {
            float center = mapSize * cellSize * 0.5f;
            float extent = mapSize * cellSize / 10f + 3.5f;
            CreatePrimitive(generatedRoot, PrimitiveType.Plane, "Coastal Sea",
                new Vector3(center, -0.08f, center),
                new Vector3(extent, 1f, extent),
                new Color(0.16f, 0.34f, 0.43f));
        }

        private void BuildTerrain()
        {
            int side = mapSize + 1;
            var vertices = new Vector3[side * side];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[mapSize * mapSize * 6];

            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                int i = z * side + x;
                float worldX = x * cellSize;
                float worldZ = z * cellSize;
                float h = HeightAt(worldX, worldZ);
                vertices[i] = new Vector3(worldX, h, worldZ);
                uv[i] = new Vector2((float)x / mapSize, (float)z / mapSize);

                float slope = 0f;
                if (x > 0 && z > 0)
                    slope = Mathf.Abs(h - HeightAt(worldX - cellSize, worldZ)) + Mathf.Abs(h - HeightAt(worldX, worldZ - cellSize));
                Color baseColor = h < heightScale * 0.23f ? lowland : h < heightScale * 0.48f ? meadow : h < heightScale * 0.72f ? highland : rock;
                colors[i] = Color.Lerp(baseColor, rock, Mathf.Clamp01(slope * 0.18f));
            }

            int t = 0;
            for (int z = 0; z < mapSize; z++)
            for (int x = 0; x < mapSize; x++)
            {
                int a = z * side + x;
                int b = a + 1;
                int c = a + side;
                int d = c + 1;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }

            var mesh = new Mesh { name = "Eldoria Procedural Landscape" };
            mesh.indexFormat = vertices.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var terrain = new GameObject("Continuous Terrain");
            terrain.transform.SetParent(generatedRoot, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = CreateVertexMaterial();
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private Material CreateVertexMaterial()
        {
            Shader shader = Shader.Find("Eldoria/Manhwa Vertex Terrain");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = "Manhwa Terrain - Vertex Color" };
            material.enableInstancing = true;
            material.SetFloat("_Smoothness", 0.18f);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            return material;
        }

        private void BuildRiver()
        {
            var points = new Vector3[mapSize + 1];
            for (int i = 0; i <= mapSize; i++)
            {
                float z = i * cellSize;
                float x = mapSize * cellSize * 0.49f + Mathf.Sin(i * 0.19f) * cellSize * 2.8f + Mathf.Sin(i * 0.071f) * cellSize * 2f;
                points[i] = new Vector3(x, HeightAt(x, z) + 0.08f, z);
            }

            var river = new GameObject("Winding River");
            river.transform.SetParent(generatedRoot, false);
            var line = river.AddComponent<LineRenderer>();
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = cellSize * 0.72f;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;
            line.material = CreateSimpleMaterial(riverColor);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        private void BuildForests()
        {
            var random = new System.Random(seed);
            var parent = new GameObject("Forest Clusters").transform;
            parent.SetParent(generatedRoot, false);
            for (int i = 0; i < treeCount; i++)
            {
                float x = (float)random.NextDouble() * mapSize * cellSize;
                float z = (float)random.NextDouble() * mapSize * cellSize;
                if (Mathf.Abs(x - mapSize * cellSize * 0.5f) < cellSize * 2.4f) continue;
                float y = HeightAt(x, z);
                float scale = 0.72f + (float)random.NextDouble() * 0.75f;
                var tree = new GameObject("Tree Cluster");
                tree.transform.SetParent(parent, false);
                tree.transform.position = new Vector3(x, y, z);
                tree.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
                CreatePrimitive(tree.transform, PrimitiveType.Cylinder, "Trunk", new Vector3(0, 0.72f, 0), new Vector3(0.18f, 0.72f, 0.18f), new Color(0.28f, 0.19f, 0.13f));
                CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Canopy Lower", new Vector3(0, 1.75f, 0), new Vector3(1.05f, 1.25f, 0.95f) * scale, new Color(0.13f, 0.29f, 0.18f));
                CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Canopy Upper", new Vector3(0.08f, 2.35f, 0.02f), new Vector3(0.78f, 1.05f, 0.75f) * scale, new Color(0.22f, 0.39f, 0.22f));
            }
        }

        private void BuildSettlement()
        {
            float x = mapSize * cellSize * 0.70f;
            float z = mapSize * cellSize * 0.58f;
            float y = HeightAt(x, z);
            var town = new GameObject("Hilltop Keep");
            town.transform.SetParent(generatedRoot, false);
            town.transform.position = new Vector3(x, y, z);
            Color stone = new Color(0.57f, 0.54f, 0.46f);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Keep Hall", new Vector3(0, 1.25f, 0), new Vector3(3.8f, 2.5f, 3.2f), stone);
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Main Roof", new Vector3(0, 2.85f, 0), new Vector3(4.1f, 0.45f, 3.5f), new Color(0.27f, 0.19f, 0.18f));
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * 2.1f;
                float sz = (i < 2 ? -1f : 1f) * 1.8f;
                CreatePrimitive(town.transform, PrimitiveType.Cylinder, "Watch Tower", new Vector3(sx, 1.65f, sz), new Vector3(0.48f, 1.65f, 0.48f), stone);
                CreateCone(town.transform, "Tower Roof", new Vector3(sx, 3.55f, sz), new Vector3(0.72f, 0.8f, 0.72f), new Color(0.35f, 0.16f, 0.17f));
            }
            CreatePrimitive(town.transform, PrimitiveType.Cube, "Banner", new Vector3(0, 3.9f, -1.7f), new Vector3(0.08f, 1.1f, 0.72f), new Color(0.55f, 0.12f, 0.18f));
        }

        private void BuildArmy()
        {
            float x = mapSize * cellSize * 0.42f;
            float z = mapSize * cellSize * 0.60f;
            var army = new GameObject("Player Army Formation");
            army.transform.SetParent(generatedRoot, false);
            army.transform.position = new Vector3(x, HeightAt(x, z) + 0.12f, z);
            Color armor = new Color(0.55f, 0.62f, 0.68f);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                var soldier = new GameObject("Manhwa Soldier");
                soldier.transform.SetParent(army.transform, false);
                soldier.transform.localPosition = new Vector3((col - 1.5f) * 0.72f, 0, row * 0.8f);
                CreatePrimitive(soldier.transform, PrimitiveType.Capsule, "Armor", new Vector3(0, 0.58f, 0), new Vector3(0.34f, 0.55f, 0.28f), armor);
                CreatePrimitive(soldier.transform, PrimitiveType.Sphere, "Helmet", new Vector3(0, 1.25f, 0), new Vector3(0.31f, 0.3f, 0.3f), new Color(0.68f, 0.64f, 0.52f));
            }
            CreatePrimitive(army.transform, PrimitiveType.Cylinder, "Army Banner Pole", new Vector3(0, 1.65f, -0.55f), new Vector3(0.035f, 1.65f, 0.035f), new Color(0.23f, 0.16f, 0.12f));
            CreatePrimitive(army.transform, PrimitiveType.Cube, "Army Banner", new Vector3(0, 2.65f, -0.55f), new Vector3(0.08f, 0.75f, 0.55f), new Color(0.62f, 0.13f, 0.19f));
        }

        private static void CreateCone(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
        {
            const int segments = 16;
            var vertices = new Vector3[segments + 1];
            var triangles = new int[segments * 6];

            vertices[0] = new Vector3(0f, 1f, 0f);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, 0f, Mathf.Sin(angle) * 0.5f);
            }

            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int current = i + 1;
                int next = (i + 1) % segments + 1;
                triangles[t++] = 0;
                triangles[t++] = current;
                triangles[t++] = next;
                triangles[t++] = 0;
                triangles[t++] = next;
                triangles[t++] = current;
            }

            var mesh = new Mesh { name = objectName + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(color);
        }

        private static void CreatePrimitive(Transform parent, PrimitiveType type, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(color);
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        private static Material CreateSimpleMaterial(Color color)
        {
            Color32 key = color;
            if (MaterialCache.TryGetValue(key, out Material cached))
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            material.enableInstancing = true;
            MaterialCache.Add(key, material);
            return material;
        }
    }
}
