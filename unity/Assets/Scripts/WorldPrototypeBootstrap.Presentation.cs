using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        private void ClearGenerated()
        {
            Transform old = transform.Find("Generated World");
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            regionBorderRenderers.Clear();
            regionBorderOwnerA.Clear();
            regionBorderOwnerB.Clear();
            campaignArmyMarkers.Clear();
            campaignArmyVisualRoot = null;
        }

        // Signed normalized distance to one connected continental shoreline.
        // Low-frequency domain warping forms broad bays and peninsulas; no angular sine scalloping.
        private float CoastDistance(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            float center = worldSize * 0.5f;
            float offsetX = seed * 0.0137f;
            float offsetZ = seed * 0.0271f;
            float nx = (x - center) / (worldSize * 0.5f);
            float nz = (z - center) / (worldSize * 0.5f);
            float warpX = (Mathf.PerlinNoise((x + offsetX + 173f) * 0.010f, (z + offsetZ) * 0.010f) - 0.5f) * 0.13f;
            float warpZ = (Mathf.PerlinNoise((x + offsetX) * 0.010f, (z + offsetZ + 419f) * 0.010f) - 0.5f) * 0.13f;
            float broadCoast = Mathf.PerlinNoise((x + offsetX - 307f) * 0.0065f, (z + offsetZ + 211f) * 0.0065f);
            float radial = Mathf.Sqrt(Mathf.Pow((nx + warpX) * 0.96f, 2f) + Mathf.Pow((nz + warpZ) * 1.04f, 2f));
            float coastalVariation = (broadCoast - 0.5f) * 0.075f;
            return 1f - (radial + coastalVariation);
        }

        private float ContinentalSpine(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            Vector2 start = new Vector2(worldSize * 0.22f, worldSize * 0.78f);
            Vector2 end = new Vector2(worldSize * 0.78f, worldSize * 0.24f);
            Vector2 point = new Vector2(x, z);
            Vector2 axis = end - start;
            float along = Mathf.Clamp01(Vector2.Dot(point - start, axis) / axis.sqrMagnitude);
            Vector2 nearest = start + axis * along;
            return Vector2.Distance(point, nearest);
        }

        // Macro terrain follows a simplified geomorphology model:
        // continental uplift -> broad plateaus/hills -> convergent mountain belt -> coastal shelf.
        // Seeded noise only perturbs these landforms; it does not independently place mountains.
        private float HeightAt(float x, float z)
        {
            float offsetX = seed * 0.0137f;
            float offsetZ = seed * 0.0271f;
            float worldSize = mapSize * cellSize;
            float broad = Mathf.PerlinNoise((x + offsetX) * noiseScale * 0.34f, (z + offsetZ) * noiseScale * 0.34f);
            float regional = Mathf.PerlinNoise((x + offsetX + 173f) * noiseScale * 0.82f, (z + offsetZ - 91f) * noiseScale * 0.82f);
            float detail = Mathf.PerlinNoise((x + offsetX - 307f) * noiseScale * 2.1f, (z + offsetZ + 419f) * noiseScale * 2.1f);

            float warpX = (Mathf.PerlinNoise(x * 0.012f + 17f, z * 0.012f) - 0.5f) * cellSize * 2.2f;
            float warpZ = (Mathf.PerlinNoise(x * 0.012f, z * 0.012f + 31f) - 0.5f) * cellSize * 2.2f;
            float spineDistance = ContinentalSpine(x + warpX, z + warpZ);
            float mountainWidth = worldSize * 0.055f;
            float orogeny = Mathf.Exp(-(spineDistance * spineDistance) / (mountainWidth * mountainWidth));
            float ridgeNoise = Mathf.PerlinNoise((x + offsetX - 63f) * noiseScale * 0.72f, (z + offsetZ + 211f) * noiseScale * 0.72f);
            float ridgeSharpness = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ridgeNoise * 2f - 1f)), 1.65f);
            float mountainRelief = orogeny * (0.58f + ridgeSharpness * 0.72f) * heightScale * 2.15f;

            float foothillMask = Mathf.Exp(-Mathf.Pow(spineDistance / (mountainWidth * 2.7f), 2f));
            float foothills = foothillMask * Mathf.SmoothStep(0.28f, 0.72f, regional) * heightScale * 0.72f;
            float plateau = (broad - 0.40f) * heightScale * 1.15f;
            float rollingHills = (regional - 0.5f) * heightScale * 0.48f;
            float erodedRelief = (detail - 0.5f) * heightScale * 0.16f;
            float interiorUplift = Mathf.SmoothStep(0.02f, 0.65f, CoastDistance(x, z)) * heightScale * 0.22f;
            float landform = Mathf.Max(0.12f, 0.82f + plateau + rollingHills + foothills + mountainRelief + erodedRelief + interiorUplift);

            // A broad shelf and low coastal plain rise gradually toward the continental interior.
            float coastDistance = CoastDistance(x, z);
            float coastMask = Mathf.SmoothStep(-0.025f, 0.12f, coastDistance);
            float shelf = Mathf.SmoothStep(0.0f, 0.24f, coastDistance);
            float coastalElevation = Mathf.Lerp(0.10f, landform, shelf);
            return Mathf.Lerp(0.035f, coastalElevation, coastMask);
        }

        public float GetSurfaceHeightAt(float x, float z)
        {
            return HeightAt(x, z);
        }

        public bool IsLandAt(float x, float z)
        {
            return CoastDistance(x, z) > 0.015f && HeightAt(x, z) > 0.12f;
        }

        /// <summary>
        /// Converts the generated height/moisture fields into the CORE SPEC combat terrain classes.
        /// Thresholds are prototype classification values, not new simulation balance rules.
        /// </summary>
        public string GetCombatTerrainAt(Vector3 worldPosition)
        {
            float elevation = HeightAt(worldPosition.x, worldPosition.z);
            if (elevation >= 8.5f) return "snow";
            if (elevation >= 3.6f) return "highland";
            if (MoistureAt(worldPosition.x, worldPosition.z) >= 0.57f) return "forest";
            return "plains";
        }

        public string GetCampaignTileCombatTerrain(int tileX, int tileZ)
        {
            if (territoryWorld == null || territoryWorld.GetTile(tileX, tileZ) == null)
                return "plains";
            Vector3 tileCenter = new Vector3(
                (tileX + 0.5f) * Mathf.Max(0.2f, cellSize), 0f,
                (tileZ + 0.5f) * Mathf.Max(0.2f, cellSize));
            return GetCombatTerrainAt(tileCenter);
        }

        // Simplified prevailing-wind rainfall: moist air enters from the west,
        // rises on the windward mountain slope, then dries behind the ridge.
        private float MoistureAt(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            float baseRain = 0.42f + Mathf.PerlinNoise((x + seed * 0.17f) * 0.010f, (z - seed * 0.11f) * 0.010f) * 0.20f;
            float ridgeSigned = (x / Mathf.Max(1f, worldSize) - 0.5f) * 0.72f +
                                (z / Mathf.Max(1f, worldSize) - 0.5f) * 0.28f;
            float windwardBoost = Mathf.SmoothStep(-0.22f, -0.02f, ridgeSigned) * 0.20f;
            float rainShadow = Mathf.SmoothStep(0.02f, 0.28f, ridgeSigned) * 0.27f;
            float coastalHumidity = Mathf.SmoothStep(0.02f, 0.42f, CoastDistance(x, z)) * -0.08f;
            return Mathf.Clamp01(baseRain + windwardBoost - rainShadow + coastalHumidity);
        }

        private void BuildOcean()
        {
            float center = mapSize * cellSize * 0.5f;
            float extent = mapSize * cellSize / 10f * 2.35f + 3.5f;
            CreatePrimitive(generatedRoot, PrimitiveType.Plane, "Coastal Sea",
                new Vector3(center, -0.08f, center),
                new Vector3(extent, 1f, extent),
                new Color(0.16f, 0.34f, 0.43f));
        }

        private Color GetRegionPaletteTint(float x, float z)
        {
            float worldSize = mapSize * cellSize;
            float gx = Mathf.Clamp(x / worldSize * 3f - 0.5f, 0f, 2f);
            float gz = Mathf.Clamp(z / worldSize * 3f - 0.5f, 0f, 2f);
            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            int x1 = Mathf.Min(2, x0 + 1);
            int z1 = Mathf.Min(2, z0 + 1);
            float tx = Mathf.SmoothStep(0f, 1f, gx - x0);
            float tz = Mathf.SmoothStep(0f, 1f, gz - z0);
            Color north = Color.Lerp(RegionPalette[z0 * 3 + x0], RegionPalette[z0 * 3 + x1], tx);
            Color south = Color.Lerp(RegionPalette[z1 * 3 + x0], RegionPalette[z1 * 3 + x1], tx);
            return Color.Lerp(north, south, tz);
        }

        private void BuildTerrain()
        {
            const int subdivisionsPerCell = 5;
            int resolution = mapSize * subdivisionsPerCell;
            int side = resolution + 1;
            var vertices = new Vector3[side * side];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[resolution * resolution * 6];

            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                int i = z * side + x;
                float worldX = x * cellSize / subdivisionsPerCell;
                float worldZ = z * cellSize / subdivisionsPerCell;
                float h = HeightAt(worldX, worldZ);
                vertices[i] = new Vector3(worldX, h, worldZ);
                uv[i] = new Vector2((float)x / resolution, (float)z / resolution);

                float sampleDistance = cellSize / subdivisionsPerCell;
                float slope = 0f;
                if (x > 0 && z > 0)
                {
                    slope = (Mathf.Abs(h - HeightAt(worldX - sampleDistance, worldZ)) +
                             Mathf.Abs(h - HeightAt(worldX, worldZ - sampleDistance))) / Mathf.Max(0.01f, sampleDistance);
                }
                float elevation = h / Mathf.Max(0.01f, heightScale);
                float moisture = MoistureAt(worldX, worldZ);
                Color dryGrass = new Color(0.55f, 0.50f, 0.29f);
                Color lushGrass = new Color(0.24f, 0.39f, 0.25f);
                Color grassTone = Color.Lerp(dryGrass, lushGrass, Mathf.SmoothStep(0.28f, 0.76f, moisture));
                float normalizedX = worldX / Mathf.Max(1f, mapSize * cellSize);
                float normalizedZ = worldZ / Mathf.Max(1f, mapSize * cellSize);
                float southeasternAridity = Mathf.SmoothStep(0.48f, 0.92f, normalizedX) *
                                            Mathf.SmoothStep(0.48f, 0.94f, normalizedZ);
                grassTone = Color.Lerp(grassTone, dryGrass, southeasternAridity * 0.78f);
                Color baseColor = elevation < 0.34f ? Color.Lerp(lowland, grassTone, 0.35f) :
                                  elevation < 0.92f ? Color.Lerp(meadow, grassTone, 0.58f) :
                                  elevation < 1.42f ? highland : rock;
                float coastBlend = Mathf.SmoothStep(0.015f, 0.105f, CoastDistance(worldX, worldZ));
                Color beach = new Color(0.66f, 0.58f, 0.39f);
                baseColor = Color.Lerp(beach, baseColor, coastBlend);

                // Softly blend neighboring region palettes; no hard painted borders.
                Color regionTint = GetRegionPaletteTint(worldX, worldZ);
                baseColor = Color.Lerp(baseColor, regionTint, 0.22f);

                float cliffBlend = Mathf.SmoothStep(0.42f, 0.95f, slope);
                Color slopeTint = Color.Lerp(highland, rock, cliffBlend);
                baseColor = Color.Lerp(baseColor, slopeTint, Mathf.Clamp01(slope * 0.68f));

                // Snow is a visual high-altitude cap, not a new simulation rule.
                Color alpineSnow = new Color(0.78f, 0.82f, 0.84f);
                float snowBlend = Mathf.SmoothStep(2.05f, 2.55f, elevation);
                colors[i] = Color.Lerp(baseColor, alpineSnow, snowBlend);
            }

            int t = 0;
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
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
            if (shader == null)
            {
                Debug.LogError("ELDORIA TERRAIN SHADER ERROR: Eldoria/Manhwa Vertex Terrain is unavailable. Check shader compilation and render-pipeline package setup.");
                return null;
            }
            var material = new Material(shader) { name = "Manhwa Terrain - Vertex Color" };
            material.enableInstancing = true;
            material.SetFloat("_Smoothness", 0.18f);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            return material;
        }

        private void BuildMountainLandmarks()
        {
            // Distinct rocky summits reinforce the continental spine at far zoom.
            float worldSize = mapSize * cellSize;
            Vector2 start = new Vector2(worldSize * 0.22f, worldSize * 0.78f);
            Vector2 end = new Vector2(worldSize * 0.78f, worldSize * 0.24f);
            Vector2 axis = end - start;
            Vector2 perpendicular = new Vector2(-axis.y, axis.x).normalized;
            for (int i = 0; i < 9; i++)
            {
                float t = 0.10f + i * 0.10f;
                Vector2 point = Vector2.Lerp(start, end, t) + perpendicular * ((i % 2 == 0 ? 1f : -1f) * cellSize * (0.8f + (i % 3) * 0.45f));
                float x = point.x;
                float z = point.y;
                if (CoastDistance(x, z) < 0.12f) continue;
                float baseHeight = HeightAt(x, z);
                float radius = cellSize * (1.35f + (i % 3) * 0.32f);
                float peakHeight = cellSize * (2.0f + (i % 4) * 0.72f);
                CreateJaggedPeak("Continental Crown " + (i + 1), new Vector3(x, baseHeight - 0.15f, z),
                    radius, peakHeight, new Color(0.34f, 0.35f, 0.35f), new Color(0.77f, 0.81f, 0.83f), seed + i * 97);
            }
        }

        private void CreateJaggedPeak(string peakName, Vector3 position, float radius, float height, Color stone, Color snow, int variationSeed)
        {
            const int sides = 9;
            var vertices = new Vector3[sides * 2 + 1];
            var triangles = new int[sides * 6];
            var random = new System.Random(variationSeed);
            float[] irregular = new float[sides];
            for (int i = 0; i < sides; i++)
                irregular[i] = 0.78f + (float)random.NextDouble() * 0.42f;

            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float r = radius * irregular[i];
                vertices[i] = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                vertices[sides + i] = new Vector3(Mathf.Cos(angle) * r * 0.43f,
                    height * (0.57f + (float)random.NextDouble() * 0.12f),
                    Mathf.Sin(angle) * r * 0.43f);
                int next = (i + 1) % sides;
                int tri = i * 6;
                // Reverse winding so the rock faces point outward under back-face culling.
                triangles[tri] = i;
                triangles[tri + 1] = sides + i;
                triangles[tri + 2] = next;
                triangles[tri + 3] = next;
                triangles[tri + 4] = sides + i;
                triangles[tri + 5] = sides + next;
            }
            vertices[sides * 2] = new Vector3(radius * 0.08f, height, -radius * 0.06f);
            var upperTriangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                upperTriangles.Add(sides + i);
                upperTriangles.Add(sides * 2);
                upperTriangles.Add(sides + next);
            }
            var mesh = new Mesh { name = peakName + " Mesh" };
            mesh.vertices = vertices;
            var allTriangles = new int[triangles.Length + upperTriangles.Count];
            triangles.CopyTo(allTriangles, 0);
            upperTriangles.CopyTo(allTriangles, triangles.Length);
            mesh.triangles = allTriangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var peak = new GameObject(peakName);
            peak.transform.SetParent(generatedRoot, false);
            peak.transform.position = position;
            peak.AddComponent<MeshFilter>().sharedMesh = mesh;
            peak.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(stone);

            // Small snow crown on the tallest ridges; omitted on lower foothill spires.
            if (height > cellSize * 3.2f)
            {
                var capVertices = new Vector3[sides + 1];
                var capTriangles = new int[sides * 3];
                capVertices[0] = new Vector3(radius * 0.035f, height * 0.91f, -radius * 0.025f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    float r = radius * 0.19f * irregular[i];
                    capVertices[i + 1] = new Vector3(Mathf.Cos(angle) * r, height * 0.70f, Mathf.Sin(angle) * r);
                    int next = (i + 1) % sides + 1;
                    capTriangles[i * 3] = 0;
                    capTriangles[i * 3 + 1] = next;
                    capTriangles[i * 3 + 2] = i + 1;
                }
                var capMesh = new Mesh { name = peakName + " Snow Cap Mesh" };
                capMesh.vertices = capVertices;
                capMesh.triangles = capTriangles;
                capMesh.RecalculateNormals();
                capMesh.RecalculateBounds();
                var cap = new GameObject("Snow Crown");
                cap.transform.SetParent(peak.transform, false);
                cap.AddComponent<MeshFilter>().sharedMesh = capMesh;
                cap.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(snow);
            }
        }

        private void BuildRockOutcrops()
        {
            // Boulder groups make highland slopes read as rocky terrain, not smooth green hills.
            var random = new System.Random(seed + 4409);
            var parent = new GameObject("Highland Rock Outcrops").transform;
            parent.SetParent(generatedRoot, false);
            float worldSize = mapSize * cellSize;
            Vector2 start = new Vector2(worldSize * 0.22f, worldSize * 0.78f);
            Vector2 end = new Vector2(worldSize * 0.78f, worldSize * 0.24f);
            Vector2 axis = end - start;
            Vector2 side = new Vector2(-axis.y, axis.x).normalized;
            for (int i = 0; i < 84; i++)
            {
                float t = (float)random.NextDouble() * 0.88f + 0.06f;
                Vector2 spine = Vector2.Lerp(start, end, t);
                Vector2 p = spine + side * (((float)random.NextDouble() - 0.5f) * cellSize * 10f);
                float x = Mathf.Clamp(p.x, cellSize * 2f, worldSize - cellSize * 2f);
                float z = Mathf.Clamp(p.y, cellSize * 2f, worldSize - cellSize * 2f);
                float ground = HeightAt(x, z);
                if (ground < heightScale * 0.85f || CoastDistance(x, z) < 0.08f) continue;
                float sx = cellSize * (0.18f + (float)random.NextDouble() * 0.34f);
                float sy = sx * (0.55f + (float)random.NextDouble() * 0.75f);
                var boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = "Weathered Highland Boulder";
                boulder.transform.SetParent(parent, false);
                boulder.transform.position = new Vector3(x, ground + sy * 0.34f, z);
                boulder.transform.rotation = Quaternion.Euler(
                    (float)random.NextDouble() * 24f,
                    (float)random.NextDouble() * 360f,
                    (float)random.NextDouble() * 24f);
                boulder.transform.localScale = new Vector3(sx * 1.25f, sy, sx);
                var renderer = boulder.GetComponent<Renderer>();
                float shade = 0.34f + (float)random.NextDouble() * 0.18f;
                renderer.sharedMaterial = CreateSimpleMaterial(new Color(shade, shade * 1.02f, shade * 1.04f));
                var collider = boulder.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
            }
        }

        // Keep drainage sampling proportional to campaign-world resolution.
        // The default 60x60 world remains exactly 72x72 for visual continuity;
        // larger maps gain proportionally finer watershed and tributary detail.
        private int DrainageGrid { get { return Mathf.Clamp(Mathf.CeilToInt(mapSize * 1.2f), 72, 240); } }
        private static readonly int[,] DrainageDirections =
        {
            { -1,-1 }, { 0,-1 }, { 1,-1 }, { -1,0 },
            { 1,0 }, { -1,1 }, { 0,1 }, { 1,1 }
        };
        private float[] drainageHeight;
        private float[] filledHeight;
        private int[] drainageParent;
        private float[] flowAccumulation;
        private bool[] drainageLand;
        private float drainageStep;
        private readonly List<int> drainageOrder = new List<int>();

        private struct DrainageNode : System.IComparable<DrainageNode>
        {
            public float height;
            public int index;
            public int CompareTo(DrainageNode other)
            {
                int byHeight = height.CompareTo(other.height);
                return byHeight != 0 ? byHeight : index.CompareTo(other.index);
            }
        }

        private void BuildRiver()
        {
            BuildDrainageField();
            int source = -1;
            float greatestFlow = 0f;
            for (int i = 0; i < flowAccumulation.Length; i++)
            {
                if (!drainageLand[i]) continue;
                int x = i % DrainageGrid, z = i / DrainageGrid;
                if (CoastDistance(x * drainageStep, z * drainageStep) < 0.12f) continue;
                if (flowAccumulation[i] > greatestFlow)
                {
                    greatestFlow = flowAccumulation[i];
                    source = i;
                }
            }
            if (source < 0) return;

            var path = TraceDrainagePath(source, null);
            if (path.Count < 3) return;
            mainRiverPath.AddRange(path);
            CreateRiverRibbon("Terrain-following Main River", path, cellSize * 0.42f);
        }

        private void BuildDrainageField()
        {
            int count = DrainageGrid * DrainageGrid;
            float worldSize = mapSize * cellSize;
            drainageStep = worldSize / (DrainageGrid - 1);
            drainageHeight = new float[count];
            filledHeight = new float[count];
            drainageParent = new int[count];
            flowAccumulation = new float[count];
            drainageLand = new bool[count];
            var visited = new bool[count];
            drainageOrder.Clear();
            var open = new SortedSet<DrainageNode>();

            for (int i = 0; i < count; i++)
            {
                int x = i % DrainageGrid, z = i / DrainageGrid;
                float px = x * drainageStep, pz = z * drainageStep;
                drainageHeight[i] = HeightAt(px, pz);
                filledHeight[i] = drainageHeight[i];
                drainageLand[i] = CoastDistance(px, pz) > 0.015f && drainageHeight[i] > 0.12f;
                drainageParent[i] = -1;
                flowAccumulation[i] = drainageLand[i] ? 1f : 0f;
            }

            // Priority-Flood: every coastal land cell adjacent to sea is an outlet.
            // Depressions are filled to their lowest spill elevation and every cell
            // receives a deterministic D8 receiver pointing toward an outlet.
            for (int z = 0; z < DrainageGrid; z++)
            for (int x = 0; x < DrainageGrid; x++)
            {
                int i = z * DrainageGrid + x;
                if (!drainageLand[i]) continue;
                bool outlet = x == 0 || z == 0 || x == DrainageGrid - 1 || z == DrainageGrid - 1;
                for (int d = 0; d < 8 && !outlet; d++)
                {
                    int nx = x + DrainageDirections[d, 0];
                    int nz = z + DrainageDirections[d, 1];
                    if (!drainageLand[nz * DrainageGrid + nx]) outlet = true;
                }
                if (!outlet) continue;
                visited[i] = true;
                open.Add(new DrainageNode { height = filledHeight[i], index = i });
            }

            while (open.Count > 0)
            {
                DrainageNode node = open.Min;
                open.Remove(node);
                int current = node.index;
                drainageOrder.Add(current);
                int x = current % DrainageGrid, z = current / DrainageGrid;
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + DrainageDirections[d, 0];
                    int nz = z + DrainageDirections[d, 1];
                    if (nx < 0 || nz < 0 || nx >= DrainageGrid || nz >= DrainageGrid) continue;
                    int next = nz * DrainageGrid + nx;
                    if (!drainageLand[next] || visited[next]) continue;
                    visited[next] = true;
                    drainageParent[next] = current;
                    filledHeight[next] = Mathf.Max(drainageHeight[next], filledHeight[current] + 0.001f);
                    open.Add(new DrainageNode { height = filledHeight[next], index = next });
                }
            }

            // Any disconnected land pocket is safely excluded rather than assigned a false outlet.
            for (int i = 0; i < count; i++)
                if (!visited[i]) drainageLand[i] = false;

            // Accumulate upstream contributing cells from high spill elevations toward outlets.
            for (int i = drainageOrder.Count - 1; i >= 0; i--)
            {
                int cell = drainageOrder[i];
                int receiver = drainageParent[cell];
                if (receiver >= 0) flowAccumulation[receiver] += flowAccumulation[cell];
            }
        }

        private List<Vector2> TraceDrainagePath(int source, HashSet<int> stopAt)
        {
            var path = new List<Vector2>();
            var visited = new HashSet<int>();
            int current = source;
            while (current >= 0 && visited.Add(current) && path.Count < DrainageGrid * DrainageGrid)
            {
                int x = current % DrainageGrid, z = current / DrainageGrid;
                path.Add(new Vector2(x * drainageStep, z * drainageStep));
                if (stopAt != null && stopAt.Contains(current)) break;
                current = drainageParent[current];
            }
            return path;
        }

        private void CreateRiverRibbon(string riverName, List<Vector2> path, float halfWidth)
        {
            var vertices = new Vector3[path.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(path.Count - 1) * 6];
            float total = 0f;
            for (int i = 1; i < path.Count; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float travelled = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                if (i > 0) travelled += Vector2.Distance(path[i - 1], path[i]);
                float width = halfWidth * Mathf.Lerp(0.68f, 1.0f, Mathf.Clamp01((float)i / (path.Count - 1)));
                float y = HeightAt(path[i].x, path[i].y) + 0.12f;
                vertices[i * 2] = new Vector3(path[i].x + side.x * width, y, path[i].y + side.y * width);
                vertices[i * 2 + 1] = new Vector3(path[i].x - side.x * width, y, path[i].y - side.y * width);
                uv[i * 2] = new Vector2(0f, total > 0f ? travelled / total * 8f : 0f);
                uv[i * 2 + 1] = new Vector2(1f, uv[i * 2].y);
                if (i < path.Count - 1)
                {
                    int t = i * 6, v = i * 2;
                    triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = riverName + " Mesh" };
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.uv = uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var river = new GameObject(riverName);
            river.transform.SetParent(generatedRoot, false);
            river.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = river.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(riverColor);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildLakes()
        {
            if (drainageHeight == null || filledHeight == null) return;
            int count = drainageHeight.Length;
            var visited = new bool[count];
            var component = new List<int>();
            int created = 0;
            for (int seedCell = 0; seedCell < count && created < 3; seedCell++)
            {
                if (visited[seedCell] || !drainageLand[seedCell] ||
                    filledHeight[seedCell] - drainageHeight[seedCell] < 0.30f) continue;
                component.Clear();
                var queue = new Queue<int>();
                queue.Enqueue(seedCell);
                visited[seedCell] = true;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    component.Add(current);
                    int x = current % DrainageGrid, z = current / DrainageGrid;
                    for (int d = 0; d < 8; d++)
                    {
                        int nx = x + DrainageDirections[d, 0];
                        int nz = z + DrainageDirections[d, 1];
                        if (nx < 0 || nz < 0 || nx >= DrainageGrid || nz >= DrainageGrid) continue;
                        int next = nz * DrainageGrid + nx;
                        if (visited[next] || !drainageLand[next] ||
                            filledHeight[next] - drainageHeight[next] < 0.30f) continue;
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }
                if (component.Count < 5 || component.Count > 180) continue;
                var spillHeights = new List<float>(component.Count);
                for (int i = 0; i < component.Count; i++) spillHeights.Add(filledHeight[component[i]]);
                spillHeights.Sort();
                float waterLevel = spillHeights[spillHeights.Count / 2];
                var lakeCells = new HashSet<int>();
                for (int i = 0; i < component.Count; i++)
                {
                    int cell = component[i];
                    if (drainageHeight[cell] < waterLevel - 0.12f) lakeCells.Add(cell);
                }
                if (lakeCells.Count < 5) continue;
                CreateBasinLake("Natural Basin Lake " + (created + 1), lakeCells, waterLevel);
                created++;
            }
        }

        private void CreateBasinLake(string lakeName, HashSet<int> waterCells, float waterLevel)
        {
            var lookup = new Dictionary<int, int>();
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>(waterCells.Count * 6);
            foreach (int cell in waterCells)
            {
                int x = cell % DrainageGrid, z = cell / DrainageGrid;
                int a = GetLakeVertex(x, z, waterLevel, lookup, vertices, uv);
                int b = GetLakeVertex(x + 1, z, waterLevel, lookup, vertices, uv);
                int d = GetLakeVertex(x, z + 1, waterLevel, lookup, vertices, uv);
                int e = GetLakeVertex(x + 1, z + 1, waterLevel, lookup, vertices, uv);
                triangles.Add(a); triangles.Add(d); triangles.Add(b);
                triangles.Add(b); triangles.Add(d); triangles.Add(e);
            }
            var mesh = new Mesh { name = lakeName + " Surface" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var lake = new GameObject(lakeName);
            lake.transform.SetParent(generatedRoot, false);
            lake.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = lake.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.13f, 0.35f, 0.45f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private int GetLakeVertex(int x, int z, float waterLevel, Dictionary<int, int> lookup,
            List<Vector3> vertices, List<Vector2> uv)
        {
            int key = z * (DrainageGrid + 1) + x;
            if (lookup.TryGetValue(key, out int existing)) return existing;
            float px = x * drainageStep;
            float pz = z * drainageStep;
            float warp = drainageStep * 0.10f;
            px += (Mathf.PerlinNoise(x * 0.31f + seed * 0.001f, z * 0.27f) - 0.5f) * warp;
            pz += (Mathf.PerlinNoise(x * 0.27f, z * 0.31f + seed * 0.001f) - 0.5f) * warp;
            int index = vertices.Count;
            vertices.Add(new Vector3(px, waterLevel + 0.035f, pz));
            uv.Add(new Vector2(px / Mathf.Max(1f, cellSize * 2f), pz / Mathf.Max(1f, cellSize * 2f)));
            lookup.Add(key, index);
            return index;
        }

        private void CreateLake(string lakeName, float centerX, float centerZ, float radiusX, float radiusZ)
        {
            const int segments = 48;
            var vertices = new Vector3[segments + 1];
            var triangles = new int[segments * 3];
            vertices[0] = new Vector3(centerX, HeightAt(centerX, centerZ) + 0.12f, centerZ);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float wobble = 1f + 0.08f * Mathf.Sin(angle * 3f + seed * 0.01f) + 0.04f * Mathf.Sin(angle * 7f);
                float x = centerX + Mathf.Cos(angle) * radiusX * wobble;
                float z = centerZ + Mathf.Sin(angle) * radiusZ * wobble;
                vertices[i + 1] = new Vector3(x, HeightAt(x, z) + 0.13f, z);
                int next = (i + 1) % segments + 1;
                int t = i * 3;
                // Reverse the fan winding so the lake surface normal faces upward.
                triangles[t] = 0;
                triangles[t + 1] = next;
                triangles[t + 2] = i + 1;
            }

            var mesh = new Mesh { name = lakeName + " Surface" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var lake = new GameObject(lakeName);
            lake.transform.SetParent(generatedRoot, false);
            lake.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = lake.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.16f, 0.39f, 0.49f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }


        private float MainRiverXAt(float z)
        {
            float worldSize = mapSize * cellSize;
            float t = Mathf.InverseLerp(cellSize * 1.4f, worldSize - cellSize * 1.4f, z);
            return worldSize * 0.49f +
                   Mathf.Sin(t * Mathf.PI * 2.1f) * cellSize * 2.5f +
                   Mathf.Sin(t * Mathf.PI * 5.3f + 0.7f) * cellSize * 0.85f;
        }

        private void BuildTributaries()
        {
            if (drainageParent == null || mainRiverPath.Count < 3) return;
            var mainCells = new HashSet<int>();
            for (int i = 0; i < mainRiverPath.Count; i++)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(mainRiverPath[i].x / drainageStep), 0, DrainageGrid - 1);
                int z = Mathf.Clamp(Mathf.RoundToInt(mainRiverPath[i].y / drainageStep), 0, DrainageGrid - 1);
                mainCells.Add(z * DrainageGrid + x);
            }

            var candidates = new List<int>();
            for (int i = 0; i < flowAccumulation.Length; i++)
            {
                if (!drainageLand[i] || mainCells.Contains(i) || flowAccumulation[i] < 7f) continue;
                int x = i % DrainageGrid, z = i / DrainageGrid;
                if (CoastDistance(x * drainageStep, z * drainageStep) < 0.10f) continue;
                candidates.Add(i);
            }
            candidates.Sort((a, b) => flowAccumulation[b].CompareTo(flowAccumulation[a]));

            var used = new HashSet<int>();
            int created = 0;
            for (int i = 0; i < candidates.Count && created < 5; i++)
            {
                int source = candidates[i];
                if (used.Contains(source)) continue;
                var branch = new List<Vector2>();
                var branchCells = new List<int>();
                var branchVisited = new HashSet<int>();
                int current = source;
                bool joinsMain = false;
                while (current >= 0 && branch.Count < DrainageGrid * DrainageGrid)
                {
                    if (mainCells.Contains(current)) { joinsMain = true; break; }
                    if (used.Contains(current) || !branchVisited.Add(current)) break;
                    branchCells.Add(current);
                    int x = current % DrainageGrid, z = current / DrainageGrid;
                    branch.Add(new Vector2(x * drainageStep, z * drainageStep));
                    current = drainageParent[current];
                }
                if (!joinsMain || branch.Count < 4) continue;
                for (int p = 0; p < branchCells.Count; p++) used.Add(branchCells[p]);
                branch.Reverse();
                float width = cellSize * Mathf.Lerp(0.14f, 0.27f, Mathf.Clamp01(flowAccumulation[source] / 45f));
                CreateRiverRibbon("Terrain-fed Tributary " + (created + 1), branch, width);
                created++;
            }
        }

        private void CreateTributary(string waterName, Vector2 start, Vector2 end, float halfWidth)
        {
            const int segments = 56;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            Vector2 delta = end - start;
            Vector2 controlA = start + new Vector2(delta.x * 0.35f, delta.y * 0.18f);
            Vector2 controlB = start + new Vector2(delta.x * 0.72f, delta.y * 0.82f);

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float u = 1f - t;
                Vector2 p = u * u * u * start + 3f * u * u * t * controlA +
                            3f * u * t * t * controlB + t * t * t * end;
                float nextT = Mathf.Min(1f, t + 1f / segments);
                float nu = 1f - nextT;
                Vector2 next = nu * nu * nu * start + 3f * nu * nu * nextT * controlA +
                               3f * nu * nextT * nextT * controlB + nextT * nextT * nextT * end;
                Vector2 tangent = (next - p).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = Mathf.Lerp(halfWidth * 0.72f, halfWidth, Mathf.Sin(t * Mathf.PI));
                float y = HeightAt(p.x, p.y) + 0.115f;
                int v = i * 2;
                vertices[v] = new Vector3(p.x + side.x * width, y, p.y + side.y * width);
                vertices[v + 1] = new Vector3(p.x - side.x * width, y, p.y - side.y * width);
                uv[v] = new Vector2(0f, t * 5f);
                uv[v + 1] = new Vector2(1f, t * 5f);
                if (i < segments)
                {
                    int k = i * 6;
                    triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                    triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                }
            }

            var mesh = new Mesh { name = waterName + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var water = new GameObject(waterName);
            water.transform.SetParent(generatedRoot, false);
            water.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(riverColor);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void SelectCampaignTile(Vector3 worldPosition)
        {
            if (territoryWorld == null) return;
            int x = Mathf.Clamp(Mathf.FloorToInt(worldPosition.x / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(worldPosition.z / Mathf.Max(0.2f, cellSize)),
                0, territoryWorld.height - 1);
            PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
            if (tile == null || !tile.isLand) return;
            selectedTerritoryX = x;
            selectedTerritoryZ = z;
            SetSelectedFacilityForPresentation(selectedFacilityForPresentation);
            string owner = string.IsNullOrEmpty(tile.ownerFactionId) ? "Unclaimed" : tile.ownerFactionId;
            PrototypeFaction faction = factionHierarchy == null || string.IsNullOrEmpty(tile.ownerFactionId)
                ? null : factionHierarchy.Find(tile.ownerFactionId);
            string rank = faction == null ? string.Empty : " · " + faction.rank;
            string settlement = string.IsNullOrEmpty(tile.settlementId) ? "미개발 영토" : tile.settlementId;
            string terrain = tile.terrainClass == 3 ? "설원 / 고산" :
                tile.terrainClass == 2 ? "고지대" : tile.terrainClass == 1 ? "숲" : "평야";
            string specialization = tile.settlementSpecialization == 0 ? "농업" :
                tile.settlementSpecialization == 1 ? "임업" :
                tile.settlementSpecialization == 2 ? "광업" :
                tile.settlementSpecialization == 3 ? "교역" :
                tile.settlementSpecialization == 4 ? "목축업" : "미지정";
            string settlementDetails = string.IsNullOrEmpty(tile.settlementId) ? string.Empty :
                "  ·  정착지 등급 " + tile.settlementTier + "  ·  인구 " + tile.settlementPopulation +
                "  ·  특화 " + specialization + "  ·  개발도 " + tile.settlementDevelopmentLevel +
                "  ·  번영도 " + tile.settlementProsperity;
            string relic = !string.IsNullOrEmpty(tile.imperialHeirloomId) ? "  ·  제국 유물" :
                !string.IsNullOrEmpty(tile.familyHeirloomId) ? "  ·  가문 유물" : string.Empty;
            selectedTerritorySummary = "영토 " + (x + 1) + "," + (z + 1) +
                "  ·  " + terrain + "  ·  " + owner + rank + "\n" +
                settlement + settlementDetails + relic + "  ·  주둔군 창병 " + tile.garrisonSpearmen +
                " 궁병 " + tile.garrisonArchers + "  ·  성벽 " + tile.wallLevel +
                "  ·  방어 시설 " + tile.buildingLevel + "  ·  충성도 " + tile.loyalty + "  ·  점령 턴 " + tile.claimedTurn;
            UpdateSelectedTerritoryOutline();
        }

        public string GetSelectedTerritorySummary()
        {
            return selectedTerritorySummary;
        }

        // Called by the campaign settlement panel. Facility: 0 farm, 1 lumberyard,
        // 2 quarry, 3 mine, 4 market, 5 pasture.
        // Compatibility entry point retained for existing HUD callers.
        // Facility upgrades now enqueue work instead of mutating levels instantly.
        public bool TryUpgradeSelectedSettlementFacility(int facility)
        {
            string reason;
            return TryQueuePlayerFacilityAtSelectedSettlement(facility, out reason);
        }

        public string GetPlayerSettlementDefenseOverviewSummary(int maxEntries = 5)
        {
            if (!IsCampaignRunning() || territoryWorld == null || territoryWorld.tiles == null)
                return "왕국 방어 현황 · 캠페인 영토 정보를 불러올 수 없습니다.";

            var settlements = new System.Collections.Generic.List<PrototypeTerritoryTile>();
            int exposedCount = 0;
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || tile.ownerFactionId != "PLAYER" ||
                    string.IsNullOrEmpty(tile.settlementId)) continue;
                settlements.Add(tile);
                if (IsPlayerSettlementExposedToWar(tile)) exposedCount++;
            }

            if (settlements.Count == 0)
                return "왕국 방어 현황 · 관리할 정착지가 없습니다.";

            settlements.Sort((a, b) =>
            {
                bool aExposed = IsPlayerSettlementExposedToWar(a);
                bool bExposed = IsPlayerSettlementExposedToWar(b);
                if (aExposed != bExposed) return aExposed ? -1 : 1;
                int aStrength = Mathf.Max(0, a.garrisonSpearmen) +
                    Mathf.Max(0, a.garrisonArchers) + Mathf.Max(0, a.wallLevel) * 3 +
                    Mathf.Max(0, a.buildingLevel) * 4;
                int bStrength = Mathf.Max(0, b.garrisonSpearmen) +
                    Mathf.Max(0, b.garrisonArchers) + Mathf.Max(0, b.wallLevel) * 3 +
                    Mathf.Max(0, b.buildingLevel) * 4;
                int byStrength = aStrength.CompareTo(bStrength);
                return byStrength != 0 ? byStrength :
                    string.CompareOrdinal(a.settlementId, b.settlementId);
            });

            int limit = Mathf.Clamp(maxEntries, 1, 12);
            string summary = "왕국 방어 현황 · 정착지 " + settlements.Count +
                "곳 · 교전 중인 적과 맞닿은 정착지 " + exposedCount + "곳";
            for (int i = 0; i < settlements.Count && i < limit; i++)
            {
                PrototypeTerritoryTile tile = settlements[i];
                int garrison = Mathf.Max(0, tile.garrisonSpearmen) +
                    Mathf.Max(0, tile.garrisonArchers);
                int capacity = territoryWorld.GetSettlementGarrisonCapacity(tile);
                bool exposed = IsPlayerSettlementExposedToWar(tile);
                summary += "\n" + FormatSettlementDefenseOverviewEntry(
                    i + 1, tile, capacity, exposed);
            }
            if (settlements.Count > limit)
                summary += "\n그 외 " + (settlements.Count - limit) + "곳은 지도에서 선택해 확인하세요.";
            return summary;
        }

        public static string FormatSettlementDefenseOverviewEntry(int index,
            PrototypeTerritoryTile tile, int capacity, bool exposed)
        {
            if (tile == null || string.IsNullOrEmpty(tile.settlementId)) return string.Empty;
            int garrison = Mathf.Max(0, tile.garrisonSpearmen) +
                Mathf.Max(0, tile.garrisonArchers);
            string statusLabel = exposed ? "전선" :
                garrison == 0 && tile.wallLevel == 0 && tile.buildingLevel == 0
                    ? "방어 취약" : "내륙";
            return Mathf.Max(1, index) + ". " + tile.settlementId + " [" +
                (tile.x + 1) + "," + (tile.z + 1) + "] · " + statusLabel +
                " · 주둔 " + garrison + "/" + Mathf.Max(0, capacity) +
                " · 성벽 " + Mathf.Max(0, tile.wallLevel) +
                " · 방어 시설 " + Mathf.Max(0, tile.buildingLevel);
        }

        private bool IsPlayerSettlementExposedToWar(PrototypeTerritoryTile tile)
        {
            if (tile == null || territoryWorld == null) return false;
            PrototypeTerritoryTile neighbor = territoryWorld.GetTile(tile.x - 1, tile.z);
            if (IsHostileWartimeNeighbor(neighbor)) return true;
            neighbor = territoryWorld.GetTile(tile.x + 1, tile.z);
            if (IsHostileWartimeNeighbor(neighbor)) return true;
            neighbor = territoryWorld.GetTile(tile.x, tile.z - 1);
            if (IsHostileWartimeNeighbor(neighbor)) return true;
            neighbor = territoryWorld.GetTile(tile.x, tile.z + 1);
            return IsHostileWartimeNeighbor(neighbor);
        }

        private bool IsHostileWartimeNeighbor(PrototypeTerritoryTile neighbor)
        {
            return neighbor != null && neighbor.isLand &&
                !string.IsNullOrEmpty(neighbor.ownerFactionId) &&
                neighbor.ownerFactionId != "PLAYER" &&
                IsPlayerAtWarWith(neighbor.ownerFactionId);
        }

        public int GetSelectedWallLevel()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return -1;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId)
                ? -1 : tile.wallLevel;
        }

        public int GetSelectedDefensiveBuildingLevel()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return -1;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId)
                ? -1 : tile.buildingLevel;
        }

        public bool CanUpgradeSelectedDefense(bool wall)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return false;
            int level = wall ? tile.wallLevel : tile.buildingLevel;
            PrototypeResourceBundle cost;
            if (!PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(wall, level, out cost))
                return false;
            return woodStock >= cost.wood && stoneStock >= cost.stone &&
                ironStock >= cost.iron && foodStock >= cost.food && goldStock >= cost.gold;
        }

        public bool TryUpgradeSelectedDefense(bool wall)
        {
            if (!IsCampaignRunning()) return false;
            PrototypeTerritoryTile tile = GetSelectedPlayerSettlement();
            if (tile == null) return false;
            int level = wall ? tile.wallLevel : tile.buildingLevel;
            PrototypeResourceBundle cost;
            if (!PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(wall, level, out cost) ||
                !CanUpgradeSelectedDefense(wall)) return false;
            string spendReason;
            if (gameSession == null || !gameSession.TrySpendPlayerResources(cost, out spendReason, wall ? "Wall fortification" : "Defensive works upgrade"))
                return false;
            if (wall) tile.wallLevel++;
            else tile.buildingLevel++;
            BuildCampaignSettlementMarkers();
            if (tile.isCapital) RefreshPlayerCapitalFacilityVisuals(tile);
            SelectCampaignTile(new Vector3((tile.x + 0.5f) * cellSize, 0f,
                (tile.z + 0.5f) * cellSize));
            RecordCampaignEvent(tile.settlementId + (wall ? " strengthened its walls to level " :
                " improved its defensive works to level ") + (level + 1) + ".");
            return true;
        }

        private PrototypeTerritoryTile GetSelectedPlayerSettlement()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return null;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile != null && tile.ownerFactionId == "PLAYER" && !string.IsNullOrEmpty(tile.settlementId)
                ? tile : null;
        }

        public int GetFactionSmithyLevel(string factionId)
        {
            return territoryWorld == null ? 0 : territoryWorld.GetFactionSmithyLevel(factionId);
        }

        public bool CanUpgradeSelectedSettlementFacility(int facility)
        {
            if (!IsCampaignRunning() || territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0) return false;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId))
                return false;
            int level = GetSelectedFacilityLevel(facility);
            if (facility < 0 || facility > 10 || level < 0) return false;
            int queuedLevel = level;
            int effectiveCastleLevel = tile.lordCastleLevel;
            if (tile.constructionQueue != null)
            {
                for (int i = 0; i < tile.constructionQueue.Count; i++)
                {
                    PrototypeSettlementConstructionOrder order = tile.constructionQueue[i];
                    if (order == null) continue;
                    if (order.facilityType == facility) queuedLevel = order.targetLevel;
                    if (order.facilityType == 10)
                        effectiveCastleLevel = Mathf.Max(effectiveCastleLevel, order.targetLevel);
                }
            }
            if (queuedLevel >= 5) return false;
            if (facility != 10 && queuedLevel > 0 &&
                effectiveCastleLevel < queuedLevel)
                return false;
            PrototypeResourceBundle cost;
            int workHours;
            if (!PrototypeCampaignFacilityRules.TryGetTerms(facility, out cost, out workHours))
                return false;
            return tile.resourceWood >= cost.wood && tile.resourceStone >= cost.stone &&
                tile.resourceIron >= cost.iron && tile.resourceFood >= cost.food &&
                goldStock >= cost.gold;
        }

        public int GetSelectedFacilityLevel(int facility)
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0 || facility < 0 || facility > 10) return -1;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || string.IsNullOrEmpty(tile.settlementId)) return -1;
            switch (facility)
            {
                case 0: return tile.farmLevel;
                case 1: return tile.lumberyardLevel;
                case 2: return tile.quarryLevel;
                case 3: return tile.mineLevel;
                case 4: return tile.marketLevel;
                case 5: return tile.pastureLevel;
                case 6: return tile.barracksLevel;
                case 7: return tile.cavalryStableLevel;
                case 8: return tile.workshopLevel;
                case 9: return tile.smithyLevel;
                case 10: return tile.lordCastleLevel;
                default: return -1;
            }
        }

        public int GetSelectedFacilityQueuedLevel(int facility)
        {
            int level = GetSelectedFacilityLevel(facility);
            if (level < 0 || facility < 0 || facility > 10) return level;
            PrototypeTerritoryTile tile = territoryWorld == null ? null :
                territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.constructionQueue == null) return level;
            for (int i = 0; i < tile.constructionQueue.Count; i++)
            {
                PrototypeSettlementConstructionOrder order = tile.constructionQueue[i];
                if (order != null && order.facilityType == facility)
                    level = order.targetLevel;
            }
            return level;
        }

        public string GetSelectedConstructionQueueSummary()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return "건설 대기열  ·  정착지를 선택하세요.";
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || tile.ownerFactionId != "PLAYER" || string.IsNullOrEmpty(tile.settlementId))
                return "건설 대기열  ·  우리 왕국 소유 정착지에서 이용할 수 있습니다.";
            int queueCount = territoryWorld.GetSettlementConstructionQueueCount(
                "PLAYER", selectedTerritoryX, selectedTerritoryZ);
            int totalHours = territoryWorld.GetSettlementConstructionWorkHoursRemaining(
                "PLAYER", selectedTerritoryX, selectedTerritoryZ);
            if (queueCount == 0 || tile.constructionQueue == null)
                return "건설 대기열  ·  진행 중인 명령이 없습니다.";

            string summary = "건설 대기열  ·  " + queueCount + "건, " +
                totalHours + "시간 남음";
            int displayed = 0;
            for (int i = 0; i < tile.constructionQueue.Count && displayed < 3; i++)
            {
                PrototypeSettlementConstructionOrder order = tile.constructionQueue[i];
                if (order == null) continue;
                string facilityName = order.facilityType == 0 ? "농장" :
                    order.facilityType == 1 ? "벌목장" :
                    order.facilityType == 2 ? "채석장" :
                    order.facilityType == 3 ? "광산" :
                    order.facilityType == 4 ? "시장" :
                    order.facilityType == 5 ? "목장" :
                    order.facilityType == 6 ? "병영" :
                    order.facilityType == 7 ? "기병대" :
                    order.facilityType == 8 ? "공방" :
                    order.facilityType == 9 ? "대장간" :
                    order.facilityType == 10 ? "영주성" : "알 수 없는 건물";
                summary += "\n" + (displayed == 0 ? "진행 중: " : "다음: ") +
                    facilityName + " 레벨 " + order.targetLevel + " — " +
                    System.Math.Max(0, order.remainingWorkHours) + "시간";
                displayed++;
            }
            if (queueCount > displayed)
                summary += "\n… 외 " + (queueCount - displayed) + "건 추가";
            return summary;
        }

        public string GetSelectedTerritoryFactionId()
        {
            if (territoryWorld == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return string.Empty;
            PrototypeTerritoryTile tile = territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            return tile == null ? string.Empty : tile.ownerFactionId ?? string.Empty;
        }

        public bool TryGetSelectedTerritoryCoordinates(out int x, out int z)
        {
            x = selectedTerritoryX;
            z = selectedTerritoryZ;
            return territoryWorld != null && x >= 0 && z >= 0 &&
                territoryWorld.GetTile(x, z) != null;
        }

        private void UpdateSelectedTerritoryOutline()
        {
            if (generatedRoot == null || selectedTerritoryX < 0 || selectedTerritoryZ < 0) return;
            if (selectedTerritoryOutline != null)
            {
                MeshFilter old = selectedTerritoryOutline.GetComponent<MeshFilter>();
                if (old != null && old.sharedMesh != null) Destroy(old.sharedMesh);
                Destroy(selectedTerritoryOutline);
            }
            float left = selectedTerritoryX * cellSize + 0.08f;
            float right = (selectedTerritoryX + 1) * cellSize - 0.08f;
            float near = selectedTerritoryZ * cellSize + 0.08f;
            float far = (selectedTerritoryZ + 1) * cellSize - 0.08f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const float width = 0.075f;
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(left, near-width), new Vector2(right, near-width),
                new Vector2(left, near+width), new Vector2(right, near+width));
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(left, far-width), new Vector2(right, far-width),
                new Vector2(left, far+width), new Vector2(right, far+width));
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(left-width, near), new Vector2(left+width, near),
                new Vector2(left-width, far), new Vector2(left+width, far));
            AddTerritoryBorderQuad(vertices, triangles,
                new Vector2(right-width, near), new Vector2(right+width, near),
                new Vector2(right-width, far), new Vector2(right+width, far));
            selectedTerritoryOutline = new GameObject("Selected Campaign Tile");
            selectedTerritoryOutline.transform.SetParent(generatedRoot, false);
            selectedTerritoryOutline.AddComponent<MeshFilter>().sharedMesh = new Mesh {
                name = "Selected Campaign Tile Mesh"
            };
            Mesh mesh = selectedTerritoryOutline.GetComponent<MeshFilter>().sharedMesh;
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            MeshRenderer renderer = selectedTerritoryOutline.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(1f, 0.82f, 0.34f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildTerritoryBorders()
        {
            if (generatedRoot == null || territoryWorld == null || territoryWorld.tiles == null) return;
            if (territoryBorderObject != null)
            {
                MeshFilter[] oldFilters = territoryBorderObject.GetComponentsInChildren<MeshFilter>();
                for (int i = 0; i < oldFilters.Length; i++)
                    if (oldFilters[i].sharedMesh != null) Destroy(oldFilters[i].sharedMesh);
                Destroy(territoryBorderObject);
                territoryBorderObject = null;
            }

            var vertices = new Dictionary<string, List<Vector3>>();
            var triangles = new Dictionary<string, List<int>>();
            var borderColors = new Dictionary<string, Color>();
            // Keep faction frontiers legible at strategic zoom without changing tile ownership.
            float halfWidth = Mathf.Clamp(cellSize * 0.055f, 0.075f, 0.16f);
            for (int z = 0; z < territoryWorld.height; z++)
            for (int x = 0; x < territoryWorld.width; x++)
            {
                PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
                if (tile == null || !tile.isLand) continue;
                PrototypeTerritoryTile east = territoryWorld.GetTile(x + 1, z);
                if (east != null && east.isLand)
                {
                    AddFactionBorderSegment(tile, east, x, z, true,
                        halfWidth, vertices, triangles, borderColors);
                }
                PrototypeTerritoryTile south = territoryWorld.GetTile(x, z + 1);
                if (south != null && south.isLand)
                {
                    AddFactionBorderSegment(tile, south, x, z, false,
                        halfWidth, vertices, triangles, borderColors);
                }
            }

            territoryBorderObject = new GameObject("Faction Territory Frontiers");
            territoryBorderObject.transform.SetParent(generatedRoot, false);
            foreach (KeyValuePair<string, List<Vector3>> pair in vertices)
                CreateTerritoryBorderLayer("Frontier " + pair.Key, pair.Value,
                    triangles[pair.Key], borderColors[pair.Key]);
            BuildCampaignTileGridLines();
            UpdateSelectedTerritoryOutline();
            BuildCampaignSettlementMarkers();
        }

        // Subtle tile seams expose the underlying square strategy grid without
        // competing with the stronger faction-frontier colors.
        private void BuildCampaignTileGridLines()
        {
            if (generatedRoot == null || territoryWorld == null || territoryWorld.tiles == null) return;

            const float lineWidth = 0.035f;
            const float terrainLift = 0.045f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float halfWidth = lineWidth * 0.5f;

            for (int z = 0; z < territoryWorld.height; z++)
            for (int x = 0; x < territoryWorld.width; x++)
            {
                PrototypeTerritoryTile tile = territoryWorld.GetTile(x, z);
                if (tile == null || !tile.isLand) continue;

                PrototypeTerritoryTile east = territoryWorld.GetTile(x + 1, z);
                if (east != null && east.isLand)
                    AddCampaignTileGridSegment(new Vector2((x + 1) * cellSize, z * cellSize),
                        new Vector2((x + 1) * cellSize, (z + 1) * cellSize),
                        halfWidth, terrainLift, vertices, triangles);

                PrototypeTerritoryTile south = territoryWorld.GetTile(x, z + 1);
                if (south != null && south.isLand)
                    AddCampaignTileGridSegment(new Vector2(x * cellSize, (z + 1) * cellSize),
                        new Vector2((x + 1) * cellSize, (z + 1) * cellSize),
                        halfWidth, terrainLift, vertices, triangles);
            }

            if (triangles.Count == 0) return;
            var mesh = new Mesh { name = "Campaign Tile Grid Seams" };
            mesh.indexFormat = vertices.Count > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var gridObject = new GameObject("Subtle Campaign Tile Grid");
            gridObject.transform.SetParent(generatedRoot, false);
            gridObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = gridObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.20f, 0.23f, 0.18f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void AddCampaignTileGridSegment(Vector2 start, Vector2 end, float halfWidth,
            float terrainLift, List<Vector3> vertices, List<int> triangles)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x) * halfWidth;
            int first = vertices.Count;
            Vector2[] corners = { start - perpendicular, start + perpendicular,
                end - perpendicular, end + perpendicular };
            for (int i = 0; i < corners.Length; i++)
                vertices.Add(new Vector3(corners[i].x,
                    HeightAt(corners[i].x, corners[i].y) + terrainLift, corners[i].y));
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            triangles.Add(first + 2); triangles.Add(first + 1); triangles.Add(first + 3);
        }

        private static void CreateBannerPiece(Transform parent, PrimitiveType type,
            string name, Vector3 position, Vector3 scale, Color color, Vector3 rotation)
        {
            GameObject piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            piece.transform.localEulerAngles = rotation;
            Renderer renderer = piece.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = color;
            Collider collider = piece.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying) Destroy(collider);
                else DestroyImmediate(collider);
            }
        }

        private static void CreateBannerRod(Transform parent, string name,
            Vector3 from, Vector3 to, float radius, Color color)
        {
            Vector3 delta = to - from;
            GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = name;
            rod.transform.SetParent(parent, false);
            rod.transform.localPosition = (from + to) * 0.5f;
            rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            rod.transform.localScale = new Vector3(radius * 2f, delta.magnitude * 0.5f, radius * 2f);
            Renderer renderer = rod.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = color;
            Collider collider = rod.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying) Destroy(collider);
                else DestroyImmediate(collider);
            }
        }

        private static GameObject CreateBannerMesh(Transform parent, string name,
            Vector3[] vertices, int[] triangles, Color color)
        {
            var mesh = new Mesh();
            mesh.name = name + " Mesh";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var filter = holder.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = holder.AddComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Standard"));
            material.color = color;
            renderer.sharedMaterial = material;
            return holder;
        }

        private static void CreateCapitalHeraldicBanner(Transform parent, float baseY,
            Color factionColor, string heraldryId)
        {
            Color gold = new Color(0.78f, 0.62f, 0.31f);
            Color darkGold = new Color(0.36f, 0.24f, 0.10f);
            Color cloth = Color.Lerp(factionColor, new Color(0.045f, 0.035f, 0.035f), 0.24f);
            const float poleX = 0f;
            const float poleZ = -0.20f;
            const float clothWidth = 0.94f;
            const float clothHeight = 1.34f;
            const float topY = 0.48f;
            const float bottomY = -0.86f;
            const float frontZ = poleZ - 0.055f;

            // One tall standard pole, topped with a spear finial, supports a single
            // broad crossbar and one long hanging banner.
            CreateBannerPiece(parent, PrimitiveType.Cylinder, "Capital Banner Long Staff",
                new Vector3(poleX, baseY - 0.08f, poleZ),
                new Vector3(0.035f, 1.17f, 0.035f), darkGold, Vector3.zero);
            CreateBannerPiece(parent, PrimitiveType.Cylinder, "Capital Banner Spear Finial",
                new Vector3(poleX, baseY + 1.13f, poleZ),
                new Vector3(0.075f, 0.17f, 0.075f), gold, Vector3.zero);
            CreateBannerMesh(parent, "Capital Banner Spear Point",
                new[]
                {
                    new Vector3(poleX - 0.065f, baseY + 1.20f, poleZ - 0.025f),
                    new Vector3(poleX + 0.065f, baseY + 1.20f, poleZ - 0.025f),
                    new Vector3(poleX, baseY + 1.49f, poleZ - 0.025f)
                },
                new[] { 0, 2, 1 }, gold);
            CreateBannerPiece(parent, PrimitiveType.Sphere, "Capital Banner Finial Collar",
                new Vector3(poleX, baseY + 0.98f, poleZ),
                new Vector3(0.11f, 0.11f, 0.11f), gold, Vector3.zero);

            CreateBannerRod(parent, "Capital Banner Horizontal Crossbar",
                new Vector3(-0.70f, baseY + topY, poleZ),
                new Vector3(0.70f, baseY + topY, poleZ), 0.025f, darkGold);
            CreateBannerPiece(parent, PrimitiveType.Sphere, "Capital Banner Left Finial",
                new Vector3(-0.73f, baseY + topY, poleZ),
                new Vector3(0.09f, 0.09f, 0.09f), gold, Vector3.zero);
            CreateBannerPiece(parent, PrimitiveType.Sphere, "Capital Banner Right Finial",
                new Vector3(0.73f, baseY + topY, poleZ),
                new Vector3(0.09f, 0.09f, 0.09f), gold, Vector3.zero);

            // One broad, subtly folded cloth panel. The pointed lower silhouette
            // keeps the clean royal-standard design while the shallow depth waves
            // make the banner read as fabric rather than a flat colored board.
            const int clothColumns = 12;
            const int clothRows = 18;
            int clothVertexCount = (clothColumns + 1) * (clothRows + 1);
            var clothVertices = new Vector3[clothVertexCount * 2];
            var clothTriangles = new List<int>(clothColumns * clothRows * 12);
            for (int row = 0; row <= clothRows; row++)
            {
                float v = row / (float)clothRows;
                for (int column = 0; column <= clothColumns; column++)
                {
                    float u = column / (float)clothColumns;
                    float x = Mathf.Lerp(-clothWidth * 0.5f, clothWidth * 0.5f, u);
                    float edgeInset = Mathf.Abs(u - 0.5f) * 2f;
                    float bottom = baseY + bottomY + 0.20f;
                    float y = Mathf.Lerp(baseY + topY - 0.035f, bottom, v);
                    if (v > 0.985f)
                        y = Mathf.Lerp(y, baseY + bottomY - 0.12f, 1f - edgeInset);
                    float fold = Mathf.Sin(u * Mathf.PI * 8f + 0.35f) * 0.018f +
                        Mathf.Sin(u * Mathf.PI * 17f) * 0.006f;
                    float depth = frontZ - fold * Mathf.Sin(v * Mathf.PI * 0.92f) -
                        0.012f * Mathf.Sin(v * Mathf.PI * 2f + u * 3f);
                    int vertexIndex = row * (clothColumns + 1) + column;
                    clothVertices[vertexIndex] = new Vector3(x, y, depth);
                    clothVertices[vertexIndex + clothVertexCount] = clothVertices[vertexIndex];
                }
            }
            for (int row = 0; row < clothRows; row++)
            {
                for (int column = 0; column < clothColumns; column++)
                {
                    int a = row * (clothColumns + 1) + column;
                    int b = a + 1;
                    int d = (row + 1) * (clothColumns + 1) + column;
                    int e = d + 1;
                    // Duplicate vertices keep front/back normals independent.
                    // Reverse winding on the rear surface prevents normal cancellation.
                    clothTriangles.AddRange(new[] {
                        a, d, b, b, d, e,
                        b + clothVertexCount, d + clothVertexCount, a + clothVertexCount,
                        e + clothVertexCount, d + clothVertexCount, b + clothVertexCount
                    });
                }
            }
            CreateBannerMesh(parent, "Single Long Faction Cloth Banner", clothVertices,
                clothTriangles.ToArray(), cloth);

            // Gold edging follows the cloth silhouette and emphasizes the long shape.
            float leftX = -clothWidth * 0.5f;
            float rightX = clothWidth * 0.5f;
            float upperY = baseY + topY - 0.035f;
            float lowerY = baseY + bottomY + 0.20f;
            float pointY = baseY + bottomY - 0.12f;
            CreateBannerRod(parent, "Banner Left Gold Edge",
                new Vector3(leftX, upperY, frontZ - 0.012f),
                new Vector3(leftX, lowerY, frontZ - 0.012f), 0.012f, gold);
            CreateBannerRod(parent, "Banner Right Gold Edge",
                new Vector3(rightX, upperY, frontZ - 0.012f),
                new Vector3(rightX, lowerY, frontZ - 0.012f), 0.012f, gold);
            CreateBannerRod(parent, "Banner Left Pointed Hem",
                new Vector3(leftX, lowerY, frontZ - 0.012f),
                new Vector3(0f, pointY, frontZ - 0.012f), 0.012f, gold);
            CreateBannerRod(parent, "Banner Right Pointed Hem",
                new Vector3(0f, pointY, frontZ - 0.012f),
                new Vector3(rightX, lowerY, frontZ - 0.012f), 0.012f, gold);
            CreateBannerRod(parent, "Banner Top Gold Hem",
                new Vector3(leftX, upperY, frontZ - 0.012f),
                new Vector3(rightX, upperY, frontZ - 0.012f), 0.012f, gold);

            // The cloth stays plain until a family heirloom has actually been found.
            if (string.IsNullOrEmpty(heraldryId)) return;

            int ordinal = 0;
            int separator = heraldryId.LastIndexOf('_');
            if (separator >= 0)
                int.TryParse(heraldryId.Substring(separator + 1), out ordinal);
            int motif = Mathf.Abs(ordinal - 1) % 20;
            Vector3 center = new Vector3(0f, baseY + 0.02f, frontZ - 0.035f);
            int shape = motif % 5;
            PrimitiveType centerType = shape == 0 ? PrimitiveType.Sphere :
                shape == 1 ? PrimitiveType.Cylinder :
                shape == 2 ? PrimitiveType.Cube :
                shape == 3 ? PrimitiveType.Capsule : PrimitiveType.Sphere;
            CreateBannerPiece(parent, centerType, "Unlocked Family Crest " + heraldryId,
                center, new Vector3(0.22f, 0.28f, 0.045f), gold,
                shape == 2 ? new Vector3(0f, 0f, 45f) :
                shape == 4 ? new Vector3(0f, 0f, 90f) : Vector3.zero);
            int ornament = motif / 5;
            if (ornament == 0 || ornament == 2)
            {
                CreateBannerPiece(parent, PrimitiveType.Cube, "Family Crest Left Wing",
                    center + new Vector3(-0.15f, 0.01f, 0.006f),
                    new Vector3(0.15f, 0.06f, 0.03f), gold,
                    new Vector3(0f, 0f, -25f - ornament * 8f));
                CreateBannerPiece(parent, PrimitiveType.Cube, "Family Crest Right Wing",
                    center + new Vector3(0.15f, 0.01f, 0.006f),
                    new Vector3(0.15f, 0.06f, 0.03f), gold,
                    new Vector3(0f, 0f, 25f + ornament * 8f));
            }
            else
            {
                CreateBannerPiece(parent, PrimitiveType.Cube, "Family Crest Crown",
                    center + new Vector3(0f, 0.19f, 0.006f),
                    new Vector3(0.27f, 0.05f, 0.03f), gold,
                    new Vector3(0f, 0f, ornament * 8f));
            }
        }

                public bool TryCyclePlayerCapitalHeraldry()
        {
            if (factionHierarchy == null || territoryWorld == null) return false;
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            if (player == null) return false;
            List<string> owned = territoryWorld.GetOwnedFamilyHeirloomIds("PLAYER");
            if (owned.Count == 0) return false;
            int current = owned.IndexOf(player.selectedFamilyHeraldryId);
            player.selectedFamilyHeraldryId = owned[(current + 1) % owned.Count];
            BuildCampaignSettlementMarkers();
            return true;
        }

        public string GetPlayerCapitalHeraldrySummary()
        {
            if (factionHierarchy == null || territoryWorld == null) return "가문 문양: 정보 없음";
            PrototypeFaction player = factionHierarchy.Find("PLAYER");
            List<string> owned = territoryWorld.GetOwnedFamilyHeirloomIds("PLAYER");
            if (owned.Count == 0) return "가문 문양: 미발견 · 가문유산을 찾아야 합니다.";
            string selected = player == null ? string.Empty : player.selectedFamilyHeraldryId;
            int index = owned.IndexOf(selected);
            if (index < 0) index = 0;
            return "가문 문양: " + owned[index] + "  (" + (index + 1) + "/" + owned.Count + ")";
        }

        private void BuildCampaignSettlementMarkers()
        {
            if (generatedRoot == null || territoryWorld == null) return;
            if (campaignSettlementVisualRoot != null)
            {
                if (Application.isPlaying) Destroy(campaignSettlementVisualRoot.gameObject);
                else DestroyImmediate(campaignSettlementVisualRoot.gameObject);
            }
            campaignSettlementVisualRoot = new GameObject("Campaign Settlements").transform;
            campaignSettlementVisualRoot.SetParent(generatedRoot, false);
            campaignSettlementDetailRoots.Clear();
            campaignFacilityVisuals.Clear();
            selectedFacilityHighlight = null;
            if (territoryWorld.tiles == null) return;

            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || !tile.isLand || string.IsNullOrEmpty(tile.settlementId))
                    continue;
                float x = (tile.x + 0.5f) * cellSize;
                float z = (tile.z + 0.5f) * cellSize;
                int tier = Mathf.Clamp(tile.settlementTier, 1, 4);
                // Settlement tier describes urban scale; only the explicit capital flag
                // grants the sovereign keep silhouette.
                bool capital = tile.isCapital;
                var settlement = new GameObject((capital ? "Capital " : tier >= 3 ? "City " :
                    tier == 2 ? "Town " : "Hamlet ") + tile.settlementId).transform;
                settlement.SetParent(campaignSettlementVisualRoot, false);
                settlement.localPosition = new Vector3(x, HeightAt(x, z) + 0.06f, z);
                bool neutral = string.IsNullOrEmpty(tile.ownerFactionId);
                Color factionColor = neutral ? new Color(0.68f, 0.60f, 0.42f) :
                    GetCampaignFactionColor(tile.ownerFactionId);
                // Shared settlement footprint is needed by both the realm marker and hall.
                // Strategic-map settlements need clear negative space between neighboring sites.
                // Keep the footprint inside each tile and let the hall silhouette carry identity.
                float footprint = (capital ? 1.42f : tier >= 3 ? 1.0f : tier == 2 ? 0.82f : 0.62f) * 0.72f;
                if (IsPlayerRealmFaction(tile.ownerFactionId))
                {
                    // A restrained gold ground ring makes friendly realm settlements
                    // readable at strategic zoom without adding another building prop.
                    CreatePrimitive(settlement, PrimitiveType.Cylinder, "Player Realm Settlement Marker",
                        new Vector3(0f, 0.025f, 0f),
                        new Vector3(footprint * 1.95f, 0.035f, footprint * 1.95f),
                        new Color(0.92f, 0.66f, 0.20f));
                }
                Color timber = capital ? new Color(0.57f, 0.54f, 0.46f) :
                    tier >= 3 ? new Color(0.46f, 0.45f, 0.41f) :
                    tier == 2 ? new Color(0.31f, 0.25f, 0.18f) : new Color(0.27f, 0.21f, 0.16f);
                // A capital remains visually dominant even when its settlement tier is still low.
                float height = capital ? 1.28f : tier >= 3 ? 0.90f : tier == 2 ? 0.62f : 0.46f;
                Vector3 hallSize = new Vector3(footprint, height, footprint * 0.90f);
                CreatePrimitive(settlement, PrimitiveType.Cube, capital ? "Keep" :
                    tier >= 3 ? "Stone City Hall" : tier == 2 ? "Timber Town Hall" : "Timber Village Hall",
                    new Vector3(0f, hallSize.y * 0.5f, 0f), hallSize, timber);
                // Capitals keep their dark keep roof; cities use slate, villages use timber.
                Color roofColor = capital ? new Color(0.29f, 0.22f, 0.17f) :
                    tier >= 3 ? new Color(0.25f, 0.29f, 0.31f) : new Color(0.31f, 0.23f, 0.17f);
                CreatePrimitive(settlement, PrimitiveType.Cube, capital ? "Keep Roof" :
                    tier >= 3 ? "Slate City Roof" : "Timber Hall Roof",
                    new Vector3(0f, hallSize.y + 0.08f, 0f),
                    new Vector3(footprint * 1.18f, 0.16f, footprint * 1.04f), roofColor);
                CreatePrimitive(settlement, PrimitiveType.Cube, neutral ? "Neutral Village Roof Ridge" : "Heraldic Roof Ridge",
                    new Vector3(0f, hallSize.y + 0.17f, 0f),
                    new Vector3(footprint * 0.78f, 0.035f, 0.10f), factionColor);
                var detailsRoot = new GameObject("Zoom Detail").transform;
                detailsRoot.SetParent(settlement, false);
                campaignSettlementDetailRoots.Add(detailsRoot);
                if (!capital)
                {
                    // A visible entrance and paired windows make civic halls read as buildings,
                    // while the sovereign capital remains the only full keep silhouette.
                    float frontZ = footprint * 0.46f;
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Hall Entrance",
                        new Vector3(0f, height * 0.19f, frontZ + 0.012f),
                        new Vector3(footprint * 0.16f, height * 0.38f, 0.025f),
                        new Color(0.20f, 0.13f, 0.08f));
                    for (int windowSide = -1; windowSide <= 1; windowSide += 2)
                    {
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Hall Front Window",
                            new Vector3(windowSide * footprint * 0.27f, height * 0.66f, frontZ + 0.014f),
                            new Vector3(footprint * 0.13f, height * 0.18f, 0.022f),
                            tier >= 3 ? new Color(0.12f, 0.18f, 0.22f) : new Color(0.16f, 0.12f, 0.08f));
                    }
                }
                // A compact faction standard gives every realm settlement a readable
                // political identity at close zoom without cluttering the far map.
                if (!neutral)
                {
                    float standardX = footprint * 0.43f;
                    float standardZ = -footprint * 0.24f;
                    CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Heraldic Standard Pole",
                        new Vector3(standardX, hallSize.y + 0.34f, standardZ),
                        new Vector3(0.035f, 0.40f, 0.035f), new Color(0.72f, 0.66f, 0.48f));
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Heraldic Standard",
                        new Vector3(standardX + footprint * 0.16f, hallSize.y + 0.43f, standardZ),
                        new Vector3(footprint * 0.30f, 0.28f, 0.035f), factionColor);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Standard Hem",
                        new Vector3(standardX + footprint * 0.16f, hallSize.y + 0.285f, standardZ),
                        new Vector3(footprint * 0.30f, 0.035f, 0.04f), new Color(0.82f, 0.70f, 0.40f));
                }
                if (capital && !neutral)
                {
                    PrototypeFaction bannerFaction = factionHierarchy == null
                        ? null : factionHierarchy.Find(tile.ownerFactionId);
                    List<string> ownedHeraldry = territoryWorld.GetOwnedFamilyHeirloomIds(tile.ownerFactionId);
                    string heraldryId = bannerFaction == null ? string.Empty :
                        bannerFaction.selectedFamilyHeraldryId;
                    if (ownedHeraldry.Count > 0 && !ownedHeraldry.Contains(heraldryId))
                        heraldryId = ownedHeraldry[0];
                    if (bannerFaction != null && string.IsNullOrEmpty(bannerFaction.selectedFamilyHeraldryId) &&
                        !string.IsNullOrEmpty(heraldryId))
                        bannerFaction.selectedFamilyHeraldryId = heraldryId;
                    // Keep the sovereign banner outside the optional close-zoom
                    // detail root so it remains visible on the strategic world map.
                    CreateCapitalHeraldicBanner(settlement, height + 0.72f,
                        factionColor, heraldryId);
                }
                if (capital)
                {
                    // Paired keep towers make sovereign capitals recognizable at a glance.
                    for (int tower = -1; tower <= 1; tower += 2)
                    {
                        CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Capital Keep Tower",
                            new Vector3(tower * footprint * 0.42f, height + 0.28f, 0f),
                            new Vector3(0.20f, 0.58f, 0.20f), timber);
                        CreateCone(detailsRoot, "Capital Tower Crown",
                            new Vector3(tower * footprint * 0.42f, height + 0.70f, 0f),
                            new Vector3(0.28f, 0.42f, 0.28f), factionColor);
                    }
                }
                if (tier >= 2)
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Storehouse",
                        new Vector3(footprint * 0.68f, 0.18f, -footprint * 0.52f),
                        new Vector3(footprint * 0.42f, 0.36f, footprint * 0.42f),
                        new Color(0.43f, 0.34f, 0.22f));
                int defensiveLevel = Mathf.Clamp(tile.wallLevel, 0, 10);
                // The sovereign capital always has a visible stone curtain wall.
                // This is a map landmark only; combat and wallLevel remain unchanged.
                if (defensiveLevel > 0 || capital)
                {
                    int visualDefenseLevel = Mathf.Max(defensiveLevel, capital ? 2 : 0);
                    float wallHeight = 0.12f + visualDefenseLevel * 0.055f;
                    float wallLength = footprint * (capital ? 1.72f : 1.45f + defensiveLevel * 0.035f);
                    bool stoneFortification = capital || defensiveLevel >= 5;
                    float wallThickness = stoneFortification ? 0.14f + visualDefenseLevel * 0.006f : 0.10f;
                    Color wallColor = stoneFortification
                        ? new Color(0.49f, 0.47f, 0.42f)
                        : new Color(0.48f, 0.39f, 0.29f);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, stoneFortification ? "North Stone Wall" : "North Palisade",
                        new Vector3(0f, wallHeight, -wallLength * 0.5f),
                        new Vector3(wallLength, wallHeight * 2f, wallThickness), wallColor);
                    bool hasGate = capital || defensiveLevel >= 7;
                    float gateWidth = footprint * (capital ? 0.48f : 0.42f);
                    float wallHalfLength = wallLength * 0.5f;
                    float gateHalfWidth = gateWidth * 0.5f;
                    if (hasGate)
                    {
                        float sideLength = Mathf.Max(0.05f, wallHalfLength - gateHalfWidth);
                        float sideCenter = gateHalfWidth + sideLength * 0.5f;
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, stoneFortification ? "South Stone Wall Left" : "South Palisade Left",
                            new Vector3(-sideCenter, wallHeight, wallHalfLength),
                            new Vector3(sideLength, wallHeight * 2f, wallThickness), wallColor);
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, stoneFortification ? "South Stone Wall Right" : "South Palisade Right",
                            new Vector3(sideCenter, wallHeight, wallHalfLength),
                            new Vector3(sideLength, wallHeight * 2f, wallThickness), wallColor);
                    }
                    else
                    {
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, stoneFortification ? "South Stone Wall" : "South Palisade",
                            new Vector3(0f, wallHeight, wallHalfLength),
                            new Vector3(wallLength, wallHeight * 2f, wallThickness), wallColor);
                    }
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, stoneFortification ? "East Stone Wall" : "East Palisade",
                        new Vector3(wallLength * 0.5f, wallHeight, 0f),
                        new Vector3(wallThickness, wallHeight * 2f, wallLength), wallColor);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, stoneFortification ? "West Stone Wall" : "West Palisade",
                        new Vector3(-wallLength * 0.5f, wallHeight, 0f),
                        new Vector3(wallThickness, wallHeight * 2f, wallLength), wallColor);

                    if (defensiveLevel >= 3)
                    {
                        for (int corner = -1; corner <= 1; corner += 2)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 postPosition = new Vector3(
                                corner * wallLength * 0.5f, wallHeight * 2f, side * wallLength * 0.5f);
                            CreatePrimitive(detailsRoot, PrimitiveType.Cylinder,
                                stoneFortification ? "Stone Watchtower" : "Palisade Watch Post",
                                postPosition,
                                new Vector3(0.12f + defensiveLevel * 0.006f,
                                    wallHeight * (stoneFortification ? 1.65f : 1.4f),
                                    0.12f + defensiveLevel * 0.006f), wallColor);
                            if (defensiveLevel >= 5)
                                CreateCone(detailsRoot, "Watchtower Roof",
                                    postPosition + new Vector3(0f, wallHeight * 1.55f, 0f),
                                    new Vector3(0.18f, 0.22f, 0.18f), factionColor);
                        }
                    }

                    if (defensiveLevel >= 5)
                    {
                        // Stone parapets and evenly spaced merlons appear only on mature walls.
                        float parapetY = wallHeight * 2f + 0.035f;
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, "North Wall Walk",
                            new Vector3(0f, parapetY, -wallLength * 0.5f),
                            new Vector3(wallLength, 0.07f, wallThickness * 1.8f), new Color(0.62f, 0.59f, 0.52f));
                        if (hasGate)
                        {
                            float walkSideLength = Mathf.Max(0.05f, wallHalfLength - gateHalfWidth);
                            float walkSideCenter = gateHalfWidth + walkSideLength * 0.5f;
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "South Wall Walk Left",
                                new Vector3(-walkSideCenter, parapetY, wallHalfLength),
                                new Vector3(walkSideLength, 0.07f, wallThickness * 1.8f), new Color(0.62f, 0.59f, 0.52f));
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "South Wall Walk Right",
                                new Vector3(walkSideCenter, parapetY, wallHalfLength),
                                new Vector3(walkSideLength, 0.07f, wallThickness * 1.8f), new Color(0.62f, 0.59f, 0.52f));
                        }
                        else
                        {
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "South Wall Walk",
                                new Vector3(0f, parapetY, wallHalfLength),
                                new Vector3(wallLength, 0.07f, wallThickness * 1.8f), new Color(0.62f, 0.59f, 0.52f));
                        }
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, "East Wall Walk",
                            new Vector3(wallLength * 0.5f, parapetY, 0f),
                            new Vector3(wallThickness * 1.8f, 0.07f, wallLength), new Color(0.62f, 0.59f, 0.52f));
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, "West Wall Walk",
                            new Vector3(-wallLength * 0.5f, parapetY, 0f),
                            new Vector3(wallThickness * 1.8f, 0.07f, wallLength), new Color(0.62f, 0.59f, 0.52f));

                        int merlonCount = 2 + defensiveLevel;
                        for (int merlonIndex = 0; merlonIndex < merlonCount; merlonIndex++)
                        {
                            float along = Mathf.Lerp(-wallLength * 0.42f, wallLength * 0.42f,
                                (merlonIndex + 0.5f) / merlonCount);
                            float merlonHeight = 0.10f + defensiveLevel * 0.018f;
                            Vector3 merlonSize = new Vector3(0.09f, merlonHeight, wallThickness * 1.9f);
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "North Stone Merlon",
                                new Vector3(along, parapetY + merlonHeight * 0.5f, -wallLength * 0.5f),
                                merlonSize, wallColor);
                            if (!hasGate || Mathf.Abs(along) > gateHalfWidth + merlonSize.x)
                                CreatePrimitive(detailsRoot, PrimitiveType.Cube, "South Stone Merlon",
                                    new Vector3(along, parapetY + merlonHeight * 0.5f, wallHalfLength),
                                    merlonSize, wallColor);
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "East Stone Merlon",
                                new Vector3(wallLength * 0.5f, parapetY + merlonHeight * 0.5f, along),
                                new Vector3(wallThickness * 1.9f, merlonHeight, 0.09f), wallColor);
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "West Stone Merlon",
                                new Vector3(-wallLength * 0.5f, parapetY + merlonHeight * 0.5f, along),
                                new Vector3(wallThickness * 1.9f, merlonHeight, 0.09f), wallColor);
                        }
                    }

                    if (hasGate)
                    {
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, capital ? "Capital Gatehouse" : "Settlement Gatehouse",
                            new Vector3(0f, wallHeight * 2.25f, wallHalfLength),
                            new Vector3(gateWidth * 1.28f, wallHeight * 2.5f, wallThickness * 2.4f),
                            stoneFortification ? new Color(0.55f, 0.53f, 0.48f) : new Color(0.52f, 0.49f, 0.43f));
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, capital ? "Capital Gate Door" : "Settlement Gate Door",
                            new Vector3(0f, wallHeight * 1.05f, wallHalfLength + wallThickness * 1.35f),
                            new Vector3(gateWidth * 0.68f, wallHeight * 1.9f, 0.035f),
                            new Color(0.24f, 0.15f, 0.09f));
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Gate Lintel",
                            new Vector3(0f, wallHeight * 3.55f, wallHalfLength),
                            new Vector3(gateWidth * 1.48f, wallHeight * 0.24f, wallThickness * 2.8f),
                            new Color(0.40f, 0.38f, 0.34f));

                        // Flanking towers visually anchor the opening to the curtain wall.
                        for (int gateSide = -1; gateSide <= 1; gateSide += 2)
                        {
                            Vector3 gateTowerPosition = new Vector3(
                                gateSide * (gateHalfWidth + wallThickness * 0.72f),
                                wallHeight * 1.55f,
                                wallHalfLength);
                            float towerDiameter = capital ? 0.22f : 0.16f;
                            CreatePrimitive(detailsRoot, PrimitiveType.Cylinder,
                                capital ? "Capital Gate Flanking Tower" : "Settlement Gate Flanking Tower",
                                gateTowerPosition,
                                new Vector3(towerDiameter, wallHeight * 3.1f, towerDiameter),
                                wallColor);
                            if (stoneFortification)
                                CreateCone(detailsRoot, "Gate Tower Roof",
                                    gateTowerPosition + new Vector3(0f, wallHeight * 1.75f, 0f),
                                    new Vector3(towerDiameter * 1.55f, wallHeight * 0.95f, towerDiameter * 1.55f),
                                    factionColor);
                        }

                        // A restrained paved approach makes the entrance direction legible
                        // without adding roads or movement rules to the campaign simulation.
                        float approachLength = footprint * (capital ? 1.35f : 0.95f);
                        float approachWidth = gateWidth * 0.82f;
                        float approachStart = wallHalfLength + wallThickness * 1.8f;
                        CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Gate Approach Road",
                            new Vector3(0f, 0.018f, approachStart + approachLength * 0.5f),
                            new Vector3(approachWidth, 0.035f, approachLength),
                            new Color(0.39f, 0.36f, 0.31f));
                        int pavingCount = capital ? 5 : 3;
                        for (int paving = 0; paving < pavingCount; paving++)
                        {
                            float pavingZ = approachStart + approachLength * (paving + 0.5f) / pavingCount;
                            CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Gate Approach Paving",
                                new Vector3(0f, 0.039f, pavingZ),
                                new Vector3(approachWidth * 0.92f, 0.012f, approachLength / pavingCount * 0.72f),
                                new Color(0.53f, 0.50f, 0.44f));
                        }
                    }
                }
                int defensiveWorks = Mathf.Clamp(tile.buildingLevel, 0, 10);
                if (defensiveWorks > 0)
                {
                    float size = 0.24f + defensiveWorks * 0.035f;
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Defensive Barracks",
                        new Vector3(footprint * 0.78f, size, footprint * 0.70f),
                        new Vector3(size * 1.8f, size * 2f, size * 1.5f),
                        new Color(0.34f, 0.31f, 0.27f));
                    if (defensiveWorks >= 3)
                        CreatePrimitive(detailsRoot, PrimitiveType.Cylinder, "Training Yard",
                            new Vector3(-footprint * 0.78f, 0.04f, footprint * 0.70f),
                            new Vector3(0.32f + defensiveWorks * 0.04f, 0.04f, 0.32f + defensiveWorks * 0.04f),
                            new Color(0.42f, 0.39f, 0.29f));
                }
                // Urban tier alone does not make a settlement a fortress.
                // Watchtowers are rendered only by the defensive wall-level section above.
                // Resource production is managed as Travian-style settlement slots in the
                // domestic screen. Do not scatter resource props around strategic map markers.
                int development = Mathf.Clamp(tile.settlementDevelopmentLevel, 1, 5);
                int homes = Mathf.Clamp(development + tier - 2, 0, 6);
                // Arrange homes as two compact, readable street rows behind the hall.
                // This is presentation-only; population and development values are unchanged.
                float houseWidth = 0.22f + tier * 0.025f;
                float houseHeight = houseWidth * 0.72f;
                Color houseTimber = new Color(0.38f, 0.29f, 0.21f);
                Color houseRoof = tier >= 3
                    ? new Color(0.30f, 0.20f, 0.17f)
                    : new Color(0.34f, 0.22f, 0.15f);
                for (int home = 0; home < homes; home++)
                {
                    int row = home / 3;
                    int column = home % 3;
                    float xOffset = (column - 1) * footprint * 0.72f;
                    float zOffset = -footprint * (1.08f + row * 0.68f);
                    Vector3 housePosition = new Vector3(xOffset, 0f, zOffset);
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Residential House",
                        housePosition + new Vector3(0f, houseHeight * 0.5f, 0f),
                        new Vector3(houseWidth, houseHeight, houseWidth * 0.82f), houseTimber);
                    CreateCone(detailsRoot, "Residential House Roof",
                        housePosition + new Vector3(0f, houseHeight + houseWidth * 0.30f, 0f),
                        new Vector3(houseWidth * 0.78f, houseWidth * 0.62f, houseWidth * 0.78f),
                        houseRoof);
                }
                if (capital)
                    CreatePrimitive(detailsRoot, PrimitiveType.Cube, "Keep Gate",
                        new Vector3(0f, 0.24f, footprint * 0.72f),
                        new Vector3(footprint * 0.62f, 0.48f, 0.18f),
                        new Color(0.43f, 0.39f, 0.32f));
                // Non-capital settlements retain a small ownership marker.
                // The capital uses the single large heraldic banner above; do not
                // generate a second, conflicting miniature standard there.
                if (!capital)
                {
                    float bannerHeight = tier == 3 ? 1.12f : tier == 2 ? 0.90f : 0.72f;
                    CreatePrimitive(settlement, PrimitiveType.Cylinder, "Settlement Banner Pole",
                        new Vector3(-footprint * 0.48f, bannerHeight * 0.72f, footprint * 0.34f),
                        new Vector3(0.025f, bannerHeight * 0.62f, 0.025f),
                        new Color(0.62f, 0.49f, 0.30f));
                    CreatePrimitive(settlement, PrimitiveType.Cube, "Settlement Banner",
                        new Vector3(-footprint * 0.35f, bannerHeight, footprint * 0.34f),
                        new Vector3(footprint * 0.30f, 0.22f, 0.035f), factionColor);
                }
            }

            // Economic facilities are deliberately absent from the strategic map.
            // Their levels remain attached to each settlement and are shown in Domestic.
            SetSelectedFacilityForPresentation(selectedFacilityForPresentation);
        }

        private static string GetCampaignFacilityVisualKey(int tileX, int tileZ, int facility)
        {
            return tileX + ":" + tileZ + ":" + facility;
        }

        public void SetSelectedFacilityForPresentation(int facility)
        {
            selectedFacilityForPresentation = facility >= 0 && facility < 11 ? facility : -1;
            if (selectedFacilityHighlight != null)
            {
                if (Application.isPlaying) Destroy(selectedFacilityHighlight.gameObject);
                else DestroyImmediate(selectedFacilityHighlight.gameObject);
                selectedFacilityHighlight = null;
            }
            if (selectedFacilityForPresentation < 0 || selectedTerritoryX < 0 || selectedTerritoryZ < 0)
                return;

            Transform facilityVisual;
            string key = GetCampaignFacilityVisualKey(
                selectedTerritoryX, selectedTerritoryZ, selectedFacilityForPresentation);
            if (!campaignFacilityVisuals.TryGetValue(key, out facilityVisual) || facilityVisual == null)
                return;

            selectedFacilityHighlight = CreatePrimitive(facilityVisual, PrimitiveType.Cylinder,
                "Selected Facility Highlight", new Vector3(0f, -0.08f, 0f),
                new Vector3(1.65f, 0.025f, 1.65f), new Color(0.96f, 0.76f, 0.24f));
        }

        private void RefreshSettlementDetailVisibility()
        {
            if (campaignSettlementDetailRoots.Count == 0) return;
            Camera viewCamera = Camera.main;
            if (viewCamera == null) return;
            // Keep the campaign map readable at strategic zoom. Dense district,
            // facility, housing and fortification props appear only when the camera
            // is deliberately brought close to inspect a settlement.
            // Separate enter/exit thresholds prevent rapid toggling at the LOD boundary.
            float threshold = settlementDetailsVisible ? 0.60f : 0.45f;
            bool showDetails;
            if (viewCamera.orthographic)
                showDetails = viewCamera.orthographicSize <= settlementDetailMaxOrthographicSize * threshold;
            else
                showDetails = viewCamera.transform.position.y <= settlementDetailMaxCameraDistance * threshold;
            settlementDetailsVisible = showDetails;
            for (int i = campaignSettlementDetailRoots.Count - 1; i >= 0; i--)
            {
                Transform detailRoot = campaignSettlementDetailRoots[i];
                if (detailRoot == null)
                {
                    campaignSettlementDetailRoots.RemoveAt(i);
                    continue;
                }
                if (detailRoot.gameObject.activeSelf != showDetails)
                    detailRoot.gameObject.SetActive(showDetails);
            }
        }

        private void AddFactionBorderSegment(PrototypeTerritoryTile a, PrototypeTerritoryTile b,
            int x, int z, bool vertical, float halfWidth,
            Dictionary<string, List<Vector3>> vertices,
            Dictionary<string, List<int>> triangles, Dictionary<string, Color> colors)
        {
            if (a == null || b == null || a.ownerFactionId == b.ownerFactionId) return;
            if (string.IsNullOrEmpty(a.ownerFactionId) && string.IsNullOrEmpty(b.ownerFactionId)) return;
            bool aPlayerRealm = IsPlayerRealmFaction(a.ownerFactionId);
            bool bPlayerRealm = IsPlayerRealmFaction(b.ownerFactionId);
            // Vassal holdings are part of the player's political realm. Do not draw
            // distracting internal borders; make the realm's external frontier unmistakable.
            if (aPlayerRealm && bPlayerRealm) return;
            bool playerRealmFrontier = aPlayerRealm != bPlayerRealm;
            string first = string.CompareOrdinal(a.ownerFactionId, b.ownerFactionId) <= 0
                ? a.ownerFactionId : b.ownerFactionId;
            string second = first == a.ownerFactionId ? b.ownerFactionId : a.ownerFactionId;
            string key = playerRealmFrontier ? "PLAYER_REALM_FRONTIER" :
                (string.IsNullOrEmpty(first) ? "NEUTRAL" : first) + "__" +
                (string.IsNullOrEmpty(second) ? "NEUTRAL" : second);
            float visibleHalfWidth = playerRealmFrontier
                ? Mathf.Max(halfWidth, Mathf.Clamp(cellSize * 0.095f, 0.12f, 0.22f))
                : halfWidth;
            List<Vector3> v;
            if (!vertices.TryGetValue(key, out v))
            {
                v = new List<Vector3>();
                vertices.Add(key, v);
                triangles.Add(key, new List<int>());
                if (playerRealmFrontier)
                    colors.Add(key, new Color(1f, 0.72f, 0.20f));
                else
                {
                    Color ca = string.IsNullOrEmpty(a.ownerFactionId) ? new Color(0.52f,0.59f,0.61f) :
                        GetCampaignFactionColor(a.ownerFactionId);
                    Color cb = string.IsNullOrEmpty(b.ownerFactionId) ? new Color(0.52f,0.59f,0.61f) :
                        GetCampaignFactionColor(b.ownerFactionId);
                    colors.Add(key, Color.Lerp(ca, cb, 0.5f) * 1.12f);
                }
            }
            if (vertical)
            {
                float bx = (x + 1) * cellSize;
                AddTerritoryBorderQuad(v, triangles[key],
                    new Vector2(bx-visibleHalfWidth, z*cellSize),
                    new Vector2(bx+visibleHalfWidth, z*cellSize),
                    new Vector2(bx-visibleHalfWidth, (z+1)*cellSize),
                    new Vector2(bx+visibleHalfWidth, (z+1)*cellSize));
            }
            else
            {
                float bz = (z + 1) * cellSize;
                AddTerritoryBorderQuad(v, triangles[key],
                    new Vector2(x*cellSize, bz-visibleHalfWidth),
                    new Vector2(x*cellSize, bz+visibleHalfWidth),
                    new Vector2((x+1)*cellSize, bz-visibleHalfWidth),
                    new Vector2((x+1)*cellSize, bz+visibleHalfWidth));
            }
        }

        private void CreateTerritoryBorderLayer(string objectName, List<Vector3> vertices,
            List<int> triangles, Color color)
        {
            if (vertices == null || vertices.Count == 0 || triangles == null || triangles.Count == 0) return;
            var mesh = new Mesh { name = objectName + " Mesh" };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var layer = new GameObject(objectName);
            layer.transform.SetParent(territoryBorderObject.transform, false);
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void AddTerritoryBorderQuad(List<Vector3> vertices, List<int> triangles,
            Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = vertices.Count;
            vertices.Add(new Vector3(a.x, HeightAt(a.x, a.y) + 0.22f, a.y));
            vertices.Add(new Vector3(b.x, HeightAt(b.x, b.y) + 0.16f, b.y));
            vertices.Add(new Vector3(c.x, HeightAt(c.x, c.y) + 0.16f, c.y));
            vertices.Add(new Vector3(d.x, HeightAt(d.x, d.y) + 0.16f, d.y));
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            triangles.Add(start + 1); triangles.Add(start + 2); triangles.Add(start + 3);
        }

        private void BuildRegionBorders()
        {
            float worldSize = mapSize * cellSize;
            for (int boundary = 1; boundary <= 2; boundary++)
            for (int regionRow = 0; regionRow < 3; regionRow++)
            {
                var segment = new List<Vector2>();
                float zStart = worldSize * regionRow / 3f;
                float zEnd = worldSize * (regionRow + 1) / 3f;
                float baseX = worldSize * boundary / 3f;
                for (int sample = 0; sample <= 48; sample++)
                {
                    float z = Mathf.Lerp(zStart, zEnd, sample / 48f);
                    float x = baseX + (Mathf.PerlinNoise(boundary * 7.1f + seed * 0.001f, z * 0.018f) - 0.5f) * cellSize * 1.6f;
                    if (IsLandAt(x, z)) segment.Add(new Vector2(x, z));
                    else
                    {
                        AddRegionBorderSegment(segment, regionRow * 3 + boundary - 1, regionRow * 3 + boundary);
                        segment.Clear();
                    }
                }
                AddRegionBorderSegment(segment, regionRow * 3 + boundary - 1, regionRow * 3 + boundary);
            }

            for (int boundary = 1; boundary <= 2; boundary++)
            for (int regionColumn = 0; regionColumn < 3; regionColumn++)
            {
                var segment = new List<Vector2>();
                float xStart = worldSize * regionColumn / 3f;
                float xEnd = worldSize * (regionColumn + 1) / 3f;
                float baseZ = worldSize * boundary / 3f;
                for (int sample = 0; sample <= 48; sample++)
                {
                    float x = Mathf.Lerp(xStart, xEnd, sample / 48f);
                    float z = baseZ + (Mathf.PerlinNoise(x * 0.018f, boundary * 9.3f + seed * 0.001f) - 0.5f) * cellSize * 1.6f;
                    if (IsLandAt(x, z)) segment.Add(new Vector2(x, z));
                    else
                    {
                        AddRegionBorderSegment(segment, (boundary - 1) * 3 + regionColumn, boundary * 3 + regionColumn);
                        segment.Clear();
                    }
                }
                AddRegionBorderSegment(segment, (boundary - 1) * 3 + regionColumn, boundary * 3 + regionColumn);
            }
            RefreshRegionBorders();
        }

        private void AddRegionBorderSegment(List<Vector2> path, int ownerA, int ownerB)
        {
            if (path == null || path.Count < 2) return;
            var vertices = new Vector3[path.Count * 2];
            var triangles = new int[(path.Count - 1) * 6];
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = cellSize * 0.035f;
                float y = HeightAt(path[i].x, path[i].y) + 0.13f;
                int v = i * 2;
                vertices[v] = new Vector3(path[i].x + side.x * width, y, path[i].y + side.y * width);
                vertices[v + 1] = new Vector3(path[i].x - side.x * width, y, path[i].y - side.y * width);
                if (i < path.Count - 1)
                {
                    int t = i * 6;
                    triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = "Regional Border Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var border = new GameObject("Regional Border");
            border.transform.SetParent(generatedRoot, false);
            border.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = border.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            regionBorderRenderers.Add(renderer);
            regionBorderOwnerA.Add(ownerA);
            regionBorderOwnerB.Add(ownerB);
        }

        private void RefreshRegionBorders()
        {
            for (int i = 0; i < regionBorderRenderers.Count; i++)
            {
                MeshRenderer renderer = regionBorderRenderers[i];
                if (renderer == null) continue;
                int a = regionBorderOwnerA[i], b = regionBorderOwnerB[i];
                string ownerA = prototypeRegionOwners[a];
                string ownerB = prototypeRegionOwners[b];
                renderer.enabled = ownerA != ownerB;
                Color color = ownerA == "Hostile" || ownerB == "Hostile"
                    ? new Color(0.72f, 0.24f, 0.19f)
                    : ownerA == "Player" || ownerB == "Player"
                        ? new Color(0.24f, 0.55f, 0.82f)
                        : new Color(0.62f, 0.57f, 0.43f);
                renderer.sharedMaterial = CreateSimpleMaterial(color);
            }
        }

        private Vector2 FindSettlementSite(Vector2 preferred, float searchRadius)
        {
            // Keep settlement footprints on contiguous, gently sloping land rather than
            // scattering buildings across arbitrary height samples.
            float sampleStep = Mathf.Max(0.8f, cellSize * 0.45f);
            int rings = Mathf.Max(1, Mathf.CeilToInt(searchRadius / sampleStep));
            Vector2 best = preferred;
            float bestScore = float.MaxValue;
            bool found = false;
            for (int z = -rings; z <= rings; z++)
            for (int x = -rings; x <= rings; x++)
            {
                Vector2 candidate = preferred + new Vector2(x * sampleStep, z * sampleStep);
                if (Vector2.Distance(candidate, preferred) > searchRadius) continue;
                if (CoastDistance(candidate.x, candidate.y) < 0.045f) continue;
                float elevation = HeightAt(candidate.x, candidate.y);
                if (elevation < 0.55f || elevation > 5.8f) continue;
                float probe = cellSize * 0.85f;
                Vector2[] probes =
                {
                    candidate + new Vector2(probe, 0), candidate - new Vector2(probe, 0),
                    candidate + new Vector2(0, probe), candidate - new Vector2(0, probe)
                };
                bool allLand = true;
                float maxSlope = 0f;
                for (int i = 0; i < probes.Length; i++)
                {
                    if (!IsLandAt(probes[i].x, probes[i].y)) { allLand = false; break; }
                    float delta = Mathf.Abs(HeightAt(probes[i].x, probes[i].y) - elevation) / probe;
                    maxSlope = Mathf.Max(maxSlope, delta);
                }
                if (!allLand || maxSlope > 0.72f) continue;
                float moisture = MoistureAt(candidate.x, candidate.y);
                float score = maxSlope * 8f + Mathf.Abs(elevation - 1.8f) * 0.16f +
                              Mathf.Abs(moisture - 0.48f) * 0.45f +
                              Vector2.Distance(candidate, preferred) / Mathf.Max(1f, searchRadius) * 0.12f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                    found = true;
                }
            }
            return found ? best : preferred;
        }

        private struct RoadNode : System.IComparable<RoadNode>
        {
            public float score;
            public int index;
            public int CompareTo(RoadNode other)
            {
                int byScore = score.CompareTo(other.score);
                return byScore != 0 ? byScore : index.CompareTo(other.index);
            }
        }

        private void BuildRoadNetwork()
        {
            // Render roads only between real campaign settlements. Do not spawn
            // decorative hamlets or authored landmark roads on the strategic map.
            BuildCampaignTradeRoads();
        }

        private struct RoadConnectionCandidate : IComparable<RoadConnectionCandidate>
        {
            public int a;
            public int b;
            public int distanceSquared;

            public int CompareTo(RoadConnectionCandidate other)
            {
                int byDistance = distanceSquared.CompareTo(other.distanceSquared);
                if (byDistance != 0) return byDistance;
                int byA = a.CompareTo(other.a);
                return byA != 0 ? byA : b.CompareTo(other.b);
            }
        }

        // Connect every campaign settlement with a deterministic, land-routed
        // minimum spanning network instead of connecting only five sites to the player.
        private void BuildCampaignTradeRoads()
        {
            if (territoryWorld == null || territoryWorld.tiles == null) return;

            var settlements = new List<PrototypeTerritoryTile>();
            for (int i = 0; i < territoryWorld.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territoryWorld.tiles[i];
                if (tile == null || !tile.isLand || string.IsNullOrEmpty(tile.settlementId))
                    continue;
                settlements.Add(tile);
            }
            settlements.Sort((a, b) =>
            {
                int byOwner = string.CompareOrdinal(a.ownerFactionId, b.ownerFactionId);
                if (byOwner != 0) return byOwner;
                int byZ = a.z.CompareTo(b.z);
                return byZ != 0 ? byZ : a.x.CompareTo(b.x);
            });
            if (settlements.Count < 2) return;

            var candidates = new List<RoadConnectionCandidate>(
                settlements.Count * (settlements.Count - 1) / 2);
            for (int a = 0; a < settlements.Count; a++)
            for (int b = a + 1; b < settlements.Count; b++)
            {
                int dx = settlements[a].x - settlements[b].x;
                int dz = settlements[a].z - settlements[b].z;
                candidates.Add(new RoadConnectionCandidate
                {
                    a = a,
                    b = b,
                    distanceSquared = dx * dx + dz * dz
                });
            }
            candidates.Sort();

            var parent = new int[settlements.Count];
            var rank = new byte[settlements.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            int connectedEdges = 0;
            for (int i = 0; i < candidates.Count && connectedEdges < settlements.Count - 1; i++)
            {
                RoadConnectionCandidate edge = candidates[i];
                int rootA = FindRoadSetRoot(parent, edge.a);
                int rootB = FindRoadSetRoot(parent, edge.b);
                if (rootA == rootB) continue;

                PrototypeTerritoryTile a = settlements[edge.a];
                PrototypeTerritoryTile b = settlements[edge.b];
                Vector2 start = new Vector2((a.x + 0.5f) * cellSize, (a.z + 0.5f) * cellSize);
                Vector2 end = new Vector2((b.x + 0.5f) * cellSize, (b.z + 0.5f) * cellSize);
                string ownerA = string.IsNullOrEmpty(a.ownerFactionId) ? "Frontier" : a.ownerFactionId;
                string ownerB = string.IsNullOrEmpty(b.ownerFactionId) ? "Frontier" : b.ownerFactionId;
                string roadName = "Campaign Road " + ownerA.Replace("/", "_").Replace(" ", "_") +
                    " to " + ownerB.Replace("/", "_").Replace(" ", "_");

                // Only merge the sets when A* found and drew a valid land route.
                if (!CreateTerrainRoad(roadName, start, end, cellSize * 0.22f))
                    continue;

                UnionRoadSets(parent, rank, rootA, rootB);
                connectedEdges++;
            }
        }

        private static int FindRoadSetRoot(int[] parent, int value)
        {
            while (parent[value] != value)
            {
                parent[value] = parent[parent[value]];
                value = parent[value];
            }
            return value;
        }

        private static void UnionRoadSets(int[] parent, byte[] rank, int rootA, int rootB)
        {
            if (rank[rootA] < rank[rootB]) parent[rootA] = rootB;
            else if (rank[rootA] > rank[rootB]) parent[rootB] = rootA;
            else
            {
                parent[rootB] = rootA;
                rank[rootA]++;
            }
        }

        private bool IsRoadCellWalkable(int x, int z, int resolution, float step)
        {
            if (x < 0 || z < 0 || x >= resolution || z >= resolution) return false;
            float px = x * step, pz = z * step;
            return CoastDistance(px, pz) > 0.015f && HeightAt(px, pz) > 0.12f;
        }

        private int SnapRoadCell(Vector2 point, int resolution, float step)
        {
            int sx = Mathf.Clamp(Mathf.RoundToInt(point.x / step), 0, resolution - 1);
            int sz = Mathf.Clamp(Mathf.RoundToInt(point.y / step), 0, resolution - 1);
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int radius = 0; radius <= 8 && best < 0; radius++)
            for (int z = sz - radius; z <= sz + radius; z++)
            for (int x = sx - radius; x <= sx + radius; x++)
            {
                if (Mathf.Max(Mathf.Abs(x - sx), Mathf.Abs(z - sz)) != radius) continue;
                if (!IsRoadCellWalkable(x, z, resolution, step)) continue;
                float distance = (new Vector2(x * step, z * step) - point).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = z * resolution + x; }
            }
            return best;
        }

        private bool CreateTerrainRoad(string roadName, Vector2 start, Vector2 end, float halfWidth)
        {
            const int resolution = 64;
            float worldSize = mapSize * cellSize;
            float step = worldSize / (resolution - 1);
            int startCell = SnapRoadCell(start, resolution, step);
            int goalCell = SnapRoadCell(end, resolution, step);
            if (startCell < 0 || goalCell < 0) return false;

            int count = resolution * resolution;
            var costs = new float[count];
            var parents = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++) { costs[i] = float.PositiveInfinity; parents[i] = -1; }
            var open = new SortedSet<RoadNode>();
            costs[startCell] = 0f;
            open.Add(new RoadNode { score = RoadHeuristic(startCell, goalCell, resolution), index = startCell });
            int[,] dirs = { { -1,-1 }, { 0,-1 }, { 1,-1 }, { -1,0 }, { 1,0 }, { -1,1 }, { 0,1 }, { 1,1 } };

            while (open.Count > 0)
            {
                RoadNode node = open.Min;
                open.Remove(node);
                int current = node.index;
                if (closed[current]) continue;
                if (current == goalCell) break;
                closed[current] = true;
                int x = current % resolution, z = current / resolution;
                float currentHeight = HeightAt(x * step, z * step);
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + dirs[d, 0], nz = z + dirs[d, 1];
                    if (!IsRoadCellWalkable(nx, nz, resolution, step)) continue;
                    int next = nz * resolution + nx;
                    if (closed[next]) continue;
                    float nextHeight = HeightAt(nx * step, nz * step);
                    float horizontal = step * (dirs[d, 0] != 0 && dirs[d, 1] != 0 ? 1.4142f : 1f);
                    float slope = Mathf.Abs(nextHeight - currentHeight) / Mathf.Max(0.01f, horizontal);
                    if (slope > 0.95f) continue;
                    float forestPenalty = MoistureAt(nx * step, nz * step) > 0.62f ? 0.12f : 0f;
                    float tentative = costs[current] + horizontal * (1f + slope * 3.2f + forestPenalty);
                    if (tentative >= costs[next]) continue;
                    costs[next] = tentative;
                    parents[next] = current;
                    open.Add(new RoadNode { score = tentative + RoadHeuristic(next, goalCell, resolution), index = next });
                }
            }
            if (startCell != goalCell && parents[goalCell] < 0) return false;
            var reverse = new List<Vector2>();
            int cursor = goalCell;
            while (cursor >= 0 && reverse.Count <= count)
            {
                reverse.Add(new Vector2((cursor % resolution) * step, (cursor / resolution) * step));
                if (cursor == startCell) break;
                cursor = parents[cursor];
            }
            if (reverse.Count < 2 || cursor != startCell) return false;
            reverse.Reverse();
            List<Vector2> simplified = SimplifyRoadPath(reverse, step);
            DrawTerrainRoad(roadName, simplified, halfWidth);
            return true;
        }

        private List<Vector2> SimplifyRoadPath(List<Vector2> path, float gridStep)
        {
            if (path == null || path.Count < 3) return path;
            var result = new List<Vector2> { path[0] };
            int anchor = 0;
            while (anchor < path.Count - 1)
            {
                int farthest = anchor + 1;
                for (int candidate = path.Count - 1; candidate > anchor + 1; candidate--)
                {
                    if (!CanRoadSegment(path[anchor], path[candidate], gridStep)) continue;
                    farthest = candidate;
                    break;
                }
                result.Add(path[farthest]);
                anchor = farthest;
            }
            return result;
        }

        private bool CanRoadSegment(Vector2 start, Vector2 end, float gridStep)
        {
            float distance = Vector2.Distance(start, end);
            int samples = Mathf.Max(2, Mathf.CeilToInt(distance / Mathf.Max(0.25f, gridStep * 0.4f)));
            float previousHeight = HeightAt(start.x, start.y);
            Vector2 previous = start;
            for (int i = 1; i <= samples; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, (float)i / samples);
                if (!IsLandAt(point.x, point.y)) return false;
                float height = HeightAt(point.x, point.y);
                float segmentLength = Vector2.Distance(previous, point);
                if (Mathf.Abs(height - previousHeight) / Mathf.Max(0.01f, segmentLength) > 0.95f)
                    return false;
                previous = point;
                previousHeight = height;
            }
            return true;
        }

        private static float RoadHeuristic(int a, int b, int resolution)
        {
            int dx = Mathf.Abs(a % resolution - b % resolution);
            int dz = Mathf.Abs(a / resolution - b / resolution);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void DrawTerrainRoad(string roadName, List<Vector2> path, float halfWidth)
        {
            var vertices = new Vector3[path.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(path.Count - 1) * 6];
            float travelled = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                if (i > 0) travelled += Vector2.Distance(path[i - 1], path[i]);
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = halfWidth * Mathf.Lerp(0.82f, 1f, Mathf.Clamp01((float)i / (path.Count - 1)));
                float y = HeightAt(path[i].x, path[i].y) + 0.075f;
                int v = i * 2;
                vertices[v] = new Vector3(path[i].x + side.x * width, y, path[i].y + side.y * width);
                vertices[v + 1] = new Vector3(path[i].x - side.x * width, y, path[i].y - side.y * width);
                uv[v] = new Vector2(0f, travelled / Mathf.Max(1f, cellSize * 2f));
                uv[v + 1] = new Vector2(1f, uv[v].y);
                if (i < path.Count - 1)
                {
                    int k = i * 6;
                    triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                    triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                }
            }
            var mesh = new Mesh { name = roadName + " Mesh" };
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.uv = uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var road = new GameObject(roadName);
            road.transform.SetParent(generatedRoot, false);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = road.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.34f, 0.27f, 0.18f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreateRoad(string roadName, Vector2 start, Vector2 end, float halfWidth)
        {
            const int segments = 64;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            var uv = new Vector2[vertices.Length];
            Vector2 delta = end - start;
            Vector2 controlA = start + new Vector2(delta.x * 0.34f, delta.y * 0.10f);
            Vector2 controlB = start + new Vector2(delta.x * 0.68f, delta.y * 0.90f);

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float u = 1f - t;
                Vector2 p = u * u * u * start + 3f * u * u * t * controlA +
                            3f * u * t * t * controlB + t * t * t * end;
                float nextT = Mathf.Min(1f, t + 1f / segments);
                float nu = 1f - nextT;
                Vector2 next = nu * nu * nu * start + 3f * nu * nu * nextT * controlA +
                               3f * nu * nextT * nextT * controlB + nextT * nextT * nextT * end;
                Vector2 tangent = (next - p).normalized;
                Vector2 side = new Vector2(-tangent.y, tangent.x);
                float width = halfWidth * (0.88f + 0.12f * Mathf.Sin(t * Mathf.PI));
                float y = HeightAt(p.x, p.y) + 0.075f;
                int v = i * 2;
                vertices[v] = new Vector3(p.x + side.x * width, y, p.y + side.y * width);
                vertices[v + 1] = new Vector3(p.x - side.x * width, y, p.y - side.y * width);
                uv[v] = new Vector2(0f, t * 12f);
                uv[v + 1] = new Vector2(1f, t * 12f);
                if (i < segments)
                {
                    int k = i * 6;
                    triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                    triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
                }
            }

            var mesh = new Mesh { name = roadName + " Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var road = new GameObject(roadName);
            road.transform.SetParent(generatedRoot, false);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = road.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = CreateSimpleMaterial(new Color(0.34f, 0.27f, 0.18f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreateHamlet(string hamletName, Vector2 center, int houseCount)
        {
            var village = new GameObject(hamletName);
            village.transform.SetParent(generatedRoot, false);
            village.transform.position = new Vector3(center.x, HeightAt(center.x, center.y), center.y);
            Color plaster = new Color(0.62f, 0.54f, 0.40f);
            Color thatch = new Color(0.30f, 0.22f, 0.16f);
            for (int i = 0; i < houseCount; i++)
            {
                float angle = i * 2.39996f;
                float radius = cellSize * (0.65f + (i % 2) * 0.38f);
                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                var house = new GameObject("Cottage " + (i + 1));
                house.transform.SetParent(village.transform, false);
                house.transform.localPosition = offset;
                house.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                float scale = 0.78f + (i % 3) * 0.12f;
                CreatePrimitive(house.transform, PrimitiveType.Cube, "Timber Cottage", new Vector3(0, 0.48f, 0),
                    new Vector3(0.95f, 0.95f, 0.9f) * scale, plaster);
                CreateCone(house.transform, "Thatched Roof", new Vector3(0, 1.18f, 0),
                    new Vector3(1.35f, 0.95f, 1.25f) * scale, thatch);
            }
        }

        private void BuildRegionalCities()
        {
            // Two larger regional settlements make the world read as a lived-in realm.
            float size = mapSize * cellSize;
            Vector2 westernCity = FindSettlementSite(new Vector2(size * 0.24f, size * 0.76f), cellSize * 3.0f);
            Vector2 northernTown = FindSettlementSite(new Vector2(size * 0.78f, size * 0.32f), cellSize * 3.0f);
            CreateHamlet("Western Walled Borough", westernCity, 14);
            CreateHamlet("Northern Highland Borough", northernTown, 10);
            CreateTownLandmark("Western Guildhall", westernCity, new Color(0.55f, 0.48f, 0.34f));
            CreateTownLandmark("Northern Watch Keep", northernTown, new Color(0.48f, 0.50f, 0.48f));
            CreateBoroughDefenses("Western Borough Curtain Wall", westernCity, cellSize * 3.6f, cellSize * 2.9f, false);
            CreateBoroughDefenses("Northern Borough Timber Palisade", northernTown, cellSize * 3.0f, cellSize * 2.5f, true);
        }

        private void CreateBoroughDefenses(string defenseName, Vector2 center, float halfWidth, float halfDepth, bool timber)
        {
            var walls = new GameObject(defenseName);
            walls.transform.SetParent(generatedRoot, false);
            walls.transform.position = new Vector3(center.x, HeightAt(center.x, center.y), center.y);
            Color material = timber ? new Color(0.34f, 0.24f, 0.15f) : new Color(0.49f, 0.47f, 0.41f);
            float wallHeight = timber ? 1.65f : 2.1f;
            float thickness = timber ? 0.22f : 0.42f;
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "North Wall",
                new Vector3(0f, wallHeight * 0.5f, -halfDepth), new Vector3(halfWidth * 2f, wallHeight, thickness), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "South Wall",
                new Vector3(0f, wallHeight * 0.5f, halfDepth), new Vector3(halfWidth * 2f, wallHeight, thickness), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "East Wall",
                new Vector3(halfWidth, wallHeight * 0.5f, 0f), new Vector3(thickness, wallHeight, halfDepth * 2f), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "West Wall",
                new Vector3(-halfWidth, wallHeight * 0.5f, 0f), new Vector3(thickness, wallHeight, halfDepth * 2f), material);

            // A deliberately broad opening makes the main approach legible from strategy zoom.
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "Gatehouse Left",
                new Vector3(-0.95f, wallHeight * 0.72f, halfDepth), new Vector3(0.55f, wallHeight * 1.45f, 0.72f), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "Gatehouse Right",
                new Vector3(0.95f, wallHeight * 0.72f, halfDepth), new Vector3(0.55f, wallHeight * 1.45f, 0.72f), material);
            CreatePrimitive(walls.transform, PrimitiveType.Cube, "Gate Lintel",
                new Vector3(0f, wallHeight * 1.42f, halfDepth), new Vector3(2.45f, 0.35f, 0.82f), material);

            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * halfWidth;
                float z = (i < 2 ? -1f : 1f) * halfDepth;
                CreatePrimitive(walls.transform, PrimitiveType.Cylinder, "Wall Watchtower",
                    new Vector3(x, wallHeight * 0.62f, z), new Vector3(0.58f, wallHeight * 0.62f, 0.58f), material);
                if (!timber)
                    CreateCone(walls.transform, "Tower Roof", new Vector3(x, wallHeight * 1.35f, z),
                        new Vector3(0.88f, 0.82f, 0.88f), new Color(0.27f, 0.19f, 0.17f));
            }
        }

        private void CreateTownLandmark(string landmarkName, Vector2 center, Color stone)
        {
            var landmark = new GameObject(landmarkName);
            landmark.transform.SetParent(generatedRoot, false);
            landmark.transform.position = new Vector3(center.x, HeightAt(center.x, center.y), center.y);
            Color roof = new Color(0.25f, 0.17f, 0.15f);
            CreatePrimitive(landmark.transform, PrimitiveType.Cube, "Great Hall", new Vector3(0f, 1.25f, 0f),
                new Vector3(3.8f, 2.5f, 3.4f), stone);
            CreatePrimitive(landmark.transform, PrimitiveType.Cube, "Hall Roof", new Vector3(0f, 2.65f, 0f),
                new Vector3(4.2f, 0.38f, 3.8f), roof);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 2.8f, 1.2f, Mathf.Sin(angle) * 2.8f);
                CreatePrimitive(landmark.transform, PrimitiveType.Cylinder, "Gate Tower", p,
                    new Vector3(0.48f, 1.2f, 0.48f), stone);
                CreateCone(landmark.transform, "Tower Cap", p + Vector3.up * 1.45f,
                    new Vector3(0.78f, 0.85f, 0.78f), roof);
            }
            CreatePrimitive(landmark.transform, PrimitiveType.Cube, "Guild Banner",
                new Vector3(0f, 3.5f, -1.25f), new Vector3(0.08f, 0.8f, 0.52f),
                new Color(0.60f, 0.18f, 0.12f));
        }

        private void BuildRiverCrossing()
        {
            // Place the visual bridge on the generated drainage path, not on a separate guessed curve.
            if (mainRiverPath.Count < 8) return;
            int crossingIndex = Mathf.Clamp(mainRiverPath.Count / 2, 2, mainRiverPath.Count - 3);
            Vector2 center = mainRiverPath[crossingIndex];
            Vector2 riverTangent = (mainRiverPath[crossingIndex + 2] -
                                    mainRiverPath[crossingIndex - 2]).normalized;
            Vector2 acrossRiver = new Vector2(-riverTangent.y, riverTangent.x);
            float deckLength = cellSize * 1.75f;
            float deckWidth = cellSize * 1.25f;
            float deckY = HeightAt(center.x, center.y) + 0.30f;

            var bridge = new GameObject("Stone River Bridge");
            bridge.transform.SetParent(generatedRoot, false);
            bridge.transform.position = new Vector3(center.x, deckY, center.y);
            bridge.transform.rotation = Quaternion.LookRotation(
                new Vector3(acrossRiver.x, 0f, acrossRiver.y), Vector3.up);

            Color stone = new Color(0.48f, 0.45f, 0.39f);
            Color timber = new Color(0.30f, 0.22f, 0.15f);
            Color deck = new Color(0.49f, 0.39f, 0.27f);
            CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Stone Bridge Deck",
                Vector3.zero, new Vector3(deckWidth, 0.28f, deckLength), stone);
            CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Timber Road Surface",
                new Vector3(0f, 0.17f, 0f), new Vector3(deckWidth * 0.82f, 0.08f, deckLength * 0.94f), deck);

            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Stone Parapet",
                    new Vector3(side * deckWidth * 0.46f, 0.34f, 0f),
                    new Vector3(0.16f, 0.42f, deckLength * 0.92f), stone);
                for (int plank = 0; plank < 5; plank++)
                {
                    float z = Mathf.Lerp(-deckLength * 0.42f, deckLength * 0.42f, plank / 4f);
                    CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Bridge Parapet Post",
                        new Vector3(side * deckWidth * 0.46f, 0.63f, z),
                        new Vector3(0.20f, 0.56f, 0.20f), timber);
                }
            }
            for (int pier = -1; pier <= 1; pier += 2)
                CreatePrimitive(bridge.transform, PrimitiveType.Cube, "Stone Pier",
                    new Vector3(0f, -0.30f, pier * deckLength * 0.27f),
                    new Vector3(deckWidth * 0.70f, 0.75f, 0.62f), stone);
        }

        private void BuildHarborSettlement()
        {
            float size = mapSize * cellSize;
            float coastX = size * 0.17f;
            float coastZ = size * 0.57f;
            float groundY = HeightAt(coastX, coastZ);

            // Coastal port district, connected visually to the western borough by a trade road.
            Vector2 port = new Vector2(coastX, coastZ);
            Vector2 borough = new Vector2(size * 0.24f, size * 0.76f);
            CreateTerrainRoad("Western Harbor Road", port, borough, cellSize * 0.34f);
            CreateHamlet("Saltwind Harbor", port, 9);

            var harbor = new GameObject("Saltwind Harbor Works");
            harbor.transform.SetParent(generatedRoot, false);
            harbor.transform.position = new Vector3(coastX, groundY, coastZ);
            Color stone = new Color(0.47f, 0.45f, 0.39f);
            Color timber = new Color(0.31f, 0.22f, 0.15f);
            Color sail = new Color(0.76f, 0.69f, 0.50f);

            // Quay and three timber piers extend westward toward the sea.
            CreatePrimitive(harbor.transform, PrimitiveType.Cube, "Harbor Quay",
                new Vector3(-cellSize * 0.55f, 0.22f, 0f),
                new Vector3(cellSize * 1.2f, 0.44f, cellSize * 2.6f), stone);
            for (int pier = -1; pier <= 1; pier++)
            {
                float z = pier * cellSize * 0.82f;
                CreatePrimitive(harbor.transform, PrimitiveType.Cube, "Timber Pier",
                    new Vector3(-cellSize * 2.0f, 0.16f, z),
                    new Vector3(cellSize * 2.3f, 0.25f, cellSize * 0.20f), timber);
                for (int post = 0; post < 4; post++)
                {
                    float x = -cellSize * (1.05f + post * 0.62f);
                    CreatePrimitive(harbor.transform, PrimitiveType.Cylinder, "Mooring Post",
                        new Vector3(x, 0.40f, z), new Vector3(0.10f, 0.40f, 0.10f), timber);
                }
            }

            CreatePrimitive(harbor.transform, PrimitiveType.Cube, "Harbor Storehouse",
                new Vector3(cellSize * 0.8f, 0.78f, -cellSize * 1.35f),
                new Vector3(2.0f, 1.55f, 1.65f), new Color(0.52f, 0.43f, 0.31f));
            CreateCone(harbor.transform, "Storehouse Roof",
                new Vector3(cellSize * 0.8f, 1.75f, -cellSize * 1.35f),
                new Vector3(2.5f, 0.95f, 2.0f), timber);

            // A compact trading vessel gives the coast a strong recognizable landmark.
            var ship = new GameObject("Merchant Cog");
            ship.transform.SetParent(generatedRoot, false);
            ship.transform.position = new Vector3(size * 0.095f, 0.30f, coastZ + cellSize * 1.25f);
            ship.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Wooden Hull",
                Vector3.zero, new Vector3(1.0f, 0.65f, 3.8f), new Color(0.30f, 0.19f, 0.12f));
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Deck",
                new Vector3(0f, 0.34f, 0f), new Vector3(0.88f, 0.12f, 3.2f), timber);
            CreatePrimitive(ship.transform, PrimitiveType.Cylinder, "Main Mast",
                new Vector3(0f, 1.65f, 0f), new Vector3(0.09f, 1.65f, 0.09f), timber);
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Main Sail",
                new Vector3(0f, 1.75f, 0.1f), new Vector3(0.10f, 2.15f, 1.45f), sail);
            CreatePrimitive(ship.transform, PrimitiveType.Cube, "Fore Sail",
                new Vector3(0f, 1.15f, -1.15f), new Vector3(0.08f, 1.25f, 0.72f), sail);

            // A beacon tower marks the harbor entrance from the sea.
            var beacon = new GameObject("Harbor Beacon Tower");
            beacon.transform.SetParent(generatedRoot, false);
            beacon.transform.position = new Vector3(size * 0.145f, groundY, coastZ - cellSize * 2.3f);
            CreatePrimitive(beacon.transform, PrimitiveType.Cylinder, "Beacon Stone Tower",
                new Vector3(0f, 2.1f, 0f), new Vector3(0.82f, 2.1f, 0.82f), stone);
            CreateCone(beacon.transform, "Beacon Roof", new Vector3(0f, 4.45f, 0f),
                new Vector3(1.5f, 1.25f, 1.5f), new Color(0.32f, 0.20f, 0.16f));
            CreatePrimitive(beacon.transform, PrimitiveType.Sphere, "Beacon Light",
                new Vector3(0f, 4.0f, 0f), new Vector3(0.42f, 0.42f, 0.42f),
                new Color(1f, 0.72f, 0.30f));
        }

        private void BuildFarmlands()
        {
            float size = mapSize * cellSize;
            CreateFarmPlot("Southern Wheat Fields", size * 0.45f, size * 0.78f, cellSize * 2.0f, cellSize * 1.45f);
            CreateFarmPlot("Eastern Barley Fields", size * 0.66f, size * 0.83f, cellSize * 1.8f, cellSize * 1.25f);
            CreateWindmill("Southern Windmill", size * 0.40f, size * 0.80f);
        }

        private void CreateFarmPlot(string plotName, float centerX, float centerZ, float halfWidth, float halfDepth)
        {
            const int divisions = 8;
            var vertices = new Vector3[(divisions + 1) * (divisions + 1)];
            var triangles = new int[divisions * divisions * 6];
            int v = 0;
            for (int z = 0; z <= divisions; z++)
            for (int x = 0; x <= divisions; x++)
            {
                float px = centerX + Mathf.Lerp(-halfWidth, halfWidth, (float)x / divisions);
                float pz = centerZ + Mathf.Lerp(-halfDepth, halfDepth, (float)z / divisions);
                vertices[v++] = new Vector3(px, HeightAt(px, pz) + 0.055f, pz);
            }
            int t = 0;
            int row = divisions + 1;
            for (int z = 0; z < divisions; z++)
            for (int x = 0; x < divisions; x++)
            {
                int a = z * row + x;
                int b = a + 1;
                int d = a + row;
                int e = d + 1;
                triangles[t++] = a; triangles[t++] = d; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = e;
            }
            var mesh = new Mesh { name = plotName + " Ground Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var plot = new GameObject(plotName);
            plot.transform.SetParent(generatedRoot, false);
            plot.AddComponent<MeshFilter>().sharedMesh = mesh;
            plot.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(new Color(0.43f, 0.34f, 0.19f));

            // Parallel crop strips follow the terrain profile and read as cultivated rows at middle zoom.
            for (int i = 0; i < 7; i++)
            {
                float x = centerX + Mathf.Lerp(-halfWidth * 0.82f, halfWidth * 0.82f, i / 6f);
                CreateFarmFurrow(plot.transform, x, centerZ, halfDepth * 0.88f);
            }
        }

        private void CreateFarmFurrow(Transform parent, float x, float centerZ, float halfDepth)
        {
            const int segments = 12;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            float halfWidth = 0.055f;
            for (int i = 0; i <= segments; i++)
            {
                float z = centerZ - halfDepth + 2f * halfDepth * i / segments;
                float y = HeightAt(x, z) + 0.095f;
                int k = i * 2;
                vertices[k] = new Vector3(x - halfWidth, y, z);
                vertices[k + 1] = new Vector3(x + halfWidth, y, z);
                if (i < segments)
                {
                    int q = i * 6;
                    triangles[q] = k; triangles[q + 1] = k + 2; triangles[q + 2] = k + 1;
                    triangles[q + 3] = k + 1; triangles[q + 4] = k + 2; triangles[q + 5] = k + 3;
                }
            }
            var mesh = new Mesh { name = "Cultivated Furrow Mesh" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var row = new GameObject("Crop Furrow");
            row.transform.SetParent(parent, false);
            row.AddComponent<MeshFilter>().sharedMesh = mesh;
            row.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(new Color(0.69f, 0.55f, 0.27f));
        }

        private void CreateWindmill(string millName, float x, float z)
        {
            var mill = new GameObject(millName);
            mill.transform.SetParent(generatedRoot, false);
            mill.transform.position = new Vector3(x, HeightAt(x, z), z);
            Color plaster = new Color(0.66f, 0.60f, 0.45f);
            Color wood = new Color(0.29f, 0.20f, 0.14f);
            CreatePrimitive(mill.transform, PrimitiveType.Cylinder, "Windmill Tower",
                new Vector3(0f, 1.45f, 0f), new Vector3(0.72f, 1.45f, 0.72f), plaster);
            CreateCone(mill.transform, "Windmill Roof", new Vector3(0f, 3.05f, 0f),
                new Vector3(1.0f, 1.0f, 1.0f), new Color(0.31f, 0.22f, 0.17f));
            CreatePrimitive(mill.transform, PrimitiveType.Cube, "Windmill Axle",
                new Vector3(0f, 2.55f, -0.62f), new Vector3(0.22f, 0.22f, 0.22f), wood);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                var sail = CreatePrimitiveAndReturn(mill.transform, PrimitiveType.Cube, "Windmill Sail",
                    new Vector3(0f, 2.55f, -0.82f), new Vector3(0.16f, 1.35f, 0.10f), wood);
                sail.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void BuildForests()
        {
            var random = new System.Random(seed);
            var parent = new GameObject("Forest Clusters").transform;
            parent.SetParent(generatedRoot, false);
            for (int i = 0; i < treeCount; i++)
            {
                // Scatter around deterministic woodland centers so forests read as groves,
                // leaving open sightlines around the river, keep, and army.
                int grove = i % 12;
                float centerX = (0.12f + (grove % 4) * 0.25f) * mapSize * cellSize;
                float centerZ = (0.16f + (grove / 4) * 0.34f) * mapSize * cellSize;
                float x = centerX + ((float)random.NextDouble() - 0.5f) * cellSize * 7.5f;
                float z = centerZ + ((float)random.NextDouble() - 0.5f) * cellSize * 7.5f;
                x = Mathf.Clamp(x, cellSize * 1.5f, (mapSize - 1.5f) * cellSize);
                z = Mathf.Clamp(z, cellSize * 1.5f, (mapSize - 1.5f) * cellSize);
                if (Mathf.Abs(x - mapSize * cellSize * 0.5f) < cellSize * 2.4f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.70f, mapSize * cellSize * 0.58f)) < cellSize * 4.5f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.42f, mapSize * cellSize * 0.60f)) < cellSize * 2.8f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.22f, mapSize * cellSize * 0.55f)) < cellSize * 4.2f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.49f, mapSize * cellSize * 0.16f)) < cellSize * 3.8f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(mapSize * cellSize * 0.55f, mapSize * cellSize * 0.86f)) < cellSize * 3.5f) continue;
                float y = HeightAt(x, z);
                if (y < 0.55f) continue;
                float scale = 0.72f + (float)random.NextDouble() * 0.9f;
                // Quantized palette keeps a painterly variation while preserving material reuse for GPU instancing.
                float hueShift = (random.Next(5) - 2) * 0.018f;
                float shadeStep = random.Next(3) * 0.035f;
                Color canopyDark = Color.HSVToRGB(0.31f + hueShift, 0.48f, 0.34f + shadeStep);
                Color canopyLight = Color.HSVToRGB(0.27f + hueShift, 0.42f, 0.48f + shadeStep);
                var tree = new GameObject("Tree Cluster");
                tree.transform.SetParent(parent, false);
                tree.transform.position = new Vector3(x, y, z);
                tree.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
                CreatePrimitive(tree.transform, PrimitiveType.Cylinder, "Trunk", new Vector3(0, 0.72f, 0), new Vector3(0.18f, 0.72f, 0.18f), new Color(0.28f, 0.19f, 0.13f));

                // Three low-cost silhouettes break up repeated spherical canopies.
                float regionalX = x / Mathf.Max(1f, mapSize * cellSize);
                float regionalZ = z / Mathf.Max(1f, mapSize * cellSize);
                int species = random.Next(3);
                // Northern slopes favor conifers; the southeast favors shorter, drought-tolerant crowns.
                if (regionalZ < 0.34f) species = random.NextDouble() < 0.72 ? 1 : 0;
                else if (regionalX > 0.62f && regionalZ > 0.60f) species = random.NextDouble() < 0.68 ? 2 : 0;
                if (species == 0)
                {
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Broadleaf Lower", new Vector3(0, 1.75f, 0), new Vector3(1.05f, 1.25f, 0.95f) * scale, canopyDark);
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Broadleaf Upper", new Vector3(0.08f, 2.35f, 0.02f), new Vector3(0.78f, 1.05f, 0.75f) * scale, canopyLight);
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Broadleaf Crown", new Vector3(-0.16f, 2.65f, 0.06f), new Vector3(0.48f, 0.72f, 0.48f) * scale, canopyDark);
                }
                else if (species == 1)
                {
                    CreateCone(tree.transform, "Conifer Lower", new Vector3(0, 1.65f, 0), new Vector3(1.35f, 2.15f, 1.35f) * scale, canopyDark);
                    CreateCone(tree.transform, "Conifer Upper", new Vector3(0, 2.55f, 0), new Vector3(0.92f, 1.65f, 0.92f) * scale, canopyLight);
                }
                else
                {
                    CreatePrimitive(tree.transform, PrimitiveType.Sphere, "Rounded Canopy", new Vector3(0, 2.05f, 0), new Vector3(1.35f, 1.55f, 1.25f) * scale, canopyLight);
                }
            }
        }

        // The campaign map's only settlement visuals are projected from territory data.
        // Legacy Hilltop Keep generation was removed to avoid a duplicate capital landmark.

        private void RefreshPlayerCapitalFacilityVisuals(PrototypeTerritoryTile capital)
        {
            // Facility visuals belong to the Domestic settlement interface, not the map.
            if (capital == null) return;
            for (int facility = 0; facility < 6; facility++)
                campaignFacilityVisuals.Remove(GetCampaignFacilityVisualKey(capital.x, capital.z, facility));
        }

        private void BuildPlayerCapitalFacilityVisuals(Transform keep, PrototypeTerritoryTile capital)
        {
            // Retained as a compatibility stub for older presentation call sites.
            // The Travian-style resource slots are no longer rendered around the keep.
            if (keep == null || capital == null) return;
            Transform old = keep.Find("Capital Economic District");
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            for (int facility = 0; facility < 6; facility++)
                campaignFacilityVisuals.Remove(GetCampaignFacilityVisualKey(capital.x, capital.z, facility));
        }

        private static string FacilityVisualName(int facility)
        {
            switch (facility)
            {
                case 0: return "Farm";
                case 1: return "Lumberyard";
                case 2: return "Quarry";
                case 3: return "Mine";
                case 4: return "Market";
                default: return "Pasture";
            }
        }

        private void BuildArmy()
        {
            PrototypeTerritoryTile capital = null;
            if (territoryWorld != null && territoryWorld.tiles != null)
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                    if (territoryWorld.tiles[i] != null && territoryWorld.tiles[i].isCapital &&
                        territoryWorld.tiles[i].ownerFactionId == "PLAYER")
                    { capital = territoryWorld.tiles[i]; break; }
            PrototypeTerritoryTile musterTile = null;
            if (capital != null && territoryWorld != null)
            {
                int bestDistance = int.MaxValue;
                for (int i = 0; i < territoryWorld.tiles.Count; i++)
                {
                    PrototypeTerritoryTile candidate = territoryWorld.tiles[i];
                    if (candidate == null || candidate.ownerFactionId != "PLAYER" ||
                        candidate.isCapital || !string.IsNullOrEmpty(candidate.settlementId)) continue;
                    int distance = Mathf.Abs(candidate.x - capital.x) + Mathf.Abs(candidate.z - capital.z);
                    if (distance < bestDistance) { bestDistance = distance; musterTile = candidate; }
                }
            }
            Vector2 armySite = musterTile != null
                ? new Vector2((musterTile.x + 0.5f) * cellSize, (musterTile.z + 0.5f) * cellSize)
                : capital != null
                    ? new Vector2((capital.x + 0.5f) * cellSize, (capital.z + 0.5f) * cellSize)
                    : FindSettlementSite(new Vector2(mapSize * cellSize * 0.42f, mapSize * cellSize * 0.60f), cellSize * 2.5f);
            float x = armySite.x;
            float z = armySite.y;
            var army = new GameObject("Player Army Formation");
            army.transform.SetParent(generatedRoot, false);
            army.transform.position = new Vector3(x, HeightAt(x, z) + 0.12f, z);
            army.gameObject.AddComponent<PrototypeArmyController>();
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

        private void BuildEnemyGarrison()
        {
            Vector2 enemySite = FindSettlementSite(new Vector2(mapSize * cellSize * 0.68f, mapSize * cellSize * 0.43f), cellSize * 2.8f);
            float x = enemySite.x;
            float z = enemySite.y;
            if (CoastDistance(x, z) < 0.10f) return;
            var camp = new GameObject("Enemy Border Garrison");
            camp.transform.SetParent(generatedRoot, false);
            camp.transform.position = new Vector3(x, HeightAt(x, z), z);
            PrototypeEnemyGarrison enemyGarrison = camp.AddComponent<PrototypeEnemyGarrison>();
            enemyGarrison.factionId = GetNearestEnemyFactionId(camp.transform.position);
            var hitArea = camp.AddComponent<SphereCollider>();
            hitArea.radius = 4.2f;
            hitArea.center = new Vector3(0f, 1.2f, 0f);
            Color enemyArmor = new Color(0.42f, 0.24f, 0.25f);
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                var soldier = new GameObject("Enemy Garrison Soldier");
                soldier.transform.SetParent(camp.transform, false);
                soldier.transform.localPosition = new Vector3((col - 1.5f) * 0.85f, 0f, row * 0.9f);
                CreatePrimitive(soldier.transform, PrimitiveType.Capsule, "Crimson Armor",
                    new Vector3(0f, 0.58f, 0f), new Vector3(0.36f, 0.58f, 0.30f), enemyArmor);
                CreatePrimitive(soldier.transform, PrimitiveType.Sphere, "Iron Helmet",
                    new Vector3(0f, 1.27f, 0f), new Vector3(0.32f, 0.30f, 0.30f), new Color(0.34f, 0.32f, 0.32f));
            }
            CreatePrimitive(camp.transform, PrimitiveType.Cube, "Enemy Standard",
                new Vector3(0f, 2.5f, -1.0f), new Vector3(0.10f, 0.85f, 0.62f), new Color(0.55f, 0.10f, 0.13f));
            CreatePrimitive(camp.transform, PrimitiveType.Cube, "Garrison Campfire",
                new Vector3(0f, 0.18f, 2.0f), new Vector3(0.8f, 0.25f, 0.8f), new Color(0.24f, 0.18f, 0.13f));
        }

        private static void CreateCone(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
        {
            if (SharedConeMesh == null)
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

                SharedConeMesh = new Mesh { name = "Eldoria Shared Cone Mesh" };
                SharedConeMesh.vertices = vertices;
                SharedConeMesh.triangles = triangles;
                SharedConeMesh.RecalculateNormals();
                SharedConeMesh.RecalculateBounds();
            }

            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = SharedConeMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = CreateSimpleMaterial(color);
        }

        private static GameObject CreatePrimitiveAndReturn(Transform parent, PrimitiveType type, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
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
            return go;
        }

        private static Transform CreatePrimitive(Transform parent, PrimitiveType type, string objectName, Vector3 localPosition, Vector3 localScale, Color color)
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
            return go.transform;
        }

        private static Material CreateSimpleMaterial(Color color)
        {
            Color32 key = color;
            if (MaterialCache.TryGetValue(key, out Material cached))
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("ELDORIA MATERIAL ERROR: Neither URP/Lit nor Standard shader is available.");
                return null;
            }
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            material.enableInstancing = true;
            MaterialCache.Add(key, material);
            return material;
        }
    }
}
