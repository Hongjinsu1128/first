using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Shared selection state for campaign screens. It is presentation state,
    /// deliberately excluded from campaign saves and simulation rules.
    /// </summary>
    public sealed class PrototypeCampaignSelectionState
    {
        public int TileX { get; private set; } = -1;
        public int TileZ { get; private set; } = -1;
        public string Summary { get; private set; } =
            "Click any land tile to inspect its realm and holdings.";

        public bool HasTile => TileX >= 0 && TileZ >= 0;

        public void SetCoordinates(int x, int z)
        {
            TileX = x;
            TileZ = z;
        }

        public void SetSummary(string summary)
        {
            Summary = summary ?? string.Empty;
        }

        public void SelectTile(int x, int z, string summary)
        {
            if (x < 0 || z < 0) return;
            SetCoordinates(x, z);
            SetSummary(summary);
        }

        public void Clear()
        {
            TileX = -1;
            TileZ = -1;
            Summary = "Click any land tile to inspect its realm and holdings.";
        }
    }

    /// <summary>
    /// Fractional player-economy carry between hourly ticks. Whole resource stocks
    /// remain in the bootstrap for serialized-scene compatibility; these transient
    /// remainders are owned by the live campaign session and copied to the same save fields.
    /// </summary>
    public sealed class PrototypePlayerEconomyState
    {
        private readonly float[] fractionalProduction = new float[5];
        private bool stocksInitialized;
        public bool StocksInitialized => stocksInitialized;
        public float[] FractionalProduction => fractionalProduction;
        public float FractionalFoodUpkeep { get; set; }
        public int FoodUpkeepPerHour { get; set; }

        public int Wood { get; set; } = 100;
        public int Stone { get; set; } = 80;
        public int Iron { get; set; } = 50;
        public int Food { get; set; } = 1000;
        public int Gold { get; set; } = 100;

        public void InitializeStocks(int wood, int stone, int iron, int food, int gold)
        {
            if (stocksInitialized) return;
            Wood = Mathf.Max(0, wood);
            Stone = Mathf.Max(0, stone);
            Iron = Mathf.Max(0, iron);
            Food = Mathf.Max(0, food);
            Gold = Mathf.Max(0, gold);
            stocksInitialized = true;
        }

        public void Reset()
        {
            for (int i = 0; i < fractionalProduction.Length; i++)
                fractionalProduction[i] = 0f;
            FractionalFoodUpkeep = 0f;
            FoodUpkeepPerHour = 0;
        }
    }

    /// <summary>
    /// Runtime session boundary shared by campaign screens. Existing simulation
    /// authorities remain in their established components during this migration;
    /// this object centralizes screen access and shared presentation selection.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeGameSession : MonoBehaviour
    {
        public WorldPrototypeBootstrap World { get; private set; }
        public PrototypeScreenRouter Screens { get; private set; }
        public PrototypeArmyController PlayerArmy { get; private set; }
        public PrototypeCampaignSelectionState Selection { get; } =
            new PrototypeCampaignSelectionState();
        public PrototypePlayerEconomyState PlayerEconomy { get; } =
            new PrototypePlayerEconomyState();

        // The fixed-hour accumulator belongs to the live campaign session, not
        // to the screen/bootstrap presenter. It is intentionally not serialized.
        private float campaignHourAccumulator;
        public float CampaignHourAccumulator => campaignHourAccumulator;
        public string LastResourceTransactionSummary { get; private set; } = string.Empty;

        private void RecordResourceTransaction(string label, int wood, int stone, int iron, int food, int gold)
        {
            LastResourceTransactionSummary = (string.IsNullOrEmpty(label) ? "Order" : label) +
                " cost: W" + wood + " S" + stone + " I" + iron + " F" + food + " G" + gold;
        }

        public bool TryConsumeCampaignHour(float elapsedSeconds, float hourDurationSeconds)
        {
            return PrototypeCampaignClock.TryConsumeHour(
                ref campaignHourAccumulator, elapsedSeconds, hourDurationSeconds);
        }

        public void ResetCampaignClock()
        {
            campaignHourAccumulator = 0f;
        }

        /// <summary>
        /// Executes a player command against a snapshot of the session-owned treasury.
        /// Resource balances are committed only after the canonical command succeeds.
        /// Player and AI continue to share PrototypeCampaignCommandExecutor rules.
        /// </summary>
        public bool TryExecutePlayerCommand(PrototypeCampaignCommand command,
            PrototypeForce force, PrototypeTerritoryWorld territoryWorld, int campaignTurn,
            out PrototypeTerritoryTile claimedTile, out PrototypeTerritoryTile upgradedTile,
            out string reason)
        {
            claimedTile = null;
            upgradedTile = null;
            reason = string.Empty;
            if (!PlayerEconomy.StocksInitialized)
            {
                reason = "Player economy is not initialized.";
                return false;
            }

            bool villageCost = command.type == PrototypeCampaignCommandType.EnqueueFacilityConstruction ||
                command.type == PrototypeCampaignCommandType.Recruit ||
                command.type == PrototypeCampaignCommandType.ClaimAdjacent ||
                command.type == PrototypeCampaignCommandType.FundSettlementProject;
            PrototypeTerritoryTile localSettlement = null;
            if (villageCost && territoryWorld != null)
                localSettlement = command.type == PrototypeCampaignCommandType.EnqueueFacilityConstruction ||
                    command.type == PrototypeCampaignCommandType.Recruit
                    ? territoryWorld.GetTile(command.settlementX, command.settlementZ)
                    : territoryWorld.GetFactionCapitalSettlement(command.actorFactionId);
            if (villageCost && (localSettlement == null || localSettlement.ownerFactionId != command.actorFactionId ||
                string.IsNullOrEmpty(localSettlement.settlementId)))
            {
                reason = "해당 명령을 실행할 마을을 찾을 수 없습니다.";
                return false;
            }

            var treasury = new PrototypeResourceBundle
            {
                wood = villageCost ? localSettlement.resourceWood : PlayerEconomy.Wood,
                stone = villageCost ? localSettlement.resourceStone : PlayerEconomy.Stone,
                iron = villageCost ? localSettlement.resourceIron : PlayerEconomy.Iron,
                food = villageCost ? localSettlement.resourceFood : PlayerEconomy.Food,
                gold = PlayerEconomy.Gold
            };
            int initialWood = treasury.wood, initialStone = treasury.stone,
                initialIron = treasury.iron, initialFood = treasury.food, initialGold = treasury.gold;
            if (!PrototypeCampaignCommandExecutor.TryExecute(command, treasury, force,
                territoryWorld, campaignTurn, out claimedTile, out upgradedTile, out reason))
                return false;

            int woodSpent = initialWood - treasury.wood;
            int stoneSpent = initialStone - treasury.stone;
            int ironSpent = initialIron - treasury.iron;
            int foodSpent = initialFood - treasury.food;
            int goldSpent = initialGold - treasury.gold;
            if (villageCost)
            {
                localSettlement.resourceWood = treasury.wood;
                localSettlement.resourceStone = treasury.stone;
                localSettlement.resourceIron = treasury.iron;
                localSettlement.resourceFood = treasury.food;
            }
            else
            {
                PlayerEconomy.Wood = treasury.wood;
                PlayerEconomy.Stone = treasury.stone;
                PlayerEconomy.Iron = treasury.iron;
                PlayerEconomy.Food = treasury.food;
            }
            PlayerEconomy.Gold = treasury.gold;
            if (woodSpent != 0 || stoneSpent != 0 || ironSpent != 0 ||
                foodSpent != 0 || goldSpent != 0)
                RecordResourceTransaction(command.type.ToString(), woodSpent, stoneSpent,
                    ironSpent, foodSpent, goldSpent);
            return true;
        }

        /// <summary>Charges a player treasury cost without allowing a negative balance.</summary>
        public bool TrySpendPlayerResources(PrototypeResourceBundle cost, out string reason, string transactionLabel = "Settlement order")
        {
            reason = string.Empty;
            if (cost == null || !PlayerEconomy.StocksInitialized)
            {
                reason = "Player economy is not initialized.";
                return false;
            }
            if (cost.wood < 0 || cost.stone < 0 || cost.iron < 0 ||
                cost.food < 0 || cost.gold < 0 ||
                PlayerEconomy.Wood < cost.wood || PlayerEconomy.Stone < cost.stone ||
                PlayerEconomy.Iron < cost.iron || PlayerEconomy.Food < cost.food ||
                PlayerEconomy.Gold < cost.gold)
            {
                reason = "Insufficient resources for this order.";
                return false;
            }
            PlayerEconomy.Wood -= cost.wood;
            PlayerEconomy.Stone -= cost.stone;
            PlayerEconomy.Iron -= cost.iron;
            PlayerEconomy.Food -= cost.food;
            PlayerEconomy.Gold -= cost.gold;
            RecordResourceTransaction(transactionLabel, cost.wood, cost.stone, cost.iron,
                cost.food, cost.gold);
            return true;
        }

        public bool IsCampaignRunning => World != null && World.IsCampaignRunning();
        public int CurrentTurn => World == null ? 0 : World.GetCurrentCampaignTurn();

        private void Awake()
        {
            World = GetComponent<WorldPrototypeBootstrap>();
            Screens = GetComponent<PrototypeScreenRouter>();
            if (Screens == null) Screens = gameObject.AddComponent<PrototypeScreenRouter>();
        }

        private void Start()
        {
            RefreshRuntimeReferences();
        }

        public void RefreshRuntimeReferences()
        {
            if (World == null) World = GetComponent<WorldPrototypeBootstrap>();
            // The GameObject owns exactly one canonical router. Re-resolve it even
            // when a stale reference was assigned during component initialization.
            Screens = GetComponent<PrototypeScreenRouter>();
            if (Screens == null) Screens = gameObject.AddComponent<PrototypeScreenRouter>();
            if (PlayerArmy == null) PlayerArmy = FindFirstObjectByType<PrototypeArmyController>();
        }
    }
}
