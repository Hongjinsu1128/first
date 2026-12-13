import { dispatchMarch } from "./march";
import { calculateEconomyRates } from "./economy";
import { enqueueBuilding, enqueueUnitTraining } from "./queues";
import type { BuildingType, ResourceType } from "./types";
import type { FactionGameState, GameState } from "./storage";

export type TributePolicy = "generous" | "standard" | "harsh";
export type VassalState = "loyal" | "restless" | "disloyal" | "rebellion";

export interface VassalRelation {
  overlordFactionId: string;
  vassalFactionId: string;
  /** Effective hourly tribute rate; retained for compatibility with older saves. */
  tributeRate: number;
  tributeIntervalSeconds: number;
  nextTributeAt: number;
  /** Missing policy/discontent fields are migrated in-memory from legacy tributeRate. */
  tributePolicy?: TributePolicy;
  discontent?: number;
  /** A pending target is consumed when the vassal next evaluates its orders. */
  pendingAttackTargetTerritoryId?: string;
}

export interface AIFactionTickResult {
  state: GameState;
  events: AIFactionEvent[];
}

export type AIFactionEvent =
  | { kind: "ai_building_queued"; factionId: string; buildingType: BuildingType }
  | { kind: "ai_training_queued"; factionId: string; unitType: string; quantity: number }
  | { kind: "tribute_paid"; overlordFactionId: string; vassalFactionId: string; resources: Record<ResourceType, number> }
  | { kind: "joint_attack_dispatched"; overlordFactionId: string; vassalFactionId: string; targetTerritoryId: string; marchId: string }
  | { kind: "joint_attack_unavailable"; overlordFactionId: string; vassalFactionId: string; targetTerritoryId: string };

export const AI_FACTION_RULES = {
  decisionIntervalSeconds: 300,
  tributeRate: 0.2,
  tributeIntervalSeconds: 3600,
  jointAttackGarrisonShare: 0.5,
  trainingBatchSize: 5,
  maxVassals: 8,
  minimumAcceptanceScore: 100,
} as const;

const RESOURCE_KEYS: readonly ResourceType[] = ["wood", "stone", "iron", "food", "gold"];

export type RulerRank = "lord" | "grand_lord" | "king";
export const RANK_GOVERNANCE_RULES = {
  maxDirectVassals: { lord: 0, grand_lord: 3, king: 8 },
  acceptanceRankBonus: { lord: 0, grand_lord: 15, king: 45 },
} as const;

function getRulerRank(faction: FactionGameState): RulerRank {
  if (faction.isKing || faction.rank === "king") return "king";
  return faction.rank === "grand_lord" ? "grand_lord" : "lord";
}
const RESOURCE_BUILDINGS: readonly BuildingType[] = [
  "lumber_mill", "quarry", "iron_mine", "farm", "trading_post",
];

function factionById(state: GameState, factionId: string): FactionGameState {
  const faction = state.factions.find((item) => item.id === factionId);
  if (!faction) throw new Error(`Unknown faction: ${factionId}.`);
  return faction;
}

/** Marks every non-player faction as independently simulated AI. */
export function initializeAIFactions(state: GameState, playerFactionId: string): GameState {
  if (!state.factions.some((faction) => faction.id === playerFactionId)) {
    throw new Error(`Unknown player faction: ${playerFactionId}.`);
  }
  return {
    ...state,
    factions: state.factions.map((faction) => faction.id === playerFactionId
      ? { ...faction, aiControlled: false, nextAiDecisionAt: undefined }
      : { ...faction, aiControlled: true, nextAiDecisionAt: state.elapsedSeconds }),
  };
}

function wouldCreateCycle(
  relations: readonly VassalRelation[],
  overlordFactionId: string,
  vassalFactionId: string,
): boolean {
  let current = overlordFactionId;
  const visited = new Set<string>([vassalFactionId]);
  while (true) {
    if (visited.has(current)) return true;
    visited.add(current);
    const parent = relations.find((relation) => relation.vassalFactionId === current);
    if (!parent) return false;
    current = parent.overlordFactionId;
  }
}

/**
 * Provisional diplomacy score based on CORE SPEC v1.0.
 * Army strength is the sum of deployed unit counts; adjacency uses cardinally
 * neighboring owned tiles. Shared-enemy pressure is represented by both sides
 * currently marching against the same hostile faction.
 */
