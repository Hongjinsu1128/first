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
        public WorldPrototypeBootstrap worldBootstrap;

        private const float SeaLevel = 0.12f;
        private const float GroundClearance = 0.16f;
        private bool selected;
        private bool hasDestination;
        private string status = "Select the army to begin.";
        private readonly List<Vector3> route = new List<Vector3>();
        private int routeIndex;
        private Collider terrainCollider;
        private string selectedCommand = "assault";
        private string selectedDiplomacyTarget = string.Empty;
        private PrototypeForce playerForce = new PrototypeForce { spearman = 80, archer = 35, cavalry = 12, ram = 4, catapult = 2 };
        private readonly List<string> battleLog = new List<string>();
        private string lastBattleSummary = "No battles yet.";
        public bool IsDefeated => playerForce == null || playerForce.Total <= 0;

        public void AddPlayerUnits(int spearmen, int archers, int cavalry, int rams, int catapults)
        {
            playerForce.spearman += Mathf.Max(0, spearmen);
            playerForce.archer += Mathf.Max(0, archers);
            playerForce.cavalry += Mathf.Max(0, cavalry);
            playerForce.ram += Mathf.Max(0, rams);
            playerForce.catapult += Mathf.Max(0, catapults);
        }

        public int GetStrategicMilitaryStrength()
        {
            return playerForce == null ? 0 :
                playerForce.spearman + playerForce.archer + playerForce.cavalry * 2;
        }

        private void Start()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldBootstrap == null) worldBootstrap = FindObjectOfType<WorldPrototypeBootstrap>();
            FindTerrain();
        }

        public void WriteSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || playerForce == null) return;
            save.hasArmyState = true;
            save.armyPosition = transform.position;
            save.playerSpearman = playerForce.spearman;
            save.playerArcher = playerForce.archer;
            save.playerCavalry = playerForce.cavalry;
            save.playerRam = playerForce.ram;
            save.playerCatapult = playerForce.catapult;
            save.selectedCommand = selectedCommand;
            save.lastBattleSummary = lastBattleSummary;
            save.battleLog = battleLog.ToArray();
        }

        public void ReadSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || !save.hasArmyState) return;
            playerForce = new PrototypeForce
            {
                spearman = Mathf.Max(0, save.playerSpearman),
                archer = Mathf.Max(0, save.playerArcher),
                cavalry = Mathf.Max(0, save.playerCavalry),
                ram = Mathf.Max(0, save.playerRam),
                catapult = Mathf.Max(0, save.playerCatapult)
            };
            transform.position = save.armyPosition;
            selectedCommand = save.selectedCommand == "raid" || save.selectedCommand == "skirmish" ||
                save.selectedCommand == "assault" || save.selectedCommand == "vassal_strike"
                ? save.selectedCommand : "assault";
            lastBattleSummary = string.IsNullOrEmpty(save.lastBattleSummary) ? "No battles yet." : save.lastBattleSummary;
            battleLog.Clear();
            if (save.battleLog != null)
            {
                for (int i = 0; i < save.battleLog.Length && i < 5; i++)
                    if (!string.IsNullOrEmpty(save.battleLog[i])) battleLog.Add(save.battleLog[i]);
            }
            hasDestination = false;
            route.Clear();
            routeIndex = 0;
        }

        private void FindTerrain()
        {
            GameObject terrain = GameObject.Find("Continuous Terrain");
            terrainCollider = terrain != null ? terrain.GetComponent<Collider>() : null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                SetSimulationSpeed(Time.timeScale > 0f ? 0f : 1f);
                status = Time.timeScale > 0f ? "Simulation resumed." : "Simulation paused.";
            }
            if (worldBootstrap == null) worldBootstrap = FindObjectOfType<WorldPrototypeBootstrap>();
            if (worldBootstrap != null && playerForce != null)
                worldBootstrap.SetPlayerFoodUpkeep(playerForce.spearman + playerForce.archer + playerForce.cavalry * 2 + playerForce.ram * 2 + playerForce.catapult * 3);
            if (IsDefeated)
            {
                hasDestination = false;
                status = "Your field army has been defeated.";
                return;
            }
            if (worldCamera == null) worldCamera = Camera.main;
            if (terrainCollider == null) FindTerrain();
            if (Input.GetKeyDown(KeyCode.Alpha1)) { selectedCommand = "raid"; status = "Command: Raid"; }
            if (Input.GetKeyDown(KeyCode.Alpha2)) { selectedCommand = "skirmish"; status = "Command: Skirmish"; }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { selectedCommand = "assault"; status = "Command: Full assault"; }
            if (Input.GetKeyDown(KeyCode.Alpha4)) { selectedCommand = "vassal_strike"; status = "Command: Vassal strike"; }
            if (worldCamera == null || !Input.GetMouseButtonDown(0)) return;
            Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            if (new Rect(12, 12, 560, 830).Contains(guiMouse)) return;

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
            if (enemy == null || IsDefeated) return;
            if (enemy.captured)
            {
                status = "This outpost is already under your control.";
                return;
            }
            if (worldBootstrap != null)
                enemy.factionId = worldBootstrap.ResolveGarrisonFactionId(enemy.factionId);
            string combatTerrain = worldBootstrap != null
                ? worldBootstrap.GetCombatTerrainAt(enemy.transform.position)
                : "plains";
            PrototypeForce attackingForce = CopyForce(playerForce);
            List<PrototypeVassalDispatchRecord> vassalDispatches = null;
            int supportingVassals = 0;
            if (selectedCommand == "vassal_strike")
            {
                if (worldBootstrap == null || !worldBootstrap.CanPlayerCallVassalStrike())
                {
                    status = "A Grand Lord or King with direct vassals is required for a vassal strike.";
                    return;
                }
                PrototypeForce support = worldBootstrap.PreparePlayerVassalStrike(enemy.factionId, out vassalDispatches);
                if (vassalDispatches == null || vassalDispatches.Count == 0)
                {
                    status = "No loyal vassals answered the strike request.";
                    return;
                }
                AddForce(attackingForce, support);
                supportingVassals = vassalDispatches.Count;
            }
            PrototypeCombatResult result = PrototypeCombatRules.Resolve(
                selectedCommand == "vassal_strike" ? "assault" : selectedCommand,
                attackingForce, enemy.force, enemy.wallLevel, enemy.buildingLevel,
                enemy.loyalty, combatTerrain, true);
            playerForce.ApplyLoss(result.attackerLoss);
            if (supportingVassals > 0)
                worldBootstrap.ApplyPlayerVassalStrikeLosses(vassalDispatches, result.attackerLoss);
            enemy.force.ApplyLoss(result.defenderLoss);
            if (worldBootstrap != null && !string.IsNullOrEmpty(enemy.factionId))
            {
                int warScore = result.winner == "attacker" ? 10 : result.winner == "defender" ? -10 : 0;
                if (warScore != 0) worldBootstrap.AddFactionWarScore("PLAYER", enemy.factionId, warScore);
            }
            enemy.wallLevel = Mathf.Max(0, enemy.wallLevel - result.wallReduction);
            enemy.buildingLevel = Mathf.Max(0, enemy.buildingLevel - result.buildingDamage);
            enemy.loyalty = Mathf.Clamp(enemy.loyalty + result.loyaltyDelta, 0, 100);
            enemy.defeated = enemy.force.Total <= 0;
            if (result.captured)
            {
                enemy.captured = true;
                enemy.name = "Captured Outpost";
                enemy.SetCapturedAppearance();
                if (worldBootstrap != null)
                {
                    worldBootstrap.CaptureRegionAt(enemy.transform.position);
                    worldBootstrap.TryCaptureEnemyTerritory(enemy.factionId, enemy.transform.position);
                }
            }

            string captureText = result.captured ? " | OUTPOST CAPTURED" : "";
            status = selectedCommand.ToUpperInvariant() + ": " + result.winner +
                     " | Our losses " + result.attackerLoss.ToString("P0") +
                     " | Enemy losses " + result.defenderLoss.ToString("P0") + captureText;
            if (enemy.defeated) status += " | Garrison defeated";

            lastBattleSummary = (result.captured ? "OUTPOST CAPTURED" : "Encounter resolved") +
                " — " + selectedCommand.ToUpperInvariant() + " / " + result.winner +
                (supportingVassals > 0 ? " | VASSALS " + supportingVassals : "") +
                " | Losses " + result.attackerLoss.ToString("P0") + " : " + result.defenderLoss.ToString("P0") +
                " | Loyalty " + enemy.loyalty + " | Wall " + enemy.wallLevel + " | Building " + enemy.buildingLevel;
            battleLog.Insert(0, lastBattleSummary);
            if (battleLog.Count > 5) battleLog.RemoveAt(battleLog.Count - 1);
        }

        public void ResolveEnemyContact(PrototypeEnemyGarrison enemy)
        {
            if (enemy == null || enemy.captured || enemy.force.Total <= 0 || IsDefeated) return;
            if (worldBootstrap != null)
                enemy.factionId = worldBootstrap.ResolveGarrisonFactionId(enemy.factionId);
            PrototypeCombatResult result = PrototypeCombatRules.Resolve(
                "assault", enemy.force, playerForce, 0, 0, 100,
                worldBootstrap != null ? worldBootstrap.GetCombatTerrainAt(transform.position) : "plains");
            enemy.force.ApplyLoss(result.attackerLoss);
            playerForce.ApplyLoss(result.defenderLoss);
            if (worldBootstrap != null && !string.IsNullOrEmpty(enemy.factionId))
            {
                int warScore = result.winner == "attacker" ? 10 : result.winner == "defender" ? -10 : 0;
                if (warScore != 0) worldBootstrap.AddFactionWarScore(enemy.factionId, "PLAYER", warScore);
            }
            enemy.defeated = enemy.force.Total <= 0;
            status = "ENEMY ATTACK: " + result.winner + " | Our losses " +
                result.defenderLoss.ToString("P0") + " | Enemy losses " + result.attackerLoss.ToString("P0");
            lastBattleSummary = status + " | Friendly survivors " + playerForce.Total;
            battleLog.Insert(0, lastBattleSummary);
            if (battleLog.Count > 5) battleLog.RemoveAt(battleLog.Count - 1);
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

        private void SetCommand(string command)
        {
            selectedCommand = command;
            status = "Command selected: " + command.ToUpperInvariant() + ". Select an enemy garrison.";
        }

        private static PrototypeForce CopyForce(PrototypeForce source)
        {
            return new PrototypeForce {
                spearman=source.spearman, archer=source.archer, cavalry=source.cavalry,
                ram=source.ram, catapult=source.catapult
            };
        }

        private static void AddForce(PrototypeForce target, PrototypeForce addition)
        {
            if (target == null || addition == null) return;
            target.spearman += addition.spearman;
            target.archer += addition.archer;
            target.cavalry += addition.cavalry;
            target.ram += addition.ram;
            target.catapult += addition.catapult;
        }

        private void BuildIndustry(string industry)
        {
            if (worldBootstrap == null) return;
            worldBootstrap.TryBuildRegionalIndustry(transform.position, industry, out string message);
            status = message;
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12, 12, 560, 870), "ELDORIA — FIELD COMMAND");
            GUI.Label(new Rect(24, 38, 440, 20), "Click ground near army: select | Click land: move");
            GUI.Label(new Rect(24, 58, 440, 20), "Choose an order, then select an enemy garrison.");
            if (GUI.Button(new Rect(24, 80, 105, 24), selectedCommand == "raid" ? "Raid  ✓" : "1  Raid"))
                SetCommand("raid");
            if (GUI.Button(new Rect(135, 80, 125, 24), selectedCommand == "skirmish" ? "Skirmish  ✓" : "2  Skirmish"))
                SetCommand("skirmish");
            if (GUI.Button(new Rect(266, 80, 145, 24), selectedCommand == "assault" ? "Assault  ✓" : "3  Assault"))
                SetCommand("assault");
            GUI.enabled = worldBootstrap != null && worldBootstrap.CanPlayerCallVassalStrike();
            if (GUI.Button(new Rect(416, 80, 128, 24), selectedCommand == "vassal_strike" ? "Vassals  ✓" : "4  Vassal Strike"))
                SetCommand("vassal_strike");
            GUI.enabled = true;
            GUI.Label(new Rect(24, 109, 440, 34), status);
            GUI.Label(new Rect(24, 137, 440, 20), "YOUR FORCE  S:" + playerForce.spearman +
                " A:" + playerForce.archer + " C:" + playerForce.cavalry +
                " R:" + playerForce.ram + " T:" + playerForce.catapult);
            GUI.Label(new Rect(24, 158, 440, 20), "LAST BATTLE  " + lastBattleSummary);
            GUI.Label(new Rect(24, 182, 440, 18), "BATTLE LOG");
            for (int i = 0; i < battleLog.Count; i++)
                GUI.Label(new Rect(24, 200 + i * 18, 440, 18), (i + 1) + ". " + battleLog[i]);
            if (worldBootstrap != null)
                GUI.Label(new Rect(24, 295, 520, 18), "CONTROLLED REGIONS: " + worldBootstrap.GetPlayerControlledRegionCount() + " / 9");
            if (worldBootstrap != null)
            {
                GUI.Label(new Rect(24, 318, 530, 36), worldBootstrap.GetPrototypeEconomySummary());
                GUI.Label(new Rect(24, 354, 530, 18), worldBootstrap.GetRegionalIndustrySummaryAt(transform.position));
                GUI.Label(new Rect(24, 376, 530, 18), "DEVELOP THE REGION UNDER YOUR ARMY");
                if (GUI.Button(new Rect(24, 398, 98, 30), "Farm")) BuildIndustry("farm");
                if (GUI.Button(new Rect(128, 398, 98, 30), "Lumber")) BuildIndustry("lumber");
                if (GUI.Button(new Rect(232, 398, 98, 30), "Quarry")) BuildIndustry("quarry");
                if (GUI.Button(new Rect(336, 398, 98, 30), "Mine")) BuildIndustry("mine");
                if (GUI.Button(new Rect(440, 398, 98, 30), "Market")) BuildIndustry("market");
                if (GUI.Button(new Rect(24, 438, 150, 30), "Save World"))
                {
                    worldBootstrap.SavePrototypeWorld();
                    status = "World saved on this device.";
                }
                if (GUI.Button(new Rect(184, 438, 150, 30), "Load World"))
                {
                    status = worldBootstrap.LoadPrototypeWorld()
                        ? "Saved world loaded."
                        : "No valid saved world found.";
                }
                if (GUI.Button(new Rect(344, 438, 170, 30), "Claim Frontier"))
                {
                    status = worldBootstrap.TryPlayerClaimAdjacent()
                        ? "Adjacent frontier claimed."
                        : "No reachable unclaimed land.";
                }
            }
            if (worldBootstrap != null)
            {
                if (GUI.Button(new Rect(24, 472, 98, 28), "Spear +10"))
                { string reason; worldBootstrap.TryRecruitPlayerUnit("spearmen", out reason); status = reason; }
                if (GUI.Button(new Rect(128, 472, 98, 28), "Archer +8"))
                { string reason; worldBootstrap.TryRecruitPlayerUnit("archers", out reason); status = reason; }
                if (GUI.Button(new Rect(232, 472, 98, 28), "Cavalry +4"))
                { string reason; worldBootstrap.TryRecruitPlayerUnit("cavalry", out reason); status = reason; }
                if (GUI.Button(new Rect(336, 472, 98, 28), "Ram"))
                { string reason; worldBootstrap.TryRecruitPlayerUnit("ram", out reason); status = reason; }
                if (GUI.Button(new Rect(440, 472, 98, 28), "Catapult"))
                { string reason; worldBootstrap.TryRecruitPlayerUnit("catapult", out reason); status = reason; }
            }
            if (worldBootstrap != null)
            {
                List<string> adjacent = worldBootstrap.GetPlayerAdjacentFactionIds();
                List<string> vassals = worldBootstrap.GetPlayerVassalIds();
                for (int v = 0; v < vassals.Count; v++)
                    if (!adjacent.Contains(vassals[v])) adjacent.Add(vassals[v]);
                adjacent.Sort(System.StringComparer.Ordinal);
                GUI.Label(new Rect(24, 506, 530, 18), "BORDER DIPLOMACY / VASSAL MANAGEMENT");
                if (adjacent.Count > 0)
                {
                    if (!adjacent.Contains(selectedDiplomacyTarget)) selectedDiplomacyTarget = adjacent[0];
                    int selectedIndex = Mathf.Max(0, adjacent.IndexOf(selectedDiplomacyTarget));
                    int visibleCount = Mathf.Min(8, adjacent.Count);
                    var visible = new string[visibleCount];
                    for (int i = 0; i < visibleCount; i++) visible[i] = adjacent[i];
                    selectedIndex = Mathf.Clamp(selectedIndex, 0, visibleCount - 1);
                    selectedIndex = GUI.SelectionGrid(new Rect(24, 524, 530, 44), selectedIndex, visible, Mathf.Min(4, visibleCount));
                    selectedDiplomacyTarget = visible[selectedIndex];
                    if (GUI.Button(new Rect(24, 592, 170, 28), "Declare Border War"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerDeclareWar(selectedDiplomacyTarget, out reason);
                        status = reason;
                    }
                    if (GUI.Button(new Rect(204, 592, 170, 28), "Offer Vassalage"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerOfferVassalage(selectedDiplomacyTarget, out reason);
                        status = reason;
                    }
                    if (vassals.Contains(selectedDiplomacyTarget) &&
                        GUI.Button(new Rect(384, 592, 170, 28), "Cycle Tribute Policy"))
                    {
                        string reason;
                        worldBootstrap.CyclePlayerVassalPolicy(selectedDiplomacyTarget, out reason);
                        status = reason;
                    }
                }
                else GUI.Label(new Rect(24, 490, 530, 28), "No adjacent sovereign faction.");
                if (!string.IsNullOrEmpty(selectedDiplomacyTarget))
                {
                    if (GUI.Button(new Rect(24, 624, 170, 28), "Non-Aggression"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerOfferTreaty(selectedDiplomacyTarget, PrototypeTreatyType.NonAggression, out reason);
                        status = reason;
                    }
                    if (GUI.Button(new Rect(204, 624, 170, 28), "Trade Pact"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerOfferTreaty(selectedDiplomacyTarget, PrototypeTreatyType.TradePact, out reason);
                        status = reason;
                    }
                    if (GUI.Button(new Rect(384, 624, 170, 28), "Alliance"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerOfferTreaty(selectedDiplomacyTarget, PrototypeTreatyType.Alliance, out reason);
                        status = reason;
                    }
                    if (worldBootstrap.GetPlayerTreaty(selectedDiplomacyTarget) != PrototypeTreatyType.None &&
                        GUI.Button(new Rect(24, 656, 170, 28), "Break Treaty"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerBreakTreaty(selectedDiplomacyTarget, out reason);
                        status = reason;
                    }
                }
                GUI.Label(new Rect(24, 570, 530, 18), string.IsNullOrEmpty(selectedDiplomacyTarget)
                    ? "NO DIPLOMATIC TARGET" : selectedDiplomacyTarget + "  |  RELATION " +
                    worldBootstrap.GetPlayerRelationScore(selectedDiplomacyTarget) + "  |  " +
                    worldBootstrap.GetPlayerTreaty(selectedDiplomacyTarget));
                List<string> activeWars = worldBootstrap.GetPlayerActiveWarTargets();
                if (activeWars.Count > 0)
                {
                    if (GUI.Button(new Rect(204, 656, 170, 28), "Make Peace"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerMakePeace(activeWars[0], out reason);
                        status = reason;
                    }
                    if (GUI.Button(new Rect(384, 656, 170, 28), "Peace + Border"))
                    {
                        string reason;
                        worldBootstrap.TryPlayerMakePeaceWithBorderTransfer(activeWars[0], out reason);
                        status = reason;
                    }
                }
                GUI.Label(new Rect(24, 688, 545, 105), worldBootstrap.GetFactionHierarchySummary() + "\n" +
                    worldBootstrap.GetAiNationSummary() + "\n" + worldBootstrap.GetWarSystemSummary() + "  |  " +
                    worldBootstrap.GetPlayerWarSummary() + "\n" + worldBootstrap.GetTerritoryWorldSummary() +
                    "\n" + worldBootstrap.GetPlayerVassalSummary() + "\n" + worldBootstrap.GetPlayerDiplomacySummary() +
                    "\n" + worldBootstrap.GetCampaignArmySummary());
            }
            GUI.Label(new Rect(24, 797, 400, 18), "WORLD TIME  " +
                (Time.timeScale <= 0f ? "PAUSED" : Time.timeScale.ToString("0.#") + "x") +
                "   |   Space: pause / resume");
            if (GUI.Button(new Rect(24, 821, 105, 30), "Pause"))
                SetSimulationSpeed(0f);
            if (GUI.Button(new Rect(135, 821, 105, 30), "1x"))
                SetSimulationSpeed(1f);
            if (GUI.Button(new Rect(246, 821, 105, 30), "2x"))
                SetSimulationSpeed(2f);
            if (GUI.Button(new Rect(357, 821, 105, 30), "3x"))
                SetSimulationSpeed(3f);
        }

        private void SetSimulationSpeed(float scale)
        {
            Time.timeScale = Mathf.Clamp(scale, 0f, 3f);
        }
    }

    [System.Serializable]
    public sealed class PrototypeForce
    {
        public int spearman, archer, cavalry, ram, catapult;
        public int Total => spearman + archer + cavalry + ram + catapult;
        public void ApplyLoss(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            spearman = Mathf.Max(0, Mathf.RoundToInt(spearman * (1f - ratio)));
            archer = Mathf.Max(0, Mathf.RoundToInt(archer * (1f - ratio)));
            cavalry = Mathf.Max(0, Mathf.RoundToInt(cavalry * (1f - ratio)));
            ram = Mathf.Max(0, Mathf.RoundToInt(ram * (1f - ratio)));
            catapult = Mathf.Max(0, Mathf.RoundToInt(catapult * (1f - ratio)));
        }
    }

    public sealed class PrototypeEnemyGarrison : MonoBehaviour
    {
        public string factionId;
        public PrototypeForce force = new PrototypeForce { spearman = 45, archer = 20, cavalry = 8, ram = 1, catapult = 0 };
        public int wallLevel = 2;
        public int buildingLevel = 2;
        [Range(0, 100)] public int loyalty = 55;
        public bool defeated;
        public bool captured;
        [Min(0.5f)] public float advanceSpeed = 3.2f;
        [Min(4f)] public float detectionRange = 46f;
        [Min(2f)] public float attackRange = 6f;
        [Min(1f)] public float attackCooldown = 5f;
        private PrototypeArmyController targetArmy;
        private WorldPrototypeBootstrap world;
        private float nextAttackTime;
        private float initialY;
        private readonly List<Vector3> pursuitRoute = new List<Vector3>();
        private int pursuitRouteIndex;
        private float nextRepathTime;
        private Vector3 lastPursuitTarget;
        private const int PursuitGrid = 48;
        private const float PursuitMaxSlope = 0.95f;
        [Range(0.1f, 0.8f)] public float retreatForceThreshold = 0.35f;
        [Min(8f)] public float retreatDistance = 28f;
        private int initialForceTotal;
        private bool retreating;
        private bool hasRetreatDestination;
        private Vector3 retreatDestination;

        public void WriteSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || force == null) return;
            save.hasGarrisonState = true;
            save.garrisonPosition = transform.position;
            save.enemySpearman = force.spearman;
            save.enemyArcher = force.archer;
            save.enemyCavalry = force.cavalry;
            save.enemyRam = force.ram;
            save.enemyCatapult = force.catapult;
            save.enemyWallLevel = wallLevel;
            save.enemyBuildingLevel = buildingLevel;
            save.enemyLoyalty = loyalty;
            save.enemyDefeated = defeated;
            save.enemyCaptured = captured;
            save.enemyInitialForceTotal = initialForceTotal > 0 ? initialForceTotal : force.Total;
            save.enemyFactionId = factionId;
            save.enemyRetreating = retreating;
            save.enemyHasRetreatDestination = hasRetreatDestination;
            save.retreatDestination = retreatDestination;
        }

        public void ReadSaveData(PrototypeWorldSaveData save)
        {
            if (save == null || !save.hasGarrisonState) return;
            force = new PrototypeForce
            {
                spearman = Mathf.Max(0, save.enemySpearman),
                archer = Mathf.Max(0, save.enemyArcher),
                cavalry = Mathf.Max(0, save.enemyCavalry),
                ram = Mathf.Max(0, save.enemyRam),
                catapult = Mathf.Max(0, save.enemyCatapult)
            };
            transform.position = save.garrisonPosition;
            wallLevel = Mathf.Max(0, save.enemyWallLevel);
            buildingLevel = Mathf.Max(0, save.enemyBuildingLevel);
            loyalty = Mathf.Clamp(save.enemyLoyalty, 0, 100);
            defeated = save.enemyDefeated;
            captured = save.enemyCaptured;
            initialForceTotal = Mathf.Max(0, save.enemyInitialForceTotal);
            factionId = save.enemyFactionId ?? string.Empty;
            retreating = save.enemyRetreating;
            hasRetreatDestination = save.enemyHasRetreatDestination;
            retreatDestination = save.retreatDestination;
            pursuitRoute.Clear();
            pursuitRouteIndex = 0;
            nextRepathTime = 0f;
            if (captured) SetCapturedAppearance();
        }

        private void Start()
        {
            initialY = transform.position.y;
            if (initialForceTotal <= 0) initialForceTotal = force != null ? force.Total : 0;
            targetArmy = FindObjectOfType<PrototypeArmyController>();
            world = FindObjectOfType<WorldPrototypeBootstrap>();
        }

        private void Update()
        {
            if (captured || defeated || force.Total <= 0) return;
            if (targetArmy == null) targetArmy = FindObjectOfType<PrototypeArmyController>();
            if (world == null) world = FindObjectOfType<WorldPrototypeBootstrap>();
            if (targetArmy == null || targetArmy.IsDefeated) return;

            Vector3 delta = targetArmy.transform.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (!retreating && initialForceTotal > 0 && force.Total <= Mathf.CeilToInt(initialForceTotal * retreatForceThreshold))
            {
                retreating = true;
                hasRetreatDestination = FindRetreatDestination(targetArmy.transform.position, out retreatDestination);
                pursuitRoute.Clear();
                pursuitRouteIndex = 0;
                nextRepathTime = 0f;
            }
            if (retreating)
            {
                if (!hasRetreatDestination) return;
                if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(retreatDestination.x, retreatDestination.z)) <= 2.5f)
                {
                    pursuitRoute.Clear();
                    pursuitRouteIndex = 0;
                    return;
                }
                if (Time.time >= nextRepathTime || pursuitRouteIndex >= pursuitRoute.Count)
                {
                    nextRepathTime = Time.time + 3f;
                    BuildPursuitRoute(retreatDestination);
                }
                FollowPursuitWaypoint();
                return;
            }
            if (distance > detectionRange) return;
            if (distance > attackRange)
            {
                if (world == null) return;
                if (Time.time >= nextRepathTime || Vector3.Distance(lastPursuitTarget, targetArmy.transform.position) > 5f ||
                    pursuitRouteIndex >= pursuitRoute.Count)
                {
                    nextRepathTime = Time.time + 2.0f;
                    lastPursuitTarget = targetArmy.transform.position;
                    BuildPursuitRoute(targetArmy.transform.position);
                }

                FollowPursuitWaypoint();
            }
            else if (!retreating && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                targetArmy.ResolveEnemyContact(this);
            }
        }

        private void FollowPursuitWaypoint()
        {
            if (world == null || pursuitRouteIndex >= pursuitRoute.Count) return;
            Vector3 waypoint = pursuitRoute[pursuitRouteIndex];
            Vector3 next = Vector3.MoveTowards(transform.position, waypoint, advanceSpeed * Time.deltaTime);
            next.y = world.GetSurfaceHeightAt(next.x, next.z);
            transform.position = next;
            Vector3 facing = waypoint - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), Time.deltaTime * 3f);
            if (Vector2.Distance(new Vector2(next.x, next.z), new Vector2(waypoint.x, waypoint.z)) < 0.65f)
                pursuitRouteIndex++;
        }

        private bool FindRetreatDestination(Vector3 threat, out Vector3 destination)
        {
            destination = transform.position;
            if (world == null) return false;
            Vector3 away = transform.position - threat;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            away.Normalize();
            float size = world.mapSize * world.cellSize;
            float bestScore = float.NegativeInfinity;
            bool found = false;
            for (int ring = 1; ring <= 5; ring++)
            {
                float distance = retreatDistance * ring / 5f;
                for (int angle = -4; angle <= 4; angle++)
                {
                    Vector3 candidate = transform.position + Quaternion.Euler(0f, angle * 15f, 0f) * away * distance;
                    candidate.x = Mathf.Clamp(candidate.x, 1f, size - 1f);
                    candidate.z = Mathf.Clamp(candidate.z, 1f, size - 1f);
                    if (!world.IsLandAt(candidate.x, candidate.z)) continue;
                    float score = Vector3.Distance(candidate, threat) - Mathf.Abs(distance - retreatDistance) * 0.25f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    candidate.y = world.GetSurfaceHeightAt(candidate.x, candidate.z);
                    destination = candidate;
                    found = true;
                }
            }
            return found;
        }

        private void BuildPursuitRoute(Vector3 target)
        {
            pursuitRoute.Clear();
            pursuitRouteIndex = 0;
            if (world == null) return;

            float size = world.mapSize * world.cellSize;
            float step = size / (PursuitGrid - 1);
            int count = PursuitGrid * PursuitGrid;
            var heights = new float[count];
            var land = new bool[count];
            var costs = new float[count];
            var parents = new int[count];
            var closed = new bool[count];

            for (int i = 0; i < count; i++)
            {
                costs[i] = float.PositiveInfinity;
                parents[i] = -1;
            }

            for (int z = 0; z < PursuitGrid; z++)
            for (int x = 0; x < PursuitGrid; x++)
            {
                int index = z * PursuitGrid + x;
                float wx = x * step;
                float wz = z * step;
                if (!world.IsLandAt(wx, wz)) continue;
                heights[index] = world.GetSurfaceHeightAt(wx, wz);
                land[index] = true;
            }

            int start = PursuitCell(transform.position, size);
            int goal = PursuitCell(target, size);
            if (start < 0 || goal < 0 || !land[goal]) return;
            land[start] = true;
            if (float.IsNaN(heights[start]) || float.IsInfinity(heights[start])) heights[start] = transform.position.y;

            var open = new List<int> { start };
            costs[start] = 0f;
            while (open.Count > 0)
            {
                int bestAt = 0;
                float bestScore = float.PositiveInfinity;
                for (int i = 0; i < open.Count; i++)
                {
                    int node = open[i];
                    float score = costs[node] + PursuitHeuristic(node, goal);
                    if (score < bestScore) { bestScore = score; bestAt = i; }
                }

                int current = open[bestAt];
                open.RemoveAt(bestAt);
                if (current == goal) break;
                if (closed[current]) continue;
                closed[current] = true;
                int cx = current % PursuitGrid;
                int cz = current / PursuitGrid;

                for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oz == 0) continue;
                    int nx = cx + ox, nz = cz + oz;
                    if (nx < 0 || nz < 0 || nx >= PursuitGrid || nz >= PursuitGrid) continue;
                    int next = nz * PursuitGrid + nx;
                    if (!land[next] || closed[next]) continue;
                    if (ox != 0 && oz != 0 &&
                        (!land[cz * PursuitGrid + nx] || !land[nz * PursuitGrid + cx])) continue;

                    float rise = Mathf.Abs(heights[next] - heights[current]) / Mathf.Max(0.01f, step);
                    if (rise > PursuitMaxSlope) continue;
                    float horizontal = ox == 0 || oz == 0 ? 1f : 1.4142f;
                    float tentative = costs[current] + horizontal * (1f + rise * 2.2f);
                    if (tentative >= costs[next]) continue;
                    costs[next] = tentative;
                    parents[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }

            if (goal != start && parents[goal] < 0) return;
            var reversed = new List<int> { goal };
            int cursor = goal;
            while (cursor != start)
            {
                cursor = parents[cursor];
                if (cursor < 0 || reversed.Count > count) return;
                reversed.Add(cursor);
            }
            reversed.Reverse();

            for (int i = 0; i < reversed.Count; i++)
            {
                int cell = reversed[i];
                Vector3 point = new Vector3((cell % PursuitGrid) * step, heights[cell],
                    (cell / PursuitGrid) * step);
                if (i == 0 || i == reversed.Count - 1 ||
                    Vector3.Distance(pursuitRoute[pursuitRoute.Count - 1], point) >= step * 2.1f)
                    pursuitRoute.Add(point);
            }
            if (pursuitRoute.Count > 1) pursuitRouteIndex = 1;
        }

        private static int PursuitCell(Vector3 point, float size)
        {
            if (point.x < 0f || point.z < 0f || point.x > size || point.z > size) return -1;
            int x = Mathf.Clamp(Mathf.RoundToInt(point.x / size * (PursuitGrid - 1)), 0, PursuitGrid - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(point.z / size * (PursuitGrid - 1)), 0, PursuitGrid - 1);
            return z * PursuitGrid + x;
        }

        private static float PursuitHeuristic(int a, int b)
        {
            int dx = Mathf.Abs(a % PursuitGrid - b % PursuitGrid);
            int dz = Mathf.Abs(a / PursuitGrid - b / PursuitGrid);
            return Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz);
        }

        public void SetCapturedAppearance()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i].material;
                if (material == null) continue;
                Color capturedColor = material.HasProperty("_BaseColor")
                    ? material.GetColor("_BaseColor")
                    : material.color;
                if (renderers[i].name.Contains("Standard"))
                    capturedColor = new Color(0.18f, 0.38f, 0.68f);
                else if (renderers[i].name.Contains("Crimson Armor"))
                    capturedColor = new Color(0.30f, 0.43f, 0.58f);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", capturedColor);
                if (material.HasProperty("_Color")) material.SetColor("_Color", capturedColor);
            }
        }
    }

    public struct PrototypeCombatResult
    {
        public string winner;
        public float attackerLoss, defenderLoss;
        public int wallReduction, buildingDamage, loyaltyDelta;
        public bool captured;
    }

    /// <summary>Prototype C# port of CORE SPEC v1.0 combat ratios; balance values remain spec-owned.</summary>
    public static class PrototypeCombatRules
    {
        public static PrototypeCombatResult Resolve(string command, PrototypeForce atk, PrototypeForce def,
            int wallLevel, int buildingLevel, int loyalty, string terrain = "plains",
            bool isDefenderGarrison = false, float skirmishCapRatio = 0.45f)
        {
            if (atk == null) atk = new PrototypeForce();
            if (def == null) def = new PrototypeForce();
            float cavAtkMod = terrain == "plains" ? 1.12f : terrain == "highland" ? 0.88f : 1f;
            float archerAtkMod = terrain == "forest" ? 1.10f : 1f;
            float terrainDefenseMod = terrain == "highland" ? 1.12f : terrain == "snow" ? 1.10f : 1f;
            float total = def.Total;
            float cavShare = total > 0 ? def.cavalry / total : 0.33f;
            float infShare = total > 0 ? def.spearman / total : 0.34f;
            float otherShare = Mathf.Max(0f, 1f - cavShare - infShare);
            float atkPower =
                atk.spearman * 35f * (cavShare * 1.35f + (1f - cavShare)) +
                atk.archer * 60f * archerAtkMod * (infShare * 1.30f + otherShare * 1.25f + cavShare) +
                atk.cavalry * 95f * cavAtkMod * ((otherShare * 1.35f) + (otherShare * 1.50f) + cavShare + infShare) +
                atk.ram * 30f * 0.60f +
                atk.catapult * 55f * (infShare * 1.20f + (1f - infShare));
            float archerDefenseMod = isDefenderGarrison ? 1.15f : 1f;
            float defPower = (def.spearman * 58f + def.archer * 28f * archerDefenseMod +
                def.cavalry * 33f + def.ram * 20f + def.catapult * 10f) *
                (1f + Mathf.Max(0, wallLevel) * 0.04f) * terrainDefenseMod;
            float ratio = atkPower / Mathf.Max(1f, defPower);
            float atkLoss = 0f, defLoss = 0f, siege = 0f;
            if (command == "raid")
            {
                atkLoss = RoundRatio(Mathf.Min(0.65f, 0.25f / Mathf.Max(0.4f, ratio)));
                defLoss = RoundRatio(Mathf.Min(0.65f, 0.25f * Mathf.Min(2.2f, ratio)));
            }
            else if (command == "skirmish")
            {
                float cap = Mathf.Clamp(skirmishCapRatio, 0.40f, 0.50f);
                if (ratio >= 1f) { defLoss = cap; atkLoss = RoundRatio(cap / Mathf.Min(2.5f, ratio)); }
                else { atkLoss = cap; defLoss = RoundRatio(cap * Mathf.Max(0.4f, ratio)); }
                siege = cap;
            }
            else
            {
                if (ratio >= 1f) { defLoss = 1f; atkLoss = RoundRatio(Mathf.Min(0.95f, 0.45f / Mathf.Sqrt(ratio))); siege = 1f; }
                else { atkLoss = 1f; defLoss = RoundRatio(Mathf.Min(0.95f, 0.45f * Mathf.Sqrt(ratio))); }
            }
            int wallDamage = wallLevel > 0 && siege > 0f ? Mathf.FloorToInt(atk.ram * siege / (wallLevel * 4f)) : 0;
            int survivors = Mathf.FloorToInt(atk.catapult * (1f - atkLoss));
            int buildingDamage = buildingLevel > 0 && siege > 0f
                ? Mathf.FloorToInt(survivors * siege / (buildingLevel * 5f)) : 0;
            int loyaltyDelta = 0;
            if (command == "skirmish" && defLoss > atkLoss)
                loyaltyDelta = -Mathf.Max(3, Mathf.FloorToInt(10f * siege + buildingDamage * 4f));
            else if ((command == "assault" || command == "vassal_strike") && defLoss >= 1f)
                loyaltyDelta = -(20 + Mathf.FloorToInt((1f - atkLoss) * 15f) + buildingDamage * 5);
            int nextLoyalty = loyalty + loyaltyDelta;
            return new PrototypeCombatResult
            {
                winner = defLoss > atkLoss ? "attacker" : atkLoss > defLoss ? "defender" : "draw",
                attackerLoss = atkLoss, defenderLoss = defLoss, wallReduction = wallDamage,
                buildingDamage = buildingDamage, loyaltyDelta = loyaltyDelta,
                captured = command == "assault" && nextLoyalty <= 0
            };
        }

        private static float RoundRatio(float value)
        {
            return Mathf.Round(value * 1000f) / 1000f;
        }
    }

}