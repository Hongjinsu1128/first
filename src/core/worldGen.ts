import { HOUSE_LEGACY_DEFINITIONS } from "./constants";
import { CLIMATE_ZONES } from "./types";
import type {
  ClimateZone,
  HouseLegacyDefinition,
  HouseLegacyId,
  ImperialLegacyDefinition,
} from "./types";

export type TerrainType =
  | "snowfield"
  | "tundra"
  | "coast"
  | "jungle"
  | "forest"
  | "highland"
  | "desert"
  | "volcanic"
  | "grassland"
  | "mountain"
  | "snow_mountain"
  | "desert_mountain";

export interface WorldCoordinate {
  x: number;
  y: number;
}

export interface WorldTile extends WorldCoordinate {
  climateZone: ClimateZone;
  terrain: TerrainType;
}

export interface NeutralVillage {
  id: string;
  position: WorldCoordinate;
  houseLegacyId: HouseLegacyId;
}

export interface AncientRuin {
  id: string;
  position: WorldCoordinate;
  imperialLegacy: ImperialLegacyDefinition;
}

export interface FactionSpawn {
  factionId: string;
  position: WorldCoordinate;
  isPlayer: boolean;
}

export interface WorldGenOptions {
  width?: number;
  height?: number;
  villageCount?: number;
  ruinCount?: number;
  aiFactionCount?: number;
  houseLegacies?: readonly HouseLegacyDefinition[];
}

export interface GeneratedWorld {
  seed: string;
  width: number;
  height: number;
  tiles: WorldTile[];
  villages: NeutralVillage[];
  ruins: AncientRuin[];
  factionSpawns: FactionSpawn[];
}

const DEFAULT_OPTIONS = {
  width: 60,
  height: 60,
  villageCount: 36,
  ruinCount: 8,
  aiFactionCount: 7,
} as const;

const ZONE_TERRAINS: Record<ClimateZone, readonly TerrainType[]> = {
  north: ["snowfield", "tundra", "snow_mountain"],
  south: ["coast", "jungle", "grassland"],
  west: ["grassland", "forest", "highland", "mountain"],
  east: ["desert", "volcanic", "desert_mountain"],
};

const IMPERIAL_LEGACY_NAMES = [
  "황실 북부 수호유산",
  "황실 남부 수호유산",
  "황실 서부 수호유산",
  "황실 동부 수호유산",
] as const;

function hashSeed(seed: string): number {
  let hash = 2166136261;
  for (let index = 0; index < seed.length; index += 1) {
    hash ^= seed.charCodeAt(index);
    hash = Math.imul(hash, 16777619);
  }
  return hash >>> 0;
}

/** Small deterministic PRNG. It never reads ambient time or global randomness. */
function createRandom(seed: string): () => number {
  let state = hashSeed(seed);
  return () => {
    state = (state + 0x6d2b79f5) | 0;
    let value = state;
    value = Math.imul(value ^ (value >>> 15), value | 1);
    value ^= value + Math.imul(value ^ (value >>> 7), value | 61);
    return ((value ^ (value >>> 14)) >>> 0) / 4294967296;
  };
}

function climateAt(x: number, y: number, width: number, height: number): ClimateZone {
  const east = x >= Math.ceil(width / 2);
  const south = y >= Math.ceil(height / 2);
  if (!east && !south) return "north";
  if (east && south) return "south";
  if (!east && south) return "west";
  return "east";
}

function pick<T>(items: readonly T[], random: () => number): T {
  return items[Math.floor(random() * items.length)];
}

function terrainNoise(seed: string, x: number, y: number, scale: number): number {
  const gridX = x / scale;
  const gridY = y / scale;
  const x0 = Math.floor(gridX);
  const y0 = Math.floor(gridY);
  const tx = gridX - x0;
  const ty = gridY - y0;
  const smooth = (value: number) => value * value * (3 - 2 * value);
  const sample = (gx: number, gy: number) => createRandom(`${seed}:terrain-noise:${gx},${gy}`)();
  const top = sample(x0, y0) * (1 - smooth(tx)) + sample(x0 + 1, y0) * smooth(tx);
  const bottom = sample(x0, y0 + 1) * (1 - smooth(tx)) + sample(x0 + 1, y0 + 1) * smooth(tx);
  return top * (1 - smooth(ty)) + bottom * smooth(ty);
}

function createImperialLegacy(index: number, regionIndex: number): ImperialLegacyDefinition {
  const suffix = String(index + 1).padStart(2, "0");
  const region = CLIMATE_ZONES[regionIndex % CLIMATE_ZONES.length];
  // Every ruin receives a unique guard ID so legacy NN always unlocks guard NN.
  return {
    id: `imperial_legacy_${suffix}`,
    name: IMPERIAL_LEGACY_NAMES[regionIndex % IMPERIAL_LEGACY_NAMES.length],
    regionId: region,
    specialUnitId: `imperial_guard_${suffix}`,
    relic: {
      id: `imperial_relic_${suffix}`,
      name: `황실 ${region}의 유물 ${suffix}`,
      effects: [
        {
          type: index % 2 === 0 ? "unit_attack" : "unit_defense",
          value: 0.05,
        },
      ],
    },
  };
}

