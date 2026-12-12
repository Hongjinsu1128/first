// The only import path allowed for UI/Pixi/Runtime code. Rule modules (economy, march, combat, ...) stay internal.
export type {
  BattleResolvedEvent,
  Command,
  CommandReport,
  CommandResult,
  GameState,
  GameStore,
  VictoryState,
  LoadResult,
  SaveAdapter,
  SaveResult,
  StorageReadResult,
  StorageWriteResult,
} from "./api";

export type { FactionGameState, TerritoryState, VassalRelationState } from "./storage";
export type { NewGameOptions } from "./newGame";

export { createGameStore, isValidGameState } from "./store";
export { createInitialState, PROVISIONAL_START_RESOURCES } from "./newGame";
export { loadGame, saveGame } from "./persistence";

export { checkHegemonyVictory } from "./victory";
export type { HegemonyVictoryEligibility } from "./victory";

export { RESOURCE_DEFINITIONS, BUILDING_DEFINITIONS, UNIT_DEFINITIONS } from "./constants";
export type { BuildingType, UnitType } from "./types";
export type { Command } from "./api";
