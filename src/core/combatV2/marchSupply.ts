import type { UnitStack } from "./types";
import { COMBAT_PARAMETER_MANIFEST } from "./parameters";
import { decimalToQ, divQ, mulQ } from "./fixedPoint";
import type { CombatParameterManifest, CombatTerrain, MarchLifecycleState } from "./types";

const Q = 1_000_000n;
const SECONDS_PER_GAME_HOUR = 3_600n;

export interface CombatFoodAccount {
  readonly factionId: string;
  readonly balanceQ: bigint;
  readonly reservedQ: bigint;
}

export interface CombatMarchOrder {
  readonly marchId: string;
  readonly commandId: string;
  readonly ownerFactionId: string;
  readonly stackIds: readonly string[];
  readonly pathTileKeys: readonly string[];
  readonly currentTileIndex: number;
  readonly progressOnEdgeQ: bigint;
  readonly state: MarchLifecycleState;
  readonly resumeState: "outbound" | "returning";
  readonly arrivalState: "occupying" | "stationed" | "returning";
  readonly safeStopIndex: number;
  readonly reservedFoodQ: bigint;
  /** Remainder numerator modulo 3600; retained to make split ticks lossless. */
  readonly foodRemainderNumerator: bigint;
  readonly lastUpdatedGameSecondQ: bigint;
}

export interface MarchMovementModifiers {
  /** Modifier applied once per traversed edge, keyed by the destination tile. Missing means neutral Q. */
  readonly movementModifierQByTileKey: Readonly<Record<string, bigint>>;
}

export interface MarchDispatchOutcome {
  readonly order: CombatMarchOrder;
  readonly account: CombatFoodAccount;
  readonly foodReservedQ: bigint;
  readonly travelTimeToSafeStopQ: bigint;
}

export interface MarchAdvanceOutcome {
  readonly order: CombatMarchOrder;
  readonly account: CombatFoodAccount;
  readonly foodCostQ: bigint;
  readonly movedEdges: number;
}

export interface FoodChargeOutcome {
  readonly account: CombatFoodAccount;
  readonly foodCostQ: bigint;
  readonly foodRemainderNumerator: bigint;
  readonly paidGameSecondsQ: bigint;
  readonly shortage: boolean;
}

export interface CombatTickEvent {
  readonly phase: "support_arrival" | "attack";
  readonly arrivalGameSecondQ: bigint;
  readonly territoryId: string;
  readonly commandId: string;
}

function compareUtf8(a: string, b: string): number {
  const encoder = new TextEncoder();
  const left = encoder.encode(a), right = encoder.encode(b);
  for (let i = 0; i < Math.min(left.length, right.length); i += 1) {
    if (left[i] !== right[i]) return left[i] - right[i];
  }
  return left.length - right.length;
}

function assertFoodAccount(account: CombatFoodAccount): void {
  if (!account.factionId.trim() || account.balanceQ < 0n || account.reservedQ < 0n
    || account.reservedQ > account.balanceQ) {
    throw new RangeError("Invalid food account balance/reservation.");
  }
}

function getStacks(
  stackIds: readonly string[],
  stacksById: Readonly<Record<string, UnitStack>>,
  ownerFactionId?: string,
  allowedStates: readonly UnitStack["state"][] = ["reserved", "marching", "returning"],
): UnitStack[] {
  if (stackIds.length === 0 || new Set(stackIds).size !== stackIds.length) {
    throw new Error("March requires unique, non-empty stack IDs.");
  }
  const stacks = stackIds.map((id) => {
    const stack = stacksById[id];
    if (!stack || stack.quantity <= 0) throw new Error(`Missing or empty march stack: ${id}`);
    if (ownerFactionId !== undefined && stack.ownerFactionId !== ownerFactionId) {
      throw new Error("A single march order cannot mix force owners; vassal forces use separate orders.");
    }
    if (!allowedStates.includes(stack.state)) {
      throw new Error(`Stack is not reserved for marching: ${id}`);
    }
    return stack;
  });
  return stacks.sort((a, b) => compareUtf8(a.ownerFactionId, b.ownerFactionId)
    || compareUtf8(a.unitId, b.unitId)
    || compareUtf8(a.sourceTerritoryId, b.sourceTerritoryId)
    || compareUtf8(a.commandId ?? "", b.commandId ?? "")
    || compareUtf8(a.stackId, b.stackId));
}

