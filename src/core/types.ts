/** Domain state is deliberately minimal until gameplay rules are approved. */
export interface GameState {
  /** Number of deterministic simulation steps applied. */
  readonly tick: number;
}

export type Command =
  | { readonly type: "AdvanceTick" };

export type CommandResult =
  | { readonly ok: true }
  | { readonly ok: false; readonly reason: "invalid_command" | "invalid_state" };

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
