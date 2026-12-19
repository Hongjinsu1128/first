using UnityEngine;

namespace Eldoria.WorldPrototype
{
    public sealed partial class WorldPrototypeBootstrap
    {
        private Transform domesticVillagePreviewRoot;
        private string domesticVillagePreviewSignature = string.Empty;
        private bool domesticPresentationApplied;

        public void RefreshDomesticView()
        {
            RefreshDomesticPresentation();
        }

        public bool TryGetDomesticVillagePreviewPosition(out Vector3 position)
        {
            EnsureDomesticVillagePreview();
            position = domesticVillagePreviewRoot == null
                ? Vector3.zero : domesticVillagePreviewRoot.position + new Vector3(0f, 0.7f, 0f);
            return domesticVillagePreviewRoot != null;
        }

        private void RefreshDomesticPresentation()
        {
            PrototypeScreenRouter router = GetComponent<PrototypeScreenRouter>();
            bool domestic = router != null && router.IsDomestic;
            EnsureDomesticVillagePreview();
            string signature = GetDomesticVillagePreviewSignature();
            if (signature != domesticVillagePreviewSignature)
                RebuildDomesticVillagePreview(signature);

            bool modeChanged = domesticPresentationApplied != domestic;
            domesticPresentationApplied = domestic;
            // Re-apply visibility even when the screen mode is unchanged: Generate
            // and Load rebuild the strategic root while Domestic may already be open.
            if (generatedRoot != null && generatedRoot.gameObject.activeSelf == domestic)
                generatedRoot.gameObject.SetActive(!domestic);
            if (territoryBorderObject != null && territoryBorderObject.activeSelf == domestic)
                territoryBorderObject.SetActive(!domestic);
            if (selectedTerritoryOutline != null && selectedTerritoryOutline.activeSelf == domestic)
                selectedTerritoryOutline.SetActive(!domestic);
            if (domesticVillagePreviewRoot != null &&
                domesticVillagePreviewRoot.gameObject.activeSelf != domestic)
                domesticVillagePreviewRoot.gameObject.SetActive(domestic);

            if (domestic && modeChanged)
            {
                Vector3 focus;
                if (TryGetDomesticVillagePreviewPosition(out focus))
                {
                    StrategyCameraController cameraController =
                        FindFirstObjectByType<StrategyCameraController>();
                    if (cameraController != null) cameraController.EnterDomesticView(focus);
                }
            }
        }

        private void EnsureDomesticVillagePreview()
        {
            if (domesticVillagePreviewRoot == null)
            {
                domesticVillagePreviewRoot = new GameObject("Domestic Village Preview").transform;
                domesticVillagePreviewRoot.SetParent(transform, false);
                domesticVillagePreviewRoot.gameObject.SetActive(false);
                domesticVillagePreviewRoot.position = new Vector3(
                    mapSize * cellSize + 100f, 0f, 0f);
                RebuildDomesticVillagePreview(GetDomesticVillagePreviewSignature());
                return;
            }
            domesticVillagePreviewRoot.position = new Vector3(
                mapSize * cellSize + 100f, 0f, 0f);
        }

        private string GetDomesticVillagePreviewSignature()
        {
            PrototypeTerritoryTile tile = territoryWorld == null ||
                selectedTerritoryX < 0 || selectedTerritoryZ < 0
                ? null : territoryWorld.GetTile(selectedTerritoryX, selectedTerritoryZ);
            if (tile == null || string.IsNullOrEmpty(tile.settlementId))
                return "empty:" + seed + ":" + mapSize;
            return seed + ":" + tile.settlementId + ":" +
                tile.farmLevel + ":" + tile.lumberyardLevel + ":" +
                tile.quarryLevel + ":" + tile.mineLevel + ":" +
                tile.marketLevel + ":" + tile.pastureLevel + ":" +
                tile.barracksLevel + ":" + tile.cavalryStableLevel + ":" +
                tile.workshopLevel + ":" + tile.smithyLevel + ":" + tile.lordCastleLevel + ":" +
                (tile.constructionQueue == null ? 0 : tile.constructionQueue.Count);
        }

        private void RebuildDomesticVillagePreview(string signature)
        {
            if (domesticVillagePreviewRoot == null) return;
            for (int i = domesticVillagePreviewRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = domesticVillagePreviewRoot.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Plane,
                "Village Meadow", new Vector3(0f, -0.12f, 0f),
                new Vector3(5.2f, 1f, 4.2f), new Color(0.36f, 0.48f, 0.29f));
            CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cube,
                "Main Village Road", new Vector3(0f, 0.015f, 0f),
                new Vector3(2.2f, 0.035f, 34f), new Color(0.58f, 0.49f, 0.35f));
            CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cube,
                "Cross Village Road", new Vector3(0f, 0.02f, 0f),
                new Vector3(43f, 0.04f, 2.1f), new Color(0.58f, 0.49f, 0.35f));