export function calculateFoodRatePerHour(
  stacks: readonly UnitStack[],
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): bigint {
  let rate = 0n;
  for (const stack of stacks) {
    if (!Number.isSafeInteger(stack.quantity) || stack.quantity < 0) {
      throw new RangeError(`Invalid march stack quantity: ${stack.stackId}`);
    }
    const foodQ = decimalToQ(manifest.units[stack.unitId].food);
    if (foodQ % Q !== 0n) throw new Error("FOOD unit parameters must be integer units per game-hour.");
    rate += BigInt(stack.quantity) * (foodQ / Q);
  }
  return rate;
}

export function calculateSlowestSpeedQ(
  stacks: readonly UnitStack[],
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): bigint {
  if (stacks.length === 0) throw new Error("Cannot calculate speed for an empty march.");
  let slowest: bigint | null = null;
  for (const stack of stacks) {
    const speedQ = decimalToQ(manifest.units[stack.unitId].spd);
    if (speedQ <= 0n) throw new RangeError(`Invalid SPD for ${stack.unitId}`);
    slowest = slowest === null || speedQ < slowest ? speedQ : slowest;
  }
  return slowest!;
}

export function terrainMovementModifierQ(
  terrain: CombatTerrain,
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): bigint {
  const modifier = decimalToQ(manifest.terrain[terrain].marchSpeed);
  if (modifier <= 0n) throw new RangeError(`Invalid terrain movement modifier: ${terrain}`);
  return modifier;
}

export function calculateEffectiveSpeedQ(
  stacks: readonly UnitStack[],
  movementModifierQ: bigint,
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): bigint {
  if (movementModifierQ <= 0n) throw new RangeError("Movement modifier must be positive.");
  const speedQ = mulQ(calculateSlowestSpeedQ(stacks, manifest), movementModifierQ);
  if (speedQ <= 0n) throw new RangeError("Effective march speed must be positive.");
  return speedQ;
}

export function calculateEdgeTravelTimeQ(effectiveSpeedQ: bigint): bigint {
  if (effectiveSpeedQ <= 0n) throw new RangeError("Effective march speed must be positive.");
  return divQ(SECONDS_PER_GAME_HOUR * Q, effectiveSpeedQ);
}

function edgeModifier(
  tileKey: string,
  modifiers: MarchMovementModifiers,
): bigint {
  const modifier = modifiers.movementModifierQByTileKey[tileKey] ?? Q;
  if (modifier <= 0n) throw new RangeError(`Invalid movement modifier for tile ${tileKey}`);
  return modifier;
}

export function calculateTravelTimeToIndexQ(
  order: Pick<CombatMarchOrder, "pathTileKeys" | "currentTileIndex" | "progressOnEdgeQ">,
  stacks: readonly UnitStack[],
  targetIndex: number,
  modifiers: MarchMovementModifiers,
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): bigint {
  if (!Number.isSafeInteger(targetIndex) || targetIndex < order.currentTileIndex
    || targetIndex >= order.pathTileKeys.length) throw new RangeError("Invalid march safe-stop index.");
  if (order.currentTileIndex < 0 || order.currentTileIndex >= order.pathTileKeys.length
    || order.progressOnEdgeQ < 0n || order.progressOnEdgeQ >= Q) {
    throw new RangeError("Invalid current march position.");
  }
  let travelTimeQ = 0n;
  for (let edgeIndex = order.currentTileIndex; edgeIndex < targetIndex; edgeIndex += 1) {
    const destinationTile = order.pathTileKeys[edgeIndex + 1];
    const speedQ = calculateEffectiveSpeedQ(stacks, edgeModifier(destinationTile, modifiers), manifest);
    const edgeTimeQ = calculateEdgeTravelTimeQ(speedQ);
    travelTimeQ += edgeIndex === order.currentTileIndex
      ? mulQ(edgeTimeQ, Q - order.progressOnEdgeQ)
      : edgeTimeQ;
  }
  return travelTimeQ;
}

export function calculateFoodCostQ(
  foodRatePerHour: bigint,
  elapsedGameSecondsQ: bigint,
  remainderNumerator = 0n,
): { costQ: bigint; remainderNumerator: bigint } {
  if (foodRatePerHour < 0n || elapsedGameSecondsQ < 0n
    || remainderNumerator < 0n || remainderNumerator >= SECONDS_PER_GAME_HOUR) {
    throw new RangeError("Invalid FOOD cost inputs.");
  }
  const numerator = foodRatePerHour * elapsedGameSecondsQ + remainderNumerator;
  return {
    costQ: numerator / SECONDS_PER_GAME_HOUR,
    remainderNumerator: numerator % SECONDS_PER_GAME_HOUR,
  };
}

