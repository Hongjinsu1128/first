import type { ResourceAmounts } from "./types";
import type { FactionGameState, GameState } from "./storage";

/**
 * Phase 4.1 first-pass balance proposal.
 * Scores are intentionally transparent and centralized for later playtesting.
 */
export const CORONATION_RULES = {
  minimumTerritories: 12,
  minimumDistinctHouseLegacies: 3,
  minimumImperialLegacies: 1,
  minimumPowerScore: 2000,
  ceremonyCost: {
    wood: 1000,
    stone: 1000,
    iron: 1000,
    food: 1000,
    gold: 2500,
  } satisfies ResourceAmounts,
} as const;

const UNIT_SCORE: Readonly<Record<string, number>> = {
  spearman: 1,
  archer: 1,
  heavy_cavalry: 3,
  siege_engine: 4,
};

/** Calculates territorial, military and infrastructure power without mutating state. */
export function calculateFactionPowerScore(state: GameState, faction: FactionGameState): number {
  const territoryScore = state.territories.filter((territory) =>
    territory.ownerFactionId === faction.id).length * 100;

  const unitScore = Object.entries(faction.units).reduce((total, [unitId, count]) => {
    if (!Number.isSafeInteger(count) || (count ?? 0) < 0) {
      throw new Error(`Invalid unit count for ${unitId}.`);
    }
    const weight = UNIT_SCORE[unitId] ?? (unitId.startsWith("house_special_") ? 4
      : unitId.startsWith("imperial_guard_") ? 6 : 0);
    return total + weight * (count ?? 0);
  }, 0);

  const buildingScore = Object.values(faction.buildings ?? {}).reduce((total, level) => {
    if (!Number.isSafeInteger(level) || (level ?? 0) < 0) {
      throw new Error("Building levels must be non-negative safe integers.");
    }
    return total + (level ?? 0) * 10;
  }, 0);

  return territoryScore + unitScore + buildingScore;
}

export interface CoronationEligibility {
  eligible: boolean;
  powerScore: number;
  requirements: {
    territories: { current: number; required: number; met: boolean };
    houseLegacies: { current: number; required: number; met: boolean };
    imperialLegacies: { current: number; required: number; met: boolean };
    powerScore: { current: number; required: number; met: boolean };
    ceremonyResources: { current: ResourceAmounts; required: ResourceAmounts; met: boolean };
  };
}

function canAfford(resources: ResourceAmounts, cost: ResourceAmounts): boolean {
  return (Object.keys(cost) as (keyof ResourceAmounts)[])
    .every((key) => resources[key] >= cost[key]);
}

export function checkCoronationEligibility(
  state: GameState,
  factionId: string,
): CoronationEligibility {
  const faction = state.factions.find((item) => item.id === factionId);
  if (!faction) throw new Error(`Unknown faction: ${factionId}.`);

  const territories = state.territories.filter((item) => item.ownerFactionId === factionId).length;
  const houseLegacies = Object.values(faction.legacyProgress.houseLegacyLevels)
    .filter((level) => (level ?? 0) > 0).length;
  const imperialLegacies = new Set(faction.legacyProgress.imperialLegacyIds).size;
  const powerScore = calculateFactionPowerScore(state, faction);
  const resourcesMet = canAfford(faction.resources, CORONATION_RULES.ceremonyCost);

  const requirements = {
    territories: { current: territories, required: CORONATION_RULES.minimumTerritories,
      met: territories >= CORONATION_RULES.minimumTerritories },
    houseLegacies: { current: houseLegacies, required: CORONATION_RULES.minimumDistinctHouseLegacies,
      met: houseLegacies >= CORONATION_RULES.minimumDistinctHouseLegacies },
    imperialLegacies: { current: imperialLegacies, required: CORONATION_RULES.minimumImperialLegacies,
      met: imperialLegacies >= CORONATION_RULES.minimumImperialLegacies },
    powerScore: { current: powerScore, required: CORONATION_RULES.minimumPowerScore,
      met: powerScore >= CORONATION_RULES.minimumPowerScore },
    ceremonyResources: {
      current: { ...faction.resources },
      required: { ...CORONATION_RULES.ceremonyCost },
      met: resourcesMet,
    },
  };

  return {
    eligible: Object.values(requirements).every((requirement) => requirement.met),
    powerScore,
    requirements,
  };
}

/** Performs the coronation atomically: either all costs and the king flag apply, or nothing changes. */
export function performCoronation(state: GameState, factionId: string): GameState {
  const faction = state.factions.find((item) => item.id === factionId);
  if (!faction) throw new Error(`Unknown faction: ${factionId}.`);
  if (faction.isKing) throw new Error(`Faction is already crowned: ${factionId}.`);

  const eligibility = checkCoronationEligibility(state, factionId);
  if (!eligibility.eligible) {
    const unmet = Object.entries(eligibility.requirements)
      .filter(([, requirement]) => !requirement.met)
      .map(([key]) => key);
    throw new Error(`Coronation requirements not met: ${unmet.join(", ")}.`);
  }

  const resources = { ...faction.resources };
  for (const key of Object.keys(CORONATION_RULES.ceremonyCost) as (keyof ResourceAmounts)[]) {
    resources[key] -= CORONATION_RULES.ceremonyCost[key];
  }

  return {
    ...state,
    factions: state.factions.map((item) => item.id === factionId
      ? { ...item, resources, isKing: true }
      : item),
  };
}
