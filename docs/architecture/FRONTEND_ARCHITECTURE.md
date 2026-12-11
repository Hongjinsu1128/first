# ELDORIA Web — 프론트엔드 아키텍처 설계 (Phase 1)

- 작업 ID: T-007B
- 브랜치: \`docs/T-007B-frontend-architecture\` (기준: \`main\`)
- 담당: Claude 2 영역의 프론트엔드·UI·렌더링 설계
- 상태: **PM 보완 초안 — Claude 2 원본 파일/커밋은 원격 브랜치에서 확인되지 않아, Claude 1 코어 계약을 기준으로 누락분을 작성**
- 범위: 설계 문서만. 게임 기능 코드 및 실제 UI 구현 없음.

표기:
- **권장**: Phase 1 구현을 위한 프론트엔드 측 권장안. 통합 승인 전 확정 아님.
- **미결정**: 게임 규칙/운영 정책 결정이 필요함.
- **ICF**: Claude 1 코어 문서의 인터페이스 충돌 가능 항목.

---

## 1. 승인된 기술 스택과 설계 원칙

승인된 스택(변경 금지): Vite + TypeScript + React + PixiJS. React 상태 연결은 \`useSyncExternalStore\` 기반 external store 구독을 사용한다.

책임 원칙:

1. Core는 순수 TypeScript이며 React, PixiJS, DOM을 import하지 않는다.
2. React는 HUD, 메뉴, 패널, 모달, 폼 등 DOM 기반 UI를 담당한다.
3. PixiJS는 지도, 타일, 월드 레이어, 애니메이션 및 시각 효과를 담당한다.
4. React와 PixiJS는 같은 Core Store를 각각 구독한다. React가 Pixi 객체를 소유하거나 Pixi 객체를 React state에 넣지 않는다.
5. 게임 상태의 단일 진실 원천은 Core의 \`GameState\`다. UI/Pixi 내부 상태는 선택 상태·포커스·애니메이션 진행 등 표현에 필요한 임시 상태로 제한한다.
6. 프론트엔드는 Core 계약을 소비하며 GameState/Command/Event 타입을 별도로 재정의하지 않는다.

## 2. 권장 디렉터리 구조

프로젝트 루트 구조의 프론트엔드 제안이다. Core 내부 파일 구성은 Claude 1의 문서를 따른다.

\`\`\`text
src/
  core/                         # Claude 1 소유: 순수 TS 게임 코어
    index.ts
    types/
    store/
    rules/
    persistence/

  app/
    main.tsx                    # React 앱 진입
    App.tsx                     # 앱 셸/화면 전환
    runtime/
      createGameRuntime.ts      # Core Store 및 adapter 조립
      gameLifecycle.ts          # 초기화/종료/구독 해제
      gameScheduler.ts          # 시간 진행 정책 확정 후 연결

  ui/
    hooks/
      useGameSnapshot.ts        # useSyncExternalStore adapter
    components/                 # 공통 UI
    hud/
    panels/
    menus/
    modals/
    screens/

  rendering/
    pixi/
      createPixiApp.ts          # Pixi Application 생성/해제
      GameCanvas.tsx            # React-Pixi 생명주기 연결 경계
      scenes/
      layers/
      systems/
      assets/

  infrastructure/
    persistence/
      indexeddb/                # IndexedDB SaveAdapter 구현
\`\`\`

- \`src/core/\`는 Claude 1 문서의 위치 제안을 채택하는 방향을 권장한다. 프로젝트 루트 구조와 최종 폴더 확정은 통합 승인 대상이다.
- React 컴포넌트는 \`core/index.ts\` 공개 API만 import한다. Core 내부 경로 직접 import 금지.
- Pixi 모듈도 Core 공개 API만 사용한다.
- \`ui/\`와 \`rendering/pixi/\` 사이에 서로의 내부 구현을 참조하는 의존성을 만들지 않는다.
- Pixi 관련 모듈은 React 컴포넌트 트리에서 관리되는 생명주기 경계만 공유한다. Pixi Container/Sprite/Texture 등 객체는 Core Store에 저장하지 않는다.

## 3. Core Runtime 연결 계약

프론트엔드는 Claude 1이 소유하는 Store 계약을 소비한다. 아래는 소비 관점 예시이며 Core API를 새로 정의하는 것이 아니다.

\`\`\`ts
interface GameStore {
  getSnapshot(): GameState;
  subscribe(listener: () => void): () => void;
  dispatch(command: Command): CommandResult;
}
\`\`\`

- Store 인스턴스는 앱 런타임에서 한 번 생성하고 React와 Pixi에 동일 인스턴스를 전달한다.
- 컴포넌트별로 Store를 새로 생성하지 않는다.
- 상태 변경은 \`dispatch(command)\`를 통해서만 요청한다.
- \`getSnapshot()\`은 변경이 없을 때 동일 참조를 반환해야 한다. 변경 시 새 불변 스냅샷을 제공한다.
- 구독자는 사용 종료 시 반드시 unsubscribe 한다.
- React adapter는 Store를 감싸는 얇은 연결 계층이며 게임 규칙이나 상태 복제 로직을 포함하지 않는다.

## 4. React 상태 구독

권장 훅 형태:

\`\`\`ts
function useGameSnapshot(store: GameStore): GameState {
  return useSyncExternalStore(
    store.subscribe,
    store.getSnapshot
  );
}
\`\`\`

- 실제 구현 시 메서드의 \`this\` 바인딩 여부를 확인한다. 필요하면 Store가 안정된 함수 참조를 제공하거나 adapter에서 안전하게 바인딩한다.
- \`subscribe\`와 \`getSnapshot\` 함수 참조는 렌더마다 새로 만들지 않는다.
- 초기 버전은 전체 \`GameState\` 스냅샷 구독을 권장한다. Selector 기반 구독은 실제 성능 문제가 확인된 후 별도 설계한다.
- React 컴포넌트는 읽은 스냅샷을 직접 수정하지 않는다.
- 입력 폼의 미확정 값, 모달 열림, 선택 탭, hover 등 게임 도메인에 속하지 않는 UI 상태는 해당 UI 계층의 로컬 state로 관리한다.
- 게임에 저장되어야 하는 선택/명령 결과는 UI 로컬 state만으로 유지하지 않고 Core Command로 반영한다.

## 5. PixiJS 상태 연결 및 생명주기

- Pixi Runtime은 React와 별도로 Core Store의 \`subscribe\` 및 \`getSnapshot\`을 사용한다.
- Core 상태 변경 시 Pixi renderer는 필요한 월드/레이어만 갱신한다.
- Pixi 객체 참조를 GameState에 저장하지 않는다.
- Pixi 객체 생성·파괴, ticker, texture, event listener는 Pixi Runtime이 소유한다.
- 화면/앱 종료 시 Store 구독, ticker callback, pointer listener, Pixi Application을 정리한다.
- Pixi 렌더링은 Core 상태를 표시하는 소비자다. Pixi ticker에서 게임 상태를 직접 변경하지 않는다. 게임 진행이 필요하면 명시된 Command를 dispatch한다.
- React와 Pixi가 같은 변경을 각각 구독하므로 두 계층의 시각 갱신 타이밍이 달라도 게임 상태의 진실 원천은 Core 하나로 유지한다.

## 6. 명령(Command)과 이벤트(Event) 소비

### Command

- React UI의 사용자 액션은 Core Command로 변환해 \`dispatch\`한다.
- 성공/실패는 Core의 \`CommandResult\`로 처리한다.
- UI는 도메인 규칙을 재구현하지 않는다. 예: 자원 부족 여부, 건설 가능 여부를 UI에서 최종 판정하지 않고 Core 결과를 따른다.
- 실패 사유는 사용자에게 표시할 수 있는 UI 메시지로 매핑한다. 도메인 오류와 예기치 않은 시스템 오류는 구분한다.

### Event

- Claude 1 문서에서는 Event 채널 분리가 미결정이다.
- 권장 초기안: 우선 상태 스냅샷만으로 UI를 갱신하고 별도 이벤트 버스는 도입하지 않는다.
- 특정 순간에만 필요한 애니메이션/사운드/토스트가 상태만으로 표현 불가능하다는 요구가 확인되면 Core의 GameEvent 계약과 전달·소비·중복 처리 규칙을 먼저 합의한다.
- 프론트엔드가 독자적인 도메인 이벤트 타입을 만들어 Core 이벤트와 이중 관리하지 않는다.

## 7. 파생 데이터와 렌더링 최적화

권장 책임 분리:

- 게임 규칙·도메인 불변식에 영향을 주는 계산: Core 소유.
- 화면 표시 전용 계산(문자열 포맷, 색상, UI 표시용 그룹핑): UI/Pixi 계층에서 순수 함수로 처리.
- React와 Pixi가 공통으로 사용해야 하는 도메인 파생 데이터는 Core 공개 selector/query로 제공할지 통합 단계에서 결정한다.
- 파생 객체를 매 렌더마다 무조건 새로 생성해 snapshot 안정성을 깨뜨리지 않는다.
- 초기에는 전체 스냅샷 구독으로 단순하게 시작한다. 성능 문제가 측정되면 selector/memoization을 별도 작업으로 추가한다.

## 8. 저장/로드와 앱 시작 흐름

IndexedDB 구현은 Infrastructure 계층에 둔다. UI는 IndexedDB API를 직접 호출하지 않고 Runtime이 제공하는 저장 기능을 사용한다.

권장 시작 흐름:

1. 앱 진입 및 Runtime 생성.
2. 저장 어댑터에서 저장 데이터 조회.
3. 저장 데이터가 있으면 Core의 검증/마이그레이션 경로를 거쳐 로드.
4. 저장 데이터가 없으면 새 게임 시작 여부를 사용자에게 제시.
5. 로드 성공 후 React와 Pixi에 동일 Store 연결.
6. 로드 실패 시 오류 유형에 맞는 복구 UI 표시. 실패 데이터를 자동으로 덮어쓰지 않는다.

오류 UI 구분(표시 정책 권장):

- 저장 데이터 없음: 새 게임 시작 선택지.
- 손상/파싱 실패: 재시도 또는 데이터 초기화 전 확인.
- 지원하지 않는 미래 schemaVersion: 현재 앱으로 덮어쓰지 않고 업데이트/백업 안내.
- IndexedDB 접근 실패: 저장 기능 사용 불가 안내 및 가능한 대체 조치 안내.

자동 저장 시점은 Claude 1 문서의 D6 미결정 사항이다. 프론트엔드가 임의로 저장 주기를 확정하지 않는다. 저장 완료/실패 상태는 UI에 표시할 수 있도록 Runtime 경계를 둔다.

## 9. 시간 진행과 ticker

게임이 실시간/턴제/혼합 중 무엇인지는 미결정이다.

- Pixi ticker는 기본적으로 렌더링/시각 애니메이션에 사용한다.
- Pixi ticker delta를 곧바로 게임 시간으로 간주하지 않는다.
- 게임 진행이 실시간으로 확정될 경우 Runtime Scheduler가 시간 입력을 관리하고 Core가 정한 진행 Command를 dispatch하는 구조를 권장한다.
- 턴제라면 사용자 액션/턴 완료 등 명시적 Command만으로 진행한다.
- 프레임률 변동, 탭 비활성화, 브라우저 throttling이 게임 규칙에 직접 영향을 주지 않도록 한다.
- 진행 단위, 주기, 오프라인 진행 여부는 게임 시간 모델 결정 후 확정한다.

## 10. 오류 및 경계 처리

- Command 실패는 사용자 액션과 연결된 UI 위치에서 설명한다.
- 초기화/로드/저장 실패는 Runtime 경계에서 포착하고 화면 상태로 전달한다.
- 예상하지 못한 렌더링 오류는 UI 오류 경계 또는 Pixi Runtime 오류 처리 경계에서 격리한다.
- 오류 처리 과정에서 Core GameState를 UI가 직접 수정하지 않는다.
- 저장 실패를 성공으로 표시하지 않는다. 저장 중/성공/실패 UI 상태는 게임 도메인 상태와 분리한다.

## 11. ICF-01~08 비교 및 권장 결론

아래는 Claude 1의 \`CORE_ARCHITECTURE.md\`와 본 프론트엔드 설계 간 대조 결과다. 권장 결론은 통합 제안이며 사용자 승인 전 최종 확정이 아니다.

| ID | Core 문서의 쟁점 | Frontend 측 권장안 | 상태 |
|---|---|---|---|
| ICF-01 | Core 외부 import 경계 | React/Pixi 모두 \`core/index.ts\` 공개 API만 import. 내부 경로 직접 참조 금지. | 호환 |
| ICF-02 | 전체 스냅샷 vs selector 구독 | Phase 1은 전체 스냅샷 단일 구독. selector는 성능 측정 후 확장. | 권장안 일치 |
| ICF-03 | 파생 데이터 계산 위치 | 도메인 규칙은 Core, 표현 전용 계산은 UI/Pixi. 공통 도메인 selector는 추후 합의. | 부분 미결정 |
| ICF-04 | 별도 GameEvent 채널 | 초기에는 상태 구독만. 실제 연출 요구가 확인될 때 이벤트 계약을 공동 설계. | 부분 미결정 |
| ICF-05 | 시간 진행 주체·주기 | Pixi ticker는 렌더링 전용. 게임 시간은 별도 Runtime Scheduler/명시적 Command 경계. 진행 방식·주기는 게임 모델 확정 후. | 미결정 유지 |
| ICF-06 | getServerSnapshot 필요 여부 | Vite SPA, SSR 미사용 전제에서는 불필요. SSR 도입 시 재검토. | 전제부 호환 |
| ICF-07 | 로드 실패 UI | 없음/손상/미래 버전/저장소 접근 실패를 구분하고 자동 덮어쓰기 금지. | 프론트엔드 제안 |
| ICF-08 | src/core 위치 | Core 제안인 \`src/core/\`를 수용하고 나머지 UI/Pixi 구조를 분리. | 권장안 일치 |

### 통합 시 확인할 사항

1. ICF-01: Core 공개 API export 목록 및 내부 import 제한을 양측 문서에 동일하게 반영.
2. ICF-02: Store 메서드명과 참조 안정성 보장에 합의. selector는 초기 범위에서 제외.
3. ICF-03: 도메인 계산과 표현 계산의 경계 및 공통 selector 소유자를 결정.
4. ICF-04: 이벤트 채널은 초기 제외를 권장하되, 연출 요구가 생기면 별도 결정.
5. ICF-05: 게임 시간 모델(D2)이 정해지기 전 Scheduler는 구조만 두고 실제 ticker 연결 금지.
6. ICF-06: 현재 SPA 전제에서는 \`getServerSnapshot\` 미사용. SSR 여부가 바뀌면 재검토.
7. ICF-07: Core의 LoadResult 오류 타입과 UI 표시 상태 간 매핑 계약을 정한다.
8. ICF-08: \`src/core/\` 위치를 공통 기준으로 사용하되 최종 루트 구조는 통합 승인한다.

## 12. 미결정 및 사용자 승인 필요 사항

- 게임 시간 모델 및 진행 정책: Claude 1 D2 / ICF-05.
- Event 채널 필요성: Claude 1 D3 / ICF-04.
- 파생 도메인 데이터의 공통 selector/query 소유 위치: Claude 1 D4 / ICF-03.
- LoadResult의 구체 오류 타입과 UI 복구 동선: ICF-07.
- 저장 자동화 시점: Claude 1 D6.
- SSR 도입 여부: 현재 Vite SPA 전제로 제외 권장. 도입 시 ICF-06 재검토.
- 최종 폴더 구조 및 공개 API 명칭: 통합 승인 필요.

## 13. 검증 범위

- 검사 프로파일: S2 — 연결구조 검사.
- 확인한 기준: Claude 1의 \`CORE_ARCHITECTURE.md\`, \`CHECK_RULES.md\`, 승인된 기술 스택.
- 수행: 문서 간 인터페이스·책임 경계·ICF-01~08 정합성 검토.
- 미수행: 코드 빌드, 타입 검사, 테스트, 브라우저 런타임 검증. 실제 구현 코드가 없으므로 대상 아님.
- 결과: 문서 수준의 호환성 검토 완료. 아래 미결정 사항은 통합 승인 전까지 확정하지 않는다.

## 14. Phase 1 범위 밖

멀티플레이어, 서버 동기화, SSR, Web Worker 렌더링, 복잡한 상태관리 라이브러리, 별도 이벤트 버스, selector 기반 최적화, 플러그인/모드 시스템은 현재 도입하지 않는다. 필요성이 확인되면 별도 승인 작업으로 진행한다.

## 15. 변경 이력

| 날짜 | 변경 | 작성 |
|---|---|---|
| 2026-12-11 | Claude 1 코어 계약 기준 프론트엔드 설계 보완 초안 | ChatGPT PM |
