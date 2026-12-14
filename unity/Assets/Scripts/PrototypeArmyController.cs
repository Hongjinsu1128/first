using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// First field-command prototype: select an army, then issue terrain-aware move orders.
    /// A* routes across the generated terrain and avoids water and excessively steep cells.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeArmyController : MonoBehaviour
    {
        [Min(1f)] public float moveSpeed = 8f;
        [Min(1f)] public float selectionRadius = 5.5f;
        [Range(24, 120)] public int pathGridResolution = 60;
        [Min(0f)] public float maxWalkableSlope = 0.82f;
        public Camera worldCamera;

        private const float SeaLevel = 0.12f;
        private const float GroundClearance = 0.16f;
        private bool selected;
        private bool hasDestination;
        private string status = "Select the army to begin.";
        private readonly List<Vector3> route = new List<Vector3>();
        private int routeIndex;
        private Collider terrainCollider;
        private string selectedCommand = "assault";
        private PrototypeForce playerForce = new PrototypeForce { spearman = 80, archer = 35, cavalry = 12, ram = 4, catapult = 2 };

        private void Start()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            FindTerrain();
        }

        private void FindTerrain()
        {
            GameObject terrain = GameObject.Find("Continuous Terrain");
            terrainCollider = terrain != null ? terrain.GetComponent<Collider>() : null;
        }

        private void Update()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (terrainCollider == null) FindTerrain();
            if (Input.GetKeyDown(KeyCode.Alpha1)) { selectedCommand = "raid"; status = "Command: Raid"; }
            if (Input.GetKeyDown(KeyCode.Alpha2)) { selectedCommand = "skirmish"; status = "Command: Skirmish"; }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { selectedCommand = "assault"; status = "Command: Full assault"; }
            if (worldCamera == null || !Input.GetMouseButtonDown(0)) return;

            Ray ray = worldCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 1000f)) return;

            PrototypeEnemyGarrison enemy = hit.collider.GetComponentInParent<PrototypeEnemyGarrison>();
            if (enemy != null && selected)
            {
                ResolveEncounter(enemy);
                return;
            }

            if (hit.collider == terrainCollider)
            {
                Vector3 clickedGround = hit.point;
                if (!selected || Vector3.Distance(new Vector3(clickedGround.x, transform.position.y, clickedGround.z), transform.position) <= selectionRadius)
                {
                    if (Vector3.Distance(new Vector3(clickedGround.x, transform.position.y, clickedGround.z), transform.position) <= selectionRadius)
                    {
                        selected = true;
                        status = "Army selected. Click open land to move.";
                    }
                    else if (!selected) status = "Click near your army to select it.";
                    return;
                }

                if (BuildRoute(hit.point))
                    status = "A* route found. Moving to destination.";
                else
                    status = "No safe land route to that destination.";
                return;
            }

            if (selected) status = "Orders must target visible land terrain.";
        }

        private void ResolveEncounter(PrototypeEnemyGarrison enemy)
        {
            if (enemy == null || enemy.defeated) return;
            PrototypeCombatResult result = PrototypeCombatRules.Resolve(
                selectedCommand, playerForce, enemy.force, enemy.wallLevel, enemy.buildingLevel, enemy.loyalty);
            playerForce.ApplyLoss(result.attackerLoss);
            enemy.force.ApplyLoss(result.defenderLoss);
            enemy.wallLevel = Mathf.Max(0, enemy.wallLevel - result.wallReduction);
            enemy.buildingLevel = Mathf.Max(0, enemy.buildingLevel - result.buildingDamage);
            enemy.loyalty = Mathf.Clamp(enemy.loyalty + result.loyaltyDelta, 0, 100);
            enemy.defeated = enemy.force.Total <= 0;
            status = selectedCommand.ToUpperInvariant() + ": " + result.winner +
                     " | Our losses " + result.attackerLoss.ToString("P0") +
                     " | Enemy losses " + result.defenderLoss.ToString("P0") +
                     (result.captured ? " | OUTPOST CAPTURED" : "");
            if (enemy.defeated) status += " | Garrison defeated";
        }

        private bool BuildRoute(Vector3 destination)
        {
            if (terrainCollider == null) return false;
            Bounds bounds = terrainCollider.bounds;
            int resolution = Mathf.Clamp(pathGridResolution, 24, 120);
            float stepX = bounds.size.x / (resolution - 1);
            float stepZ = bounds.size.z / (resolution - 1);
            int count = resolution * resolution;
            var heights = new float[count];
            var walkable = new bool[count];
            var gCost = new float[count];
            var parent = new int[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++) { heights[i] = float.NegativeInfinity; gCost[i] = float.PositiveInfinity; parent[i] = -1; }

            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int index = z * resolution + x;
                float wx = bounds.min.x + x * stepX;
                float wz = bounds.min.z + z * stepZ;
                if (SampleGround(wx, wz, out float groundY))
                {
                    heights[index] = groundY;
                    float dx = SampleHeight(wx + stepX, wz, groundY) - groundY;
                    float dz = SampleHeight(wx, wz + stepZ, groundY) - groundY;
                    float slope = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(0.01f, Mathf.Min(stepX, stepZ));
                    walkable[index] = groundY > SeaLevel && slope <= maxWalkableSlope;
                }
            }

            int start = WorldToCell(transform.position, bounds, resolution);
            int goal = WorldToCell(destination, bounds, resolution);
            if (start < 0 || goal < 0 || !walkable[goal]) return false;
            // Permit the army's current cell even if its footprint lies on a narrow slope.
            walkable[start] = true;
            var open = new List<int> { start };
            gCost[start] = 0f;

            while (open.Count > 0)
            {
                int bestAt = 0;
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < open.Count; i++)
                {
                    int candidate = open[i];
                    float score = gCost[candidate] + Heuristic(candidate, goal, resolution);
                    if (score < bestScore) { bestScore = score; bestAt = i; }
                }

                int current = open[bestAt];
                open.RemoveAt(bestAt);
                if (current == goal) break;
                if (closed[current]) continue;
                closed[current] = true;
                int cx = current % resolution;
                int cz = current / resolution;

                for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oz == 0) continue;
                    int nx = cx + ox, nz = cz + oz;
                    if (nx < 0 || nz < 0 || nx >= resolution || nz >= resolution) continue;
                    int next = nz * resolution + nx;
                    if (!walkable[next] || closed[next]) continue;
                    if (ox != 0 && oz != 0 &&
                        (!walkable[cz * resolution + nx] || !walkable[nz * resolution + cx])) continue;

                    float horizontal = (ox == 0 || oz == 0) ? 1f : 1.4142f;
                    float rise = Mathf.Abs(heights[next] - heights[current]) / Mathf.Max(0.01f, Mathf.Min(stepX, stepZ));
                    float cost = horizontal * (1f + rise * 2.4f);
                    float tentative = gCost[current] + cost;
                    if (tentative >= gCost[next]) continue;
                    gCost[next] = tentative;
                    parent[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }

            if (goal != start && parent[goal] < 0) return false;
            var reversed = new List<int>();
            int cursor = goal;
            reversed.Add(cursor);
            while (cursor != start)
            {
                cursor = parent[cursor];
                if (cursor < 0 || reversed.Count > count) return false;
                reversed.Add(cursor);
            }
            reversed.Reverse();

            route.Clear();
            for (int i = 0; i < reversed.Count; i++)
            {
                int cell = reversed[i];
                int x = cell % resolution, z = cell / resolution;
                Vector3 point = new Vector3(bounds.min.x + x * stepX, heights[cell] + GroundClearance,
                    bounds.min.z + z * stepZ);
                if (i == 0 || i == reversed.Count - 1 || Vector3.Distance(route[route.Count - 1], point) >= Mathf.Min(stepX, stepZ) * 2.2f)
                    route.Add(point);
            }
            if (route.Count == 0 || Vector3.Distance(route[route.Count - 1], destination) > Mathf.Min(stepX, stepZ) * 1.5f)
                route.Add(new Vector3(destination.x, destination.y + GroundClearance, destination.z));
            routeIndex = route.Count > 1 ? 1 : 0;
            hasDestination = true;
            return true;
        }

        private bool SampleGround(float x, float z, out float y)
        {
            Ray ray = new Ray(new Vector3(x, terrainCollider.bounds.max.y + 50f, z), Vector3.down);
            if (terrainCollider.Raycast(ray, out RaycastHit hit, terrainCollider.bounds.size.y + 100f))
            {
                y = hit.point.y;
                return true;
            }
            y = 0f;
            return false;
        }

        private float SampleHeight(float x, float z, float fallback)
        {
            return SampleGround(x, z, out float y) ? y : fallback;
        }

        private static int WorldToCell(Vector3 point, Bounds bounds, int resolution)
        {
            if (!bounds.Contains(new Vector3(point.x, bounds.center.y, point.z))) return -1;
            float nx = Mathf.Clamp01((point.x - bounds.min.x) / Mathf.Max(0.01f, bounds.size.x));
            float nz = Mathf.Clamp01((point.z - bounds.min.z) / Mathf.Max(0.01f, bounds.size.z));
            int x = Mathf.Clamp(Mathf.RoundToInt(nx * (resolution - 1)), 0, resolution - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(nz * (resolution - 1)), 0, resolution - 1);
            return z * resolution + x;
        }

        private static float Heuristic(int a, int b, int resolution)
        {
            int dx = Mathf.Abs(a % resolution - b % resolution);
            int dz = Mathf.Abs(a / resolution - b / resolution);
            return Mathf.Max(dx, dz) + (1.4142f - 1f) * Mathf.Min(dx, dz);
        }

        private void LateUpdate()
        {
            if (!hasDestination || route.Count == 0 || routeIndex >= route.Count) return;
            Vector3 target = route[routeIndex];
            Vector3 next = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
            if (SampleGround(next.x, next.z, out float groundY)) next.y = groundY + GroundClearance;
            transform.position = next;
            Vector3 flatDelta = new Vector3(target.x - next.x, 0f, target.z - next.z);
            if (flatDelta.sqrMagnitude < 0.7f * 0.7f)
            {
                routeIndex++;
                if (routeIndex >= route.Count)
                {
                    hasDestination = false;
                    status = "Army arrived.";
                }
            }
            Vector3 direction = new Vector3(target.x - transform.position.x, 0f, target.z - transform.position.z);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12, 12, 390, 142), "ELDORIA — FIELD COMMAND");
            GUI.Label(new Rect(24, 38, 365, 20), "Left-click army: select | Left-click land: move");
            GUI.Label(new Rect(24, 58, 365, 20), "1 Raid   2 Skirmish   3 Full assault");
            GUI.Label(new Rect(24, 78, 365, 20), "Select a red enemy garrison to engage");
            GUI.Label(new Rect(24, 104, 365, 38), status);
        }
    }
}