export function calculateVassalAcceptanceScore(
  state: GameState,
  overlordFactionId: string,
  vassalFactionId: string,
): number {
  const overlord = factionById(state, overlordFactionId);
  const vassal = factionById(state, vassalFactionId);
  const army = (faction: FactionGameState) =>
    Object.values(faction.units).reduce<number>((sum, count) => sum + (count ?? 0), 0);
  const overlordArmy = army(overlord);
  const vassalArmy = army(vassal);
  const powerRatio = vassalArmy > 0 ? overlordArmy / vassalArmy : overlordArmy > 0 ? 3 : 0;
  const overlordTiles = state.territories.filter((t) => t.ownerFactionId === overlordFactionId);
  const vassalTiles = state.territories.filter((t) => t.ownerFactionId === vassalFactionId);
  const isAdjacent = overlordTiles.some((a) => vassalTiles.some((b) =>
    Math.abs(a.position.x - b.position.x) + Math.abs(a.position.y - b.position.y) === 1));
  const targetIds = (factionId: string) => new Set(state.marches
    .filter((march) => march.factionId === factionId)
    .map((march) => state.territories.find((t) =>
      t.position.x === march.destination.x && t.position.y === march.destination.y)?.ownerFactionId)
    .filter((id): id is string => !!id && id !== overlordFactionId && id !== vassalFactionId));
  const overlordTargets = targetIds(overlordFactionId);
  const sharesEnemy = [...targetIds(vassalFactionId)].some((id) => overlordTargets.has(id));
  const powerScore = Math.min(75, Math.max(0, powerRatio * 25));
  const rankBonus = RANK_GOVERNANCE_RULES.acceptanceRankBonus[getRulerRank(overlord)];
  const geoScore = (isAdjacent ? 15 : 0) + (sharesEnemy ? 15 : 0);
  const existingOverlord = (state.vassalRelations ?? []).find((r) => r.vassalFactionId === vassalFactionId);
  const overlordPenalty = existingOverlord
    ? (factionById(state, existingOverlord.overlordFactionId).isKing ? -20 : -40)
    : 0;
  return Math.round(powerScore + rankBonus + geoScore + overlordPenalty);
}

/** Establishes a separate vassal faction; territory, troops and identity are not absorbed. */
export function establishVassalage(
  state: GameState,
  overlordFactionId: string,
  vassalFactionId: string,
): GameState {
  if (overlordFactionId === vassalFactionId) throw new Error("A faction cannot become its own vassal.");
  const overlord = factionById(state, overlordFactionId);
  const vassal = factionById(state, vassalFactionId);
  if (vassal.isKing || vassal.rank === "king") throw new Error("A crowned king cannot become a vassal.");
  const overlordRank = getRulerRank(overlord);
  if (overlordRank === "lord") throw new Error("Only a grand lord or king can establish vassalage.");
  const relations = state.vassalRelations ?? [];
  if (relations.some((relation) => relation.vassalFactionId === vassalFactionId)) {
    throw new Error("Faction is already a vassal.");
  }
  const maxDirectVassals = RANK_GOVERNANCE_RULES.maxDirectVassals[overlordRank];
  if (relations.filter((relation) => relation.overlordFactionId === overlordFactionId).length >= maxDirectVassals) {
    throw new Error(`A ${overlordRank.replace("_", " ")} may have at most ${maxDirectVassals} direct vassals.`);
  }
  const acceptanceScore = calculateVassalAcceptanceScore(state, overlordFactionId, vassalFactionId);
  if (acceptanceScore < AI_FACTION_RULES.minimumAcceptanceScore) {
    throw new Error(`Vassal acceptance score ${acceptanceScore} is below the required ${AI_FACTION_RULES.minimumAcceptanceScore}.`);
  }
  if (wouldCreateCycle(relations, overlordFactionId, vassalFactionId)) {
    throw new Error("Vassalage would create a hierarchy cycle.");
  }
  const now = state.elapsedSeconds;
  return {
    ...state,
    factions: state.factions.map((item) => item.id === vassalFactionId
      ? { ...item, aiControlled: true }
      : item),
    vassalRelations: [...relations, {
      overlordFactionId,
      vassalFactionId,
      tributeRate: AI_FACTION_RULES.tributeRate,
      tributeIntervalSeconds: AI_FACTION_RULES.tributeIntervalSeconds,
      nextTributeAt: now + AI_FACTION_RULES.tributeIntervalSeconds,
      tributePolicy: "standard",
      discontent: 0,
    }],
  };
}

/** Queues a joint attack request; the vassal remains an independently controlled faction. */
function isFriendlyTerritory(
  state: GameState,
  overlordFactionId: string,
  ownerFactionId: string | null,
): boolean {
  if (ownerFactionId === null) return false;
  if (ownerFactionId === overlordFactionId) return true;
  return (state.vassalRelations ?? []).some((relation) =>
    relation.overlordFactionId === overlordFactionId
    && relation.vassalFactionId === ownerFactionId);
}