            CreateDomesticBuilding("마을 회관", new Vector3(0f, 0.9f, 0f),
                new Vector3(5.0f, 1.8f, 4.4f), new Color(0.55f, 0.43f, 0.29f), true);
            CreateDomesticBuilding("주거 구역 A", new Vector3(-15f, 0.55f, -13f),
                new Vector3(3.5f, 1.1f, 3.2f), new Color(0.55f, 0.46f, 0.34f), false);
            CreateDomesticBuilding("주거 구역 B", new Vector3(15f, 0.55f, 13f),
                new Vector3(3.5f, 1.1f, 3.2f), new Color(0.55f, 0.46f, 0.34f), false);

            int[] levels = new int[11];
            for (int i = 0; i < levels.Length; i++) levels[i] = GetSelectedFacilityLevel(i);
            Vector3[] locations =
            {
                new Vector3(-14f, 0.55f, -3f),
                new Vector3(-14f, 0.55f, 8f),
                new Vector3(14f, 0.55f, -3f),
                new Vector3(14f, 0.55f, 8f),
                new Vector3(-5f, 0.55f, 14f),
                new Vector3(5f, 0.55f, -14f),
                new Vector3(-23f, 0.55f, -8f),
                new Vector3(23f, 0.55f, 8f),
                new Vector3(23f, 0.55f, -10f),
                new Vector3(-23f, 0.55f, 10f),
                new Vector3(0f, 0.65f, -25f)
            };
            Color[] colors =
            {
                new Color(0.72f, 0.61f, 0.37f), new Color(0.47f, 0.34f, 0.22f),
                new Color(0.55f, 0.55f, 0.52f), new Color(0.42f, 0.43f, 0.45f),
                new Color(0.63f, 0.48f, 0.30f), new Color(0.60f, 0.54f, 0.37f),
                new Color(0.60f, 0.39f, 0.25f), new Color(0.58f, 0.47f, 0.30f),
                new Color(0.48f, 0.42f, 0.36f), new Color(0.55f, 0.55f, 0.58f),
                new Color(0.67f, 0.57f, 0.36f)
            };
            for (int i = 0; i < levels.Length; i++)
            {
                CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cube,
                    "Facility Plot " + i, locations[i] + new Vector3(0f, -0.34f, 0f),
                    new Vector3(7.2f, 0.08f, 6.0f), new Color(0.43f, 0.39f, 0.29f));
                if (levels[i] <= 0) continue;
                float height = 1.0f + Mathf.Clamp(levels[i], 0, 5) * 0.28f;
                float width = 2.2f + Mathf.Clamp(levels[i], 0, 5) * 0.12f;
                bool landmark = i == 10;
                CreateDomesticBuilding(FacilityNamesForPreview(i) + " Lv." + levels[i],
                    locations[i] + new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(width, height, width * 0.9f), colors[i], landmark);
            }

            // Small tree clusters frame the settlement without covering its buildings.
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 22f, 0f,
                    Mathf.Sin(angle) * 18f);
                CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cylinder,
                    "Village Tree Trunk " + i, p + new Vector3(0f, 0.7f, 0f),
                    new Vector3(0.22f, 0.7f, 0.22f), new Color(0.30f, 0.22f, 0.15f));
                CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Sphere,
                    "Village Tree Crown " + i, p + new Vector3(0f, 1.9f, 0f),
                    new Vector3(1.8f, 2.2f, 1.8f), new Color(0.20f, 0.36f, 0.19f));
            }
            domesticVillagePreviewSignature = signature;
        }

        private static string FacilityNamesForPreview(int facilityType)
        {
            switch (facilityType)
            {
                case 0: return "농장";
                case 1: return "벌목장";
                case 2: return "채석장";
                case 3: return "광산";
                case 4: return "시장";
                case 5: return "목장";
                case 6: return "병영";
                case 7: return "기병대";
                case 8: return "공방";
                case 9: return "대장간";
                default: return "영주성";
            }
        }

        private void CreateDomesticBuilding(string objectName, Vector3 position,
            Vector3 size, Color wallColor, bool landmark)
        {
            CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cube,
                objectName + " Body", position, size, wallColor);
            Color roofColor = landmark
                ? new Color(0.32f, 0.22f, 0.18f)
                : new Color(0.38f, 0.24f, 0.18f);
            Transform roof = CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cube,
                objectName + " Roof", position + new Vector3(0f, size.y * 0.62f, 0f),
                new Vector3(size.x * 1.12f, size.y * 0.22f, size.z * 1.12f), roofColor);
            roof.localRotation = Quaternion.Euler(0f, 45f, 0f);
            if (landmark)
            {
                CreatePrimitive(domesticVillagePreviewRoot, PrimitiveType.Cube,
                    objectName + " Tower", position + new Vector3(0f, size.y + 1.2f, 0f),
                    new Vector3(1.0f, 2.4f, 1.0f), new Color(0.68f, 0.58f, 0.39f));
            }
        }
    }
}