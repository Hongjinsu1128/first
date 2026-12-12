import type { ImperialLegacyDefinition } from "./types";
import { tickEconomy, type GameSpeed } from "./economy";
import { tickQueues } from "./queues";
import { tickMarches, type MarchArrivalEvent } from "./march";
import { conquerNeutralTerritory } from "./legacy";
import { resolveMarchBattle } from "./combat";
import { tickAIFactions, type AIFactionEvent } from "./aiFactions";
import { refreshMarchSupply } from "./supply";
import { recordHegemonyVictory } from "./victory";
import { awardCapturePrestige } from "./kingdom";
import type { GameState } from "./storage";

export interface SimulationTickOptions {
  dtSeconds: number;
  speed?: GameSpeed;
  imperialLegacies?: readonly ImperialLegacyDefinition[];
}

export interface SimulationTickResult {
  state: GameState;
  aiEvents: AIFactionEvent[];
  arrivals: MarchArrivalEvent[];
  resolvedBattles: Array<{
    marchId: string;
    territoryId: string;
    attackerFactionId: string;
    defenderFactionId: string | null;
    winner: "attacker" | "defender";
    captured: boolean;
  }>;
}

/**
 * Runs one deterministic game step in a single, documented order:
 * economy clock -> production queues -> march timers -> arrival combat/capture
 * -> AI decisions. New AI marches therefore begin moving on the next tick.
 */
export function tickSimulation(
  initialState: GameState,
  options: SimulationTickOptions,
): SimulationTickResult {
  const speed = options.speed ?? 1;
  if (!Number.isFinite(options.dtSeconds) || options.dtSeconds < 0) {
    throw new Error("Simulation delta must be a finite, non-negative number of seconds.");
  }

  const economy = tickEconomy(initialState, options.dtSeconds, speed);
  const gameSeconds = options.dtSeconds * speed;
  const queues = tickQueues(economy.state, gameSeconds);
  const supplied = refreshMarchSupply(queues.state, queues.state.elapsedSeconds);
  const marches = tickMarches(supplied, options.dtSeconds, speed);

  let state = marches.state;
  const resolvedBattles: SimulationTickResult["resolvedBattles"] = [];

  for (const arrival of marches.events) {
    if (arrival.kind !== "destination_reached") continue;
    const march = state.marches.find((item) => item.id === arrival.marchId);
    if (!march) continue;
    const territory = state.territories.find((item) =>
      item.position.x === arrival.position.x && item.position.y === arrival.position.y);
    if (!territory) continue;

    if (territory.ownerFactionId === null
      && (territory.kind === "village" || territory.kind === "ruin")) {
      if (territory.kind === "ruin"
        && !options.imperialLegacies?.some((legacy) => legacy.id === territory.imperialLegacyId)) {
        continue;
      }
      const result = conquerNeutralTerritory(state, {
        marchId: arrival.marchId,
        imperialLegacies: options.imperialLegacies,
      });
      state = result.claim ? awardCapturePrestige(result.state, arrival.factionId) : result.state;
      resolvedBattles.push({
        marchId: arrival.marchId,
        territoryId: territory.id,
        attackerFactionId: arrival.factionId,
        defenderFactionId: null,
        winner: result.report.winner,
        captured: result.claim !== null,
      });
      continue;
    }

    if (territory.ownerFactionId !== null
      && territory.ownerFactionId !== arrival.factionId) {
      const result = resolveMarchBattle(state, { marchId: arrival.marchId });
      state = result.state;
      const captured = result.report.winner === "attacker";
      if (captured) {
        state = awardCapturePrestige(state, arrival.factionId);
        state = {
          ...state,
          territories: state.territories.map((item) => item.id === territory.id
            ? { ...item, ownerFactionId: arrival.factionId }
            : item),
        };
      }
      resolvedBattles.push({
        marchId: arrival.marchId,
        territoryId: territory.id,
        attackerFactionId: arrival.factionId,
        defenderFactionId: territory.ownerFactionId,
        winner: result.report.winner,
        captured,
      });
    }
  }

  const ai = tickAIFactions(state, 0);
  return {
    state: recordHegemonyVictory(ai.state),
    aiEvents: ai.events,
    arrivals: marches.events,
    resolvedBattles,
  };
}