export function requestJointAttack(
  state: GameState,
  overlordFactionId: string,
  targetTerritoryId: string,
): GameState {
  const target = state.territories.find((territory) => territory.id === targetTerritoryId);
  if (!target) throw new Error(`Unknown target territory: ${targetTerritoryId}.`);
  if (target.ownerFactionId === null || isFriendlyTerritory(state, overlordFactionId, target.ownerFactionId)) {
    throw new Error("Joint attacks require a territory owned by a hostile faction.");
  }
  const overlordRank = getRulerRank(factionById(state, overlordFactionId));
  if (overlordRank === "lord") {
    throw new Error("Only a grand lord or king can issue joint attack orders.");
  }
  const matching = (state.vassalRelations ?? []).filter((relation) =>
    relation.overlordFactionId === overlordFactionId);
  if (matching.length === 0) throw new Error("The ruler has no direct vassal factions.");
  return {
    ...state,
    vassalRelations: (state.vassalRelations ?? []).map((relation) =>
      relation.overlordFactionId === overlordFactionId
        ? { ...relation, pendingAttackTargetTerritoryId: targetTerritoryId }
        : relation),
  };
}

export const VASSAL_POLICY_RULES = {
  tributeRate: { generous: 0.1, standard: 0.2, harsh: 0.35 },
  discontentPerHour: { generous: -2, standard: 0, harsh: 3 },
  strikeDispatchRate: { generous: 0.4, standard: 0.25, harsh: 0.1 },
  stateThresholds: { restless: 40, disloyal: 70, rebellion: 90 },
  weakOverlordDiscontentPerHour: 4,
} as const;

export function getVassalPolicy(relation: VassalRelation): TributePolicy {
  if (relation.tributePolicy) return relation.tributePolicy;
  // Preserve the old fixed 10% tribute behavior for saves created before policies existed.
  if (relation.tributeRate <= 0.1) return "generous";
  if (relation.tributeRate <= 0.2) return "standard";
  return "harsh";
}

export function getVassalState(discontent: number): VassalState {
  if (discontent >= VASSAL_POLICY_RULES.stateThresholds.rebellion) return "rebellion";
  if (discontent >= VASSAL_POLICY_RULES.stateThresholds.disloyal) return "disloyal";
  if (discontent >= VASSAL_POLICY_RULES.stateThresholds.restless) return "restless";
  return "loyal";
}

export function setVassalTributePolicy(
  state: GameState,
  overlordFactionId: string,
  vassalFactionId: string,
  policy: TributePolicy,
): GameState {
  if (!(policy in VASSAL_POLICY_RULES.tributeRate)) throw new Error("Unknown vassal tribute policy.");
  const relation = (state.vassalRelations ?? []).find((item) =>
    item.overlordFactionId === overlordFactionId && item.vassalFactionId === vassalFactionId);
  if (!relation) throw new Error("The faction is not a direct vassal of this overlord.");
  const tributeRate = VASSAL_POLICY_RULES.tributeRate[policy];
  return {
    ...state,
    vassalRelations: (state.vassalRelations ?? []).map((item) =>
      item === relation ? { ...item, tributePolicy: policy, tributeRate } : item),
  };
}

function factionPowerRatio(state: GameState, relation: VassalRelation): number {
  const army = (factionId: string) => {
    const faction = factionById(state, factionId);
    return Object.values(faction.units).reduce<number>((sum, count) => sum + (count ?? 0), 0);
  };
  const overlordArmy = army(relation.overlordFactionId);
  const vassalArmy = army(relation.vassalFactionId);
  return vassalArmy > 0 ? overlordArmy / vassalArmy : overlordArmy > 0 ? 3 : 0;
}