function ceilFoodCostQ(foodRatePerHour: bigint, elapsedGameSecondsQ: bigint, remainderNumerator: bigint): bigint {
  const numerator = foodRatePerHour * elapsedGameSecondsQ + remainderNumerator;
  return (numerator + SECONDS_PER_GAME_HOUR - 1n) / SECONDS_PER_GAME_HOUR;
}

function maxAffordableGameSecondsQ(
  foodRatePerHour: bigint,
  availableFoodQ: bigint,
  remainderNumerator: bigint,
): bigint {
  if (foodRatePerHour === 0n) return 0n;
  const maxNumerator = (availableFoodQ + 1n) * SECONDS_PER_GAME_HOUR - 1n - remainderNumerator;
  return maxNumerator <= 0n ? 0n : maxNumerator / foodRatePerHour;
}

/** Charge all-state FOOD upkeep from unreserved stock; never creates debt or starvation casualties. */
export function chargeFoodUpkeep(
  account: CombatFoodAccount,
  foodRatePerHour: bigint,
  elapsedGameSecondsQ: bigint,
  remainderNumerator = 0n,
): FoodChargeOutcome {
  assertFoodAccount(account);
  const available = account.balanceQ - account.reservedQ;
  const desired = calculateFoodCostQ(foodRatePerHour, elapsedGameSecondsQ, remainderNumerator);
  if (desired.costQ <= available) {
    return {
      account: { ...account, balanceQ: account.balanceQ - desired.costQ },
      foodCostQ: desired.costQ,
      foodRemainderNumerator: desired.remainderNumerator,
      paidGameSecondsQ: elapsedGameSecondsQ,
      shortage: false,
    };
  }
  const paidGameSecondsQ = maxAffordableGameSecondsQ(foodRatePerHour, available, remainderNumerator);
  const paid = calculateFoodCostQ(foodRatePerHour, paidGameSecondsQ, remainderNumerator);
  return {
    account: { ...account, balanceQ: account.balanceQ - paid.costQ },
    foodCostQ: paid.costQ,
    foodRemainderNumerator: paid.remainderNumerator,
    paidGameSecondsQ,
    shortage: true,
  };
}

export function advanceGameClockQ(
  elapsedGameSecondsQ: bigint,
  realDeltaSecondsQ: bigint,
  gameSpeedQ: bigint,
): bigint {
  if (elapsedGameSecondsQ < 0n || realDeltaSecondsQ < 0n || gameSpeedQ <= 0n) {
    throw new RangeError("Invalid game clock inputs.");
  }
  return elapsedGameSecondsQ + mulQ(realDeltaSecondsQ, gameSpeedQ);
}

export function dispatchCombatMarch(
  input: {
    readonly marchId: string;
    readonly commandId: string;
    readonly ownerFactionId: string;
    readonly stackIds: readonly string[];
    readonly pathTileKeys: readonly string[];
    readonly safeStopIndex: number;
    readonly travelState?: "outbound" | "returning";
    readonly arrivalState: "occupying" | "stationed" | "returning";
    readonly gameSecondQ: bigint;
  },
  stacksById: Readonly<Record<string, UnitStack>>,
  account: CombatFoodAccount,
  modifiers: MarchMovementModifiers,
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): MarchDispatchOutcome {
  assertFoodAccount(account);
  if (input.gameSecondQ < 0n) throw new RangeError("March start time cannot be negative.");
  if (input.arrivalState !== "occupying" && input.arrivalState !== "stationed" && input.arrivalState !== "returning") {
    throw new Error("Invalid march arrival state.");
  }
  if (!input.marchId.trim() || !input.commandId.trim() || !input.ownerFactionId.trim()) {
    throw new Error("March identity fields must be non-empty.");
  }
  if (account.factionId !== input.ownerFactionId) throw new Error("March food must be paid by its owning faction.");
  if (input.pathTileKeys.length < 2 || input.pathTileKeys.some((tile) => !tile.trim())) {
    throw new Error("March path must contain at least an origin and destination tile.");
  }
  const stacks = getStacks(input.stackIds, stacksById, input.ownerFactionId);
  if (stacks.some((stack) => stack.commandId !== input.commandId)) {
    throw new Error("Every march stack must be reserved by the initiating command.");
  }
  const travelState = input.travelState ?? "outbound";
  const orderBase: CombatMarchOrder = {
    marchId: input.marchId,
    commandId: input.commandId,
    ownerFactionId: input.ownerFactionId,
    stackIds: stacks.map((stack) => stack.stackId),
    pathTileKeys: [...input.pathTileKeys],
    currentTileIndex: 0,
    progressOnEdgeQ: 0n,
    state: input.safeStopIndex === 0 ? "awaiting_supply" : travelState,
    resumeState: travelState,
    arrivalState: input.arrivalState,
    safeStopIndex: input.safeStopIndex,
    reservedFoodQ: 0n,
    foodRemainderNumerator: 0n,
    lastUpdatedGameSecondQ: input.gameSecondQ,
  };
  const travelTimeToSafeStopQ = calculateTravelTimeToIndexQ(orderBase, stacks, input.safeStopIndex, modifiers, manifest);
  const foodRatePerHour = calculateFoodRatePerHour(stacks, manifest);
  const foodReservedQ = ceilFoodCostQ(foodRatePerHour, travelTimeToSafeStopQ, orderBase.foodRemainderNumerator);
  const availableFoodQ = account.balanceQ - account.reservedQ;
  if (availableFoodQ < foodReservedQ) {
    throw new Error("Insufficient food to reach the next safe supply stop; march rejected.");
  }
  return {
    order: { ...orderBase, reservedFoodQ: foodReservedQ },
    account: { ...account, reservedQ: account.reservedQ + foodReservedQ },
    foodReservedQ,
    travelTimeToSafeStopQ,
  };
}

