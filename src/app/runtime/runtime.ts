import { createUiStore, type UiStore } from '../../ui-state/uiState';
import { createCoreStore, type StoreView } from './coreSeam';

// 앱 런타임: Core Store와 ui-state를 한 번 생성해 React와 Pixi에 같은 인스턴스를 전달한다.
// 미구현(의도적): 저장/로드 부트 흐름, IndexedDB 조립, 진행 틱 스케줄러.
//  - 저장/로드·IndexedDB: Core 포트 계약(T-012) 확정 후.
//  - 스케줄러: 틱 간격·일시정지 규칙 미확정(OPEN). Pixi ticker는 렌더 전용.
export interface Runtime {
  readonly core: StoreView;
  readonly ui: UiStore;
}

export function createRuntime(): Runtime {
  return { core: createCoreStore(), ui: createUiStore() };
}
