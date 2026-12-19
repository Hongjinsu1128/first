using System;
using System.Diagnostics;
using System.Collections.Generic;
using Eldoria.WorldPrototype;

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
    public sealed class PrototypeVassalDispatchRecord
    {
        public string factionId;
        public int spearmen, archers, cavalry, rams, catapults;
        public int foodCost;
        public int casualties;
    }

    public struct PrototypeCampaignBattleResult
    {
        public string attackerId, defenderId, winner;
        public float attackerLoss, defenderLoss;
        public bool territoryCaptured;
        public bool playerArmyEngaged;
        public int capturedX, capturedZ;
        public int supportingVassals;
        public int vassalFoodSpent;
        public int vassalCasualties;
        public string supportingVassalIds;
        public int garrisonCasualties, garrisonSurvivors;
        public int siegeWallDamage, siegeBuildingDamage;
        public bool armyRetreated;
    }

    /// <summary>
    /// Deterministic strategic movement and border battles for AI faction armies.
    /// Independent sovereigns conduct campaign fronts; subordinate armies retain
    /// their own identity and can be temporarily dispatched as vassal support.
    /// Player field movement remains controlled by PrototypeArmyController.
    /// </summary>
    [Serializable]
    public sealed class PrototypeCampaignArmySystem
    {
        public List<PrototypeCampaignArmyState> armies =
            new List<PrototypeCampaignArmyState>();

        public IReadOnlyList<PrototypeCampaignArmyState> Armies => armies;

        public void Initialize(PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory)
        {
            armies = new List<PrototypeCampaignArmyState>();
            if (hierarchy == null || territory == null) return;
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated) continue;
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

        public bool RemoveArmy(string factionId)
        {
            int index = armies.FindIndex(a => a != null && a.factionId == factionId);
            if (index < 0) return false;
            armies.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// Restores the campaign field-army record for a legitimately reconstructed
        /// sovereign. Existing records are kept idempotently and never duplicated.
        /// </summary>
        public bool TryRestoreReconstructedFactionArmy(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, string factionId)
        {
            PrototypeFaction faction = hierarchy == null ? null : hierarchy.Find(factionId);
            if (faction == null || faction.isPlayer || faction.isEliminated ||
                territory == null || territory.IsFactionEliminated(factionId)) return false;

            PrototypeCampaignArmyState existing = FindArmy(factionId);
            if (existing != null)
            {
                PrototypeTerritoryTile stationed = territory.GetTile(existing.tileX, existing.tileZ);
                if (stationed != null && stationed.ownerFactionId == factionId) return true;
                PrototypeTerritoryTile recovery = FindCapital(territory, factionId);
                if (recovery == null)
                {
                    for (int i = 0; i < territory.tiles.Count; i++)
                        if (territory.tiles[i] != null &&
                            territory.tiles[i].ownerFactionId == factionId)
                        { recovery = territory.tiles[i]; break; }
                }
                if (recovery == null) return false;
                existing.tileX = recovery.x;
                existing.tileZ = recovery.z;
                existing.targetFactionId = string.Empty;
                existing.order = PrototypeCampaignArmyOrder.Defend;
                existing.cooldownUntilTurn = PrototypeMathf.Max(0, territory.turn);
                existing.lastBattleTurn = -1;
                return true;
            }

            PrototypeTerritoryTile anchor = FindCapital(territory, factionId);
            if (anchor == null)
            {
                for (int i = 0; i < territory.tiles.Count; i++)
                    if (territory.tiles[i] != null &&
                        territory.tiles[i].ownerFactionId == factionId)
                    { anchor = territory.tiles[i]; break; }
            }
            if (anchor == null) return false;
            armies.Add(new PrototypeCampaignArmyState {
                factionId=factionId, tileX=anchor.x, tileZ=anchor.z,
                targetFactionId=string.Empty, order=PrototypeCampaignArmyOrder.Defend,
                cooldownUntilTurn=PrototypeMathf.Max(0, territory.turn), lastBattleTurn=-1
            });
            return true;
        }

        public void RetreatArmyFromCapturedTile(PrototypeTerritoryWorld territory,
            PrototypeFactionHierarchy hierarchy, string factionId, int capturedX, int capturedZ)
        {
            if (territory == null || hierarchy == null || string.IsNullOrEmpty(factionId)) return;
            string sovereignId = hierarchy.GetPoliticalRoot(factionId);
            if (string.IsNullOrEmpty(sovereignId)) return;
            // The sovereign's field army may stand on land owned by any member of
            // its realm. A captured vassal tile must therefore displace the
            // sovereign army, not the vassal's separately retained home army.
            PrototypeCampaignArmyState army = FindArmy(sovereignId);
            if (army == null) return;
            PrototypeTerritoryTile currentTile = territory.GetTile(army.tileX, army.tileZ);
            string currentOwnerRoot = currentTile == null || string.IsNullOrEmpty(currentTile.ownerFactionId)
                ? string.Empty : hierarchy.GetPoliticalRoot(currentTile.ownerFactionId);
            // A frontier capture must not teleport an army stationed elsewhere
            // inside the same political realm.
            if (currentOwnerRoot == sovereignId) return;
            MoveArmyToNearestRealmTile(territory, hierarchy, army, sovereignId, capturedX, capturedZ);
            int retreatTurn = PrototypeMathf.Max(0, territory.turn);
            army.order = PrototypeCampaignArmyOrder.Regroup;
            army.lastBattleTurn = retreatTurn;
            army.cooldownUntilTurn = PrototypeMathf.Max(army.cooldownUntilTurn,
                AddCampaignTurns(retreatTurn, GetPostBattleRecoveryCooldown(0f, 0)));
        }

        private static void MoveArmyToNearestRealmTile(PrototypeTerritoryWorld territory,
            PrototypeFactionHierarchy hierarchy, PrototypeCampaignArmyState army,
            string sovereignId, int nearX, int nearZ)
        {
            int bestDistance = int.MaxValue;
            int bestIndex = int.MaxValue;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || string.IsNullOrEmpty(tile.ownerFactionId) ||
                    hierarchy.GetPoliticalRoot(tile.ownerFactionId) != sovereignId) continue;
                int distance = PrototypeMathf.Abs(tile.x - nearX) + PrototypeMathf.Abs(tile.z - nearZ);
                if (distance > bestDistance || (distance == bestDistance && i >= bestIndex)) continue;
                bestDistance = distance;
                bestIndex = i;
                army.tileX = tile.x;
                army.tileZ = tile.z;
            }
        }

        public PrototypeCampaignArmyState FindArmy(string factionId)
        {
            for (int i = 0; i < armies.Count; i++)
                if (armies[i] != null && armies[i].factionId == factionId) return armies[i];
            return null;
        }

        /// <summary>
        /// Resolves a territory-owning vassal to the sovereign field army that
        /// commands the realm's external war front.
        /// </summary>
        public PrototypeCampaignArmyState FindArmyForPoliticalFaction(
            PrototypeFactionHierarchy hierarchy, string factionId)
        {
            if (hierarchy == null || string.IsNullOrEmpty(factionId)) return null;
            string sovereignId = hierarchy.GetPoliticalRoot(factionId);
            return string.IsNullOrEmpty(sovereignId) ? null : FindArmy(sovereignId);
        }

        public bool IsArmyAvailableForBattle(PrototypeFactionHierarchy hierarchy,
            string factionId, int tileX, int tileZ, int currentTurn)
        {
            PrototypeCampaignArmyState army = FindArmyForPoliticalFaction(hierarchy, factionId);
            if (army == null || currentTurn < army.cooldownUntilTurn) return false;
            return PrototypeMathf.Abs(army.tileX - tileX) + PrototypeMathf.Abs(army.tileZ - tileZ) <= 1;
        }

        private void ReconcileArmyRoster(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, PrototypeWarSystem wars, int currentTurn)
        {
            var seenFactionIds = new HashSet<string>();
            for (int i = armies.Count - 1; i >= 0; i--)
            {
                PrototypeCampaignArmyState army = armies[i];
                PrototypeFaction faction = army == null ? null : hierarchy.Find(army.factionId);
                if (faction == null || faction.isPlayer || faction.isEliminated ||
                    !seenFactionIds.Add(army.factionId))
                {
                    armies.RemoveAt(i);
                    continue;
                }
                bool ownsTerritory = false;
                for (int tileIndex = 0; tileIndex < territory.tiles.Count; tileIndex++)
                    if (territory.tiles[tileIndex] != null &&
                        territory.tiles[tileIndex].ownerFactionId == army.factionId)
                    { ownsTerritory = true; break; }
                if (!ownsTerritory)
                {
                    armies.RemoveAt(i);
                    continue;
                }
                if (wars == null || wars.GetActiveWarForFaction(hierarchy,
                    army.factionId) == null)
                {
                    army.targetFactionId = string.Empty;
                    army.order = PrototypeCampaignArmyOrder.Defend;
                    army.cooldownUntilTurn = PrototypeMathf.Min(army.cooldownUntilTurn, currentTurn);
                    PrototypeTerritoryTile currentTile = territory.GetTile(army.tileX, army.tileZ);
                    if (!IsValidArmyStationing(hierarchy, army, currentTile))
                    {
                        if (hierarchy.IsSovereign(army.factionId))
                            MoveArmyToNearestRealmTile(territory, hierarchy, army,
                                army.factionId, army.tileX, army.tileZ);
                        else
                            MoveArmyToNearestOwnedTile(territory, army, army.factionId,
                                army.tileX, army.tileZ);
                    }
                }
            }
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated ||
                    FindArmy(faction.factionId) != null) continue;
                PrototypeTerritoryTile anchor = FindCapital(territory, faction.factionId);
                if (anchor == null)
                {
                    for (int t = 0; t < territory.tiles.Count; t++)
                    {
                        PrototypeTerritoryTile tile = territory.tiles[t];
                        if (tile != null && tile.ownerFactionId == faction.factionId)
                        { anchor = tile; break; }
                    }
                }
                if (anchor == null) continue;
                armies.Add(new PrototypeCampaignArmyState {
                    factionId=faction.factionId, tileX=anchor.x, tileZ=anchor.z,
                    targetFactionId=string.Empty, order=PrototypeCampaignArmyOrder.Defend,
                    cooldownUntilTurn=currentTurn, lastBattleTurn=-1
                });
            }
            ReconcilePoliticalOrders(hierarchy, wars, currentTurn);
        }

        /// <summary>
        /// Removes stale sovereign-war targets after vassalage, release, elimination,
        /// or peace. A vassal keeps its own army record, but cannot retain a sovereign
        /// campaign target or an order to fight another member of its realm.
        /// </summary>
        public void ReconcilePoliticalOrders(PrototypeFactionHierarchy hierarchy,
            PrototypeWarSystem wars, int currentTurn)
        {
            if (hierarchy == null) return;
            for (int i = 0; i < armies.Count; i++)
            {
                PrototypeCampaignArmyState army = armies[i];
                if (army == null) continue;
                if (string.IsNullOrEmpty(army.targetFactionId)) continue;

                bool validTarget = hierarchy.IsSovereign(army.factionId) &&
                    hierarchy.IsSovereign(army.targetFactionId) &&
                    !hierarchy.AreInSameRealm(army.factionId, army.targetFactionId);
                PrototypeWarRecord primaryWar = validTarget && wars != null
                    ? wars.GetActiveWarForFaction(hierarchy, army.factionId) : null;
                bool isPrimaryWarTarget = primaryWar != null &&
                    ((primaryWar.attackerId == army.factionId &&
                      primaryWar.defenderId == army.targetFactionId) ||
                     (primaryWar.defenderId == army.factionId &&
                      primaryWar.attackerId == army.targetFactionId));
                if (isPrimaryWarTarget &&
                    wars.GetActiveWarForFaction(hierarchy, army.targetFactionId) != primaryWar)
                    isPrimaryWarTarget = false;
                // Queued wars remain active in the diplomacy ledger, but armies may
                // only march on the primary front of both sovereigns.
                if (isPrimaryWarTarget) continue;

                army.targetFactionId = string.Empty;
                army.order = PrototypeCampaignArmyOrder.Defend;
                army.cooldownUntilTurn = PrototypeMathf.Min(army.cooldownUntilTurn,
                    PrototypeMathf.Max(0, currentTurn));
            }
        }

        public List<string> GetArmyIntegrityIssues(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory)
        {
            var issues = new List<string>();
            if (hierarchy == null || territory == null)
            {
                issues.Add("Campaign army validation requires hierarchy and territory.");
                return issues;
            }
            var seen = new HashSet<string>();
            for (int i = 0; i < armies.Count; i++)
            {
                PrototypeCampaignArmyState army = armies[i];
                if (army == null)
                {
                    issues.Add("Campaign army entry " + i + " is null.");
                    continue;
                }
                if (string.IsNullOrEmpty(army.factionId) || !seen.Add(army.factionId))
                    issues.Add("Campaign army faction ID is empty or duplicated: " +
                        (army.factionId ?? "<null>") + ".");
                PrototypeFaction faction = hierarchy.Find(army.factionId);
                if (faction == null || faction.isPlayer || faction.isEliminated)
                    issues.Add(army.factionId + " has a campaign army without a living faction.");
                if (army.cooldownUntilTurn < 0 || army.lastBattleTurn < -1 ||
                    (army.lastBattleTurn >= 0 && army.cooldownUntilTurn < army.lastBattleTurn) ||
                    !Enum.IsDefined(typeof(PrototypeCampaignArmyOrder), army.order))
                    issues.Add(army.factionId + " has invalid campaign army timing or order state.");
                if (!string.IsNullOrEmpty(army.targetFactionId))
                {
                    PrototypeFaction target = hierarchy.Find(army.targetFactionId);
                    if (target == null || target.isEliminated || !target.IsIndependent ||
                        hierarchy.AreInSameRealm(army.factionId, target.factionId))
                        issues.Add(army.factionId + " has an invalid campaign army target.");
                }
                PrototypeTerritoryTile tile = territory.GetTile(army.tileX, army.tileZ);
                if (!IsValidArmyStationing(hierarchy, army, tile))
                    issues.Add(army.factionId + " campaign army is not stationed within its permitted realm territory.");
            }
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated ||
                    FindArmy(faction.factionId) != null) continue;
                bool ownsTerritory = false;
                for (int t = 0; t < territory.tiles.Count; t++)
                    if (territory.tiles[t] != null &&
                        territory.tiles[t].ownerFactionId == faction.factionId)
                    { ownsTerritory = true; break; }
                if (ownsTerritory)
                    issues.Add(faction.factionId + " owns territory but has no campaign army record.");
            }
            return issues;
        }

        public List<PrototypeCampaignBattleResult> AdvanceHour(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, IReadOnlyList<PrototypeAiNationState> nations,
            PrototypeWarSystem wars, int currentTurn, PrototypeDiplomacySystem diplomacy = null)
        {
            var battles = new List<PrototypeCampaignBattleResult>();
            if (hierarchy == null || territory == null || nations == null || wars == null) return battles;
            ReconcileArmyRoster(hierarchy, territory, wars, currentTurn);
            for (int i = 0; i < armies.Count; i++)
                if (armies[i] != null && armies[i].order == PrototypeCampaignArmyOrder.Support)
                    armies[i].order = PrototypeCampaignArmyOrder.Defend;
            for (int i = 0; i < wars.Wars.Count; i++)
            {
                PrototypeWarRecord war = wars.Wars[i];
                if (war == null || !war.isActive) continue;
                if (wars.GetActiveWarForFaction(hierarchy, war.attackerId) != war ||
                    wars.GetActiveWarForFaction(hierarchy, war.defenderId) != war) continue;
                PrototypeFaction attackerFaction = hierarchy.Find(war.attackerId);
                PrototypeFaction defenderFaction = hierarchy.Find(war.defenderId);
                if (attackerFaction == null || defenderFaction == null ||
                    attackerFaction.isPlayer || defenderFaction.isPlayer ||
                    attackerFaction.isEliminated || defenderFaction.isEliminated) continue;
                PrototypeCampaignArmyState attackerArmy = FindArmy(war.attackerId);
                PrototypeCampaignArmyState defenderArmy = FindArmy(war.defenderId);
                PrototypeAiNationState attacker = FindNation(nations, war.attackerId);
                PrototypeAiNationState defender = FindNation(nations, war.defenderId);
                if (attackerArmy == null || defenderArmy == null || attacker == null || defender == null)
                    continue;

                int ax, az, dx, dz;
                if (!FindNearestBorderPair(territory, war.attackerId, war.defenderId,
                    attackerArmy, defenderArmy, attacker, out ax, out az, out dx, out dz))
                {
                    attackerArmy.order = PrototypeCampaignArmyOrder.Defend;
                    defenderArmy.order = PrototypeCampaignArmyOrder.Defend;
                    continue;
                }

                attackerArmy.targetFactionId = war.defenderId;
                defenderArmy.targetFactionId = war.attackerId;
                if (currentTurn >= attackerArmy.cooldownUntilTurn &&
                    (attackerArmy.tileX != ax || attackerArmy.tileZ != az))
                {
                    MoveOneStep(territory, attackerArmy, war.attackerId, ax, az);
                    attackerArmy.order = PrototypeCampaignArmyOrder.March;
                }
                if (currentTurn >= defenderArmy.cooldownUntilTurn &&
                    (defenderArmy.tileX != dx || defenderArmy.tileZ != dz))
                {
                    MoveOneStep(territory, defenderArmy, war.defenderId, dx, dz);
                    defenderArmy.order = PrototypeCampaignArmyOrder.March;
                }
                if (attackerArmy.tileX != ax || attackerArmy.tileZ != az ||
                    defenderArmy.tileX != dx || defenderArmy.tileZ != dz ||
                    currentTurn < attackerArmy.cooldownUntilTurn ||
                    currentTurn < defenderArmy.cooldownUntilTurn) continue;

                PrototypeTerritoryTile battleTile = territory.GetTile(dx, dz);
                if (battleTile == null) continue;
                List<PrototypeVassalDispatchRecord> attackerDispatches, defenderDispatches;
                PrototypeForce attackerSupport = PrepareVassalStrike(hierarchy, nations, wars,
                    war.attackerId, war.defenderId, currentTurn, territory.seed, out attackerDispatches);
                PrototypeForce defenderSupport = PrepareVassalStrike(hierarchy, nations, wars,
                    war.defenderId, war.attackerId, currentTurn, territory.seed, out defenderDispatches);
                int attackingPower = SaturatingAdd(attacker.MilitaryStrength, GetForceStrength(attackerSupport));
                int defendingPower = SaturatingAdd(
                    SaturatingAdd(defender.MilitaryStrength, GetForceStrength(defenderSupport)),
                    GetGarrisonStrength(battleTile));
                long attackingSiege = (long)Math.Max(0, attacker.rams) +
                    Math.Max(0, attacker.catapults) + Math.Max(0, attackerSupport.ram) +
                    Math.Max(0, attackerSupport.catapult);
                bool hasAttackingSiege = attackingSiege > 0L;
                bool severelyOutmatched = attackingPower < PrototypeCampaignBalanceSettings.Current.aiArmyRetreatMinimumPower &&
                    (long)attackingPower * 100L < (long)defendingPower * PrototypeCampaignBalanceSettings.Current.aiArmyRetreatPowerRatioPercent;
                bool unpreparedForSiege = battleTile.wallLevel >= PrototypeCampaignBalanceSettings.Current.aiArmySiegePreparedWallLevel &&
                    !hasAttackingSiege &&
                    (long)attackingPower * 100L < (long)defendingPower * PrototypeCampaignBalanceSettings.Current.aiArmySiegePreparedPowerRatioPercent;
                if (severelyOutmatched || unpreparedForSiege)
                {
                    RetreatToSafeSettlement(territory, attackerArmy, war.attackerId);
                    attackerArmy.order = PrototypeCampaignArmyOrder.Regroup;
                    attackerArmy.cooldownUntilTurn = AddCampaignTurns(currentTurn, unpreparedForSiege ? PrototypeCampaignBalanceSettings.Current.aiArmyRetreatCooldownUnprepared : PrototypeCampaignBalanceSettings.Current.aiArmyRetreatCooldownOutmatched);
                    attackerArmy.lastBattleTurn = currentTurn;
                    battles.Add(new PrototypeCampaignBattleResult {
                        attackerId=war.attackerId, defenderId=war.defenderId,
                        winner="retreated", armyRetreated=true,
                        capturedX=-1, capturedZ=-1
                    });
                    continue;
                }
                string terrain = TerrainName(battleTile.terrainClass);
                var attackerForce = ToForce(attacker);
                var defenderForce = ToForce(defender);
                defenderForce.spearman = SaturatingAdd(Math.Max(0, defenderForce.spearman),
                    Math.Max(0, battleTile.garrisonSpearmen));
                defenderForce.archer = SaturatingAdd(Math.Max(0, defenderForce.archer),
                    Math.Max(0, battleTile.garrisonArchers));
                AddForce(attackerForce, attackerSupport);
                AddForce(defenderForce, defenderSupport);
                PrototypeCombatResult combat = PrototypeCombatRules.Resolve("assault",
                    attackerForce, defenderForce, battleTile.wallLevel, battleTile.buildingLevel,
                    battleTile.loyalty, terrain,
                    GetGarrisonStrength(battleTile) > 0);
                ApplyLoss(attacker, combat.attackerLoss);
                ApplyLoss(defender, combat.defenderLoss);
                int attackerVassalCasualties = ApplyVassalStrikeLosses(attackerDispatches, nations,
                    hierarchy, combat.attackerLoss);
                int defenderVassalCasualties = ApplyVassalStrikeLosses(defenderDispatches, nations,
                    hierarchy, combat.defenderLoss);
                int garrisonBefore = GetGarrisonStrength(battleTile);
                battleTile.garrisonSpearmen = PrototypeMathf.FloorToInt(
                    battleTile.garrisonSpearmen * (1f - combat.defenderLoss));
                battleTile.garrisonArchers = PrototypeMathf.FloorToInt(
                    battleTile.garrisonArchers * (1f - combat.defenderLoss));
                int siegeWallDamage = GetSiegeWallDamage(attacker, attackerDispatches,
                    combat.attackerLoss);
                int siegeBuildingDamage = GetSiegeBuildingDamage(attacker, attackerDispatches,
                    combat.attackerLoss);
                int totalSiegeWallDamage = SaturatingAdd(combat.wallReduction, siegeWallDamage);
                int totalSiegeBuildingDamage = SaturatingAdd(combat.buildingDamage, siegeBuildingDamage);
                battleTile.wallLevel = PrototypeMathf.Max(0, battleTile.wallLevel -
                    totalSiegeWallDamage);
                battleTile.buildingLevel = PrototypeMathf.Max(0, battleTile.buildingLevel -
                    totalSiegeBuildingDamage);
                battleTile.loyalty = PrototypeMathf.Clamp(battleTile.loyalty + combat.loyaltyDelta, 0, 100);
                int attackerSurvivors = SaturatingAdd(attacker.MilitaryStrength,
                    GetDispatchSurvivorStrength(attackerDispatches, combat.attackerLoss));
                int defenderSurvivors = SaturatingAdd(
                    SaturatingAdd(defender.MilitaryStrength,
                        GetDispatchSurvivorStrength(defenderDispatches, combat.defenderLoss)),
                    GetGarrisonStrength(battleTile));

                var result = new PrototypeCampaignBattleResult {
                    attackerId=war.attackerId, defenderId=war.defenderId, winner=combat.winner,
                    attackerLoss=combat.attackerLoss, defenderLoss=combat.defenderLoss,
                    supportingVassals=SaturatingAdd(attackerDispatches.Count, defenderDispatches.Count),
                    vassalFoodSpent=SaturatingAdd(GetDispatchFoodCost(attackerDispatches),
                        GetDispatchFoodCost(defenderDispatches)),
                    vassalCasualties=SaturatingAdd(attackerVassalCasualties, defenderVassalCasualties),
                    supportingVassalIds=GetDispatchFactionIds(attackerDispatches) +
                        (attackerDispatches.Count > 0 && defenderDispatches.Count > 0 ? ", " : string.Empty) +
                        GetDispatchFactionIds(defenderDispatches),
                    garrisonCasualties=PrototypeMathf.Max(0, garrisonBefore -
                        battleTile.garrisonSpearmen - battleTile.garrisonArchers),
                    garrisonSurvivors=GetGarrisonStrength(battleTile),
                    siegeWallDamage=totalSiegeWallDamage, siegeBuildingDamage=totalSiegeBuildingDamage,
                    capturedX=-1, capturedZ=-1
                };
                if (combat.winner == "attacker")
                    wars.AddWarScore(war.attackerId, war.defenderId, 10);
                else if (combat.winner == "defender")
                    wars.AddWarScore(war.defenderId, war.attackerId, PrototypeCampaignBalanceSettings.Current.campaignBattleVictoryWarScore);
                else
                    wars.AddWarScore(war.attackerId, war.defenderId, 0);

                if (combat.captured && attackerSurvivors > 0 && defenderSurvivors <= 0)
                {
                    bool defenderEliminated;
                    if (TryCaptureTile(territory, war.defenderId, war.attackerId, dx, dz, out defenderEliminated))
                    {
                        attackerArmy.tileX = dx; attackerArmy.tileZ = dz;
                        attackerArmy.order = PrototypeCampaignArmyOrder.Occupy;
                        result.territoryCaptured = true; result.capturedX = dx; result.capturedZ = dz;
                        PrototypeTerritoryTile captured = territory.GetTile(dx, dz);
                        wars.AddTerritorialWarScore(war.attackerId, war.defenderId, GetCaptureWarScore(captured));
                        if (captured != null && !string.IsNullOrEmpty(captured.settlementId)) attacker.prestige = SaturatingAdd(attacker.prestige, PrototypeCampaignBalanceSettings.Current.campaignSettlementCapturePrestigeReward);
                        if (defenderEliminated)
                            FinalizeFactionElimination(hierarchy, territory, wars, diplomacy,
                                war.defenderId, currentTurn);
                        else MoveArmyToNearestOwnedTile(territory, defenderArmy, war.defenderId, dx, dz);
                        UpdateTerritoryProgress(attacker, territory);
                        UpdateTerritoryProgress(defender, territory);
                    }
                }
                else if (defenderSurvivors > 0 && attackerSurvivors <= 0)
                {
                    bool attackerEliminated;
                    if (TryCaptureTile(territory, war.attackerId, war.defenderId, ax, az, out attackerEliminated))
                    {
                        defenderArmy.tileX = ax; defenderArmy.tileZ = az;
                        defenderArmy.order = PrototypeCampaignArmyOrder.Occupy;
                        result.territoryCaptured = true; result.capturedX = ax; result.capturedZ = az;
                        PrototypeTerritoryTile captured = territory.GetTile(ax, az);
                        wars.AddTerritorialWarScore(war.defenderId, war.attackerId, GetCaptureWarScore(captured));
                        if (captured != null && !string.IsNullOrEmpty(captured.settlementId)) defender.prestige = SaturatingAdd(defender.prestige, PrototypeCampaignBalanceSettings.Current.campaignSettlementCapturePrestigeReward);
                        if (attackerEliminated)
                            FinalizeFactionElimination(hierarchy, territory, wars, diplomacy,
                                war.attackerId, currentTurn);
                        else MoveArmyToNearestOwnedTile(territory, attackerArmy, war.attackerId, ax, az);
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
                attackerArmy.cooldownUntilTurn = AddCampaignTurns(currentTurn,
                    GetPostBattleRecoveryCooldown(combat.attackerLoss, totalSiegeWallDamage + totalSiegeBuildingDamage));
                defenderArmy.cooldownUntilTurn = AddCampaignTurns(currentTurn,
                    GetPostBattleRecoveryCooldown(combat.defenderLoss, 0));
                battles.Add(result);
            }
            return battles;
        }

        /// <summary>
        /// Returns whether a tile borders any holding inside a sovereign's political realm.
        /// </summary>
        public static bool IsTileBorderingPoliticalRealm(
            PrototypeTerritoryWorld territory, PrototypeFactionHierarchy hierarchy,
            string realmRootId, int x, int z)
        {
            if (territory == null || hierarchy == null) return false;
            PrototypeTerritoryTile neighbor = territory.GetTile(x - 1, z);
            if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == realmRootId)
                return true;
            neighbor = territory.GetTile(x + 1, z);
            if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == realmRootId)
                return true;
            neighbor = territory.GetTile(x, z - 1);
            if (neighbor != null && hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == realmRootId)
                return true;
            neighbor = territory.GetTile(x, z + 1);
            return neighbor != null &&
                hierarchy.GetPoliticalRoot(neighbor.ownerFactionId) == realmRootId;
        }

        /// <summary>
        /// Mobilizes the defender's field army when the player opens a sovereign war.
        /// AI-vs-AI fronts are advanced by AdvanceHour; player-offensive fronts need
        /// this separate response because the player's army is controlled in world space.
        /// </summary>
        public void MobilizeAgainstPlayer(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, IReadOnlyList<PrototypeAiNationState> nations,
            PrototypeWarSystem wars, int currentTurn)
        {
            if (hierarchy == null || territory == null || nations == null || wars == null)
                return;

            for (int i = 0; i < wars.Wars.Count; i++)
            {
                PrototypeWarRecord war = wars.Wars[i];
                if (war == null || !war.isActive || war.attackerId != "PLAYER" ||
                    war.defenderId == "PLAYER" ||
                    wars.GetActiveWarForFaction(hierarchy, "PLAYER") != war ||
                    wars.GetActiveWarForFaction(hierarchy, war.defenderId) != war)
                    continue;

                PrototypeFaction defender = hierarchy.Find(war.defenderId);
                PrototypeAiNationState defenderNation = FindNation(nations, war.defenderId);
                PrototypeCampaignArmyState army = FindArmy(war.defenderId);
                if (defender == null || defender.isEliminated || !defender.IsIndependent ||
                    defenderNation == null || army == null) continue;

                int targetX = -1, targetZ = -1, bestScore = int.MaxValue;
                int ownedTiles = territory.CountOwnedTiles(war.defenderId);
                for (int z = 0; z < territory.height; z++)
                for (int x = 0; x < territory.width; x++)
                {
                    PrototypeTerritoryTile tile = territory.GetTile(x, z);
                    if (tile == null || tile.ownerFactionId != war.defenderId ||
                        (tile.isCapital && ownedTiles > 1) ||
                        !IsTileBorderingPoliticalRealm(territory, hierarchy,
                            "PLAYER", x, z))
                        continue;

                    int distance = PrototypeMathf.Abs(army.tileX - x) + PrototypeMathf.Abs(army.tileZ - z);
                    int strategicValue = (string.IsNullOrEmpty(tile.settlementId) ? 0 : PrototypeCampaignBalanceSettings.Current.aiTargetSettlementValue) +
                        PrototypeMathf.Clamp(tile.settlementTier, 0, 4) * PrototypeCampaignBalanceSettings.Current.aiTargetTierWeight +
                        (tile.isCapital ? PrototypeCampaignBalanceSettings.Current.aiTargetCapitalValue : 0);
                    int score = distance * PrototypeCampaignBalanceSettings.Current.aiTargetDistanceWeight - strategicValue;
                    if (score > bestScore ||
                        (score == bestScore && (z > targetZ ||
                         (z == targetZ && x >= targetX)))) continue;
                    bestScore = score;
                    targetX = x;
                    targetZ = z;
                }

                if (targetX < 0)
                {
                    army.targetFactionId = string.Empty;
                    army.order = PrototypeCampaignArmyOrder.Defend;
                    continue;
                }

                army.targetFactionId = "PLAYER";
                if (currentTurn < army.cooldownUntilTurn)
                {
                    army.order = PrototypeCampaignArmyOrder.Regroup;
                    continue;
                }
                if (army.tileX == targetX && army.tileZ == targetZ)
                {
                    army.order = PrototypeCampaignArmyOrder.Defend;
                    continue;
                }

                if (MoveOneStep(territory, army, war.defenderId, targetX, targetZ))
                    army.order = PrototypeCampaignArmyOrder.March;
                else
                    army.order = PrototypeCampaignArmyOrder.Defend;
            }
        }

        public List<PrototypeCampaignBattleResult> AdvancePlayerDefenseHour(
            PrototypeFactionHierarchy hierarchy, PrototypeTerritoryWorld territory,
            IReadOnlyList<PrototypeAiNationState> nations, PrototypeWarSystem wars,
            int currentTurn, PrototypeForce playerForce, int playerTileX, int playerTileZ,
            PrototypeDiplomacySystem diplomacy = null)
        {
            var battles = new List<PrototypeCampaignBattleResult>();
            if (hierarchy == null || territory == null || nations == null || wars == null ||
                territory.IsFactionEliminated("PLAYER")) return battles;
            PrototypeFaction player = hierarchy.Find("PLAYER");
            if (player == null || player.isEliminated) return battles;
            var playerPosition = new PrototypeCampaignArmyState {
                factionId="PLAYER",
                tileX=PrototypeMathf.Clamp(playerTileX, 0, territory.width - 1),
                tileZ=PrototypeMathf.Clamp(playerTileZ, 0, territory.height - 1)
            };

            for (int i = 0; i < wars.Wars.Count; i++)
            {
                PrototypeWarRecord war = wars.Wars[i];
                if (war == null || !war.isActive || war.defenderId != "PLAYER") continue;
                if (wars.GetActiveWarForFaction(hierarchy, war.attackerId) != war ||
                    wars.GetActiveWarForFaction(hierarchy, "PLAYER") != war) continue;
                PrototypeFaction attackerFaction = hierarchy.Find(war.attackerId);
                if (attackerFaction == null || attackerFaction.isPlayer || attackerFaction.isEliminated) continue;
                PrototypeCampaignArmyState attackerArmy = FindArmy(war.attackerId);
                PrototypeAiNationState attacker = FindNation(nations, war.attackerId);
                if (attackerArmy == null || attacker == null ||
                    currentTurn < attackerArmy.cooldownUntilTurn) continue;

                int ax, az, px, pz;
                string defenderTileFactionId;
                if (!FindNearestBorderPairAgainstRealm(territory, hierarchy, war.attackerId,
                    "PLAYER", attackerArmy, playerPosition, attacker,
                    out ax, out az, out px, out pz, out defenderTileFactionId)) continue;
                attackerArmy.targetFactionId = "PLAYER";
                attackerArmy.order = PrototypeCampaignArmyOrder.March;
                if (attackerArmy.tileX != ax || attackerArmy.tileZ != az)
                {
                    if (!MoveOneStep(territory, attackerArmy, war.attackerId, ax, az))
                    {
                        attackerArmy.order = PrototypeCampaignArmyOrder.Defend;
                        continue;
                    }
                    attackerArmy.order = PrototypeCampaignArmyOrder.March;
                }
                // Resolve an assault only after the field army physically reaches its frontier.
                if (attackerArmy.tileX != ax || attackerArmy.tileZ != az) continue;

                PrototypeTerritoryTile playerBorder = territory.GetTile(px, pz);
                if (playerBorder == null || playerBorder.ownerFactionId != defenderTileFactionId ||
                    hierarchy.GetPoliticalRoot(playerBorder.ownerFactionId) != "PLAYER") continue;
                int playerDistance = PrototypeMathf.Abs(playerPosition.tileX - px) +
                    PrototypeMathf.Abs(playerPosition.tileZ - pz);
                bool fieldArmyEngaged = playerForce != null && playerForce.Total > 0 && playerDistance <= PrototypeCampaignBalanceSettings.Current.aiPlayerBattleEngagementDistance;
                var result = new PrototypeCampaignBattleResult {
                    attackerId=war.attackerId, defenderId="PLAYER",
                    capturedX=-1, capturedZ=-1, playerArmyEngaged=fieldArmyEngaged
                };

                PrototypeForce defenderForce = fieldArmyEngaged
                    ? new PrototypeForce {
                        spearman=playerForce.spearman + playerBorder.garrisonSpearmen,
                        archer=playerForce.archer + playerBorder.garrisonArchers,
                        cavalry=playerForce.cavalry, ram=playerForce.ram, catapult=playerForce.catapult
                    }
                    : new PrototypeForce {
                        spearman=playerBorder.garrisonSpearmen,
                        archer=playerBorder.garrisonArchers
                    };

                int garrisonBefore = playerBorder.garrisonSpearmen + playerBorder.garrisonArchers;
                List<PrototypeVassalDispatchRecord> playerDispatches;
                PrototypeForce playerVassalSupport = PrepareVassalStrike(hierarchy, nations, wars,
                    "PLAYER", war.attackerId, currentTurn, territory.seed, out playerDispatches);
                AddForce(defenderForce, playerVassalSupport);
                result.supportingVassals = playerDispatches.Count;
                result.vassalFoodSpent = GetDispatchFoodCost(playerDispatches);
                result.supportingVassalIds = GetDispatchFactionIds(playerDispatches);
                string terrain = TerrainName(playerBorder.terrainClass);
                PrototypeForce attackerForce = ToForce(attacker);
                List<PrototypeVassalDispatchRecord> attackerDispatches;
                PrototypeForce attackerVassalSupport = PrepareVassalStrike(hierarchy, nations, wars,
                    war.attackerId, "PLAYER", currentTurn, territory.seed, out attackerDispatches);
                AddForce(attackerForce, attackerVassalSupport);
                result.supportingVassals += attackerDispatches.Count;
                result.vassalFoodSpent += GetDispatchFoodCost(attackerDispatches);
                string attackerVassalIds = GetDispatchFactionIds(attackerDispatches);
                if (!string.IsNullOrEmpty(attackerVassalIds))
                    result.supportingVassalIds = string.IsNullOrEmpty(result.supportingVassalIds)
                        ? attackerVassalIds : result.supportingVassalIds + ", " + attackerVassalIds;
                PrototypeCombatResult combat = PrototypeCombatRules.Resolve("assault",
                    attackerForce, defenderForce, playerBorder.wallLevel,
                    playerBorder.buildingLevel, playerBorder.loyalty, terrain,
                    playerBorder.garrisonSpearmen + playerBorder.garrisonArchers > 0);
                ApplyLoss(attacker, combat.attackerLoss);
                result.vassalCasualties = ApplyVassalStrikeLosses(attackerDispatches, nations,
                    hierarchy, combat.attackerLoss);
                result.vassalCasualties += ApplyVassalStrikeLosses(playerDispatches, nations,
                    hierarchy, combat.defenderLoss);
                defenderForce.ApplyLoss(combat.defenderLoss);
                result.winner = combat.winner;
                result.attackerLoss = combat.attackerLoss;
                result.defenderLoss = combat.defenderLoss;

                playerBorder.garrisonSpearmen = PrototypeMathf.FloorToInt(
                    playerBorder.garrisonSpearmen * (1f - combat.defenderLoss));
                playerBorder.garrisonArchers = PrototypeMathf.FloorToInt(
                    playerBorder.garrisonArchers * (1f - combat.defenderLoss));
                int siegeWallDamage = GetSiegeWallDamage(attacker, attackerDispatches,
                    combat.attackerLoss);
                int siegeBuildingDamage = GetSiegeBuildingDamage(attacker, attackerDispatches,
                    combat.attackerLoss);
                int totalSiegeWallDamage = SaturatingAdd(combat.wallReduction, siegeWallDamage);
                int totalSiegeBuildingDamage = SaturatingAdd(combat.buildingDamage, siegeBuildingDamage);
                playerBorder.wallLevel = PrototypeMathf.Max(0, playerBorder.wallLevel -
                    totalSiegeWallDamage);
                playerBorder.buildingLevel = PrototypeMathf.Max(0, playerBorder.buildingLevel -
                    totalSiegeBuildingDamage);
                result.siegeWallDamage = totalSiegeWallDamage;
                result.siegeBuildingDamage = totalSiegeBuildingDamage;
                result.garrisonCasualties = PrototypeMathf.Max(0, garrisonBefore -
                    playerBorder.garrisonSpearmen - playerBorder.garrisonArchers);
                result.garrisonSurvivors = playerBorder.garrisonSpearmen + playerBorder.garrisonArchers;
                playerBorder.loyalty = PrototypeMathf.Clamp(playerBorder.loyalty + combat.loyaltyDelta, 0, 100);

                if (combat.winner == "attacker")
                    wars.AddWarScore(war.attackerId, "PLAYER", 10);
                else if (combat.winner == "defender")
                    wars.AddWarScore("PLAYER", war.attackerId, 10);
                else
                    wars.AddWarScore("PLAYER", war.attackerId, 0);

                if (combat.captured && attacker.MilitaryStrength > 0)
                {
                    bool defenderFactionEliminated;
                    if (TryCaptureTile(territory, defenderTileFactionId, war.attackerId,
                        px, pz, out defenderFactionEliminated))
                    {
                        result.territoryCaptured = true;
                        result.capturedX = px; result.capturedZ = pz;
                        wars.AddTerritorialWarScore(war.attackerId, "PLAYER",
                            GetCaptureWarScore(playerBorder));
                        attackerArmy.tileX = px; attackerArmy.tileZ = pz;
                        attackerArmy.order = PrototypeCampaignArmyOrder.Occupy;
                        if (defenderFactionEliminated)
                            FinalizeFactionElimination(hierarchy, territory, wars, diplomacy,
                                defenderTileFactionId, currentTurn);
                        UpdateTerritoryProgress(attacker, territory);
                    }
                }
                else if (defenderForce.Total > 0 && attacker.MilitaryStrength <= 0)
                {
                    if (fieldArmyEngaged)
                    {
                        bool attackerEliminated;
                        if (TryCaptureTile(territory, war.attackerId, defenderTileFactionId,
                            ax, az, out attackerEliminated))
                        {
                            result.territoryCaptured = true;
                            result.capturedX = ax; result.capturedZ = az;
                            wars.AddTerritorialWarScore("PLAYER", war.attackerId,
                                GetCaptureWarScore(territory.GetTile(ax, az)));
                            if (attackerEliminated)
                                FinalizeFactionElimination(hierarchy, territory, wars, diplomacy,
                                    war.attackerId, currentTurn);
                            else MoveArmyToNearestOwnedTile(territory, attackerArmy, war.attackerId, ax, az);
                            UpdateTerritoryProgress(attacker, territory);
                        }
                    }
                    else
                    {
                        attackerArmy.order = PrototypeCampaignArmyOrder.Regroup;
                        MoveArmyToNearestOwnedTile(territory, attackerArmy, war.attackerId, ax, az);
                    }
                }
                else attackerArmy.order = PrototypeCampaignArmyOrder.Regroup;

                attackerArmy.lastBattleTurn = currentTurn;
                attackerArmy.cooldownUntilTurn = AddCampaignTurns(currentTurn,
                    GetPostBattleRecoveryCooldown(combat.attackerLoss,
                        result.siegeWallDamage + result.siegeBuildingDamage));
                battles.Add(result);
            }
            return battles;
        }

        private static bool RetreatToSafeSettlement(PrototypeTerritoryWorld territory,
            PrototypeCampaignArmyState army, string factionId)
        {
            if (territory == null || army == null) return false;
            PrototypeTerritoryTile best = null;
            int bestScore = int.MaxValue;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                int distance = PrototypeMathf.Abs(tile.x - army.tileX) + PrototypeMathf.Abs(tile.z - army.tileZ);
                int protection = tile.wallLevel * PrototypeCampaignBalanceSettings.Current.aiRetreatWallProtectionWeight +
                    tile.buildingLevel * PrototypeCampaignBalanceSettings.Current.aiRetreatBuildingProtectionWeight +
                    PrototypeMathf.Clamp(tile.settlementTier, 0, 4) * PrototypeCampaignBalanceSettings.Current.aiRetreatTierProtectionWeight +
                    (tile.isCapital ? PrototypeCampaignBalanceSettings.Current.aiRetreatCapitalProtectionValue : 0) +
                    (!string.IsNullOrEmpty(tile.settlementId) ? PrototypeCampaignBalanceSettings.Current.aiRetreatSettlementProtectionValue : 0);
                int score = distance * PrototypeCampaignBalanceSettings.Current.aiRetreatDistanceWeight - protection;
                if (score >= bestScore) continue;
                bestScore = score;
                best = tile;
            }
            if (best == null) return false;
            army.tileX = best.x;
            army.tileZ = best.z;
            return true;
        }

        /// <summary>
        /// Applies the campaign recovery window after the player defeats an AI field army.
        /// Player-controlled encounters bypass the AI-vs-AI battle loop, so they must
        /// explicitly record the same cooldown and battle turn here.
        /// </summary>
        public void RecordPlayerBattleResult(string factionId, float lossRatio, int currentTurn)
        {
            PrototypeCampaignArmyState army = FindArmy(factionId);
            if (army == null) return;
            int safeTurn = PrototypeMathf.Max(0, currentTurn);
            army.order = PrototypeCampaignArmyOrder.Regroup;
            army.lastBattleTurn = safeTurn;
            army.cooldownUntilTurn = PrototypeMathf.Max(army.cooldownUntilTurn,
                AddCampaignTurns(safeTurn, GetPostBattleRecoveryCooldown(lossRatio, 0)));
        }

        public static int GetPostBattleRecoveryCooldown(float lossRatio, int siegeDamage)
        {
            int casualtyRecovery = PrototypeMathf.CeilToInt(PrototypeMathf.Clamp01(lossRatio) * PrototypeCampaignBalanceSettings.Current.aiPostBattleCasualtyRecoveryMultiplier);
            int siegeRecovery = siegeDamage > 0 ? PrototypeCampaignBalanceSettings.Current.aiPostBattleSiegeRecoveryHours : 0;
            return PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiPostBattleRecoveryBase + casualtyRecovery + siegeRecovery, PrototypeCampaignBalanceSettings.Current.aiPostBattleRecoveryMinimum, PrototypeCampaignBalanceSettings.Current.aiPostBattleRecoveryMaximum);
        }

        private static int GetSiegeWallDamage(PrototypeAiNationState attacker)
        {
            if (attacker == null) return 0;
            return PrototypeMathf.Clamp((attacker.rams > 0 ? PrototypeCampaignBalanceSettings.Current.aiSiegeRamWallDamage : 0) +
                PrototypeMathf.Min(PrototypeCampaignBalanceSettings.Current.aiSiegeCatapultWallDamageCap, attacker.catapults) * PrototypeCampaignBalanceSettings.Current.aiSiegeCatapultWallDamagePerUnit, 0, PrototypeCampaignBalanceSettings.Current.aiSiegeWallDamageMaximum);
        }

        private static int GetSiegeBuildingDamage(PrototypeAiNationState attacker)
        {
            if (attacker == null || attacker.catapults <= 0) return 0;
            return PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageBase + (attacker.catapults - 1) / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageCatapultsPerLevel), PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageMinimum, PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageMaximum);
        }

        internal static int GetSiegeWallDamage(PrototypeAiNationState attacker,
            List<PrototypeVassalDispatchRecord> supportingDispatches, float attackerLoss)
        {
            return GetSiegeWallDamage(attacker == null ? 0 : attacker.rams,
                attacker == null ? 0 : attacker.catapults, supportingDispatches, attackerLoss);
        }

        internal static int GetSiegeBuildingDamage(PrototypeAiNationState attacker,
            List<PrototypeVassalDispatchRecord> supportingDispatches, float attackerLoss)
        {
            return GetSiegeBuildingDamage(attacker == null ? 0 : attacker.catapults,
                supportingDispatches, attackerLoss);
        }

        // Own engines are supplied as post-battle survivors; dispatched engines
        // are reduced here from the same casualty ratio used for vassal levies.
        public static int GetSiegeWallDamage(int survivingOwnRams, int survivingOwnCatapults,
            List<PrototypeVassalDispatchRecord> supportingDispatches, float attackerLoss)
        {
            int rams = PrototypeMathf.Max(0, survivingOwnRams);
            int catapults = PrototypeMathf.Max(0, survivingOwnCatapults);
            if (supportingDispatches != null)
            {
                for (int i = 0; i < supportingDispatches.Count; i++)
                {
                    PrototypeVassalDispatchRecord dispatch = supportingDispatches[i];
                    if (dispatch == null) continue;
                    int[] losses = CalculateVassalDispatchLosses(dispatch, attackerLoss);
                    rams = SaturatingAdd(rams, PrototypeMathf.Max(0, dispatch.rams - losses[3]));
                    catapults = SaturatingAdd(catapults,
                        PrototypeMathf.Max(0, dispatch.catapults - losses[4]));
                }
            }
            return PrototypeMathf.Clamp((rams > 0 ? PrototypeCampaignBalanceSettings.Current.aiSiegeRamWallDamage : 0) +
                PrototypeMathf.Min(PrototypeCampaignBalanceSettings.Current.aiSiegeCatapultWallDamageCap, catapults) * PrototypeCampaignBalanceSettings.Current.aiSiegeCatapultWallDamagePerUnit, 0, PrototypeCampaignBalanceSettings.Current.aiSiegeWallDamageMaximum);
        }

        public static int GetSiegeBuildingDamage(int survivingOwnCatapults,
            List<PrototypeVassalDispatchRecord> supportingDispatches, float attackerLoss)
        {
            int catapults = PrototypeMathf.Max(0, survivingOwnCatapults);
            if (supportingDispatches != null)
            {
                for (int i = 0; i < supportingDispatches.Count; i++)
                {
                    PrototypeVassalDispatchRecord dispatch = supportingDispatches[i];
                    if (dispatch == null) continue;
                    int[] losses = CalculateVassalDispatchLosses(dispatch, attackerLoss);
                    catapults = SaturatingAdd(catapults,
                        PrototypeMathf.Max(0, dispatch.catapults - losses[4]));
                }
            }
            if (catapults <= 0) return 0;
            return PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageBase + (catapults - 1) / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageCatapultsPerLevel), PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageMinimum, PrototypeCampaignBalanceSettings.Current.aiSiegeBuildingDamageMaximum);
        }

        private static bool FindNearestBorderPairAgainstRealm(
            PrototypeTerritoryWorld territory, PrototypeFactionHierarchy hierarchy,
            string attackerFactionId, string defenderRealmId,
            PrototypeCampaignArmyState attackerArmy, PrototypeCampaignArmyState defenderPosition,
            PrototypeAiNationState attackerState,
            out int attackerX, out int attackerZ, out int defenderX, out int defenderZ,
            out string defenderTileFactionId)
        {
            attackerX = attackerZ = defenderX = defenderZ = -1;
            defenderTileFactionId = string.Empty;
            int best = int.MaxValue;
            int attackerOwnedTiles = territory.CountOwnedTiles(attackerFactionId);
            var defenderOwnedTileCounts = new Dictionary<string, int>();
            List<PrototypeFaction> realmMembers = hierarchy.GetRealmMembers(defenderRealmId);
            for (int i = 0; i < realmMembers.Count; i++)
                defenderOwnedTileCounts[realmMembers[i].factionId] =
                    territory.CountOwnedTiles(realmMembers[i].factionId);
            for (int z = 0; z < territory.height; z++)
            for (int x = 0; x < territory.width; x++)
            {
                PrototypeTerritoryTile own = territory.GetTile(x, z);
                if (own == null || own.ownerFactionId != attackerFactionId ||
                    (own.isCapital && attackerOwnedTiles > 1)) continue;
                TestRealmBorderNeighbor(territory, hierarchy, defenderRealmId,
                    attackerFactionId, x - 1, z, attackerArmy, defenderPosition,
                    attackerState, defenderOwnedTileCounts, x, z, ref best,
                    ref attackerX, ref attackerZ, ref defenderX, ref defenderZ,
                    ref defenderTileFactionId);
                TestRealmBorderNeighbor(territory, hierarchy, defenderRealmId,
                    attackerFactionId, x + 1, z, attackerArmy, defenderPosition,
                    attackerState, defenderOwnedTileCounts, x, z, ref best,
                    ref attackerX, ref attackerZ, ref defenderX, ref defenderZ,
                    ref defenderTileFactionId);
                TestRealmBorderNeighbor(territory, hierarchy, defenderRealmId,
                    attackerFactionId, x, z - 1, attackerArmy, defenderPosition,
                    attackerState, defenderOwnedTileCounts, x, z, ref best,
                    ref attackerX, ref attackerZ, ref defenderX, ref defenderZ,
                    ref defenderTileFactionId);
                TestRealmBorderNeighbor(territory, hierarchy, defenderRealmId,
                    attackerFactionId, x, z + 1, attackerArmy, defenderPosition,
                    attackerState, defenderOwnedTileCounts, x, z, ref best,
                    ref attackerX, ref attackerZ, ref defenderX, ref defenderZ,
                    ref defenderTileFactionId);
            }
            return best != int.MaxValue;
        }

        private static void TestRealmBorderNeighbor(
            PrototypeTerritoryWorld territory, PrototypeFactionHierarchy hierarchy,
            string defenderRealmId, string attackerFactionId, int x, int z,
            PrototypeCampaignArmyState attackerArmy, PrototypeCampaignArmyState defenderPosition,
            PrototypeAiNationState attackerState,
            Dictionary<string, int> defenderOwnedTileCounts, int ownX, int ownZ,
            ref int best, ref int attackerX, ref int attackerZ,
            ref int defenderX, ref int defenderZ, ref string defenderTileFactionId)
        {
            PrototypeTerritoryTile border = territory.GetTile(x, z);
            int defenderOwnedTiles;
            if (border == null || string.IsNullOrEmpty(border.ownerFactionId) ||
                hierarchy.GetPoliticalRoot(border.ownerFactionId) != defenderRealmId ||
                !defenderOwnedTileCounts.TryGetValue(border.ownerFactionId, out defenderOwnedTiles) ||
                (border.isCapital && defenderOwnedTiles > 1))
                return;
            if (!border.isCapital && !territory.CanTransferBorderTile(
                border.ownerFactionId, attackerFactionId, x, z)) return;

            int distance = PrototypeMathf.Abs(ownX - attackerArmy.tileX) +
                PrototypeMathf.Abs(ownZ - attackerArmy.tileZ) +
                PrototypeMathf.Abs(x - defenderPosition.tileX) + PrototypeMathf.Abs(z - defenderPosition.tileZ);
            int strategicValue = (border.isCapital ? PrototypeCampaignBalanceSettings.Current.aiRealmTargetCapitalValue : 0) +
                PrototypeMathf.Clamp(border.settlementTier, 0, 4) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetTierWeight +
                PrototypeMathf.Clamp(border.settlementProsperity / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRealmTargetProsperityDivisor), 0, PrototypeCampaignBalanceSettings.Current.aiRealmTargetProsperityCap) +
                PrototypeMathf.Clamp(border.settlementDevelopmentLevel, 0, 5) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetDevelopmentWeight;
            int defensiveCost = (border.garrisonSpearmen + border.garrisonArchers) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetGarrisonWeight +
                border.wallLevel * PrototypeCampaignBalanceSettings.Current.aiRealmTargetWallWeight +
                border.buildingLevel * PrototypeCampaignBalanceSettings.Current.aiRealmTargetBuildingWeight +
                PrototypeMathf.Clamp(border.loyalty, 0, 100) / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRealmTargetLoyaltyDivisor);
            int approachCost = GetMovementTerrainCost(border.terrainClass) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetApproachWeight;
            int siegeReadinessPenalty = border.wallLevel >= PrototypeCampaignBalanceSettings.Current.aiRealmTargetSiegeWallLevel && attackerState != null &&
                attackerState.rams + attackerState.catapults <= 0 ? PrototypeCampaignBalanceSettings.Current.aiRealmTargetSiegePenalty : 0;
            int score = distance * PrototypeCampaignBalanceSettings.Current.aiRealmTargetDistanceWeight + defensiveCost + approachCost +
                siegeReadinessPenalty - strategicValue;
            if (score >= best) return;
            best = score;
            attackerX = ownX;
            attackerZ = ownZ;
            defenderX = x;
            defenderZ = z;
            defenderTileFactionId = border.ownerFactionId;
        }

        private static bool FindNearestBorderPair(PrototypeTerritoryWorld territory, string factionA,
            string factionB, PrototypeCampaignArmyState armyA, PrototypeCampaignArmyState armyB,
            PrototypeAiNationState attackerState,
            out int ax, out int az, out int bx, out int bz)
        {
            ax = az = bx = bz = -1;
            int best = int.MaxValue;
            for (int z = 0; z < territory.height; z++)
            for (int x = 0; x < territory.width; x++)
            {
                PrototypeTerritoryTile a = territory.GetTile(x, z);
                if (a == null || a.ownerFactionId != factionA ||
                    (a.isCapital && territory.CountOwnedTiles(factionA) > 1)) continue;
                TestBorderNeighbor(territory, x - 1, z, factionB, armyA, armyB, attackerState, x, z, ref best, ref ax, ref az, ref bx, ref bz);
                TestBorderNeighbor(territory, x + 1, z, factionB, armyA, armyB, attackerState, x, z, ref best, ref ax, ref az, ref bx, ref bz);
                TestBorderNeighbor(territory, x, z - 1, factionB, armyA, armyB, attackerState, x, z, ref best, ref ax, ref az, ref bx, ref bz);
                TestBorderNeighbor(territory, x, z + 1, factionB, armyA, armyB, attackerState, x, z, ref best, ref ax, ref az, ref bx, ref bz);
            }
            return best != int.MaxValue;
        }

        private static void TestBorderNeighbor(PrototypeTerritoryWorld territory, int x, int z,
            string factionB, PrototypeCampaignArmyState armyA, PrototypeCampaignArmyState armyB,
            PrototypeAiNationState attackerState,
            int ownX, int ownZ, ref int best, ref int ax, ref int az, ref int bx, ref int bz)
        {
            PrototypeTerritoryTile b = territory.GetTile(x, z);
            if (b == null || b.ownerFactionId != factionB ||
                (b.isCapital && territory.CountOwnedTiles(factionB) > 1)) return;
            // Do not repeatedly assault an articulation tile that cannot legally
            // transfer without splitting either realm's connected territory.
            if (!b.isCapital && !territory.CanTransferBorderTile(
                factionB, armyA.factionId, x, z)) return;
            int distance = PrototypeMathf.Abs(ownX - armyA.tileX) + PrototypeMathf.Abs(ownZ - armyA.tileZ) +
                PrototypeMathf.Abs(x - armyB.tileX) + PrototypeMathf.Abs(z - armyB.tileZ);
            // Prefer an accessible weak point with meaningful strategic value.
            // Distance remains dominant; defenses discourage suicidal attacks on fortified tiles.
            int strategicValue = (b.isCapital ? PrototypeCampaignBalanceSettings.Current.aiRealmTargetCapitalValue : 0) +
                PrototypeMathf.Clamp(b.settlementTier, 0, 4) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetTierWeight +
                PrototypeMathf.Clamp(b.settlementProsperity / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRealmTargetProsperityDivisor), 0, PrototypeCampaignBalanceSettings.Current.aiRealmTargetProsperityCap) +
                PrototypeMathf.Clamp(b.settlementDevelopmentLevel, 0, 5) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetDevelopmentWeight;
            int defensiveCost = (b.garrisonSpearmen + b.garrisonArchers) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetGarrisonWeight +
                b.wallLevel * PrototypeCampaignBalanceSettings.Current.aiRealmTargetWallWeight +
                b.buildingLevel * PrototypeCampaignBalanceSettings.Current.aiRealmTargetBuildingWeight +
                PrototypeMathf.Clamp(b.loyalty, 0, 100) / Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiRealmTargetLoyaltyDivisor);
            // Prefer a practical lowland approach when two frontier targets are otherwise comparable.
            // This is a local approach modifier; owned-territory connectivity remains enforced by pathfinding.
            int approachCost = GetMovementTerrainCost(b.terrainClass) * PrototypeCampaignBalanceSettings.Current.aiRealmTargetApproachWeight;
            int siegeReadinessPenalty = b.wallLevel >= PrototypeCampaignBalanceSettings.Current.aiRealmTargetSiegeWallLevel && attackerState != null &&
                attackerState.rams + attackerState.catapults <= 0 ? PrototypeCampaignBalanceSettings.Current.aiRealmTargetSiegePenalty : 0;
            int score = distance * PrototypeCampaignBalanceSettings.Current.aiRealmTargetDistanceWeight + defensiveCost + approachCost +
                siegeReadinessPenalty - strategicValue;
            if (score >= best) return;
            best = score; ax = ownX; az = ownZ; bx = x; bz = z;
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
            int nodeCount = territory.width * territory.height;
            if (start < 0 || target < 0 || start >= nodeCount || target >= nodeCount) return false;
            var previous = new int[nodeCount];
            var steps = new int[nodeCount];
            var terrainCost = new int[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                previous[i] = -1;
                steps[i] = int.MaxValue;
                terrainCost[i] = int.MaxValue;
            }
            var queue = new Queue<int>();
            previous[start] = start;
            steps[start] = 0;
            terrainCost[start] = 0;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                if (current == target) continue;
                int x = current % territory.width, z = current / territory.width;
                EnqueueOwned(territory, factionId, x - 1, z, current, previous, steps, terrainCost, queue);
                EnqueueOwned(territory, factionId, x + 1, z, current, previous, steps, terrainCost, queue);
                EnqueueOwned(territory, factionId, x, z - 1, current, previous, steps, terrainCost, queue);
                EnqueueOwned(territory, factionId, x, z + 1, current, previous, steps, terrainCost, queue);
            }
            if (previous[target] < 0) return false;
            int step = target;
            while (previous[step] != start && step != start) step = previous[step];
            army.tileX = step % territory.width; army.tileZ = step / territory.width;
            return true;
        }

        private static void EnqueueOwned(PrototypeTerritoryWorld territory, string factionId,
            int x, int z, int from, int[] previous, int[] steps, int[] terrainCost, Queue<int> queue)
        {
            PrototypeTerritoryTile tile = territory.GetTile(x, z);
            if (tile == null || tile.ownerFactionId != factionId) return;
            int index = z * territory.width + x;
            int nextSteps = steps[from] + 1;
            int nextTerrainCost = terrainCost[from] + GetMovementTerrainCost(tile.terrainClass);
            if (nextSteps > steps[index] ||
                (nextSteps == steps[index] && nextTerrainCost >= terrainCost[index])) return;
            previous[index] = from;
            steps[index] = nextSteps;
            terrainCost[index] = nextTerrainCost;
            queue.Enqueue(index);
        }

        private static int GetMovementTerrainCost(int terrainClass)
        {
            switch (terrainClass)
            {
                case 1: return PrototypeCampaignBalanceSettings.Current.aiTerrainForestMovementCost; // Forest
                case 2: return PrototypeCampaignBalanceSettings.Current.aiTerrainHighlandMovementCost; // Highland
                case 3: return PrototypeCampaignBalanceSettings.Current.aiTerrainSnowMovementCost; // Snow
                default: return PrototypeCampaignBalanceSettings.Current.aiTerrainDefaultMovementCost; // Plains and ordinary lowland
            }
        }

        private static void MoveArmyToNearestOwnedTile(PrototypeTerritoryWorld territory,
            PrototypeCampaignArmyState army, string factionId, int nearX, int nearZ)
        {
            int best = int.MaxValue;
            for (int i = 0; i < territory.tiles.Count; i++)
            {
                PrototypeTerritoryTile tile = territory.tiles[i];
                if (tile == null || tile.ownerFactionId != factionId) continue;
                int distance = PrototypeMathf.Abs(tile.x - nearX) + PrototypeMathf.Abs(tile.z - nearZ);
                if (distance >= best) continue;
                best = distance; army.tileX = tile.x; army.tileZ = tile.z;
            }
        }

        public PrototypeForce PrepareVassalStrike(PrototypeFactionHierarchy hierarchy,
            IReadOnlyList<PrototypeAiNationState> nations, PrototypeWarSystem wars,
            string realmId, string opponentId, int currentTurn, int worldSeed,
            out List<PrototypeVassalDispatchRecord> dispatches,
            bool directVassalsOnly = false)
        {
            dispatches = new List<PrototypeVassalDispatchRecord>();
            var support = new PrototypeForce();
            if (hierarchy == null || nations == null || wars == null) return support;
            string sovereignId = hierarchy.GetPoliticalRoot(realmId);
            string opponentRoot = hierarchy.GetPoliticalRoot(opponentId);
            if (string.IsNullOrEmpty(sovereignId) || string.IsNullOrEmpty(opponentRoot))
                return support;
            List<PrototypeFaction> members = directVassalsOnly
                ? hierarchy.GetDirectVassals(realmId) : hierarchy.GetRealmMembers(sovereignId);
            for (int i = 0; i < members.Count; i++)
            {
                PrototypeFaction member = members[i];
                if (member == null || member.isPlayer || member.isEliminated ||
                    member.factionId == sovereignId || member.IsIndependent) continue;
                PrototypeWarRecord memberWar = wars.GetActiveWarForFaction(hierarchy, member.factionId);
                if (memberWar == null ||
                    !((memberWar.attackerId == sovereignId && memberWar.defenderId == opponentRoot) ||
                      (memberWar.defenderId == sovereignId && memberWar.attackerId == opponentRoot))) continue;
                PrototypeAiNationState nation = FindNation(nations, member.factionId);
                if (nation == null || nation.MilitaryStrength < PrototypeCampaignBalanceSettings.Current.aiVassalDispatchMinimumMilitaryStrength) continue;

                int discontent = member.vassalTerms == null ? 0 : member.vassalTerms.discontent;
                PrototypeVassalState loyaltyState = PrototypeVassalRules.GetVassalState(discontent);
                if (loyaltyState == PrototypeVassalState.Disloyal ||
                    loyaltyState == PrototypeVassalState.Rebellion)
                    continue;
                PrototypeTributePolicy policy = member.vassalTerms == null
                    ? PrototypeTributePolicy.Standard : member.vassalTerms.policy;
                float policyShare = PrototypeMathf.Min(PrototypeCampaignBalanceSettings.Current.aiVassalDispatchMaximumPolicyShare, PrototypeVassalRules.GetStrikeDispatchRate(policy));
                float loyaltyFactor = discontent >= PrototypeCampaignBalanceSettings.Current.aiVassalDispatchDisloyalThreshold ? PrototypeCampaignBalanceSettings.Current.aiVassalDispatchDisloyalFactor :
                    discontent >= PrototypeCampaignBalanceSettings.Current.aiVassalDispatchRestlessThreshold ? PrototypeCampaignBalanceSettings.Current.aiVassalDispatchRestlessFactor :
                    discontent <= PrototypeCampaignBalanceSettings.Current.aiVassalDispatchLoyalThreshold ? PrototypeCampaignBalanceSettings.Current.aiVassalDispatchLoyalFactor : PrototypeCampaignBalanceSettings.Current.aiVassalDispatchNeutralFactor;
                float share = policyShare * loyaltyFactor;
                var record = new PrototypeVassalDispatchRecord {
                    factionId = member.factionId,
                    spearmen = PrototypeMathf.Clamp(PrototypeMathf.FloorToInt(nation.spearmen * share), 0, nation.spearmen),
                    archers = PrototypeMathf.Clamp(PrototypeMathf.FloorToInt(nation.archers * share), 0, nation.archers),
                    cavalry = PrototypeMathf.Clamp(PrototypeMathf.FloorToInt(nation.cavalry * share), 0, nation.cavalry),
                    rams = PrototypeMathf.Clamp(PrototypeMathf.FloorToInt(nation.rams * share), 0, nation.rams),
                    catapults = PrototypeMathf.Clamp(PrototypeMathf.FloorToInt(nation.catapults * share), 0, nation.catapults)
                };
                int dispatchedTroops = record.spearmen + record.archers + record.cavalry +
                    record.rams + record.catapults;
                int currentMilitaryStrength = nation.MilitaryStrength;
                int reserveStrength = PrototypeMathf.Max(0, nation.settlements) * PrototypeCampaignBalanceSettings.Current.aiVassalDispatchReservePerSettlement;
                int dispatchStrength = record.spearmen * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight) + record.archers * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight) +
                    record.cavalry * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryStrengthWeight) + record.rams * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamStrengthWeight) + record.catapults * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultStrengthWeight);
                int availableStrength = PrototypeMathf.Max(0, currentMilitaryStrength - reserveStrength);
                if (dispatchStrength > availableStrength && dispatchStrength > 0)
                {
                    float reserveFactor = availableStrength / (float)dispatchStrength;
                    record.spearmen = PrototypeMathf.FloorToInt(record.spearmen * reserveFactor);
                    record.archers = PrototypeMathf.FloorToInt(record.archers * reserveFactor);
                    record.cavalry = PrototypeMathf.FloorToInt(record.cavalry * reserveFactor);
                    record.rams = PrototypeMathf.FloorToInt(record.rams * reserveFactor);
                    record.catapults = PrototypeMathf.FloorToInt(record.catapults * reserveFactor);
                    dispatchedTroops = record.spearmen + record.archers + record.cavalry +
                        record.rams + record.catapults;
                    dispatchStrength = record.spearmen * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight) + record.archers * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight) +
                        record.cavalry * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryStrengthWeight) + record.rams * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamStrengthWeight) + record.catapults * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultStrengthWeight);
                }
                int fieldTroops = record.spearmen + record.archers + record.cavalry;
                if (fieldTroops <= 0)
                {
                    record.rams = 0;
                    record.catapults = 0;
                    dispatchedTroops = 0;
                    dispatchStrength = 0;
                }
                int foodReserve = PrototypeMathf.Clamp(PrototypeCampaignBalanceSettings.Current.aiVassalDispatchFoodReserveBase + nation.settlements * PrototypeCampaignBalanceSettings.Current.aiVassalDispatchFoodReservePerSettlement, PrototypeCampaignBalanceSettings.Current.aiVassalDispatchFoodReserveMinimum, PrototypeCampaignBalanceSettings.Current.aiVassalDispatchFoodReserveMaximum);
                int availableFood = PrototypeMathf.Max(0, nation.food - foodReserve);
                int affordableTroops = availableFood * PrototypeCampaignBalanceSettings.Current.aiVassalDispatchTroopsPerFood;
                if (dispatchedTroops > affordableTroops && dispatchedTroops > 0)
                {
                    float affordability = affordableTroops / (float)dispatchedTroops;
                    record.spearmen = PrototypeMathf.FloorToInt(record.spearmen * affordability);
                    record.archers = PrototypeMathf.FloorToInt(record.archers * affordability);
                    record.cavalry = PrototypeMathf.FloorToInt(record.cavalry * affordability);
                    record.rams = PrototypeMathf.FloorToInt(record.rams * affordability);
                    record.catapults = PrototypeMathf.FloorToInt(record.catapults * affordability);
                    dispatchedTroops = record.spearmen + record.archers + record.cavalry +
                        record.rams + record.catapults;
                }
                if (dispatchedTroops <= 0) continue;
                record.foodCost = PrototypeMathf.Max(1, PrototypeMathf.CeilToInt(dispatchedTroops / (float)Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiVassalDispatchFoodCostDivisor)));
                dispatches.Add(record);
                PrototypeCampaignArmyState vassalArmy = FindArmy(member.factionId);
                if (vassalArmy != null)
                {
                    // Support is a temporary realm-level dispatch, not an independent
                    // sovereign war order owned by this vassal army record.
                    vassalArmy.targetFactionId = string.Empty;
                    vassalArmy.order = PrototypeCampaignArmyOrder.Support;
                }
                support.spearman += record.spearmen;
                support.archer += record.archers;
                support.cavalry += record.cavalry;
                support.ram += record.rams;
                support.catapult += record.catapults;
            }
            return support;
        }

        public int ApplyVassalStrikeLosses(List<PrototypeVassalDispatchRecord> dispatches,
            IReadOnlyList<PrototypeAiNationState> nations, PrototypeFactionHierarchy hierarchy,
            float lossRatio)
        {
            if (dispatches == null || nations == null) return 0;
            lossRatio = PrototypeMathf.Clamp01(lossRatio);
            int totalCasualties = 0;
            for (int i = 0; i < dispatches.Count; i++)
            {
                PrototypeVassalDispatchRecord record = dispatches[i];
                if (record == null) continue;
                PrototypeAiNationState nation = FindNation(nations, record.factionId);
                if (nation == null) continue;
                nation.food = PrototypeMathf.Max(0, nation.food - PrototypeMathf.Max(0, record.foodCost));
                int[] losses = CalculateVassalDispatchLosses(record, lossRatio);
                record.casualties = losses[0] + losses[1] + losses[2] + losses[3] + losses[4];
                totalCasualties += record.casualties;
                nation.spearmen = PrototypeMathf.Max(0, nation.spearmen - losses[0]);
                nation.archers = PrototypeMathf.Max(0, nation.archers - losses[1]);
                nation.cavalry = PrototypeMathf.Max(0, nation.cavalry - losses[2]);
                nation.rams = PrototypeMathf.Max(0, nation.rams - losses[3]);
                nation.catapults = PrototypeMathf.Max(0, nation.catapults - losses[4]);
                PrototypeFaction vassal = hierarchy == null ? null : hierarchy.Find(record.factionId);
                if (vassal != null && vassal.vassalTerms != null && record.casualties > 0)
                    vassal.vassalTerms.discontent = PrototypeMathf.Clamp(vassal.vassalTerms.discontent +
                        PrototypeMathf.Max(PrototypeCampaignBalanceSettings.Current.aiVassalDispatchCasualtyMinimumDiscontent, PrototypeMathf.CeilToInt(record.casualties / (float)Math.Max(1, PrototypeCampaignBalanceSettings.Current.aiVassalDispatchCasualtyDiscontentDivisor))), 0, 100);
            }
            return totalCasualties;
        }

        private static int GetForceStrength(PrototypeForce force)
        {
            if (force == null) return 0;
            long total = (long)(Math.Max(0, force.spearman) + (long)Math.Max(0, force.archer)) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight) +
                (long)Math.Max(0, force.cavalry) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCavalryStrengthWeight) +
                (long)Math.Max(0, force.ram) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiRamStrengthWeight) +
                (long)Math.Max(0, force.catapult) * Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiCatapultStrengthWeight);
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        private static void AddForce(PrototypeForce target, PrototypeForce extra)
        {
            if (target == null || extra == null) return;
            target.spearman = SaturatingAdd(Math.Max(0, target.spearman), Math.Max(0, extra.spearman));
            target.archer = SaturatingAdd(Math.Max(0, target.archer), Math.Max(0, extra.archer));
            target.cavalry = SaturatingAdd(Math.Max(0, target.cavalry), Math.Max(0, extra.cavalry));
            target.ram = SaturatingAdd(Math.Max(0, target.ram), Math.Max(0, extra.ram));
            target.catapult = SaturatingAdd(Math.Max(0, target.catapult), Math.Max(0, extra.catapult));
        }

        private static int GetDispatchFoodCost(List<PrototypeVassalDispatchRecord> dispatches)
        {
            int total = 0;
            if (dispatches == null) return total;
            for (int i = 0; i < dispatches.Count; i++)
                if (dispatches[i] != null)
                    total = SaturatingAdd(total, PrototypeMathf.Max(0, dispatches[i].foodCost));
            return total;
        }

        private static string GetDispatchFactionIds(List<PrototypeVassalDispatchRecord> dispatches)
        {
            if (dispatches == null || dispatches.Count == 0) return string.Empty;
            var ids = new List<string>();
            for (int i = 0; i < dispatches.Count; i++)
                if (dispatches[i] != null && !string.IsNullOrEmpty(dispatches[i].factionId))
                    ids.Add(dispatches[i].factionId);
            return string.Join(", ", ids.ToArray());
        }

        private static int[] CalculateVassalDispatchLosses(
            PrototypeVassalDispatchRecord record, float lossRatio)
        {
            var losses = new int[5];
            if (record == null) return losses;
            lossRatio = PrototypeMathf.Clamp01(lossRatio);
            int[] dispatched = {
                PrototypeMathf.Max(0, record.spearmen), PrototypeMathf.Max(0, record.archers),
                PrototypeMathf.Max(0, record.cavalry), PrototypeMathf.Max(0, record.rams),
                PrototypeMathf.Max(0, record.catapults)
            };
            float[] fractions = new float[dispatched.Length];
            int dispatchedTotal = 0;
            int roundedLossTotal = 0;
            for (int unit = 0; unit < dispatched.Length; unit++)
            {
                dispatchedTotal += dispatched[unit];
                float exactLoss = dispatched[unit] * lossRatio;
                losses[unit] = PrototypeMathf.Min(dispatched[unit], PrototypeMathf.FloorToInt(exactLoss));
                fractions[unit] = exactLoss - losses[unit];
                roundedLossTotal += losses[unit];
            }

            // Allocate the rounded aggregate casualty count by largest fractional
            // remainder. Every consumer uses this same allocation, so the battle's
            // survivor test cannot disagree with the troop ledger it later commits.
            int targetLossTotal = PrototypeMathf.Clamp(PrototypeMathf.RoundToInt(dispatchedTotal * lossRatio),
                roundedLossTotal, dispatchedTotal);
            while (roundedLossTotal < targetLossTotal)
            {
                int bestUnit = -1;
                float bestFraction = -1f;
                for (int unit = 0; unit < dispatched.Length; unit++)
                    if (losses[unit] < dispatched[unit] && fractions[unit] > bestFraction)
                    { bestUnit = unit; bestFraction = fractions[unit]; }
                if (bestUnit < 0) break;
                losses[bestUnit]++;
                fractions[bestUnit] = -1f;
                roundedLossTotal++;
            }
            return losses;
        }

        private static int GetDispatchSurvivorStrength(List<PrototypeVassalDispatchRecord> dispatches,
            float lossRatio)
        {
            if (dispatches == null) return 0;
            int total = 0;
            for (int i = 0; i < dispatches.Count; i++)
            {
                PrototypeVassalDispatchRecord d = dispatches[i];
                if (d == null) continue;
                int[] losses = CalculateVassalDispatchLosses(d, lossRatio);
                total = SaturatingAdd(total, PrototypeMathf.Max(0, d.spearmen - losses[0]));
                total = SaturatingAdd(total, PrototypeMathf.Max(0, d.archers - losses[1]));
                total = SaturatingAdd(total, SaturatingMultiply(
                    PrototypeMathf.Max(0, d.cavalry - losses[2]), 2));
                total = SaturatingAdd(total, SaturatingMultiply(
                    PrototypeMathf.Max(0, d.rams - losses[3]), 2));
                total = SaturatingAdd(total, SaturatingMultiply(
                    PrototypeMathf.Max(0, d.catapults - losses[4]), 3));
            }
            return total;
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

        private static int GetGarrisonStrength(PrototypeTerritoryTile tile)
        {
            if (tile == null) return 0;
            return SaturatingMultiply(SaturatingAdd(Math.Max(0, tile.garrisonSpearmen),
                Math.Max(0, tile.garrisonArchers)), Math.Max(0, PrototypeCampaignBalanceSettings.Current.aiInfantryStrengthWeight));
        }

        public static int SaturatingAdd(int left, int right)
        {
            long total = (long)left + right;
            if (total > int.MaxValue) return int.MaxValue;
            if (total < int.MinValue) return int.MinValue;
            return (int)total;
        }

        private static int SaturatingMultiply(int value, int multiplier)
        {
            long total = (long)value * multiplier;
            return total > int.MaxValue ? int.MaxValue :
                total < int.MinValue ? int.MinValue : (int)total;
        }

        private static void ApplyLoss(PrototypeAiNationState state, float ratio)
        {
            if (state == null) return;
            if (float.IsNaN(ratio) || float.IsInfinity(ratio)) ratio = 0f;
            ratio = PrototypeMathf.Clamp01(ratio);
            // Round surviving headcount down: rounding to nearest leaves a lone
            // defender alive forever whenever each battle inflicts less than 50% loss.
            state.spearmen = RemainingUnits(state.spearmen, ratio);
            state.archers = RemainingUnits(state.archers, ratio);
            state.cavalry = RemainingUnits(state.cavalry, ratio);
            state.rams = RemainingUnits(state.rams, ratio);
            state.catapults = RemainingUnits(state.catapults, ratio);
        }

        private static int RemainingUnits(int count, float lossRatio)
        {
            if (count <= 0) return 0;
            double remaining = count * (1d - lossRatio);
            if (double.IsNaN(remaining) || remaining <= 0d) return 0;
            if (remaining >= int.MaxValue) return int.MaxValue;
            return (int)Math.Floor(remaining);
        }

        private static int AddCampaignTurns(int currentTurn, int duration)
        {
            long result = (long)currentTurn + Math.Max(0, duration);
            return result > int.MaxValue ? int.MaxValue : (int)result;
        }

        private static int GetCaptureWarScore(PrototypeTerritoryTile tile)
        {
            if (tile == null) return PrototypeCampaignBalanceSettings.Current.aiCaptureWarScoreBase;
            return PrototypeCampaignBalanceSettings.Current.aiCaptureWarScoreBase +
                PrototypeMathf.Clamp(tile.settlementTier, 0, 4) * PrototypeCampaignBalanceSettings.Current.aiCaptureWarScoreTierWeight +
                (tile.isCapital ? PrototypeCampaignBalanceSettings.Current.aiCaptureWarScoreCapitalBonus : 0) +
                (!string.IsNullOrEmpty(tile.settlementId) ? PrototypeCampaignBalanceSettings.Current.aiCaptureWarScoreSettlementBonus : 0);
        }

        private void FinalizeFactionElimination(PrototypeFactionHierarchy hierarchy,
            PrototypeTerritoryWorld territory, PrototypeWarSystem wars,
            PrototypeDiplomacySystem diplomacy, string factionId, int currentTurn)
        {
            List<string> events;
            string reason;
            if (!PrototypePoliticalTransitionSystem.TryFinalizeElimination(
                hierarchy, territory, wars, diplomacy, this, factionId, currentTurn,
                out events, out reason))
            {
                Trace.TraceError("Political elimination transition failed for " +
                    factionId + ": " + reason);
            }
        }

        private static bool TryCaptureTile(PrototypeTerritoryWorld territory, string fromFactionId,
            string toFactionId, int x, int z, out bool eliminated)
        {
            PrototypeTerritoryTile tile = territory.GetTile(x, z);
            if (tile != null && tile.isCapital)
                return territory.TryCaptureCapital(fromFactionId, toFactionId, x, z, out eliminated);
            eliminated = false;
            return territory.TryTransferBorderTile(fromFactionId, toFactionId, x, z);
        }

        private static void UpdateTerritoryProgress(PrototypeAiNationState state, PrototypeTerritoryWorld territory)
        {
            if (territory.IsFactionEliminated(state.factionId))
            {
                state.ownedTiles = 0; state.settlements = 0; state.regions = 0;
                state.familyHeirlooms = 0; state.imperialHeirlooms = 0;
                return;
            }
            state.ownedTiles = territory.CountOwnedTiles(state.factionId);
            state.settlements = PrototypeMathf.Max(1, territory.CountOwnedSettlements(state.factionId));
            state.regions = PrototypeMathf.Max(1, territory.CountOwnedRegions(state.factionId));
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

        private static bool IsValidArmyStationing(PrototypeFactionHierarchy hierarchy,
            PrototypeCampaignArmyState army, PrototypeTerritoryTile tile)
        {
            if (army == null || tile == null || string.IsNullOrEmpty(tile.ownerFactionId))
                return false;
            if (hierarchy == null || !hierarchy.IsSovereign(army.factionId))
                return tile.ownerFactionId == army.factionId;
            return hierarchy.GetPoliticalRoot(tile.ownerFactionId) == army.factionId;
        }

        public void ReconcilePositions(PrototypeTerritoryWorld territory,
            PrototypeFactionHierarchy hierarchy = null)
        {
            if (territory == null) return;
            for (int i = armies.Count - 1; i >= 0; i--)
            {
                PrototypeCampaignArmyState army = armies[i];
                if (army == null || string.IsNullOrEmpty(army.factionId) ||
                    territory.IsFactionEliminated(army.factionId))
                {
                    armies.RemoveAt(i);
                    continue;
                }

                PrototypeTerritoryTile current = territory.GetTile(army.tileX, army.tileZ);
                if (IsValidArmyStationing(hierarchy, army, current)) continue;

                // A surviving army must never remain stranded on neutral or enemy land.
                // If its realm has no owned tile left, the political elimination path
                // should already have removed it; discard the orphan record defensively.
                PrototypeTerritoryTile recovery = null;
                int bestDistance = int.MaxValue;
                for (int tileIndex = 0; tileIndex < territory.tiles.Count; tileIndex++)
                {
                    PrototypeTerritoryTile candidate = territory.tiles[tileIndex];
                    if (!IsValidArmyStationing(hierarchy, army, candidate)) continue;
                    int distance = PrototypeMathf.Abs(candidate.x - army.tileX) +
                        PrototypeMathf.Abs(candidate.z - army.tileZ);
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    recovery = candidate;
                }

                if (recovery == null)
                {
                    armies.RemoveAt(i);
                    continue;
                }

                army.tileX = recovery.x;
                army.tileZ = recovery.z;
                army.targetFactionId = string.Empty;
                army.order = PrototypeCampaignArmyOrder.Defend;
                army.cooldownUntilTurn = PrototypeMathf.Max(army.cooldownUntilTurn, territory.turn);
                army.lastBattleTurn = PrototypeMathf.Max(army.lastBattleTurn, territory.turn);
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
            if (saved == null || hierarchy == null || territory == null) return false;
            int expected = 0;
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated) continue;
                for (int t = 0; t < territory.tiles.Count; t++)
                    if (territory.tiles[t] != null &&
                        territory.tiles[t].ownerFactionId == faction.factionId)
                    { expected++; break; }
            }
            if (saved.Count != expected) return false;
            var ids = new HashSet<string>();
            var copy = new List<PrototypeCampaignArmyState>(saved.Count);
            for (int i = 0; i < saved.Count; i++)
            {
                PrototypeCampaignArmyState a = saved[i];
                PrototypeTerritoryTile tile = a == null ? null : territory.GetTile(a.tileX, a.tileZ);
                if (a == null || string.IsNullOrEmpty(a.factionId) || hierarchy.Find(a.factionId) == null ||
                    hierarchy.Find(a.factionId).isPlayer || hierarchy.Find(a.factionId).isEliminated ||
                    !ids.Add(a.factionId) || tile == null ||
                    tile.ownerFactionId != a.factionId || a.cooldownUntilTurn < 0 || a.lastBattleTurn < -1 ||
                    (a.lastBattleTurn >= 0 && a.cooldownUntilTurn < a.lastBattleTurn) ||
                    !Enum.IsDefined(typeof(PrototypeCampaignArmyOrder), a.order) ||
                    (!string.IsNullOrEmpty(a.targetFactionId) &&
                     (hierarchy.Find(a.targetFactionId) == null ||
                      hierarchy.Find(a.targetFactionId).isEliminated ||
                      !hierarchy.Find(a.targetFactionId).IsIndependent ||
                      hierarchy.AreInSameRealm(a.factionId, a.targetFactionId))))
                    return false;
                copy.Add(new PrototypeCampaignArmyState {
                    factionId=a.factionId, tileX=a.tileX, tileZ=a.tileZ,
                    targetFactionId=a.targetFactionId, order=a.order,
                    cooldownUntilTurn=a.cooldownUntilTurn, lastBattleTurn=a.lastBattleTurn
                });
            }
            for (int i = 0; i < hierarchy.Factions.Count; i++)
            {
                PrototypeFaction faction = hierarchy.Factions[i];
                if (faction == null || faction.isPlayer || faction.isEliminated) continue;
                bool ownsTerritory = false;
                for (int t = 0; t < territory.tiles.Count; t++)
                    if (territory.tiles[t] != null &&
                        territory.tiles[t].ownerFactionId == faction.factionId)
                    { ownsTerritory = true; break; }
                if (ownsTerritory && !ids.Contains(faction.factionId)) return false;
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