function moveMarchForTime(
  order: CombatMarchOrder,
  stacks: readonly UnitStack[],
  elapsedGameSecondsQ: bigint,
  modifiers: MarchMovementModifiers,
  manifest: CombatParameterManifest,
): { order: CombatMarchOrder; movedEdges: number } {
  let currentTileIndex = order.currentTileIndex;
  let progressOnEdgeQ = order.progressOnEdgeQ;
  let remainingTimeQ = elapsedGameSecondsQ;
  let movedEdges = 0;
  while (currentTileIndex < order.safeStopIndex && remainingTimeQ > 0n) {
    const nextTile = order.pathTileKeys[currentTileIndex + 1];
    const speedQ = calculateEffectiveSpeedQ(stacks, edgeModifier(nextTile, modifiers), manifest);
    const edgeTimeQ = calculateEdgeTravelTimeQ(speedQ);
    const edgeRemainingTimeQ = mulQ(edgeTimeQ, Q - progressOnEdgeQ);
    if (remainingTimeQ >= edgeRemainingTimeQ) {
      remainingTimeQ -= edgeRemainingTimeQ;
      currentTileIndex += 1;
      progressOnEdgeQ = 0n;
      movedEdges += 1;
    } else {
      const progressDeltaQ = divQ(remainingTimeQ, edgeTimeQ);
      progressOnEdgeQ = progressOnEdgeQ + progressDeltaQ >= Q ? Q - 1n : progressOnEdgeQ + progressDeltaQ;
      remainingTimeQ = 0n;
    }
  }
  return { order: { ...order, currentTileIndex, progressOnEdgeQ }, movedEdges };
}