function payTribute(
  state: GameState,
  relation: VassalRelation,
  policy: TributePolicy,
  discontent: number,
): { state: GameState; paid: Record<ResourceType, number> } {
  const vassal = factionById(state, relation.vassalFactionId);
  const overlord = factionById(state, relation.overlordFactionId);
  const stateAtPayment = getVassalState(discontent);
  const stateMultiplier = stateAtPayment === "loyal" ? 1 : stateAtPayment === "restless" ? 0.75 : 0;
  const rate = VASSAL_POLICY_RULES.tributeRate[policy] * stateMultiplier;
  const hourlyRates = calculateEconomyRates(state)[vassal.id];
  const paid = {} as Record<ResourceType, number>;
  const vassalResources = { ...vassal.resources };
  const overlordResources = { ...overlord.resources };
  for (const key of RESOURCE_KEYS) {
    const producedPerHour = Math.max(0, hourlyRates[key]);
    const amount = Math.min(vassalResources[key], Math.floor(producedPerHour * rate));
    paid[key] = amount;
    vassalResources[key] -= amount;
    overlordResources[key] += amount;
  }
  return {
    state: {
      ...state,
      factions: state.factions.map((faction) => {
        if (faction.id === vassal.id) return { ...faction, resources: vassalResources };
        if (faction.id === overlord.id) return { ...faction, resources: overlordResources };
        return faction;
      }),
    },
    paid,
  };
}

function queueAutonomousDecision(
  state: GameState,
  factionId: string,
  now: number,
): { state: GameState; events: AIFactionEvent[] } {
  let next = state;
  const faction = factionById(next, factionId);
  if (faction.queues.buildings.length === 0) {
    // Basic unit training requires a barracks; without it an AI faction could never raise troops,
    // expand or fight. Build it first, then cycle the lowest-level resource building.
    const buildingType: BuildingType = (faction.buildings?.barracks ?? 0) < 1
      ? "barracks"
      : [...RESOURCE_BUILDINGS].sort((a, b) =>
        (faction.buildings?.[a] ?? 0) - (faction.buildings?.[b] ?? 0))[0];
    try {
      next = enqueueBuilding(next, factionId, buildingType, `ai-building-${factionId}-${Math.floor(now)}`);
      return { state: next, events: [{ kind: "ai_building_queued", factionId, buildingType }] };
    } catch {
      // If resources cannot fund a building, try a basic military batch below.
    }
  }
  const refreshed = factionById(next, factionId);
  if (refreshed.queues.units.length === 0) {
    try {
      next = enqueueUnitTraining(
        next, factionId, "spearman", AI_FACTION_RULES.trainingBatchSize,
        `ai-training-${factionId}-${Math.floor(now)}`,
      );
      return {
        state: next,
        events: [{ kind: "ai_training_queued", factionId, unitType: "spearman",
          quantity: AI_FACTION_RULES.trainingBatchSize }],
      };
    } catch {
      // No affordable action this decision cycle.
    }
  }
  return { state: next, events: [] };
}

function dispatchVassalAttack(
  state: GameState,
  relation: VassalRelation,
  targetTerritoryId: string,
  now: number,
): { state: GameState; event: AIFactionEvent } {
  const vassal = factionById(state, relation.vassalFactionId);
  if (state.marches.some((march) => march.factionId === relation.vassalFactionId)) {
    return { state, event: { kind: "joint_attack_unavailable", overlordFactionId: relation.overlordFactionId,
      vassalFactionId: relation.vassalFactionId, targetTerritoryId } };
  }
  const target = state.territories.find((territory) => territory.id === targetTerritoryId);
  if (!target || target.ownerFactionId === null
    || isFriendlyTerritory(state, relation.overlordFactionId, target.ownerFactionId)) {
    return { state, event: { kind: "joint_attack_unavailable", overlordFactionId: relation.overlordFactionId,
      vassalFactionId: relation.vassalFactionId, targetTerritoryId } };
  }
  const units: Record<string, number> = {};
  for (const unitType of ["spearman", "archer", "heavy_cavalry", "siege_engine"]) {
    const amount = Math.floor((vassal.units[unitType] ?? 0) * AI_FACTION_RULES.jointAttackGarrisonShare);
    if (amount > 0) units[unitType] = amount;
  }
  if (Object.keys(units).length === 0) {
    return { state, event: { kind: "joint_attack_unavailable", overlordFactionId: relation.overlordFactionId,
      vassalFactionId: relation.vassalFactionId, targetTerritoryId } };
  }
  const marchId = `vassal-attack-${relation.vassalFactionId}-${targetTerritoryId}-${Math.floor(now)}`;
  try {
    return {
      state: dispatchMarch(state, {
        id: marchId,
        factionId: relation.vassalFactionId,
        destination: target.position,
        units,
      }),
      event: { kind: "joint_attack_dispatched", overlordFactionId: relation.overlordFactionId,
        vassalFactionId: relation.vassalFactionId, targetTerritoryId, marchId },
    };
  } catch {
    return { state, event: { kind: "joint_attack_unavailable", overlordFactionId: relation.overlordFactionId,
      vassalFactionId: relation.vassalFactionId, targetTerritoryId } };
  }
}

