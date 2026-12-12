import type { ImperialLegacyDefinition } from "./types";
import { establishVassalage, requestJointAttack } from "./aiFactions";
import type { Command, CommandResult, GameState, GameStore } from "./api";
import { performCoronation } from "./kingdom";
import { tickSimulation } from "./simulation";
import { isGameState } from "./storage";
import { generateWorld } from "./worldGen";

export function isValidGameState(value: unknown): value is GameState {
  return isGameState(value);
}

function freezeSnapshot(state: GameState): GameState {
  return Object.freeze(state);
}

/** Applies a command with the pure rule functions. Rule violations become `rejected` results, never thrown. */
function reduce(
  state: GameState,
  command: Command,
  imperialLegacies: readonly ImperialLegacyDefinition[],
): { state: GameState } | { error: CommandResult & { ok: false } } {
  try {
    switch (command.type) {
      case "AdvanceTick":
        if (!Number.isFinite(command.dtSeconds) || command.dtSeconds <= 0) {
          return { error: { ok: false, reason: "invalid_command", detail: "dtSeconds must be a positive finite number." } };
        }
        return { state: tickSimulation(state, {
          dtSeconds: command.dtSeconds,
          speed: command.speed,
          imperialLegacies,
        }).state };
      case "Coronate":
        return { state: performCoronation(state, command.factionId) };
      case "EstablishVassalage":
        return { state: establishVassalage(state, command.overlordFactionId, command.vassalFactionId) };
      case "RequestJointAttack":
        return { state: requestJointAttack(state, command.overlordFactionId, command.targetTerritoryId) };
      default:
        return { error: { ok: false, reason: "invalid_command" } };
    }
  } catch (error) {
    return { error: { ok: false, reason: "rejected", detail: error instanceof Error ? error.message : String(error) } };
  }
}

/**
 * Creates the single Store instance shared by React and Pixi.
 * Contract: unchanged state keeps the same snapshot reference; listeners are notified synchronously
 * after the new snapshot is in place; unsubscribe is idempotent; dispatch inside a listener is forbidden.
 */
export function createGameStore(initialState: GameState): GameStore {
  if (!isValidGameState(initialState)) throw new TypeError("Invalid initial GameState");
  // Ruin definitions are derived deterministically from the world seed (they are not stored in GameState).
  const imperialLegacies = generateWorld(initialState.worldSeed).ruins.map((ruin) => ruin.imperialLegacy);

  let snapshot = freezeSnapshot(initialState);
  let notifying = false;
  const listeners = new Set<() => void>();

  const getSnapshot = (): GameState => snapshot;

  const subscribe = (listener: () => void): (() => void) => {
    listeners.add(listener);
    let subscribed = true;
    return () => {
      if (!subscribed) return;
      subscribed = false;
      listeners.delete(listener);
    };
  };

  const dispatch = (command: Command): CommandResult => {
    if (notifying) throw new Error("dispatch cannot be called from a store listener");

    const outcome = reduce(snapshot, command, imperialLegacies);
    if ("error" in outcome) return outcome.error;
    if (!isValidGameState(outcome.state)) {
      return { ok: false, reason: "invalid_state", detail: "Rule result failed GameState validation." };
    }
    if (outcome.state === snapshot) return { ok: true };

    snapshot = freezeSnapshot(outcome.state);
    notifying = true;
    let firstError: unknown;
    try {
      for (const listener of [...listeners]) {
        try {
          listener();
        } catch (error) {
          firstError ??= error;
        }
      }
    } finally {
      notifying = false;
    }
    if (firstError !== undefined) throw firstError;
    return { ok: true };
  };

  return Object.freeze({ getSnapshot, subscribe, dispatch });
}