export function advanceCombatMarch(
  order: CombatMarchOrder,
  stacksById: Readonly<Record<string, UnitStack>>,
  account: CombatFoodAccount,
  elapsedGameSecondsQ: bigint,
  modifiers: MarchMovementModifiers,
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): MarchAdvanceOutcome {
  assertFoodAccount(account);
  if (elapsedGameSecondsQ < 0n) throw new RangeError("Elapsed game time cannot be negative.");
  const allowedStates: readonly UnitStack["state"][] = order.state === "occupying" ? ["occupying"]
    : order.state === "stationed" ? ["stationed"]
      : order.resumeState === "returning" ? ["reserved", "marching", "returning"] : ["reserved", "marching"];
  const stacks = getStacks(order.stackIds, stacksById, order.ownerFactionId, allowedStates);
  const foodRate = calculateFoodRatePerHour(stacks, manifest);
  if (order.state === "awaiting_supply" || order.state === "occupying" || order.state === "stationed") {
    if (order.reservedFoodQ !== 0n) throw new Error("Stopped or stationed marches must not retain next-segment food reservations.");
    const charge = chargeFoodUpkeep(account, foodRate, elapsedGameSecondsQ, order.foodRemainderNumerator);
    return {
      order: { ...order, foodRemainderNumerator: charge.foodRemainderNumerator,
        lastUpdatedGameSecondQ: order.lastUpdatedGameSecondQ + elapsedGameSecondsQ },
      account: charge.account,
      foodCostQ: charge.foodCostQ,
      movedEdges: 0,
    };
  }

  const travelTimeToSafeStopQ = calculateTravelTimeToIndexQ(order, stacks, order.safeStopIndex, modifiers, manifest);
  const movementWindowQ = travelTimeToSafeStopQ < elapsedGameSecondsQ ? travelTimeToSafeStopQ : elapsedGameSecondsQ;
  const requiredSegmentFoodQ = ceilFoodCostQ(foodRate, travelTimeToSafeStopQ, order.foodRemainderNumerator);
  if (account.reservedQ < order.reservedFoodQ) {
    throw new Error("March food reservation is inconsistent with the faction ledger.");
  }
  if (order.reservedFoodQ < requiredSegmentFoodQ) {
    const released = order.reservedFoodQ;
    const nextAccount = { ...account, reservedQ: account.reservedQ - released };
    const charge = chargeFoodUpkeep(nextAccount, foodRate, elapsedGameSecondsQ, order.foodRemainderNumerator);
    return {
      order: { ...order, state: "awaiting_supply", safeStopIndex: order.currentTileIndex,
        reservedFoodQ: 0n, foodRemainderNumerator: charge.foodRemainderNumerator,
        lastUpdatedGameSecondQ: order.lastUpdatedGameSecondQ + elapsedGameSecondsQ },
      account: charge.account,
      foodCostQ: charge.foodCostQ,
      movedEdges: 0,
    };
  }

  const movementCost = calculateFoodCostQ(foodRate, movementWindowQ, order.foodRemainderNumerator);
  if (movementCost.costQ > order.reservedFoodQ) throw new Error("Reserved food is insufficient for the next movement interval.");
  const afterMovementAccount = {
    ...account,
    balanceQ: account.balanceQ - movementCost.costQ,
    reservedQ: account.reservedQ - movementCost.costQ,
  };
  const afterMovementOrder = {
    ...order,
    reservedFoodQ: order.reservedFoodQ - movementCost.costQ,
    foodRemainderNumerator: movementCost.remainderNumerator,
  };
  const moved = moveMarchForTime(afterMovementOrder, stacks, movementWindowQ, modifiers, manifest);
  const reachedSafeStop = moved.order.currentTileIndex >= order.safeStopIndex;
  const reachedDestination = moved.order.currentTileIndex >= order.pathTileKeys.length - 1;
  let nextOrder: CombatMarchOrder = {
    ...moved.order,
    state: reachedDestination ? order.arrivalState : reachedSafeStop ? "awaiting_supply" : order.state,
    reservedFoodQ: reachedSafeStop ? 0n : afterMovementOrder.reservedFoodQ,
    safeStopIndex: reachedSafeStop ? moved.order.currentTileIndex : order.safeStopIndex,
    lastUpdatedGameSecondQ: order.lastUpdatedGameSecondQ + elapsedGameSecondsQ,
  };
  let nextAccount = afterMovementAccount;
  let foodCostQ = movementCost.costQ;
  if (reachedSafeStop && afterMovementOrder.reservedFoodQ > 0n) {
    nextAccount = { ...nextAccount, reservedQ: nextAccount.reservedQ - afterMovementOrder.reservedFoodQ };
  }
  const waitingTimeQ = elapsedGameSecondsQ - movementWindowQ;
  if (waitingTimeQ > 0n && (reachedSafeStop || reachedDestination)) {
    const waitingCharge = chargeFoodUpkeep(nextAccount, foodRate, waitingTimeQ, nextOrder.foodRemainderNumerator);
    nextAccount = waitingCharge.account;
    foodCostQ += waitingCharge.foodCostQ;
    nextOrder = { ...nextOrder, foodRemainderNumerator: waitingCharge.foodRemainderNumerator };
  }
  return { order: nextOrder, account: nextAccount, foodCostQ, movedEdges: moved.movedEdges };
}

