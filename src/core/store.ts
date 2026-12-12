import type { Command, CommandResult, GameState, GameStore } from "./types";

function immutableSnapshot(state: GameState): GameState {
  return Object.freeze({ tick: state.tick });
}

export function createInitialState(): GameState {
  return immutableSnapshot({ tick: 0 });
}

export function createGameStore(initialState: GameState): GameStore {
  if (!isValidGameState(initialState)) {
    throw new TypeError("Invalid initial GameState");
  }

  let snapshot = immutableSnapshot(initialState);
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
    if (notifying) {
      throw new Error("dispatch cannot be called from a store listener");
    }

    let next: GameState;
    switch (command.type) {
      case "AdvanceTick":
        if (!Number.isSafeInteger(snapshot.tick) || snapshot.tick >= Number.MAX_SAFE_INTEGER) {
          return { ok: false, reason: "invalid_state" };
        }
        next = immutableSnapshot({ ...snapshot, tick: snapshot.tick + 1 });
        break;
      default:
        return { ok: false, reason: "invalid_command" };
    }

    if (next.tick === snapshot.tick) return { ok: true };

    snapshot = next;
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

export function isValidGameState(value: unknown): value is GameState {
  if (typeof value !== "object" || value === null) return false;
  const candidate = value as Record<string, unknown>;
  return Number.isSafeInteger(candidate.tick) && (candidate.tick as number) >= 0;
}
