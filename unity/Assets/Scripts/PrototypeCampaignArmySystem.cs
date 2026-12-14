using System;
using System.Collections.Generic;
using UnityEngine;

namespace Eldoria
{
    public enum PrototypeCampaignArmyOrder { Defend, March, Regroup, Occupy, Support }

    [Serializable]
    public sealed class PrototypeCampaignArmyState
    {
        public string factionId;
        public int tileX, tileZ;
        public string targetFactionId;
        public PrototypeCampaignArmyOrder order = PrototypeCampaignArmyOrder.Defend;
        public int cooldownUntilTurn;
        public int lastBattleTurn = -1;
    }

    [Serializable]
    public sealed class PrototypeVassalDispatch
    {
        public string factionId;
        public int spearmen, archers, cavalry, rams, catapults;
    }

    [Serializable]
    public sealed class PrototypeVassalDispatchRecord
    {
        public string factionId;
        public int spearmen, archers, cavalry, rams, catapults;
    }

    public struct PrototypeCampaignBattleResult
    {
        public string attackerId, defenderId, winner;
        public float attackerLoss, defenderLoss;
        public bool territoryCaptured;
        public int capturedX, capturedZ;
        public int supportingVassals;
    }

    /// <summary>
    /// Deterministic strategic movement and border battles for AI sovereign armies.
    /// Player field movement remains controlled by PrototypeArmyController.
    /// </summary>
    [Serializable]
    public sealed class PrototypeCampaignArmySystem
    {
        [SerializeField] private List<PrototypeCampaignArmyState> armies =
            new List<PrototypeCampaignArmyState>();

        public IReadOnlyList<PrototypeCampaignArmyState> Armies => armies;

        private struct VassalSupport
        {
            public PrototypeAiNationState nation;
            public PrototypeCampaignArmyState army;
            public float dispatchRate;
        }

