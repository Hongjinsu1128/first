import { isValidGameState } from "./store";
import type { GameState, LoadResult, SaveAdapter, SaveResult } from "./types";

const CURRENT_SCHEMA_VERSION = 1;

interface SaveEnvelope {
  readonly schemaVersion: number;
  readonly state: GameState;
}

export async function loadGame(adapter: SaveAdapter): Promise<LoadResult> {
  let readResult;
  try {
    readResult = await adapter.read();
  } catch {
    return { kind: "storage_unavailable" };
  }

  if (readResult.kind === "unavailable") return { kind: "storage_unavailable" };
  if (readResult.kind === "empty") return { kind: "not_found" };

  let parsed: unknown;
  try {
    parsed = JSON.parse(readResult.data);
  } catch {
    return { kind: "corrupt", stage: "parse" };
  }

  if (typeof parsed !== "object" || parsed === null) {
    return { kind: "corrupt", stage: "validate" };
  }

  const envelope = parsed as Record<string, unknown>;
  if (!Number.isSafeInteger(envelope.schemaVersion) || (envelope.schemaVersion as number) < 1) {
    return { kind: "corrupt", stage: "validate" };
  }

  const version = envelope.schemaVersion as number;
  if (version > CURRENT_SCHEMA_VERSION) {
    return { kind: "unsupported_version", found: version, supportedMax: CURRENT_SCHEMA_VERSION };
  }
  if (version < CURRENT_SCHEMA_VERSION) {
    return { kind: "corrupt", stage: "migrate" };
  }
  if (!isValidGameState(envelope.state)) return { kind: "corrupt", stage: "validate" };

  return { kind: "loaded", state: Object.freeze({ tick: envelope.state.tick }) };
}

export async function saveGame(adapter: SaveAdapter, state: GameState): Promise<SaveResult> {
  if (!isValidGameState(state)) return { kind: "failed", reason: "serialize" };

  let data: string;
  try {
    const envelope: SaveEnvelope = {
      schemaVersion: CURRENT_SCHEMA_VERSION,
      state: { tick: state.tick },
    };
    data = JSON.stringify(envelope);
    if (typeof data !== "string") return { kind: "failed", reason: "serialize" };
  } catch {
    return { kind: "failed", reason: "serialize" };
  }

  let writeResult;
  try {
    writeResult = await adapter.write(data);
  } catch {
    return { kind: "failed", reason: "unknown" };
  }

  if (writeResult.kind === "ok") return { kind: "saved" };
  if (writeResult.reason === "quota") return { kind: "failed", reason: "quota" };
  if (writeResult.reason === "unavailable") return { kind: "failed", reason: "storage_unavailable" };
  return { kind: "failed", reason: "unknown" };
}
