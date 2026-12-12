/**
 * Public store/persistence contract for UI and runtime consumers (T-011 A~F).
 * The rules in the other `src/core/*.ts` files stay pure functions; this layer only
 * adds the Store (getSnapshot/subscribe/dispatch) and the save/load ports on top of them.
 */
import type { GameSpeed } from "./economy";
import type { GameState, VictoryState } from "./storage";
import type { BuildingType, UnitType } from "./types";

export type { GameState, VictoryState };

export type Command =
  /** Advances simulated time. Runtime supplies elapsed seconds/speed; Core validates limits and splits the work into bounded simulation steps. */
  | { readonly type: "AdvanceTick"; readonly dtSeconds: number; readonly speed?: GameSpeed }
  | { readonly type: "Coronate"; readonly factionId: string }
  | { readonly type: "EstablishVassalage"; readonly overlordFactionId: string; readonly vassalFactionId: string }
  | { readonly type: "RequestJointAttack"; readonly overlordFactionId: string; readonly targetTerritoryId: string }
  | { readonly type: "EnqueueBuilding"; readonly factionId: string; readonly buildingType: BuildingType; readonly queueId: string }
  | { readonly type: "EnqueueUnitTraining"; readonly factionId: string; readonly unitType: UnitType | string; readonly quantity: number; readonly queueId: string }
  | { readonly type: "DispatchMarch"; readonly factionId: string; readonly marchId: string; readonly destination: { readonly x: number; readonly y: number }; readonly units: Readonly<Record<string, number>> };

export interface BattleResolvedEvent {
  readonly type: "battle_resolved";
  readonly marchId: string;
  readonly territoryId: string;
  readonly attackerFactionId: string;
  /** Null when the defeated/defending force is neutral rather than a player faction. */
  readonly defenderFactionId: string | null;
  readonly winner: "attacker" | "defender";
  readonly captured: boolean;
}

export interface CommandReport {
  readonly events: readonly BattleResolvedEvent[];
}

export type CommandResult =
  | { readonly ok: true; readonly report?: CommandReport }
  | {
    readonly ok: false;
    /** `rejected`: a game rule refused the command. `detail` is diagnostic text, not a UI message (OPEN: stable rejection codes). */
    readonly reason: "invalid_command" | "invalid_state" | "rejected";
    readonly detail?: string;
  };

export interface GameStore {
  getSnapshot(): GameState;
  subscribe(listener: () => void): () => void;
  dispatch(command: Command): CommandResult;
}

export type StorageReadResult =
  | { readonly kind: "found"; readonly data: string }
  | { readonly kind: "empty" }
  | { readonly kind: "unavailable" };

export type StorageWriteResult =
  | { readonly kind: "ok" }
  | { readonly kind: "failed"; readonly reason: "quota" | "unavailable" | "unknown" };

/** Port implemented by the Frontend (IndexedDB). It stores/returns an opaque string and never interprets it. */
export interface SaveAdapter {
  read(): Promise<StorageReadResult>;
  write(data: string): Promise<StorageWriteResult>;
  clear(): Promise<StorageWriteResult>;
}

export type LoadResult =
  | { readonly kind: "loaded"; readonly state: GameState; readonly migratedFrom?: number }
  | { readonly kind: "not_found" }
  | { readonly kind: "corrupt"; readonly stage: "parse" | "validate" | "migrate" }
  | { readonly kind: "unsupported_version"; readonly found: number; readonly supportedMax: number }
  | { readonly kind: "storage_unavailable" };

export type SaveResult =
  | { readonly kind: "saved" }
  | { readonly kind: "failed"; readonly reason: "serialize" | "quota" | "storage_unavailable" | "unknown" };