        public void Initialize(PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory)
        {
            armies = new List<PrototypeCampaignArmyState>();
            if (hierarchy == null || territory == null) return;
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer) continue;
                PrototypeTerritoryTile capital = FindCapital(territory, faction.factionId);
                if (capital == null) continue;
                armies.Add(new PrototypeCampaignArmyState {
                    factionId=faction.factionId, tileX=capital.x, tileZ=capital.z,
                    targetFactionId=string.Empty, order=PrototypeCampaignArmyOrder.Defend,
                    cooldownUntilTurn=0, lastBattleTurn=-1
                });
            }
        }

        private static PrototypeTerritoryTile FindCapital(PrototypeTerritoryWorld territory, string factionId)
        {
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile != null && tile.isCapital && tile.ownerFactionId == factionId) return tile;
            }
            return null;
        }

        public PrototypeCampaignArmyState FindArmy(string factionId)
        {
            for (int i = 0; i < armies.Count; i++)
                if (armies[i] != null && armies[i].factionId == factionId) return armies[i];
            return null;
        }

        public List<PrototypeCampaignBattleResult> AdvanceHour(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, IReadOnlyList<PrototypeAiNationState> nations,
            PrototypeWarSystem wars, int currentTurn)
        {
            var battles = new List<PrototypeCampaignBattleResult>();
            if (hierarchy == null || territory == null || nations == null || wars == null) return battles;
            for (int i = 0; i < armies.Count; i++)
                if (armies[i] != null && armies[i].order == PrototypeCampaignArmyOrder.Support)
                    armies[i].order = PrototypeCampaignArmyOrder.Defend;
            for (int i = 0; i < wars.Wars.Count; i++)
            {
                PrototypeWarRecord war = wars.Wars[i];
                if (war == null || !war.isActive) continue;
                PrototypeFaction attackerFaction = hierarchy.Find(war.attackerId);
                PrototypeFaction defenderFaction = hierarchy.Find(war.defenderId);
                if (attackerFaction == null || defenderFaction == null ||
                    attackerFaction.isPlayer || defenderFaction.isPlayer) continue;
                PrototypeCampaignArmyState attackerArmy = FindArmy(war.attackerId);
                PrototypeCampaignArmyState defenderArmy = FindArmy(war.defenderId);
                PrototypeAiNationState attacker = FindNation(nations, war.attackerId);
                PrototypeAiNationState defender = FindNation(nations, war.defenderId);
                if (attackerArmy == null || defenderArmy == null || attacker == null || defender == null ||
                    currentTurn < attackerArmy.cooldownUntilTurn || currentTurn < defenderArmy.cooldownUntilTurn)
                    continue;

                int ax, az, dx, dz;
                if (!FindNearestBorderPair(territory, war.attackerId, war.defenderId,
                    attackerArmy, defenderArmy, out ax, out az, out dx, out dz))
                {
                    attackerArmy.order = PrototypeCampaignArmyOrder.Defend;
                    defenderArmy.order = PrototypeCampaignArmyOrder.Defend;
                    continue;
                }

                attackerArmy.targetFactionId = war.defenderId;
                defenderArmy.targetFactionId = war.attackerId;
                if (attackerArmy.tileX != ax || attackerArmy.tileZ != az)
                {
                    MoveOneStep(territory, attackerArmy, war.attackerId, ax, az);
                    attackerArmy.order = PrototypeCampaignArmyOrder.March;
                }
                if (defenderArmy.tileX != dx || defenderArmy.tileZ != dz)
                {
                    MoveOneStep(territory, defenderArmy, war.defenderId, dx, dz);
                    defenderArmy.order = PrototypeCampaignArmyOrder.March;
                }
                if (attackerArmy.tileX != ax || attackerArmy.tileZ != az ||
                    defenderArmy.tileX != dx || defenderArmy.tileZ != dz) continue;

                PrototypeTerritoryTile battleTile = territory.GetTile(dx, dz);
                string terrain = TerrainName(battleTile == null ? 0 : battleTile.terrainClass);
                var attackerForce = ToForce(attacker);
                var defenderForce = ToForce(defender);
                List<VassalSupport> attackerSupport = CollectVassalSupport(
                    hierarchy, nations, wars, war.attackerId, war.defenderId, currentTurn, territory.seed);
                List<VassalSupport> defenderSupport = CollectVassalSupport(
                    hierarchy, nations, wars, war.defenderId, war.attackerId, currentTurn, territory.seed);
                AddSupportForce(attackerForce, attackerSupport);
                AddSupportForce(defenderForce, defenderSupport);
                PrototypeCombatResult combat = PrototypeCombatRules.Resolve("assault",
                    attackerForce, defenderForce, 1, 1, 100, terrain, true);
                ApplyLoss(attacker, combat.attackerLoss);
                ApplyLoss(defender, combat.defenderLoss);
                ApplySupportLoss(attackerSupport, combat.attackerLoss);
                ApplySupportLoss(defenderSupport, combat.defenderLoss);
                int attackerSurvivors = attacker.MilitaryStrength + GetSupportStrength(attackerSupport);
                int defenderSurvivors = defender.MilitaryStrength + GetSupportStrength(defenderSupport);

                var result = new PrototypeCampaignBattleResult {
                    attackerId=war.attackerId, defenderId=war.defenderId, winner=combat.winner,
                    attackerLoss=combat.attackerLoss, defenderLoss=combat.defenderLoss,
                    supportingVassals=attackerSupport.Count + defenderSupport.Count,
                    capturedX=-1, capturedZ=-1
                };
                if (combat.winner == "attacker")
                    wars.AddWarScore(war.attackerId, war.defenderId, 10);
                else if (combat.winner == "defender")
                    wars.AddWarScore(war.defenderId, war.attackerId, 10);

                if (attackerSurvivors > 0 && defenderSurvivors <= 0)
                {
                    if (territory.TryTransferBorderTile(war.defenderId, war.attackerId, dx, dz))
                    {
                        attackerArmy.tileX = dx; attackerArmy.tileZ = dz;
                        attackerArmy.order = PrototypeCampaignArmyOrder.Occupy;
                        MoveArmyToNearestOwnedTile(territory, defenderArmy, war.defenderId, dx, dz);
                        result.territoryCaptured = true; result.capturedX = dx; result.capturedZ = dz;
                        PrototypeTerritoryTile captured = territory.GetTile(dx, dz);
                        if (captured != null && !string.IsNullOrEmpty(captured.settlementId)) attacker.prestige += 12;
                        UpdateTerritoryProgress(attacker, territory);
                        UpdateTerritoryProgress(defender, territory);
                    }
                }
                else if (defenderSurvivors > 0 && attackerSurvivors <= 0)
                {
                    if (territory.TryTransferBorderTile(war.attackerId, war.defenderId, ax, az))
                    {
                        defenderArmy.tileX = ax; defenderArmy.tileZ = az;
                        defenderArmy.order = PrototypeCampaignArmyOrder.Occupy;
                        MoveArmyToNearestOwnedTile(territory, attackerArmy, war.attackerId, ax, az);
                        result.territoryCaptured = true; result.capturedX = ax; result.capturedZ = az;
                        PrototypeTerritoryTile captured = territory.GetTile(ax, az);
                        if (captured != null && !string.IsNullOrEmpty(captured.settlementId)) defender.prestige += 12;
                        UpdateTerritoryProgress(attacker, territory);
                        UpdateTerritoryProgress(defender, territory);
                    }
                }
                else
                {
                    attackerArmy.order = PrototypeCampaignArmyOrder.Regroup;
                    defenderArmy.order = PrototypeCampaignArmyOrder.Regroup;
                }

                attackerArmy.lastBattleTurn = currentTurn;
                defenderArmy.lastBattleTurn = currentTurn;
                attackerArmy.cooldownUntilTurn = currentTurn + 2;
                defenderArmy.cooldownUntilTurn = currentTurn + 2;
                battles.Add(result);
            }
            return battles;
        }

        private static bool FindNearestBorderPair(PrototypeTerritoryWorld territory, string factionA,
            string factionB, PrototypeCampaignArmyState armyA, PrototypeCampaignArmyState armyB,
            out int ax, out int az, out int bx, out int bz)
        {
            ax = az = bx = bz = -1;
            int best = int.MaxValue;
            for (int z = 0; z < territory.height; z++)
            for (int x = 0; x < territory.width; x++)
            {
                PrototypeTerritoryTile a = territory.GetTile(x, z);
                if (a == null || a.ownerFactionId != factionA || a.isCapital) continue;
                TestBorderNeighbor(territory, x - 1, z, factionB, armyA, armyB, x, z, ref best, ref ax, ref az, ref bx, ref bz);
                TestBorderNeighbor(territory, x + 1, z, factionB, armyA, armyB, x, z, ref best, ref ax, ref az, ref bx, ref bz);
                TestBorderNeighbor(territory, x, z - 1, factionB, armyA, armyB, x, z, ref best, ref ax, ref az, ref bx, ref bz);
                TestBorderNeighbor(territory, x, z + 1, factionB, armyA, armyB, x, z, ref best, ref ax, ref az, ref bx, ref bz);
            }
            return best != int.MaxValue;
        }

        private static void TestBorderNeighbor(PrototypeTerritoryWorld territory, int x, int z,
            string factionB, PrototypeCampaignArmyState armyA, PrototypeCampaignArmyState armyB,
            int ownX, int ownZ, ref int best, ref int ax, ref int az, ref int bx, ref int bz)
        {
            PrototypeTerritoryTile b = territory.GetTile(x, z);
            if (b == null || b.ownerFactionId != factionB || b.isCapital) return;
            int distance = Mathf.Abs(ownX - armyA.tileX) + Mathf.Abs(ownZ - armyA.tileZ) +
                Mathf.Abs(x - armyB.tileX) + Mathf.Abs(z - armyB.tileZ);
            if (distance >= best) return;
            best = distance; ax = ownX; az = ownZ; bx = x; bz = z;
        }

        private static bool MoveOneStep(PrototypeTerritoryWorld territory, PrototypeCampaignArmyState army,
            string factionId, int targetX, int targetZ)
        {
            if (army.tileX == targetX && army.tileZ == targetZ) return true;
            PrototypeTerritoryTile startTile = territory.GetTile(army.tileX, army.tileZ);
            if (startTile == null || startTile.ownerFactionId != factionId)
                MoveArmyToNearestOwnedTile(territory, army, factionId, targetX, targetZ);
            int start = army.tileZ * territory.width + army.tileX;
            int target = targetZ * territory.width + targetX;
            var previous = new int[territory.width * territory.height];
            for (int i = 0; i < previous.Length; i++) previous[i] = -1;
            var queue = new Queue<int>();
            previous[start] = start; queue.Enqueue(start);
            while (queue.Count > 0 && previous[target] < 0)
            {
                int current = queue.Dequeue();
                int x = current % territory.width, z = current / territory.width;
                EnqueueOwned(territory, factionId, x - 1, z, current, previous, queue);
                EnqueueOwned(territory, factionId, x + 1, z, current, previous, queue);
                EnqueueOwned(territory, factionId, x, z - 1, current, previous, queue);
                EnqueueOwned(territory, factionId, x, z + 1, current, previous, queue);
            }
            if (previous[target] < 0) return false;
            int step = target;
            while (previous[step] != start && step != start) step = previous[step];
            army.tileX = step % territory.width; army.tileZ = step / territory.width;
            return true;
        }

        private static void EnqueueOwned(PrototypeTerritoryWorld territory, string factionId,
            int x, int z, int from, int[] previous, Queue<int> queue)
        {
            PrototypeTerritoryTile tile = territory.GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId) return;
            int index = z * territory.width + x;
            if (previous[index] >= 0) return;
            previous[index] = from; queue.Enqueue(index);
        }

        private static void MoveArmyToNearestOwnedTile(PrototypeTerritoryWorld territory,
            PrototypeCampaignArmyState army, string factionId, int nearX, int nearZ)
        {
            int best = int.MaxValue;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                int distance = Mathf.Abs(tile.x - nearX) + Mathf.Abs(tile.z - nearZ);
                if (distance >= best) continue;
                best = distance; army.tileX = tile.x; army.tileZ = tile.z;
            }
        }

        private List<VassalSupport> CollectVassalSupport(PrototypeFactionHierarchy hierarchy,
            IReadOnlyList<PrototypeAiNationState> nations, PrototypeWarSystem wars,
            string overlordId, string targetFactionId, int currentTurn, int worldSeed)
        {
            var support = new List<VassalSupport>();
            List<PrototypeFaction> vassals = hierarchy.GetDirectVassals(overlordId);
            for (int i = 0; i < vassals.Count; i++)
            {
                PrototypeFaction vassal = vassals[i];
                if (vassal == null || vassal.vassalTerms == null ||
                    wars.IsFactionAtWar(vassal.factionId)) continue;
                PrototypeVassalState loyalty = PrototypeVassalRules.GetVassalState(vassal.vassalTerms.discontent);
                if (loyalty == PrototypeVassalState.Disloyal || loyalty == PrototypeVassalState.Rebellion) continue;
                if (loyalty == PrototypeVassalState.Restless &&
                    DeterministicDispatchRoll(vassal.factionId, currentTurn, worldSeed) < 0.30f) continue;
                PrototypeAiNationState nation = FindNation(nations, vassal.factionId);
                if (nation == null || nation.MilitaryStrength <= 0) continue;
                float rate = PrototypeVassalRules.GetStrikeDispatchRate(vassal.vassalTerms.policy);
                if (rate <= 0f) continue;
                int dispatched = Mathf.FloorToInt(nation.spearmen * rate) +
                    Mathf.FloorToInt(nation.archers * rate) + Mathf.FloorToInt(nation.cavalry * rate) +
                    Mathf.FloorToInt(nation.rams * rate) + Mathf.FloorToInt(nation.catapults * rate);
                if (dispatched <= 0) continue;
                PrototypeCampaignArmyState supportArmy = FindArmy(vassal.factionId);
                if (supportArmy != null)
                {
                    supportArmy.order = PrototypeCampaignArmyOrder.Support;
                    supportArmy.targetFactionId = targetFactionId;
                }
                support.Add(new VassalSupport { nation=nation, army=supportArmy, dispatchRate=rate });
            }
            return support;
        }

        private static void AddSupportForce(PrototypeForce force, List<VassalSupport> support)
        {
            for (int i = 0; i < support.Count; i++)
            {
                PrototypeAiNationState n = support[i].nation;
                float rate = support[i].dispatchRate;
                force.spearman += Mathf.FloorToInt(n.spearmen * rate);
                force.archer += Mathf.FloorToInt(n.archers * rate);
                force.cavalry += Mathf.FloorToInt(n.cavalry * rate);
                force.ram += Mathf.FloorToInt(n.rams * rate);
                force.catapult += Mathf.FloorToInt(n.catapults * rate);
            }
        }

        private static void ApplySupportLoss(List<VassalSupport> support, float lossRatio)
        {
            lossRatio = Mathf.Clamp01(lossRatio);
            for (int i = 0; i < support.Count; i++)
            {
                PrototypeAiNationState n = support[i].nation;
                float rate = support[i].dispatchRate;
                int dispatchedSpears = Mathf.FloorToInt(n.spearmen * rate);
                int dispatchedArchers = Mathf.FloorToInt(n.archers * rate);
                int dispatchedCavalry = Mathf.FloorToInt(n.cavalry * rate);
                n.spearmen = Mathf.Max(0, n.spearmen - Mathf.RoundToInt(dispatchedSpears * lossRatio));
                n.archers = Mathf.Max(0, n.archers - Mathf.RoundToInt(dispatchedArchers * lossRatio));
                n.cavalry = Mathf.Max(0, n.cavalry - Mathf.RoundToInt(dispatchedCavalry * lossRatio));
                int dispatchedRams = Mathf.FloorToInt(n.rams * rate);
                int dispatchedCatapults = Mathf.FloorToInt(n.catapults * rate);
                n.rams = Mathf.Max(0, n.rams - Mathf.RoundToInt(dispatchedRams * lossRatio));
                n.catapults = Mathf.Max(0, n.catapults - Mathf.RoundToInt(dispatchedCatapults * lossRatio));
            }
        }

        private static int GetSupportStrength(List<VassalSupport> support)
        {
            int total = 0;
            for (int i = 0; i < support.Count; i++)
            {
                PrototypeAiNationState n = support[i].nation;
                float rate = support[i].dispatchRate;
                total += Mathf.FloorToInt(n.spearmen * rate) +
                    Mathf.FloorToInt(n.archers * rate) + Mathf.FloorToInt(n.cavalry * rate) * 2 +
                    Mathf.FloorToInt(n.rams * rate) * 2 + Mathf.FloorToInt(n.catapults * rate) * 3;
            }
            return total;
        }

        public PrototypeForce PrepareVassalStrike(PrototypeFactionHierarchy hierarchy,
            IReadOnlyList<PrototypeAiNationState> nations, PrototypeWarSystem wars,
            string overlordId, string targetFactionId, int currentTurn, int worldSeed,
            out List<PrototypeVassalDispatchRecord> dispatches)
        {
            dispatches = new List<PrototypeVassalDispatchRecord>();
            var combined = new PrototypeForce();
            if (hierarchy == null || nations == null || wars == null ||
                hierarchy.Find(overlordId) == null) return combined;
            List<PrototypeFaction> vassals = hierarchy.GetDirectVassals(overlordId);
            for (int i = 0; i < vassals.Count; i++)
            {
                PrototypeFaction vassal = vassals[i];
                if (vassal == null || vassal.vassalTerms == null ||
                    wars.IsFactionAtWar(vassal.factionId)) continue;
                PrototypeVassalState loyalty = PrototypeVassalRules.GetVassalState(vassal.vassalTerms.discontent);
                if (loyalty == PrototypeVassalState.Disloyal || loyalty == PrototypeVassalState.Rebellion) continue;
                if (loyalty == PrototypeVassalState.Restless &&
                    DeterministicDispatchRoll(vassal.factionId, currentTurn, worldSeed) < 0.30f) continue;
                PrototypeAiNationState nation = FindNation(nations, vassal.factionId);
                if (nation == null) continue;
                float rate = PrototypeVassalRules.GetStrikeDispatchRate(vassal.vassalTerms.policy);
                var record = new PrototypeVassalDispatchRecord {
                    factionId=vassal.factionId,
                    spearmen=Mathf.FloorToInt(nation.spearmen * rate),
                    archers=Mathf.FloorToInt(nation.archers * rate),
                    cavalry=Mathf.FloorToInt(nation.cavalry * rate),
                    rams=Mathf.FloorToInt(nation.rams * rate),
                    catapults=Mathf.FloorToInt(nation.catapults * rate)
                };
                if (record.spearmen + record.archers + record.cavalry +
                    record.rams + record.catapults <= 0) continue;
                combined.spearman += record.spearmen;
                combined.archer += record.archers;
                combined.cavalry += record.cavalry;
                combined.ram += record.rams;
                combined.catapult += record.catapults;
                dispatches.Add(record);
                PrototypeCampaignArmyState supportArmy = FindArmy(vassal.factionId);
                if (supportArmy != null)
                {
                    supportArmy.order = PrototypeCampaignArmyOrder.Support;
                    supportArmy.targetFactionId = targetFactionId;
                }
            }
            return combined;
        }

        public void ApplyVassalStrikeLosses(List<PrototypeVassalDispatchRecord> dispatches,
            IReadOnlyList<PrototypeAiNationState> nations, float lossRatio)
        {
            if (dispatches == null || nations == null) return;
            lossRatio = Mathf.Clamp01(lossRatio);
            for (int i = 0; i < dispatches.Count; i++)
            {
                PrototypeVassalDispatchRecord sent = dispatches[i];
                PrototypeAiNationState nation = FindNation(nations, sent.factionId);
                if (nation == null) continue;
                nation.spearmen = Mathf.Max(0, nation.spearmen - Mathf.RoundToInt(sent.spearmen * lossRatio));
                nation.archers = Mathf.Max(0, nation.archers - Mathf.RoundToInt(sent.archers * lossRatio));
                nation.cavalry = Mathf.Max(0, nation.cavalry - Mathf.RoundToInt(sent.cavalry * lossRatio));
                nation.rams = Mathf.Max(0, nation.rams - Mathf.RoundToInt(sent.rams * lossRatio));
                nation.catapults = Mathf.Max(0, nation.catapults - Mathf.RoundToInt(sent.catapults * lossRatio));
            }
        }

        private static float DeterministicDispatchRoll(string factionId, int turn, int seed)
        {
            unchecked
            {
                uint hash = (uint)seed;
                hash = hash * 16777619u ^ (uint)turn;
                if (factionId != null)
                    for (int i = 0; i < factionId.Length; i++) hash = hash * 16777619u ^ factionId[i];
                hash = hash * 16777619u ^ 0x51A7u;
                return (hash & 0x00FFFFFFu) / 16777216f;
            }
        }

        private static PrototypeAiNationState FindNation(IReadOnlyList<PrototypeAiNationState> nations, string id)
        {
            for (int i = 0; i < nations.Count; i++)
                if (nations[i] != null && nations[i].factionId == id) return nations[i];
            return null;
        }

        private static PrototypeForce ToForce(PrototypeAiNationState state)
        {
            return new PrototypeForce {
                spearman=state.spearmen, archer=state.archers, cavalry=state.cavalry,
                ram=state.rams, catapult=state.catapults
            };
        }

        private static void ApplyLoss(PrototypeAiNationState state, float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            state.spearmen = Mathf.Max(0, Mathf.RoundToInt(state.spearmen * (1f - ratio)));
            state.archers = Mathf.Max(0, Mathf.RoundToInt(state.archers * (1f - ratio)));
            state.cavalry = Mathf.Max(0, Mathf.RoundToInt(state.cavalry * (1f - ratio)));
            state.rams = Mathf.Max(0, Mathf.RoundToInt(state.rams * (1f - ratio)));
            state.catapults = Mathf.Max(0, Mathf.RoundToInt(state.catapults * (1f - ratio)));
        }

        private static void UpdateTerritoryProgress(PrototypeAiNationState state, PrototypeTerritoryWorld territory)
        {
            state.ownedTiles = territory.CountOwnedTiles(state.factionId);
            state.settlements = Mathf.Max(1, territory.CountOwnedSettlements(state.factionId));
            state.regions = Mathf.Max(1, territory.CountOwnedRegions(state.factionId));
            state.familyHeirlooms = territory.CountOwnedFamilyHeirlooms(state.factionId);
            state.imperialHeirlooms = territory.CountOwnedImperialHeirlooms(state.factionId);
        }

        private static string TerrainName(int terrainClass)
        {
            switch (terrainClass)
            {
                case 1: return "forest";
                case 2: return "highland";
                case 3: return "snow";
                default: return "plains";
            }
        }

        public void ReconcilePositions(PrototypeTerritoryWorld territory)
        {
            if (territory == null) return;
            for (int i = 0; i < armies.Count; i++)
            {
                PrototypeCampaignArmyState army = armies[i];
                if (army == null) continue;
                PrototypeTerritoryTile tile = territory.GetTile(army.tileX, army.tileZ);
                if (tile == null || tile.ownerFactionId != army.factionId)
                    MoveArmyToNearestOwnedTile(territory, army, army.factionId, army.tileX, army.tileZ);
            }
        }

        public List<PrototypeCampaignArmyState> CreateSaveCopy()
        {
            var copy = new List<PrototypeCampaignArmyState>(armies.Count);
            for (int i = 0; i < armies.Count; i++)
            {
                PrototypeCampaignArmyState a = armies[i];
                copy.Add(a == null ? null : new PrototypeCampaignArmyState {
                    factionId=a.factionId, tileX=a.tileX, tileZ=a.tileZ,
                    targetFactionId=a.targetFactionId, order=a.order,
                    cooldownUntilTurn=a.cooldownUntilTurn, lastBattleTurn=a.lastBattleTurn
                });
            }
            return copy;
        }

        public bool Restore(List<PrototypeCampaignArmyState> saved, PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory)
        {
            if (saved == null || hierarchy == null || territory == null ||
                saved.Count != hierarchy.Factions.Count - 1) return false;
            var ids = new HashSet<string>();
            var copy = new List<PrototypeCampaignArmyState>(saved.Count);
            for (int i = 0; i < saved.Count; i++)
            {
                PrototypeCampaignArmyState a = saved[i];
                PrototypeTerritoryTile tile = a == null ? null : territory.GetTile(a.tileX, a.tileZ);
                if (a == null || string.IsNullOrEmpty(a.factionId) || hierarchy.Find(a.factionId) == null ||
                    hierarchy.Find(a.factionId).isPlayer || !ids.Add(a.factionId) || tile == null ||
                    tile.ownerFactionId != a.factionId || a.cooldownUntilTurn < 0 || a.lastBattleTurn < -1 ||
                    !Enum.IsDefined(typeof(PrototypeCampaignArmyOrder), a.order) ||
                    (!string.IsNullOrEmpty(a.targetFactionId) && hierarchy.Find(a.targetFactionId) == null))
                    return false;
                copy.Add(new PrototypeCampaignArmyState {
                    factionId=a.factionId, tileX=a.tileX, tileZ=a.tileZ,
                    targetFactionId=a.targetFactionId, order=a.order,
                    cooldownUntilTurn=a.cooldownUntilTurn, lastBattleTurn=a.lastBattleTurn
                });
            }
            armies = copy;
            return true;
        }

        public string GetSummary()
        {
            int marching = 0, regrouping = 0, supporting = 0;
            for (int i = 0; i < armies.Count; i++)
            {
                if (armies[i] == null) continue;
                if (armies[i].order == PrototypeCampaignArmyOrder.March) marching++;
                if (armies[i].order == PrototypeCampaignArmyOrder.Regroup) regrouping++;
                if (armies[i].order == PrototypeCampaignArmyOrder.Support) supporting++;
            }
            return "AI ARMIES " + armies.Count + "  |  MARCHING " + marching + "  |  SUPPORTING " + supporting +
                "  |  REGROUPING " + regrouping;
        }
    }
}
