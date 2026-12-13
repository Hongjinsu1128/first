import { SPECIAL_UNIT_UPKEEP_PER_HOUR, UNIT_UPKEEP_PER_HOUR } from "./economy";
import type { GameState, MarchState } from "./storage";
import type { UnitType } from "./types";

const CARDINAL_OFFSETS = [
  { x: 0, y: -1 },
  { x: -1, y: 0 },
  { x: 1, y: 0 },
  { x: 0, y: 1 },
] as const;
const SUPPLY_INTERVAL_SECONDS = 3600;

function positionKey(position: { x: number; y: number }): string {
  return String(position.x) + "," + String(position.y);
}

function compareTerritories(a: TerritoryState, b: TerritoryState): number {
  return a.position.y - b.position.y
    || a.position.x - b.position.x
    || a.id.localeCompare(b.id);
}

/**
 * A faction's supply network includes its own territory and only its direct
 * overlord/direct vassals. Sibling vassals and nested vassals are not shared.
 */
export function getSupplyNetworkFactionIds(state: GameState, factionId: string): Set<string> {
  const ids = new Set<string>([factionId]);
  const relations = state.vassalRelations ?? [];
  const parent = relations.find((relation) => relation.vassalFactionId === factionId);
  if (parent) ids.add(parent.overlordFactionId);
  for (const relation of relations) {
    if (relation.overlordFactionId === factionId) ids.add(relation.vassalFactionId);
  }
  return ids;
}

/**
 * Finds a deterministic four-direction BFS route through controlled map tiles.
 * For hostile/neutral destinations, the route ends at the nearest friendly
 * tile adjacent to the destination; the destination itself is never traversed.
 * The returned path consists of stable "x,y" tile keys.
 */
export function findSupplyPath(
  state: GameState,
  factionId: string,
  origin: { x: number; y: number },
  destination: { x: number; y: number },
): string[] | null {
  const networkFactionIds = getSupplyNetworkFactionIds(state, factionId);
  const passable = state.worldTiles
    .filter((tile) => tile.ownerFactionId !== null && networkFactionIds.has(tile.ownerFactionId))
    .sort((a, b) => a.y - b.y || a.x - b.x);
  const byPosition = new Map(passable.map((tile) => [positionKey(tile), tile]));
  const keyOf = (position: { x: number; y: number }) => positionKey(position);
  const start = byPosition.get(keyOf(origin));
  if (!start) return null;

  const destinationTile = state.worldTiles.find((tile) => keyOf(tile) === keyOf(destination));
  const goals = new Set<string>();
  if (destinationTile && destinationTile.ownerFactionId !== null
    && networkFactionIds.has(destinationTile.ownerFactionId)) {
    goals.add(keyOf(destinationTile));
  } else {
    for (const offset of CARDINAL_OFFSETS) {
      const neighbor = byPosition.get(keyOf({ x: destination.x + offset.x, y: destination.y + offset.y }));
      if (neighbor) goals.add(keyOf(neighbor));
    }
  }
  if (goals.size === 0) return null;

  const startKey = keyOf(start);
  const queue = [start];
  const visited = new Set<string>([startKey]);
  const previous = new Map<string, string | null>([[startKey, null]]);
  let reached: string | null = null;
  for (let cursor = 0; cursor < queue.length; cursor += 1) {
    const current = queue[cursor];
    const currentKey = keyOf(current);
    if (goals.has(currentKey)) { reached = currentKey; break; }
    for (const offset of CARDINAL_OFFSETS) {
      const nextKey = keyOf({ x: current.x + offset.x, y: current.y + offset.y });
      const next = byPosition.get(nextKey);
      if (!next || visited.has(nextKey)) continue;
      visited.add(nextKey);
      previous.set(nextKey, currentKey);
      queue.push(next);
    }
  }
  if (reached === null) return null;
  const path: string[] = [];
  let currentKey: string | null = reached;
  while (currentKey !== null) {
    path.push(currentKey);
    currentKey = previous.get(currentKey) ?? null;
  }
  return path.reverse();
}

function foodDemandPerHour(march: MarchState): number {
  return Object.entries(march.units).reduce((total, [unitType, quantity]) => {
    if (!quantity || quantity <= 0) return total;
    const upkeep = UNIT_UPKEEP_PER_HOUR[unitType as UnitType] ?? SPECIAL_UNIT_UPKEEP_PER_HOUR;
    return total + quantity * upkeep.food;
  }, 0);
}

/**
 * Re-evaluates supply routes and charges one additional field ration per
 * marching unit each game-hour while disconnected. If the faction cannot pay
 * the full ration, the march is marked for half-speed movement.
 */
export function refreshMarchSupply(state: GameState, nowSeconds: number): GameState {
  if (!Number.isFinite(nowSeconds) || nowSeconds < 0) {
    throw new Error("Supply clock must be a finite, non-negative number of seconds.");
  }
  const resourcesByFaction = new Map<string, GameState["factions"][number]["resources"]>();
  for (const faction of state.factions) {
    resourcesByFaction.set(faction.id, { ...faction.resources });
  }
  const marches = state.marches.map((march) => {
    const path = findSupplyPath(state, march.factionId, march.origin, march.destination);
    const connected = path !== null;
    let nextSupplyUpkeepAt = march.nextSupplyUpkeepAt;
    if (nextSupplyUpkeepAt === undefined) nextSupplyUpkeepAt = nowSeconds + SUPPLY_INTERVAL_SECONDS;
    if (!Number.isFinite(nextSupplyUpkeepAt) || nextSupplyUpkeepAt < 0) {
      throw new Error("Invalid supply upkeep time for march " + march.id + ".");
    }

    let supplyPenaltyActive = connected ? false : (march.supplyPenaltyActive ?? false);
    while (nowSeconds >= nextSupplyUpkeepAt) {
      if (!connected) {
        const resources = resourcesByFaction.get(march.factionId);
        if (!resources) throw new Error("March references unknown faction: " + march.factionId + ".");
        const requiredFood = foodDemandPerHour(march);
        const consumedFood = Math.min(resources.food, requiredFood);
        resources.food = Math.max(0, resources.food - consumedFood);
        supplyPenaltyActive = consumedFood + Number.EPSILON < requiredFood;
      } else {
        supplyPenaltyActive = false;
      }
      nextSupplyUpkeepAt += SUPPLY_INTERVAL_SECONDS;
    }

    return {
      ...march,
      supplyPathTileKeys: path ?? [],
      supplyPathTerritoryIds: (path ?? []).flatMap((key) => {
        const [x, y] = key.split(",").map(Number);
        const territory = state.territories.find((item) => item.position.x === x && item.position.y === y);
        return territory ? [territory.id] : [];
      }),
      supplyConnected: connected,
      supplyPenaltyActive,
      nextSupplyUpkeepAt,
    };
  });

  return {
    ...state,
    factions: state.factions.map((faction) => {
      const resources = resourcesByFaction.get(faction.id);
      return resources ? { ...faction, resources } : faction;
    }),
    marches,
  };
}
