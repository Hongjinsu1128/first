// ⚠ 임시 UI 개발용 mock. Core 계약이 아니다. (T-013 범위 4)
// - Core(`src/core`) 타입을 복제하지 않는다. 아래 타입은 이 mock 내부 전용 이름(Mock*)이다.
// - Core 공개 API(T-012) 확정 후 `src/app/runtime/coreSeam.ts`에서 이 파일 의존을 제거하고 이 폴더를 삭제한다.
// - 게임 규칙·좌표·수치를 담지 않는다. 표시 배선 확인용 값만 둔다.

export interface MockSnapshot {
  readonly pulse: number;
  readonly sites: readonly { readonly id: string; readonly label: string }[];
}

export type MockCommand = { readonly type: 'mock/pulse' };

export interface MockStore {
  getSnapshot(): MockSnapshot;
  subscribe(listener: () => void): () => void;
  dispatch(command: MockCommand): { readonly ok: true };
}

const SITES: MockSnapshot['sites'] = [
  { id: 'mock-site-a', label: '임시 거점 A' },
  { id: 'mock-site-b', label: '임시 거점 B' },
];

// Core 계약(Core §5)과 같은 성질만 흉내낸다: 변경 없으면 같은 참조, 변경 시 새 불변 스냅샷, 해제 함수 중복 호출 안전.
export function createMockStore(): MockStore {
  let snapshot: MockSnapshot = { pulse: 0, sites: SITES };
  const listeners = new Set<() => void>();
  return {
    getSnapshot: () => snapshot,
    subscribe(listener) {
      listeners.add(listener);
      return () => {
        listeners.delete(listener);
      };
    },
    dispatch() {
      snapshot = { ...snapshot, pulse: snapshot.pulse + 1 };
      for (const l of [...listeners]) l();
      return { ok: true };
    },
  };
}