export function resumeCombatMarch(
  order: CombatMarchOrder,
  stacksById: Readonly<Record<string, UnitStack>>,
  account: CombatFoodAccount,
  nextSafeStopIndex: number,
  modifiers: MarchMovementModifiers,
  manifest: CombatParameterManifest = COMBAT_PARAMETER_MANIFEST,
): { order: CombatMarchOrder; account: CombatFoodAccount; resumed: boolean; requiredFoodQ: bigint } {
  assertFoodAccount(account);
  if (order.state !== "awaiting_supply") throw new Error("Only an awaiting_supply march can resume.");
  if (order.reservedFoodQ !== 0n) throw new Error("An awaiting_supply march must release its previous segment reservation.");
  if (nextSafeStopIndex <= order.currentTileIndex || nextSafeStopIndex >= order.pathTileKeys.length) {
    throw new RangeError("Resume target must be a later tile on the locked route.");
  }
  const stacks = getStacks(order.stackIds, stacksById, order.ownerFactionId);
  const travelTimeQ = calculateTravelTimeToIndexQ(order, stacks, nextSafeStopIndex, modifiers, manifest);
  const foodRate = calculateFoodRatePerHour(stacks, manifest);
  const requiredFoodQ = ceilFoodCostQ(foodRate, travelTimeQ, order.foodRemainderNumerator);
  const available = account.balanceQ - account.reservedQ;
  if (available < requiredFoodQ) return { order, account, resumed: false, requiredFoodQ };
  return {
    order: {
      ...order,
      state: order.resumeState,
      safeStopIndex: nextSafeStopIndex,
      reservedFoodQ: requiredFoodQ,
    },
    account: { ...account, reservedQ: account.reservedQ + requiredFoodQ },
    resumed: true,
    requiredFoodQ,
  };
}

export function releaseMarchFoodReservation(
  order: CombatMarchOrder,
  account: CombatFoodAccount,
): { order: CombatMarchOrder; account: CombatFoodAccount } {
  assertFoodAccount(account);
  if (order.reservedFoodQ > account.reservedQ) throw new Error("March reservation exceeds faction reserved food.");
  return {
    order: { ...order, reservedFoodQ: 0n },
    account: { ...account, reservedQ: account.reservedQ - order.reservedFoodQ },
  };
}

/** Support arrivals are committed before attacks; each phase then uses canonical time/territory/command order. */
export function sortCombatTickEvents(events: readonly CombatTickEvent[]): CombatTickEvent[] {
  if (events.length === 0) return [];
  const tick = events[0].arrivalGameSecondQ;
  if (tick < 0n || events.some((event) => event.arrivalGameSecondQ !== tick
    || !event.territoryId.trim() || !event.commandId.trim())) {
    throw new Error("A combat tick batch must contain valid events from one game-time instant.");
  }
  const compare = (a: CombatTickEvent, b: CombatTickEvent): number =>
    a.arrivalGameSecondQ < b.arrivalGameSecondQ ? -1
      : a.arrivalGameSecondQ > b.arrivalGameSecondQ ? 1
        : compareUtf8(a.territoryId, b.territoryId) || compareUtf8(a.commandId, b.commandId);
  const supports = events.filter((event) => event.phase === "support_arrival").sort(compare);
  const attacks = events.filter((event) => event.phase === "attack").sort(compare);
  return [...supports, ...attacks];
}

/** Furthest friendly supply tile on the locked path; current tile is the safe fallback. */
export function findNextSafeSupplyStopIndex(
  pathTileKeys: readonly string[],
  currentTileIndex: number,
  friendlySupplyTileKeys: ReadonlySet<string>,
): number {
  if (currentTileIndex < 0 || currentTileIndex >= pathTileKeys.length) {
    throw new RangeError("Current path index is invalid.");
  }
  let safeIndex = currentTileIndex;
  for (let index = currentTileIndex + 1; index < pathTileKeys.length; index += 1) {
    if (friendlySupplyTileKeys.has(pathTileKeys[index])) safeIndex = index;
  }
  return safeIndex;
}

export interface FriendlyReturnCandidate {
  readonly territoryId: string;
  readonly pathIndex: number;
}

/** Closest friendly return node wins; equal distances are resolved by UTF-8 territory ID. */
export function chooseFriendlyReturnDestination(
  currentTileIndex: number,
  candidates: readonly FriendlyReturnCandidate[],
): FriendlyReturnCandidate | null {
  if (!Number.isSafeInteger(currentTileIndex) || currentTileIndex < 0) {
    throw new RangeError("Current tile index is invalid.");
  }
  const valid = candidates.filter((candidate) => candidate.territoryId.trim()
    && Number.isSafeInteger(candidate.pathIndex) && candidate.pathIndex >= 0);
  valid.sort((a, b) => Math.abs(a.pathIndex - currentTileIndex) - Math.abs(b.pathIndex - currentTileIndex)
    || compareUtf8(a.territoryId, b.territoryId));
  return valid[0] ?? null;
}