function randomFreePosition(
  width: number,
  height: number,
  random: () => number,
  occupied: Set<string>,
): WorldCoordinate {
  const capacity = width * height;
  if (occupied.size >= capacity) {
    throw new Error("World is too small for the requested number of locations.");
  }

  // Random attempts keep placement well distributed; the scan guarantees termination.
  for (let attempt = 0; attempt < capacity * 2; attempt += 1) {
    const position = {
      x: Math.floor(random() * width),
      y: Math.floor(random() * height),
    };
    const key = `${position.x},${position.y}`;
    if (!occupied.has(key)) {
      occupied.add(key);
      return position;
    }
  }

  const offset = Math.floor(random() * capacity);
  for (let step = 0; step < capacity; step += 1) {
    const cell = (offset + step) % capacity;
    const position = { x: cell % width, y: Math.floor(cell / width) };
    const key = `${position.x},${position.y}`;
    if (!occupied.has(key)) {
      occupied.add(key);
      return position;
    }
  }
  throw new Error("Unable to find an unoccupied world position.");
}

function randomFreePositionInZone(
  zone: ClimateZone,
  width: number,
  height: number,
  random: () => number,
  occupied: Set<string>,
): WorldCoordinate {
  const candidates: WorldCoordinate[] = [];
  for (let y = 0; y < height; y += 1) {
    for (let x = 0; x < width; x += 1) {
      if (climateAt(x, y, width, height) === zone && !occupied.has(`${x},${y}`)) {
        candidates.push({ x, y });
      }
    }
  }
  if (candidates.length === 0) {
    throw new Error(`No unoccupied tile remains in the ${zone} region.`);
  }
  const position = pick(candidates, random);
  occupied.add(`${position.x},${position.y}`);
  return position;
}

/**
 * Generates a complete world from a seed. Identical inputs produce identical
 * terrain, legacy assignments, locations, and faction spawn coordinates.
 */
export function generateWorld(seed: string, options: WorldGenOptions = {}): GeneratedWorld {
  if (!seed.trim()) throw new Error("World seed must not be empty.");

  const width = options.width ?? DEFAULT_OPTIONS.width;
  const height = options.height ?? DEFAULT_OPTIONS.height;
  const villageCount = options.villageCount ?? DEFAULT_OPTIONS.villageCount;
  const ruinCount = options.ruinCount ?? DEFAULT_OPTIONS.ruinCount;
  const aiFactionCount = options.aiFactionCount ?? DEFAULT_OPTIONS.aiFactionCount;
  const houseLegacies = options.houseLegacies ?? HOUSE_LEGACY_DEFINITIONS;

  for (const [name, value] of Object.entries({
    width,
    height,
    villageCount,
    ruinCount,
    aiFactionCount,
  })) {
    if (!Number.isSafeInteger(value) || value < (name === "width" || name === "height" ? 2 : 0)) {
      throw new Error(`Invalid world generation option: ${name}.`);
    }
  }
  if (houseLegacies.length === 0) {
    throw new Error("At least one house legacy definition is required.");
  }

  const totalLocations = villageCount + ruinCount + aiFactionCount + 1;
  if (totalLocations > width * height) {
    throw new Error("World dimensions cannot fit all villages, ruins, and faction spawns.");
  }

  const random = createRandom(seed);
  const tiles: WorldTile[] = [];
  for (let y = 0; y < height; y += 1) {
    for (let x = 0; x < width; x += 1) {
      const climateZone = climateAt(x, y, width, height);
      const terrainTypes = ZONE_TERRAINS[climateZone];
      const broad = terrainNoise(seed, x, y, 9);
      const detail = terrainNoise(`${seed}:detail`, x, y, 3.5);
      const terrainSample = broad * 0.78 + detail * 0.22;
      const terrain = terrainTypes[Math.min(terrainTypes.length - 1, Math.floor(terrainSample * terrainTypes.length))];
      tiles.push({ x, y, climateZone, terrain });
    }
  }

  // The setting does not yet specify each house's canonical climate assignment.
  // Distribute the 18 houses evenly across regional pools without inventing lore.
  const regionalHousePools = new Map<ClimateZone, HouseLegacyDefinition[]>(
    CLIMATE_ZONES.map((zone) => [zone, []]),
  );
  houseLegacies.forEach((house, index) => {
    regionalHousePools.get(CLIMATE_ZONES[index % CLIMATE_ZONES.length])?.push(house);
  });
  for (const zone of CLIMATE_ZONES) {
    if (regionalHousePools.get(zone)?.length === 0) {
      regionalHousePools.set(zone, [...houseLegacies]);
    }
  }

  const occupied = new Set<string>();
  const villages: NeutralVillage[] = [];
  for (let index = 0; index < villageCount; index += 1) {
    const position = randomFreePosition(width, height, random, occupied);
    const zone = climateAt(position.x, position.y, width, height);
    const house = pick(regionalHousePools.get(zone) ?? houseLegacies, random);
    villages.push({
      id: `village_${String(index + 1).padStart(3, "0")}`,
      position,
      houseLegacyId: house.id,
    });
  }

  const ruins: AncientRuin[] = [];
  for (let index = 0; index < ruinCount; index += 1) {
    const regionIndex = index % CLIMATE_ZONES.length;
    const zone = CLIMATE_ZONES[regionIndex];
    const position = randomFreePositionInZone(zone, width, height, random, occupied);
    ruins.push({
      id: `ancient_ruin_${String(index + 1).padStart(3, "0")}`,
      position,
      imperialLegacy: createImperialLegacy(index, regionIndex),
    });
  }

  const factionSpawns: FactionSpawn[] = [];
  factionSpawns.push({
    factionId: "player",
    position: randomFreePosition(width, height, random, occupied),
    isPlayer: true,
  });
  for (let index = 0; index < aiFactionCount; index += 1) {
    factionSpawns.push({
      factionId: `ai_${String(index + 1).padStart(3, "0")}`,
      position: randomFreePosition(width, height, random, occupied),
      isPlayer: false,
    });
  }

  return {
    seed,
    width,
    height,
    tiles,
    villages,
    ruins,
    factionSpawns,
  };
}
