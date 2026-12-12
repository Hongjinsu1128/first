import {
  createGameStore,
  createInitialState,
  loadGame,
  saveGame,
  type GameStore,
  type LoadResult,
  type SaveAdapter,
  type SaveResult,
} from "../../core";
import { createIndexedDbSaveAdapter } from "../../infrastructure/persistence/indexeddb/indexedDbSaveAdapter";
import { createExternalStore, type ExternalStore } from "../../ui-state/externalStore";
import { createUiStore, type UiStore } from "../../ui-state/uiState";

export type RuntimeScreen = "loading" | "new-game" | "ready" | "error";
export type RuntimeSaveStatus = "idle" | "saving" | "saved" | "failed";

export interface RuntimeState {
  readonly screen: RuntimeScreen;
  readonly core: GameStore | null;
  readonly loadResult: LoadResult | null;
  readonly saveStatus: RuntimeSaveStatus;
  readonly saveResult: SaveResult | null;
}

export interface Runtime {
  readonly state: ExternalStore<RuntimeState>;
  readonly ui: UiStore;
  boot(): Promise<void>;
  startNewGame(): void;
  save(): Promise<SaveResult | null>;
}

// 새 게임 시드는 Runtime이 정한다(Core는 시계/난수에 접근하지 않음).
function createWorldSeed(): string {
  return `${Date.now().toString(36)}-${Math.floor(Math.random() * 0xffffff).toString(36)}`;
}

export function createRuntime(adapter: SaveAdapter = createIndexedDbSaveAdapter()): Runtime {
  const state = createExternalStore<RuntimeState>({
    screen: "loading",
    core: null,
    loadResult: null,
    saveStatus: "idle",
    saveResult: null,
  });
  const ui = createUiStore();

  const boot = async (): Promise<void> => {
    state.set({ screen: "loading", core: null, loadResult: null, saveStatus: "idle", saveResult: null });
    const result = await loadGame(adapter);
    if (result.kind === "loaded") {
      state.set({ screen: "ready", core: createGameStore(result.state), loadResult: result, saveStatus: "idle", saveResult: null });
    } else if (result.kind === "not_found") {
      state.set({ screen: "new-game", core: null, loadResult: result, saveStatus: "idle", saveResult: null });
    } else {
      state.set({ screen: "error", core: null, loadResult: result, saveStatus: "idle", saveResult: null });
    }
  };

  const startNewGame = (): void => {
    if (state.getSnapshot().screen !== "new-game") return;
    state.set({
      screen: "ready",
      core: createGameStore(createInitialState({ seed: createWorldSeed() })),
      loadResult: { kind: "not_found" },
      saveStatus: "idle",
      saveResult: null,
    });
  };

  const save = async (): Promise<SaveResult | null> => {
    const current = state.getSnapshot();
    // Saving is available only after a loaded game or explicit new-game choice.
    if (current.screen !== "ready" || !current.core || current.saveStatus === "saving") return null;

    state.set({ ...current, saveStatus: "saving", saveResult: null });
    const result = await saveGame(adapter, current.core.getSnapshot());
    state.set({
      ...state.getSnapshot(),
      saveStatus: result.kind === "saved" ? "saved" : "failed",
      saveResult: result,
    });
    return result;
  };

  return { state, ui, boot, startNewGame, save };
}
