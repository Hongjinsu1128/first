// Core 연결 단일 이음새(seam). T-012 미완성 동안 UI 개발용 mock으로 연결한다.
// Core 공개 API 확정 후 이 파일만 `src/core/index.ts`의 `GameStore`/`GameState`/`Command`로 교체한다.
// 이 파일 밖의 ui/ rendering/ 코드는 아래 별칭만 사용하며 Core 타입을 재정의하지 않는다.
import { createMockStore, type MockCommand, type MockSnapshot, type MockStore } from '../../dev-mocks/mockCore';

export type SnapshotView = MockSnapshot; // TODO(T-012): GameState
export type CommandView = MockCommand; // TODO(T-012): Command
export type StoreView = MockStore; // TODO(T-012): GameStore

export function createCoreStore(): StoreView {
  return createMockStore(); // TODO(T-012): loadGame/createInitialState → createGameStore
}

// UI 개발 전용 트리거 (mock 전용, Core 명령이 아님)
export const MOCK_PULSE: CommandView = { type: 'mock/pulse' };
