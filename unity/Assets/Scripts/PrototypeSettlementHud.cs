using System.Collections.Generic;
using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Compact strategy-game HUD for campaign resources and settlement construction.
    /// Uses Unity's built-in IMGUI so the prototype has no external UI package dependency.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeSettlementHud : MonoBehaviour
    {
        private static readonly string[] FacilityNames =
        {
            "Farm", "Lumberyard", "Quarry", "Mine", "Market", "Pasture"
        };

        private WorldPrototypeBootstrap world;
        private PrototypeScreenRouter screenRouter;
        private PrototypeGameSession gameSession;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle buttonStyle;
        private GUIStyle resourceStyle;
        private GUIStyle campaignControlStyle;
        private GUIStyle diagnosticsStyle;
        private bool showDiagnostics;
        private bool showChronicle;
        private bool confirmNewCampaign;
        private float selectedCampaignSpeed = 1f;
        private readonly List<string> reconstructableFactions = new List<string>();
        private int reconstructionSelectionIndex;
        private float nextReconstructionRefreshTime;
        private string feedback = "Select one of your settlements to manage its facilities.";
        private int selectedFacilityIndex = -1;

        private void Awake()
        {
            world = GetComponent<WorldPrototypeBootstrap>();
            gameSession = GetComponent<PrototypeGameSession>();
            screenRouter = gameSession != null ? gameSession.Screens : GetComponent<PrototypeScreenRouter>();
        }

        private void Update()
        {
            if (world == null || !world.IsCampaignRunning()) return;

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                SetCampaignSpeed(1f);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                SetCampaignSpeed(2f);
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                SetCampaignSpeed(3f);

            if (Input.GetKeyDown(KeyCode.Space))
                Time.timeScale = Time.timeScale > 0f ? 0f : selectedCampaignSpeed;
        }

        private void SetCampaignSpeed(float speed)
        {
            selectedCampaignSpeed = Mathf.Clamp(speed, 1f, 3f);
            Time.timeScale = selectedCampaignSpeed;
        }

        private void EnsureStyles()
        {
            // OnGUI can be invoked during editor skin/domain transitions. Rebuild
            // each style independently instead of treating one style as proof
            // that the entire style set is valid.
            if (GUI.skin == null) return;

            if (panelStyle == null)
                panelStyle = new GUIStyle(GUI.skin.box ?? new GUIStyle())
                {
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(14, 14, 10, 10),
                    fontSize = 13
                };
            if (titleStyle == null)
                titleStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.94f, 0.84f, 0.61f) }
                };
            if (bodyStyle == null)
                bodyStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 12,
                    wordWrap = true,
                    normal = { textColor = new Color(0.88f, 0.87f, 0.79f) }
                };
            if (resourceStyle == null)
                resourceStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.93f, 0.90f, 0.78f) }
                };
            if (buttonStyle == null)
                buttonStyle = new GUIStyle(GUI.skin.button ?? new GUIStyle())
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    fixedHeight = 48
                };
            if (campaignControlStyle == null)
                campaignControlStyle = new GUIStyle(GUI.skin.button ?? new GUIStyle())
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    fixedHeight = 30
                };
            if (diagnosticsStyle == null)
                diagnosticsStyle = new GUIStyle(GUI.skin.label ?? new GUIStyle())
                {
                    fontSize = 12,
                    wordWrap = true,
                    alignment = TextAnchor.UpperLeft,
                    normal = { textColor = new Color(0.88f, 0.9f, 0.82f) }
                };
        }

        public bool IsPointerOverHud(Vector2 screenPosition)
        {
            PrototypeHudRects rects = PrototypeHudLayout.Current(showChronicle);
            Vector2 guiPosition = screenPosition / rects.scale;
            bool domesticScreen = screenRouter == null || screenRouter.IsDomestic;
            return rects.topBar.Contains(guiPosition) ||
                (domesticScreen && rects.settlementPanel.Contains(guiPosition)) ||
                rects.leftPanel.Contains(guiPosition) ||
                (domesticScreen && rects.commandPanel.Contains(guiPosition)) ||
                (showDiagnostics && rects.diagnosticsPanel.Contains(guiPosition)) ||
                (showChronicle && rects.chroniclePanel.Contains(guiPosition)) ||
                (confirmNewCampaign && new Rect(rects.width * 0.5f - 250f,
                    rects.height * 0.5f - 75f, 500f, 150f).Contains(guiPosition));
        }

        private void OnGUI()
        {
            if (world == null) world = GetComponent<WorldPrototypeBootstrap>();
            if (gameSession == null) gameSession = GetComponent<PrototypeGameSession>();
            if (screenRouter == null) screenRouter = gameSession != null ? gameSession.Screens : GetComponent<PrototypeScreenRouter>();
            if (world == null || GUI.skin == null) return;
            EnsureStyles();
            if (panelStyle == null || titleStyle == null || bodyStyle == null ||
                buttonStyle == null || resourceStyle == null ||
                campaignControlStyle == null || diagnosticsStyle == null)
                return;

            PrototypeHudRects rects = PrototypeHudLayout.Current(showChronicle);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(rects.scale, rects.scale, 1f));
            float width = rects.width;
            float height = rects.height;

            GUI.Box(rects.topBar, GUIContent.none, panelStyle);
            if (showDiagnostics)
            {
                Rect diagnostics = rects.diagnosticsPanel;
                GUI.Box(diagnostics, GUIContent.none, panelStyle);
                GUI.Label(new Rect(diagnostics.x + 14f, diagnostics.y + 10f, diagnostics.width - 28f, 24f),
                    "CAMPAIGN INTEGRITY CHECK", titleStyle);
                GUI.Label(new Rect(diagnostics.x + 14f, diagnostics.y + 38f, diagnostics.width - 28f, 136f),
                    world.GetCampaignDiagnosticsSummary(), diagnosticsStyle);
            }
            // Travian-inspired resource strip: five readable stock/production cards.
            float controlLeft = width - 500f;
            string[] resourceCards = world.GetPrototypeResourceCardSummaries();
            float resourceAreaWidth = Mathf.Max(360f, controlLeft - 220f - 42f);
            float resourceGap = 5f;
            float resourceCardWidth = (resourceAreaWidth - resourceGap * 4f) / 5f;
            for (int resourceIndex = 0; resourceIndex < resourceCards.Length; resourceIndex++)
            {
                Rect resourceRect = new Rect(24f + resourceIndex * (resourceCardWidth + resourceGap),
                    16f, resourceCardWidth, 40f);
                GUI.Box(resourceRect, GUIContent.none, panelStyle);
                GUI.Label(new Rect(resourceRect.x + 3f, resourceRect.y + 2f,
                    resourceRect.width - 6f, resourceRect.height - 4f),
                    resourceCards[resourceIndex], resourceStyle);
            }
            if (screenRouter != null)
            {
                if (GUI.Button(new Rect(controlLeft - 190f, 20f, 90f, 30f),
                    screenRouter.IsDomestic ? "DOMESTIC *" : "DOMESTIC", campaignControlStyle))
                    screenRouter.ShowDomestic();
                if (GUI.Button(new Rect(controlLeft - 96f, 20f, 90f, 30f),
                    screenRouter.IsWorldMap ? "WORLD MAP *" : "WORLD MAP", campaignControlStyle))
                    screenRouter.ShowWorldMap();
            }
            if (GUI.Button(new Rect(controlLeft, 20f, 48f, 30f), "SAVE", campaignControlStyle))
                feedback = world.SavePrototypeWorld() ? "Campaign saved." : "Save failed; see Console.";
            if (GUI.Button(new Rect(controlLeft + 52f, 20f, 48f, 30f), "LOAD", campaignControlStyle))
            {
                bool loaded = world.LoadPrototypeWorld();
                feedback = loaded ? "Campaign loaded." : "Load failed; no valid save was restored.";
                if (loaded) Time.timeScale = world.IsCampaignRunning() ? selectedCampaignSpeed : 0f;
            }

            bool canPause = world.IsCampaignRunning();
            GUI.enabled = canPause;
            if (GUI.Button(new Rect(controlLeft + 104f, 20f, 40f, 30f),
                Mathf.Approximately(selectedCampaignSpeed, 1f) ? "1X*" : "1X", campaignControlStyle))
            {
                SetCampaignSpeed(1f);
            }
            if (GUI.Button(new Rect(controlLeft + 148f, 20f, 40f, 30f),
                Mathf.Approximately(selectedCampaignSpeed, 2f) ? "2X*" : "2X", campaignControlStyle))
            {
                SetCampaignSpeed(2f);
            }
            if (GUI.Button(new Rect(controlLeft + 192f, 20f, 40f, 30f),
                Mathf.Approximately(selectedCampaignSpeed, 3f) ? "3X*" : "3X", campaignControlStyle))
            {
                SetCampaignSpeed(3f);
            }
            if (GUI.Button(new Rect(controlLeft + 236f, 20f, 60f, 30f),
                Time.timeScale > 0f ? "PAUSE" : "RESUME", campaignControlStyle))
                Time.timeScale = Time.timeScale > 0f ? 0f : selectedCampaignSpeed;
            GUI.enabled = true;
            if (GUI.Button(new Rect(controlLeft + 302f, 20f, 54f, 30f),
                showDiagnostics ? "CLOSE" : "CHECK", campaignControlStyle))
                showDiagnostics = !showDiagnostics;
            if (GUI.Button(new Rect(controlLeft + 362f, 20f, 66f, 30f),
                showChronicle ? "HIDE LOG" : "CHRONICLE", campaignControlStyle))
                showChronicle = !showChronicle;
            if (GUI.Button(new Rect(controlLeft + 434f, 20f, 48f, 30f), "NEW", campaignControlStyle))
                confirmNewCampaign = true;

            bool domesticScreen = screenRouter == null || screenRouter.IsDomestic;
            if (domesticScreen)
            {
                float panelHeight = rects.settlementPanel.height;
                float panelWidth = rects.settlementPanel.width;
                float left = rects.settlementPanel.x;
                float top = rects.settlementPanel.y;
                GUI.Box(new Rect(left, top, panelWidth, panelHeight), GUIContent.none, panelStyle);
    
                GUI.Label(new Rect(left + 14, top + 8, panelWidth - 28, 24),
                    "VILLAGE OVERVIEW", titleStyle);
                GUI.Label(new Rect(left + 14, top + 34, panelWidth - 28, 60),
                    world.GetSelectedTerritorySummary(), bodyStyle);
    
                string owner = world.GetSelectedTerritoryFactionId();
                bool playerSettlement = owner == "PLAYER";
                float gap = 7f;
                float buttonWidth = (panelWidth - 28f - gap * 2f) / 3f;
                float buttonTop = top + 100f;
                for (int i = 0; i < FacilityNames.Length; i++)
                {
                    int level = world.GetSelectedFacilityLevel(i);
                    bool available = playerSettlement && level >= 0 && level < 5 &&
                        world.CanUpgradeSelectedSettlementFacility(i);
                    Eldoria.PrototypeResourceBundle cost;
                    int workHours;
                    bool hasTerms = Eldoria.PrototypeCampaignFacilityRules.TryGetTerms(i, out cost, out workHours);
                    string label = level < 0 ? FacilityNames[i] + "\nNO FACILITY" :
                        FacilityNames[i] + "  Lv." + level + "\nW" + (hasTerms ? cost.wood : 0) +
                        " S" + (hasTerms ? cost.stone : 0) + " I" + (hasTerms ? cost.iron : 0) +
                        " G" + (hasTerms ? cost.gold : 0) + "  |  " + (hasTerms ? workHours : 0) + "h";
                    int column = i % 3;
                    int row = i / 3;
                    bool selected = selectedFacilityIndex == i;
                    string selectionLabel = selected ? "SELECTED  |  " + label : label;
                    GUI.enabled = playerSettlement && level >= 0;
                    if (GUI.Button(new Rect(left + 14f + column * (buttonWidth + gap),
                        buttonTop + row * 46f, buttonWidth, 42f), selectionLabel, buttonStyle))
                    {
                        selectedFacilityIndex = i;
                        world.SetSelectedFacilityForPresentation(i);
                        feedback = FacilityNames[i] + " selected in the village.";
                    }
                    GUI.enabled = true;
                }
    
                int selectedLevel = world.GetSelectedFacilityLevel(selectedFacilityIndex);
                bool canUpgradeSelected = playerSettlement && selectedLevel >= 0 &&
                    selectedLevel < 5 && world.CanUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                string selectedFacilityLabel = selectedFacilityIndex >= 0 &&
                    selectedFacilityIndex < FacilityNames.Length
                    ? FacilityNames[selectedFacilityIndex] + "  Lv." + Mathf.Max(0, selectedLevel)
                    : "Choose a building to inspect its 3D model.";
                GUI.Label(new Rect(left + 14f, buttonTop + 91f, panelWidth - 270f, 30f),
                    "SELECTED BUILDING  " + selectedFacilityLabel, bodyStyle);
                GUI.enabled = canUpgradeSelected;
                if (GUI.Button(new Rect(left + panelWidth - 242f, buttonTop + 91f, 228f, 30f),
                    "QUEUE UPGRADE", campaignControlStyle))
                {
                    bool upgraded = world.TryUpgradeSelectedSettlementFacility(selectedFacilityIndex);
                    feedback = upgraded ? FacilityNames[selectedFacilityIndex] +
                        " construction queued." : "Construction order failed: check resources and queue capacity.";
                }
                GUI.enabled = true;

                int displayedConstructionHours = PrototypeCampaignFacilityRules.ConstructionWorkHours;
                string stateHint = !playerSettlement ? "Select a player-owned settlement to build." :
                    world.GetSelectedFacilityLevel(0) < 0 ? "This tile has no settlement." :
                    "Orders take " + displayedConstructionHours +
                    " campaign hours; production starts after completion.";
                float defenseTop = buttonTop + 128f;
                int wallLevel = world.GetSelectedWallLevel();
                int worksLevel = world.GetSelectedDefensiveBuildingLevel();
                bool canWall = playerSettlement && wallLevel >= 0 && wallLevel < 10 &&
                    world.CanUpgradeSelectedDefense(true);
                bool canWorks = playerSettlement && worksLevel >= 0 && worksLevel < 10 &&
                    world.CanUpgradeSelectedDefense(false);
                PrototypeResourceBundle wallCost;
                PrototypeResourceBundle worksCost;
                bool hasWallTerms = PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                    true, wallLevel, out wallCost);
                bool hasWorksTerms = PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms(
                    false, worksLevel, out worksCost);
                GUI.enabled = canWall;
                if (GUI.Button(new Rect(left + 14f, defenseTop, 220f, 48f),
                    "Fortify Walls  Lv." + Mathf.Max(0, wallLevel) + "\nW" +
                    (hasWallTerms ? wallCost.wood : 0) + " S" + (hasWallTerms ? wallCost.stone : 0) +
                    " I" + (hasWallTerms ? wallCost.iron : 0) + " G" + (hasWallTerms ? wallCost.gold : 0),
                    buttonStyle))
                {
                    bool upgraded = world.TryUpgradeSelectedDefense(true);
                    feedback = upgraded ? "Settlement walls fortified." : "Wall upgrade failed.";
                }
                GUI.enabled = canWorks;
                if (GUI.Button(new Rect(left + 242f, defenseTop, 220f, 48f),
                    "Defensive Works  Lv." + Mathf.Max(0, worksLevel) + "\nW" +
                    (hasWorksTerms ? worksCost.wood : 0) + " S" + (hasWorksTerms ? worksCost.stone : 0) +
                    " I" + (hasWorksTerms ? worksCost.iron : 0) + " G" + (hasWorksTerms ? worksCost.gold : 0),
                    buttonStyle))
                {
                    bool upgraded = world.TryUpgradeSelectedDefense(false);
                    feedback = upgraded ? "Defensive works improved." : "Defensive upgrade failed.";
                }
                GUI.enabled = true;
                GUI.Label(new Rect(left + 475f, defenseTop + 2f, panelWidth - 490f, 44f),
                    "Walls increase garrison protection. Defensive works improve the settlement's military infrastructure.",
                    bodyStyle);
                float garrisonTop = defenseTop + 55f;
                int spearmen = world.GetSelectedSettlementGarrisonSpearmen();
                int archers = world.GetSelectedSettlementGarrisonArchers();
                int capacity = world.GetSelectedSettlementGarrisonCapacity();
                GUI.Label(new Rect(left + 14f, garrisonTop, 250f, 30f),
                    "GARRISON  S " + Mathf.Max(0, spearmen) + "  A " + Mathf.Max(0, archers) +
                    " / " + capacity + "  |  upkeep " + (Mathf.Max(0, spearmen) + Mathf.Max(0, archers)) + "/h", bodyStyle);
                GUI.enabled = spearmen >= 0 && world.CanRecruitSelectedGarrison(false);
                if (GUI.Button(new Rect(left + 270f, garrisonTop, 180f, 34f), "Recruit Spearmen +" + world.GetSelectedGarrisonRecruitmentAmount(false), buttonStyle))
                {
                    int recruited;
                    feedback = world.TryRecruitSelectedGarrison(false, out recruited)
                        ? recruited + " spearmen recruited." : "Recruitment unavailable.";
                }
                GUI.enabled = archers >= 0 && world.CanRecruitSelectedGarrison(true);
                if (GUI.Button(new Rect(left + 458f, garrisonTop, 180f, 34f), "Recruit Archers +" + world.GetSelectedGarrisonRecruitmentAmount(true), buttonStyle))
                {
                    int recruited;
                    feedback = world.TryRecruitSelectedGarrison(true, out recruited)
                        ? recruited + " archers recruited." : "Recruitment unavailable.";
                }
                GUI.enabled = true;
                float queueTop = garrisonTop + 38f;
                GUI.Label(new Rect(left + 14f, queueTop, panelWidth - 28f, 50f),
                    world.GetSelectedConstructionQueueSummary(), bodyStyle);
                string transactionReceipt = gameSession == null
                    ? string.Empty : gameSession.LastResourceTransactionSummary;
                string commandStatus = feedback + (string.IsNullOrEmpty(transactionReceipt)
                    ? string.Empty : "  |  " + transactionReceipt);
                GUI.Label(new Rect(left + 14f, queueTop + 50f, panelWidth - 28f, 34f),
                    commandStatus + "  " + stateHint, bodyStyle);
                GUI.Label(new Rect(left + 14, top + panelHeight - 23f, panelWidth - 28, 18),
                    "MAP KEY: GOLD BORDER = YOUR REALM  |  CITY MARKER = SETTLEMENT  |  CLICK A TILE TO INSPECT.  Facility levels cap at 5.",
                    bodyStyle);
    
    
            }
            rects = PrototypeHudLayout.Current(showChronicle);
            if (domesticScreen) DrawCampaignCommandPanel(rects.commandPanel);
            if (showChronicle) DrawCampaignChroniclePanel(rects.chroniclePanel);
            if (confirmNewCampaign) DrawNewCampaignConfirmation(width, height);
            if (!world.IsCampaignRunning())
            {
                const float resultWidth = 520f;
                const float resultHeight = 116f;
                float resultLeft = (width - resultWidth) * 0.5f;
                float resultTop = (height - resultHeight) * 0.5f;
                GUI.Box(new Rect(resultLeft, resultTop, resultWidth, resultHeight),
                    GUIContent.none, panelStyle);
                GUI.Label(new Rect(resultLeft + 18f, resultTop + 12f,
                    resultWidth - 36f, 28f), "CAMPAIGN CONCLUDED", titleStyle);
                GUI.Label(new Rect(resultLeft + 18f, resultTop + 44f,
                    resultWidth - 36f, 58f), world.GetCampaignEndgameSummary(), bodyStyle);
            }
            GUI.matrix = previous;
        }

        private void DrawNewCampaignConfirmation(float width, float height)
        {
            const float modalWidth = 500f;
            const float modalHeight = 150f;
            float left = (width - modalWidth) * 0.5f;
            float top = (height - modalHeight) * 0.5f;
            GUI.Box(new Rect(left, top, modalWidth, modalHeight), GUIContent.none, panelStyle);
            GUI.Label(new Rect(left + 18f, top + 14f, modalWidth - 36f, 28f),
                "START A NEW CAMPAIGN?", titleStyle);
            GUI.Label(new Rect(left + 18f, top + 46f, modalWidth - 36f, 38f),
                "The current campaign in memory will be replaced. A new campaign save will be created.", bodyStyle);
            if (GUI.Button(new Rect(left + 18f, top + 98f, 220f, 36f), "CANCEL", campaignControlStyle))
                confirmNewCampaign = false;
            if (GUI.Button(new Rect(left + 260f, top + 98f, 222f, 36f), "CONFIRM NEW CAMPAIGN", campaignControlStyle))
            {
                confirmNewCampaign = false;
                world.Generate();
                Time.timeScale = selectedCampaignSpeed;
                feedback = world.SavePrototypeWorld()
                    ? "New campaign started and saved."
                    : "New campaign started, but saving failed; check Console before closing the game.";
            }
        }

        private void DrawCampaignChroniclePanel(Rect rect)
        {
            float panelWidth = rect.width;
            float left = rect.x;
            float top = rect.y;
            float panelHeight = rect.height;
            GUI.Box(new Rect(left, top, panelWidth, panelHeight), GUIContent.none, panelStyle);
            GUI.Label(new Rect(left + 12f, top + 8f, panelWidth - 24f, 24f),
                "CAMPAIGN CHRONICLE", titleStyle);

            IReadOnlyList<string> events = world.GetCampaignChronicle();
            if (events == null || events.Count == 0)
            {
                GUI.Label(new Rect(left + 12f, top + 38f, panelWidth - 24f, 22f),
                    "No campaign events recorded yet.", bodyStyle);
                return;
            }

            int visibleCount = Mathf.Min(events.Count,
                Mathf.Max(1, (int)((panelHeight - 40f) / 22f)));
            for (int i = 0; i < visibleCount; i++)
            {
                string entry = events[i] ?? string.Empty;
                GUI.Label(new Rect(left + 12f, top + 34f + i * 22f,
                    panelWidth - 24f, 21f), entry, bodyStyle);
            }
        }

        private static string GetPlayerRealmVassalSummary(
            PrototypeFactionHierarchy hierarchy, PrototypeFaction player, PrototypeFaction selected)
        {
            if (hierarchy == null || player == null) return "VASSALS  Political roster unavailable.";

            if (!string.IsNullOrEmpty(player.overlordId))
            {
                string policy = player.vassalTerms == null ? "UNKNOWN" :
                    player.vassalTerms.policy == PrototypeTributePolicy.Generous ? "GENEROUS 10%" :
                    player.vassalTerms.policy == PrototypeTributePolicy.Harsh ? "HARSH 35%" : "STANDARD 20%";
                int loyalty = hierarchy.GetVassalLoyalty("PLAYER");
                string state = GetVassalStateLabel(100 - loyalty);
                return "YOUR OVERLORD  " + player.overlordId + "  |  LOYALTY " + loyalty +
                    "  |  " + state + "  |  " + policy;
            }

            PrototypeRealmPoliticalSummary summary = hierarchy.GetRealmPoliticalSummary("PLAYER");
            string overview = "VASSALS " + summary.directVassalCount +
                "  |  AVG LOYALTY " + summary.averageVassalLoyalty +
                "  |  L" + summary.loyalVassalCount +
                " R" + summary.restlessVassalCount +
                " D" + summary.disloyalVassalCount +
                " B" + summary.rebelliousVassalCount;
            if (selected == null || selected.overlordId != "PLAYER" || selected.vassalTerms == null)
                return overview;

            int selectedLoyalty = hierarchy.GetVassalLoyalty(selected.factionId);
            string selectedPolicy = selected.vassalTerms.policy == PrototypeTributePolicy.Generous
                ? "GENEROUS 10%" : selected.vassalTerms.policy == PrototypeTributePolicy.Harsh
                    ? "HARSH 35%" : "STANDARD 20%";
            return overview + "\nTARGET " + selected.factionId + "  |  LOYALTY " +
                selectedLoyalty + "  |  " + GetVassalStateLabel(100 - selectedLoyalty) +
                "  |  " + selectedPolicy;
        }

        private static string GetVassalStateLabel(int discontent)
        {
            switch (PrototypeVassalRules.GetVassalState(discontent))
            {
                case PrototypeVassalState.Restless: return "RESTLESS";
                case PrototypeVassalState.Disloyal: return "DISLOYAL";
                case PrototypeVassalState.Rebellion: return "REBELLION";
                default: return "LOYAL";
            }
        }

        private void DrawCampaignCommandPanel(Rect rect)
        {
            float panelWidth = rect.width;
            float left = rect.x;
            float top = rect.y;
            float panelHeight = rect.height;
            GUI.Box(new Rect(left, top, panelWidth, panelHeight), GUIContent.none, panelStyle);
            GUI.Label(new Rect(left + 12f, top + 8f, panelWidth - 24f, 24f),
                "REALM COMMAND", titleStyle);

            string targetId = world.GetSelectedTerritoryFactionId();
            PrototypeFactionHierarchy hierarchy = world.GetFactionHierarchy();
            PrototypeFaction target = hierarchy == null ? null : hierarchy.Find(targetId);
            PrototypeFaction player = hierarchy == null ? null : hierarchy.Find("PLAYER");
            bool targetIsForeign = target != null && !target.isEliminated &&
                target.factionId != "PLAYER" && !world.IsPlayerRealmFaction(target.factionId) &&
                target.IsIndependent;
            bool atWar = targetIsForeign && world.IsPlayerAtWarWith(targetId);
            bool directVassal = target != null && target.overlordId == "PLAYER";
            GUI.Label(new Rect(left + 12f, top + 34f, panelWidth - 24f, 42f),
                "TARGET  " + (string.IsNullOrEmpty(targetId) ? "Select a territory" : targetId) +
                (target == null ? string.Empty : "  /  " + target.rank +
                    (target.isEliminated ? "  /  FALLEN" : string.Empty)) +
                "\nRELATION  " + (target == null ? "—" :
                    world.IsPlayerRealmFaction(targetId) ? "Your realm" :
                    atWar ? "AT WAR" : "Independent / Foreign"),
                bodyStyle);

            GUI.Label(new Rect(left + 12f, top + 78f, panelWidth - 24f, 58f),
                "REALM WAR  " + world.GetPlayerWarSummary() +
                "\nFRONT QUEUE  " + world.GetFactionWarQueueSummary("PLAYER") +
                "\n" + GetPlayerRealmVassalSummary(hierarchy, player, target),
                bodyStyle);
            GUI.Label(new Rect(left + 12f, top + 138f, panelWidth - 24f, 42f),
                world.GetSelectedFrontlineSummary(), bodyStyle);

            float gap = 6f;
            float buttonWidth = (panelWidth - 30f - gap) * 0.5f;
            float x1 = left + 12f;
            float x2 = x1 + buttonWidth + gap;
            float y = top + 184f;
            GUI.enabled = world.IsCampaignRunning() && targetIsForeign;
            if (GUI.Button(new Rect(x1, y, buttonWidth, 32f),
                atWar ? "BORDER PEACE" : "DECLARE WAR", campaignControlStyle))
            {
                string reason;
                bool ok = atWar
                    ? world.TryPlayerMakePeaceWithBorderTransfer(targetId, out reason)
                    : world.TryPlayerDeclareWar(targetId, out reason);
                feedback = ok
                    ? (atWar ? "Border peace concluded with " : "War declared against ") + targetId + "."
                    : reason;
            }
            GUI.enabled = world.IsCampaignRunning() && atWar;
            if (GUI.Button(new Rect(x2, y, buttonWidth, 32f), "OFFER PEACE", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerMakePeace(targetId, out reason);
                feedback = ok ? "Peace concluded with " + targetId + "." : reason;
            }

            y += 38f;
            GUI.enabled = world.IsCampaignRunning() && targetIsForeign && !atWar &&
                world.GetPlayerAdjacentFactionIds().Contains(targetId);
            if (GUI.Button(new Rect(x1, y, buttonWidth, 32f), "OFFER VASSALAGE", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerOfferVassalage(targetId, out reason);
                feedback = ok ? "Vassalage accepted: " + targetId + "." : reason;
            }
            GUI.enabled = world.IsCampaignRunning() && directVassal;
            if (GUI.Button(new Rect(x2, y, buttonWidth, 32f), "RELEASE VASSAL", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerReleaseVassal(targetId, out reason);
                feedback = ok ? targetId + " released." : reason;
            }

            y += 38f;
            bool playerIsVassal = player != null && !string.IsNullOrEmpty(player.overlordId);
            GUI.enabled = world.IsCampaignRunning() &&
                (playerIsVassal || (targetIsForeign && !atWar));
            if (GUI.Button(new Rect(x1, y, buttonWidth, 32f),
                playerIsVassal ? "DECLARE INDEPENDENCE" : "NON-AGGRESSION", campaignControlStyle))
            {
                string reason;
                bool ok = playerIsVassal
                    ? world.TryPlayerDeclareIndependence(out reason)
                    : world.TryPlayerOfferTreaty(targetId, PrototypeTreatyType.NonAggression, out reason);
                feedback = ok ? (playerIsVassal ? "Independence declared." :
                    "Non-aggression treaty: " + targetId + ".") : reason;
            }
            GUI.enabled = world.IsCampaignRunning() && targetIsForeign && !atWar;
            if (GUI.Button(new Rect(x2, y, buttonWidth, 32f), "TRADE PACT", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryPlayerOfferTreaty(targetId, PrototypeTreatyType.TradePact, out reason);
                feedback = ok ? "Trade pact: " + targetId + "." : reason;
            }
            GUI.enabled = true;

            y += 40f;
            GUI.Label(new Rect(x1, y, panelWidth - 24f, 34f),
                "AI ARMIES  " + world.GetCampaignArmySummary(), bodyStyle);
            y += 34f;
            string[] unitTypes = { "spearmen", "archers", "cavalry", "ram", "catapult" };
            string[] unitLabels = { "SPEARMEN +5", "ARCHERS +5", "CAVALRY +2", "RAM +1", "CATAPULT +1" };
            for (int i = 0; i < unitTypes.Length; i++)
            {
                int column = i % 2;
                int row = i / 2;
                GUI.enabled = world.IsCampaignRunning();
                if (GUI.Button(new Rect(column == 0 ? x1 : x2, y + row * 34f,
                    buttonWidth, 30f), unitLabels[i], campaignControlStyle))
                {
                    string reason;
                    bool ok = world.TryRecruitPlayerUnit(unitTypes[i], out reason);
                    feedback = reason;
                }
            }
            GUI.enabled = true;

            y += 104f; // three 34px unit-button rows; the old 94px step overlapped the last row
            GUI.enabled = world.IsCampaignRunning();
            if (GUI.Button(new Rect(x1, y, buttonWidth, 30f), "CLAIM FRONTIER", campaignControlStyle))
                feedback = world.TryPlayerClaimAdjacent() ? "Frontier tile claimed." :
                    "Claim failed: requires connected land and W10 F5 G5.";
            if (GUI.Button(new Rect(x2, y, buttonWidth, 30f), "FOUND SETTLEMENT", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryEstablishPlayerSettlement(out reason);
                feedback = reason;
            }
            y += 34f;
            GUI.enabled = world.IsCampaignRunning() && world.IsPlayerRealmFaction(targetId);
            if (GUI.Button(new Rect(x1, y, panelWidth - 24f, 30f), "MOVE FIELD ARMY TO SELECTED TILE", campaignControlStyle))
            {
                string reason;
                bool ok = world.TryMovePlayerArmyToSelectedTile(out reason);
                feedback = ok ? "Field army movement order issued." : reason;
            }
            GUI.enabled = true;

            if (Time.unscaledTime >= nextReconstructionRefreshTime)
            {
                reconstructableFactions.Clear();
                reconstructableFactions.AddRange(world.GetReconstructableFactionIds());
                nextReconstructionRefreshTime = Time.unscaledTime + 1f;
                if (reconstructionSelectionIndex >= reconstructableFactions.Count)
                    reconstructionSelectionIndex = Mathf.Max(0, reconstructableFactions.Count - 1);
            }
            // Follow the move button (it used to sit at a fixed offset on top of it) and
            // skip the block instead of drawing outside the panel when space runs out.
            float legacyLabelTop = y + 36f;
            if (legacyLabelTop + 56f > top + panelHeight - 6f) return;
            if (reconstructableFactions.Count > 0)
            {
                string legacyId = reconstructableFactions[reconstructionSelectionIndex];
                GUI.Label(new Rect(x1, legacyLabelTop, panelWidth - 24f, 22f),
                    "HISTORIC LEGACY  /  " + legacyId, bodyStyle);
                float legacyButtonTop = legacyLabelTop + 24f;
                GUI.enabled = reconstructableFactions.Count > 1;
                if (GUI.Button(new Rect(x1, legacyButtonTop, 42f, 30f), "<", campaignControlStyle))
                    reconstructionSelectionIndex = (reconstructionSelectionIndex +
                        reconstructableFactions.Count - 1) % reconstructableFactions.Count;
                if (GUI.Button(new Rect(x1 + 46f, legacyButtonTop, 42f, 30f), ">", campaignControlStyle))
                    reconstructionSelectionIndex = (reconstructionSelectionIndex + 1) %
                        reconstructableFactions.Count;
                GUI.enabled = world.IsCampaignRunning();
                if (GUI.Button(new Rect(x1 + 94f, legacyButtonTop, panelWidth - 118f, 30f),
                    "RECONSTRUCT FALLEN REALM", campaignControlStyle))
                {
                    string reason;
                    bool ok = world.TryReconstructFaction(legacyId, out reason);
                    feedback = reason;
                    nextReconstructionRefreshTime = 0f;
                }
                GUI.enabled = true;
            }
            else
            {
                GUI.Label(new Rect(x1, legacyLabelTop, panelWidth - 24f, 42f),
                    "HISTORIC LEGACY  /  No fallen realm currently has a valid neutral enclave.",
                    bodyStyle);
            }
        }
    }
}