/**
 * Advances deterministic AI decisions and vassal services using game time.
 * Call from the central simulation tick alongside economy, queues and marches.
 */
function dispatchAutonomousExpansion(
  state: GameState,
  factionId: string,
  now: number,
): GameState {
  if (state.marches.some((march) => march.factionId === factionId)) return state;
  const faction = factionById(state, factionId);
  const capital = state.territories.find((territory) =>
    territory.ownerFactionId === factionId && territory.kind === "capital");
  if (!capital) return state;

  const overlordId = (state.vassalRelations ?? []).find((relation) =>
    relation.vassalFactionId === factionId)?.overlordFactionId;
  const distance = (territory: GameState["territories"][number]): number =>
    Math.hypot(territory.position.x - capital.position.x, territory.position.y - capital.position.y);
  const neutralTargets = state.territories.filter((territory) =>
    territory.ownerFactionId === null && (territory.kind === "village" || territory.kind === "ruin"));
  const hostileTargets = state.territories.filter((territory) =>
    territory.ownerFactionId !== null
    && territory.ownerFactionId !== factionId
    && territory.ownerFactionId !== overlordId);
  const candidates = neutralTargets.length > 0 ? neutralTargets : hostileTargets;
  const target = [...candidates].sort((a, b) => distance(a) - distance(b)
    || a.id.localeCompare(b.id))[0];
  if (!target) return state;

  const units: Record<string, number> = {};
  for (const unitType of ["spearman", "archer", "heavy_cavalry", "siege_engine"]) {
    const amount = Math.floor((faction.units[unitType] ?? 0) * AI_FACTION_RULES.jointAttackGarrisonShare);
    if (amount > 0) units[unitType] = amount;
  }
  if (Object.values(units).reduce((sum, count) => sum + count, 0) < 5) return state;
  try {
    return dispatchMarch(state, {
      id: `ai-expansion-${factionId}-${target.id}-${Math.floor(now)}`,
      factionId,
      destination: target.position,
      units,
    });
  } catch {
    return state;
  }
}

export function tickAIFactions(state: GameState, dtSeconds: number): AIFactionTickResult {
  if (!Number.isFinite(dtSeconds) || dtSeconds < 0) {
    throw new Error("AI tick delta must be a finite, non-negative number of seconds.");
  }
  const now = state.elapsedSeconds + dtSeconds;
  let next: GameState = { ...state };
  const events: AIFactionEvent[] = [];
  const dueRelations = (next.vassalRelations ?? []).map((relation) => ({ ...relation }));

  for (const relation of dueRelations) {
    while (now >= relation.nextTributeAt) {
      const policy = getVassalPolicy(relation);
      const powerRatio = factionPowerRatio(next, relation);
      const policyDelta = VASSAL_POLICY_RULES.discontentPerHour[policy];
      const weaknessDelta = powerRatio < 1.5 ? VASSAL_POLICY_RULES.weakOverlordDiscontentPerHour : 0;
      const discontent = Math.min(100, Math.max(0, (relation.discontent ?? 0) + policyDelta + weaknessDelta));
      relation.tributePolicy = policy;
      relation.discontent = discontent;
      relation.tributeRate = VASSAL_POLICY_RULES.tributeRate[policy];
      const result = payTribute(next, relation, policy, discontent);
      next = result.state;
      events.push({ kind: "tribute_paid", overlordFactionId: relation.overlordFactionId,
        vassalFactionId: relation.vassalFactionId, resources: result.paid });
      relation.nextTributeAt += relation.tributeIntervalSeconds;
    }
    if (relation.pendingAttackTargetTerritoryId) {
      const result = dispatchVassalAttack(next, relation, relation.pendingAttackTargetTerritoryId, now);
      next = result.state;
      events.push(result.event);
    }
  }

  next = {
    ...next,
    vassalRelations: dueRelations.map((relation) => ({
      ...relation,
      pendingAttackTargetTerritoryId: undefined,
    })),
  };

  for (const faction of [...next.factions]) {
    if (!faction.aiControlled) continue;
    const lastDecision = faction.nextAiDecisionAt ?? 0;
    if (now < lastDecision) continue;
    const result = queueAutonomousDecision(next, faction.id, now);
    next = {
      ...result.state,
      factions: result.state.factions.map((item) => item.id === faction.id
        ? { ...item, nextAiDecisionAt: now + AI_FACTION_RULES.decisionIntervalSeconds }
        : item),
    };
    next = dispatchAutonomousExpansion(next, faction.id, now);
    events.push(...result.events);
  }

  return { state: next, events };
}
