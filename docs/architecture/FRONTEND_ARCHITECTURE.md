# ELDORIA Web — 프론트엔드 아키텍처 설계 (Phase 1, 정본)

- 작업 ID: T-010B 정본 + T-011 A~F 승인 반영
- 작업 브랜치: `docs/T-010B-frontend-canonical` (main 미수정)
- 작성 담당: Claude 2 (React HUD/UI, PixiJS 렌더링, 앱 런타임 조립, IndexedDB adapter, `useSyncExternalStore` 연결, 입력 처리)
- 상태: **T-011 A~F 승인 반영본 — PM 교차검토 완료 대기. 승인된 Phase 1 범위에서 구현 가능**
- 검사 프로파일: **S2** (연결구조·인터페이스 정합성). 전체 검사 아님.
- 범위: 설계 문서만. 구현 코드 없음. 승인 스택 변경 없음.

기준 문서

| 문서 | 위치 | 용도 |
|---|---|---|
| T-011 통합 결정안 | `docs/architecture/T-011_INTEGRATION_DECISION.md` @ `docs/T-011-architecture-integration` (`351b3a0`) | 승인된 결정 A~F의 근거 |
| Core 설계 v0.3 | `docs/architecture/CORE_ARCHITECTURE.md` @ `docs/T-007A-core-architecture` (`4af7525`) | **공개 API 명칭·시그니처의 단일 기준(§4.1)**. T-011 A~F 승인 반영본 |
| 갭 분석 | `INTEGRATION_REVIEW.md` @ `docs/T-009-architecture-integration` | F-01~F-08 |
| 이전 초안 | Claude 2 원본 `docs/FRONTEND_ARCHITECTURE.md` @ `docs/phase1-frontend-architecture`, PM 보완본 @ `docs/T-007B-frontend-architecture` | 덮어쓰지 않고 보존. superseded 표시는 PM |

승인 결정 반영 요약 (T-011 §6)

| ID | 승인 내용 | 본 문서 반영 위치 |
|---|---|---|
| A | Phase 1 revision 미도입 | §4.2, §5, §12 F-04 |
| B | SaveEnvelope는 Core 내부 비공개 | §4.1, §8 (공개 API 요구에서 제거) |
| C | 명칭은 `Command` 단일 (`GameCommand` 별칭 없음) | §4.1 |
| D | IndexedDB adapter 구현은 Frontend(Claude 2) 담당 | §2, §3, §8 |
| E | 불변 스냅샷 + 변경 없는 하위 객체 참조 유지 **원칙**, 상세 범위는 지도 설계 시 확정 | §6, §9 |
| F | Store 알림·unsubscribe·이벤트 미도입·`ui-state` 등 연결 계약 채택 | §4, §6 |

표기 규칙: **권장** = 프론트 권장안 / **요청** = Core 소유 사항에 대한 소비 요구(Core 계약을 프론트가 정의하지 않음) / ⚠ 합의 필요 / 🔶 조건부 / ✅ 호환 / ❓ 미결정(확정된 것처럼 읽지 않는다).
Core 측 이름·시그니처는 `CORE_ARCHITECTURE.md` v0.3 §4.1을 기준으로 한다.

---

## 1. 전제와 원칙

승인 스택(변경 금지): Vite, TypeScript, React, PixiJS, React 상태 연결은 `useSyncExternalStore`.

1. Core는 순수 TypeScript이며 React, PixiJS, DOM을 import하지 않는다. 의존은 `UI/Pixi → Core` 단방향.
2. React는 HUD·메뉴·패널·모달 등 DOM UI, PixiJS는 지도·월드 레이어·시각 효과를 담당한다.
3. React와 Pixi는 **같은 Core Store 인스턴스**를 각각 구독한다. React가 Pixi 객체를 소유하지 않고 Pixi 객체를 React state나 Core 상태에 넣지 않는다.
4. 게임 상태의 단일 진실 원천은 Core `GameState`다. 프론트 내부 상태는 표현용(선택, 카메라, 패널, 애니메이션 진행)으로 한정한다.
5. 프론트는 Core 타입을 재정의·복제하지 않는다.
6. 초기 버전은 복잡도를 최소화한다. 새 런타임 의존성(상태관리 라이브러리, 라우터, UI 키트, 테스트 러너, 린트·검증 라이브러리)은 승인 전 도입하지 않는다.

비범위: 게임 규칙·좌표계·맵 생성·데이터 스키마·명령 목록(Core/게임 설계), 아트 에셋 제작, 서버 통신, 사운드, 모바일 전용 레이아웃.

## 2. 책임 경계

| 항목 | 담당 | 비고 |
|---|---|---|
| `GameState`/`Command`/`CommandResult`/`GameStore`/`LoadResult`/`SaveResult` 타입, `createGameStore`/`createInitialState`/`loadGame`/`saveGame`, 저장 포트(`SaveAdapter`) 타입, 저장 형식·직렬화·검증·마이그레이션 | Claude 1 | 프론트는 `core/index.ts`로 import만 |
| 지도 도메인 모델(좌표계, ID, 인접, 이동 가능 판정, 시야 규칙) | Claude 1 + 게임 설계 결정 | 프론트가 임의 확정하지 않음 (§9) |
| Vite 설정, 폴더 구조(`src/core` 제외) | Claude 2 | §3 |
| 앱 런타임 조립(Core·adapter 연결, 부트·저장 생명주기, 자동 저장 게이트) | Claude 2 | §3, §8 |
| **IndexedDB adapter 구현** | **Claude 2 (T-011 D 승인)** | `SaveAdapter` 포트 구현. 포트 계약은 Core 소유 |
| React 훅·HUD·패널·오류 화면, kind→UI 메시지 매핑 | Claude 2 | §4, §8 |
| Pixi 렌더링·카메라·컬링·텍스처 매핑·입력 변환 | Claude 2 | §5, §9, §10 |
| 표시용 문자열·서식·UI 메시지 | Claude 2 | R-4 |

## 3. 디렉터리 구조 (권장)

```text
src/
  core/                       # Claude 1 소유 (내부 구성은 Core 문서를 따름)
    index.ts                  # 외부에 허용된 유일한 import 경로
  app/
    main.tsx / App.tsx        # 진입, 화면 전환 (부트/오류/게임)
    runtime/                  # Core Store + adapter 조립, 부트·저장 생명주기, 자동 저장 게이트, (확정 후) 진행 스케줄러
  ui/                         # React: hooks/, components/, hud/, panels/, menus/, modals/, screens/
  rendering/pixi/             # createPixiApp, GameCanvas(React 경계), layers/, systems/, assets/
  ui-state/                   # 프론트 전용 공유 표현 상태 (선택, 카메라 등) — §4.4
  infrastructure/
    persistence/indexeddb/    # IndexedDB SaveAdapter 구현 (Frontend 담당). 브라우저 API 접근은 여기서만
```

의존 규칙

- `ui`, `rendering`, `ui-state`, `app`, `infrastructure` → `core`(공개 진입점만). Core는 어느 것도 import하지 않는다.
- `ui`와 `rendering`은 서로의 내부를 import하지 않는다. 공유가 필요한 표현 상태는 `ui-state`로, 게임 상태는 Core Store로만 주고받는다.
- 다른 폴더는 `app`을 import하지 않는다. `app/runtime`만 Core와 IndexedDB adapter를 조립한다.
- `infrastructure/persistence/indexeddb/`는 Core 공개 포트 타입만 import한다. 포트 해석(저장 문자열 파싱·검증)은 하지 않는다.
- 별도 `bridge` 계층은 두지 않는다.
- 경계 강제는 폴더 규칙과 리뷰로 한다. 린트 도구는 승인 스택 밖 ❓ (U9).
- 최종 루트 구조는 최종 승인 대상 ❓.

## 4. Core 계약 소비

### 4.1 Core 공개 API (프론트 소비 목록, Core §4.1 기준)

프론트는 `core/index.ts`가 내보내는 항목만 사용하며 내부 폴더를 import하지 않는다. 이름·시그니처의 단일 기준은 Core 문서 §4.1이며 이 표는 소비 관점 요약이다.

| 구분 | 항목 | 프론트 사용처 |
|---|---|---|
| 스토어 | `createGameStore(initialState)`, `GameStore` | `app/runtime`이 한 번 생성 |
| 새 게임 | `createInitialState(options?)` | 런타임 (`options` 내용은 Core D1 ❓) |
| 저장/로드 | `loadGame(adapter)` → `LoadResult`, `saveGame(adapter, state)` → `SaveResult` | 런타임 (비동기) |
| 타입 | `GameState`, `Command`, `CommandResult`, `GameStore`, `LoadResult`, `SaveResult`, `SaveAdapter` 및 포트 결과 타입 | UI·Pixi·런타임·adapter. 복제 정의 금지 |
| 지도 타입 | 지도 도메인 결정 후 확정 | §9 |
| 비공개 | `rules/`, Store 내부, 저장 형식(envelope), 직렬화·검증·개별 마이그레이션 함수 | **프론트가 사용·요구하지 않음** |

- **명칭은 `Command` 하나다 (T-011 C).** `GameCommand` 별칭을 만들거나 쓰지 않는다.
- **`SaveEnvelope`는 공개 API 요구에서 제거했다 (T-011 B).** 프론트는 envelope를 파싱·검증·소비하지 않는다. 백업 내보내기·가져오기 요구가 생기면 별도 공개 API를 설계한다 (§8.3).
- `GameEvent`는 Phase 1에서 공개하지 않는다 (§6 ICF-04).

### 4.2 Store 구독 계약 (T-011 F 채택)

| 항목 | 계약 |
|---|---|
| API | `getSnapshot()`, `subscribe(listener)`, `dispatch(command)` |
| 스냅샷 | 변경 없음 = **같은 참조**, 변경 있음 = 새 불변 스냅샷. 읽기 전용으로 취급 |
| 변경 감지 | **참조 비교만 사용한다.** `revision`은 Phase 1에 도입하지 않는다 (T-011 A). 프론트는 revision을 생성·저장·계산하지 않는다. 성능 계측·디버깅 필요가 확인되면 별도 승인으로 추가 |
| 알림 | 상태 확정 후 `dispatch` 호출 안에서 **동기** 전달. 알림 시점에 `getSnapshot()`은 이미 새 스냅샷을 반환 |
| 해제 | `subscribe`가 반환한 해제 함수는 중복 호출에 안전 |
| 재진입 | 리스너 안에서 `dispatch` 금지. 프론트는 리스너에서 `dispatch`하지 않는다 |
| 함수 참조 | `subscribe`/`getSnapshot`/`dispatch`는 `this` 없이 호출 가능한 안정된 함수 참조 (Core §4.1 제안) |
| 서버 스냅샷 | `getServerSnapshot` 미사용 (SPA, SSR 없음) |

- Store 인스턴스는 `app/runtime`에서 한 번 생성하고 React(Context)와 Pixi(생성 인자)에 **같은 인스턴스**를 전달한다. 컴포넌트별 생성 금지. Context vs 전역 싱글턴 최종 선택은 ❓ (U7), 기본 권장은 Context + 명시적 인자.
- 구독자는 사용 종료 시 반드시 해제한다.

### 4.3 React 훅

- Phase 1 기본: 전체 스냅샷 구독 훅 1개(`useGameSnapshot`) — 내부는 `useSyncExternalStore(subscribe, getSnapshot)`.
- `subscribe`/`getSnapshot` 참조는 렌더마다 새로 만들지 않는다. Core가 안정된 참조를 제공한다는 제안(Core §4.1)이 승인 후 구현되면 어댑팅 불필요. 구현 시 한 번 확인한다.
- 코어 상태를 React `useState`로 복제하지 않는다.
- **selector 구독은 초기 범위 제외.** 성능이 측정된 뒤 별도 설계. 도입 시 전제는 §6 R-2의 하위 객체 참조 유지 범위 확정이다.
- 도메인과 무관한 UI 상태(폼 입력 중 값, 모달, hover)는 해당 UI 로컬 state. 게임에 저장돼야 하는 결과는 Command로 반영한다.

### 4.4 프론트 전용 공유 상태 (`ui-state`, T-011 F 채택)

- 목적: Pixi에서 선택한 대상을 React 패널이 보여주고 반대로 패널 동작이 지도 선택을 바꾸는 교차 공유. `ui`와 `rendering`이 서로를 import하지 않고 공유하기 위한 중립 저장소.
- 내용: 선택 대상 식별자, 카메라 위치·줌, 오버레이 표시 모드, 패널 열림 등 **표현 상태만**. 규칙에 영향을 주는 값은 넣지 않는다.
- 구현 방식: Core Store와 같은 `subscribe`/`getSnapshot` 규약의 작은 외부 스토어 + 같은 방식의 훅. 새 라이브러리 없음. 저장 대상 아님. Phase 1에서 UI 설정 영속화 없음.
- Core Store와 `ui-state`는 별개이며 서로를 참조하지 않는다. 선택 대상이 명령 문맥이어도 선택 자체는 UI 상태이고, 명령은 대상 식별자를 담아 `dispatch`한다.

## 5. PixiJS 연결과 생명주기

- Pixi Runtime은 React와 별도로 Core Store의 `subscribe`/`getSnapshot`을 사용한다. React 컴포넌트(`GameCanvas`)는 호스트 DOM 연결과 생성/정리 경계만 맡는다.
- Pixi 객체(Container/Sprite/Texture)·ticker·이벤트 리스너는 Pixi Runtime이 소유한다. Core 상태나 React state에 넣지 않는다.
- 초기화가 비동기일 수 있다(Pixi 메이저 버전 ❓ U11). 마운트/언마운트가 빠르게 반복돼도(개발 모드 이중 마운트 포함) 정리(destroy)·구독 해제·리스너 제거가 **항상 짝이 맞게** 한다.
- 갱신(권장)
  1. `subscribe` 콜백은 "더티 표시"만 한다. 콜백 안에서 렌더하거나 `dispatch`하지 않는다.
  2. Pixi ticker 프레임에서 `getSnapshot()` **참조**가 마지막 렌더한 참조와 다를 때만 갱신한다.
  3. 하위 영역만 갱신(정적 지형 캐시 등)은 Core의 하위 객체 참조 유지 **범위**가 지도 설계에서 확정된 뒤에만 가능하다 (§6 R-2, §9). 확정 전에는 레이어 전체 갱신을 기본으로 하고, 청크·가상화·셰이더 최적화는 성능이 측정되기 전까지 도입하지 않는다.
- Pixi ticker는 렌더링·시각 애니메이션 전용이다. ticker에서 게임 상태를 직접 바꾸지 않고, 진행이 필요하면 명시된 Command를 dispatch한다.
- React와 Pixi의 갱신 타이밍이 달라도 진실 원천은 Core 하나다.
- 초기 레이어: 지형 / 영역 오버레이 / 개체 / 선택 표시. 안개 레이어는 시야 결정 후 추가.
- 픽셀 표현: 정수 배율 줌, 보간 없는 스케일링 기본. 아틀라스 매핑은 JSON 설정 파일. 아트 에셋과 타일 픽셀 크기는 범위 밖이며 좌표계 결정에 종속될 수 있다 ❓.

## 6. ICF-01 ~ ICF-08 판정 (T-011 반영)

| ID | 쟁점 | 판정 | 프론트 입장 |
|---|---|---|---|
| ICF-01 | `core/index.ts`만 import | ✅ | 공개 API는 §4.1. 최종 이름·시그니처는 Core §4.1 기준 |
| ICF-02 | 전체 스냅샷 vs selector | ✅ | Phase 1은 전체 스냅샷 구독. selector는 성능 측정 후, R-2 범위 확정 후 |
| ICF-03 | 파생 값 계산 위치 | ✅ (T-011 F) | 규칙·검증용은 Core, 표시 전용(서식·색·그룹)은 Frontend. 이중 계산 금지. 둘 다 쓰는 도메인 파생 값의 공통 query는 Core D4 ❓ |
| ICF-04 | 이벤트 채널 | ✅ (T-011 F) | Phase 1 미도입. 필요 사례 확인 후 별도 승인(도입 시: 스냅샷 확정 **이후** 전달, 재생 없음, 상태 대체 금지). 프론트 독자 이벤트 타입 금지 |
| ICF-05 | 시간 진행 | 설정집 v0.4: 실시간/틱 기반 확정 | Runtime이 `AdvanceTick`을 dispatch. Pixi ticker는 렌더 전용. 실제 간격·일시정지·속도 조절은 OPEN (§7) |
| ICF-06 | `getServerSnapshot` | ✅ | 미사용. SSR 도입 시 재검토 |
| ICF-07 | 로드 실패 UI | ✅ (T-011 §3.2) | Core 5종 `LoadResult` + `SaveResult` 채택. 오류 문구·복구 UI는 Frontend (§8) |
| ICF-08 | `src/core/` 위치 | ✅ | 수용. 나머지 구조 §3 |

소비 요구 상태

| ID | 내용 | 상태 |
|---|---|---|
| R-1 | 해제 중복 호출 안전, 알림은 `dispatch` 안에서 동기, 리스너 재진입 금지 | 채택 (T-011 F) |
| R-2 | 변경 없는 하위 객체는 이전 참조 유지 | **원칙 채택 (T-011 E).** 보장 범위(전체 상태/지도 등 선택 영역)는 지도 설계 시 확정 — Core D16 ❓. 범위가 정해지기 전 프론트는 지도 캐시·selector를 전제하지 않는다 |
| R-3 | 알림 시점에 `getSnapshot()`은 새 스냅샷 | 채택 (T-011 F) |
| R-4 | `CommandResult` 실패는 표시 문장이 아닌 **코드(+선택 인자)**. UI가 사용자 메시지를 소유 | ✅ 실패 코드는 Core 소유, 사용자 문구는 Frontend 소유. 코드 목록은 Command 정의 시 확정 |
| R-5 | 규칙 거부(도메인 오류)와 예기치 않은 시스템 오류를 구분 가능 | 🔶 Core §6.3 대조 필요 |

## 7. 시간 진행과 ticker (ICF-05, ❓)

- 게임은 설정집 v0.4에 따라 실시간/틱 기반이다. Core는 `AdvanceTick` 명령만 처리하며 벽시계를 읽지 않는다. Runtime 스케줄러의 실제 간격·일시정지·속도 조절은 미결정이다.
- Pixi ticker delta를 게임 시간으로 취급하지 않는다. 렌더 프레임과 게임 진행 주기를 묶지 않는다.
- `app/runtime` 스케줄러가 게임 틱을 관리하고 Core의 `AdvanceTick` Command를 dispatch한다. Pixi ticker는 렌더링 전용이다.
- 미결정: 진행 단위, 주기, 일시정지·배속, 비활성 탭 정책, 오프라인 진행 여부.

## 8. 저장/로드와 앱 시작 흐름 (F-05, F-07)

### 8.1 계층과 소유 (T-011 D 승인)

| 계층 | 위치 | 책임 | 담당 |
|---|---|---|---|
| Core persistence | `src/core/persistence/` | 포트 타입(`SaveAdapter`), 저장 형식, 직렬화·검증·마이그레이션, `LoadResult`/`SaveResult` | Claude 1 |
| IndexedDB adapter | `src/infrastructure/persistence/indexeddb/` | IndexedDB API·DB/object store 접근, **`SaveAdapter` 포트 구현** | **Claude 2** |
| Runtime | `src/app/runtime/` | Core와 adapter 조립, 부트·저장 생명주기, 자동 저장 게이트, 저장 결과의 UI 전달 | Claude 2 |

### 8.2 IndexedDB adapter 요구 (포트 계약은 Core 소유)

Core §8.2 포트 스케치(`read`/`write(string)`/`clear`와 결과 값)를 따른다. 이름·시그니처는 Core 기준이며 아래는 adapter가 지켜야 할 행동 요구다.

- 문자열을 보관·반환할 뿐 해석(파싱·검증)하지 않는다. 판정은 Core.
- 예상 가능한 저장소 오류(접근 불가, 차단, 용량 초과)는 reject가 아니라 포트 결과 값(`unavailable`, `failed`+reason 등)으로 반환한다. IndexedDB 예외 객체를 Core 계약에 노출하지 않는다.
- `write`는 원자적: 저장소 쓰기가 끝난 뒤에만 성공을 반환, 부분 쓰기 금지.
- Phase 1은 단일 저장 슬롯. 다중 슬롯·클라우드 동기화 없음.
- adapter는 Core 공개 포트 타입만 import하며 `SaveEnvelope` 등 비공개 형식을 알지 못한다.
- DB 이름·object store·키 설계는 구현 단계에서 정하며 저장 형식 버전(Core 소유)과 독립이다 ❓.

### 8.3 시작 흐름과 결과 처리 (권장)

1. 앱 진입 → Runtime 생성 → 부트 상태 `loading`.
2. `loadGame(adapter)` → `LoadResult` 분기.
3. `loaded`: `createGameStore(state)`로 Store 생성 후 React와 Pixi에 **같은 인스턴스** 연결. 이후에만 게임 화면(Provider) 마운트.
4. `not_found`: 새 게임 선택지 제시 → 선택 시 `createInitialState` → `createGameStore`.
5. 그 외: 종류별 복구 UI. 실패한 저장 데이터를 자동으로 덮어쓰지 않는다.

| `LoadResult.kind` | UI 동작 (Frontend 소유) |
|---|---|
| `loaded` | 정상 진입 (`migratedFrom`이 있으면 변환 안내 여부 ❓) |
| `not_found` | 새 게임 시작 선택지 |
| `corrupt` | 재시도 또는 데이터 초기화 — 초기화는 명시적 확인 후에만 |
| `unsupported_version` | 현재 앱으로 덮어쓰지 않음, 업데이트/백업 안내 |
| `storage_unavailable` | 저장 불가 안내 및 대체 조치(저장 없이 플레이 허용 여부 ❓) |

- `SaveResult`: `saved` / `failed`(reason 포함)로 구분해 저장 중/성공/실패 상태를 게임 도메인 상태와 분리해 UI에 전달한다. **저장 실패를 성공으로 표시하지 않는다.**
- **자동 저장 게이트(Runtime 규칙):** `saveGame`은 이전 로드 결과를 알지 못하므로 Runtime이 지킨다. `loaded`이거나 사용자가 명시적으로 새 게임/초기화를 선택하기 전에는 자동 저장을 활성화하지 않는다. 자동 저장 시점 자체는 Core D6 ❓ — 프론트가 확정하지 않는다.
- 백업 내보내기·가져오기는 Phase 1에 없다. 필요해지면 별도 공개 API로 설계한다 (T-011 B). 손상·미지원 버전 데이터 백업 보존도 Phase 1 범위 밖 ❓.
- 하위 버전 마이그레이션 경로가 없을 때의 분류는 첫 스키마 변경 시 Core가 결정한다 (Core D12).
- 오류 격리: Command 실패는 사용자 액션 위치에서 설명, 초기화/로드/저장 실패는 Runtime 경계에서 잡아 화면 상태로 전달, 렌더 예외는 UI 오류 경계·Pixi Runtime 경계에서 격리. 오류 처리가 `GameState`를 직접 수정하지 않는다.

## 9. 지도 (F-08) — 구현 보류

**상태: 지도 구현(Pixi 지도 렌더, 좌표 변환, 입력 역변환, 목업 포함)은 Core의 지도 계약 확정 전까지 보류한다 (T-011 §3.5).** 좌표계(정사각/헥스), 맵 생성 방식, 맵 크기, 시야(visibility), 정적 지도 저장 방식(Core D11)은 게임 설계 결정이며 이 문서는 **확정하지 않는다.** 아래는 승인된 책임 원칙과, Core가 계약을 정할 때 프론트가 필요로 하는 요구이다.

### 9.1 승인된 책임 원칙 (T-011 §3.5)

- 지도 규칙·ID·인접·이동 가능 판정은 **Core 소유**.
- 화면 좌표 변환·카메라·컬링·텍스처 매핑·렌더링은 **Frontend 소유**.
- Frontend는 게임 규칙을 재계산하지 않는다 (하이라이트 표시만).
- 지도 구현 전 Core가 공개할 타입과 조회 함수의 구체 시그니처를 별도 계약으로 합의한다.
- 지도 전체가 `GameState`에 포함된다고 **가정하지 않는다.** Core §14.3은 포함을 전제하지만 정적 지도 데이터의 저장·재구성 방식(D11)이 미결정이다.
- 불변 스냅샷과 변경 없는 하위 객체 참조 유지는 **원칙**으로 채택됐으나(T-011 E) 보장 범위(Core D16)는 지도 모델 확정 때 정해진다. 그 전에는 정적 지형 참조 유지를 렌더 캐시의 전제로 삼지 않는다.

### 9.2 Core read model에 대한 요구 (좌표계 비가정, 요청)

| ID | 요구 | 비고 |
|---|---|---|
| M-1 | 안정적이고 직렬화 가능한 타일/지역 식별자와 좌표 표현 | 표현 형태는 Core 결정 ❓ |
| M-2 | 맵 경계·크기 정보 | 카메라 범위 제한·컬링 |
| M-3 | 타일별 지형 종류 식별자(불투명 코드) | 식별자→스프라이트 매핑은 프론트 JSON 설정 |
| M-4 | 지역 소속(타일→지역) | 영역 오버레이용. 프론트가 추론하지 않음 |
| M-5 | 개체 위치 참조 | 개체 종류·규칙은 Core |
| M-6 | 시야 상태의 제공 주체 | Core 제공 vs 프론트 계산 ❓ |
| M-7 | 정적 지도 데이터와 동적 데이터(소유·시야·개체)의 구분, 정적 부분의 참조 유지 | 범위는 R-2/D16 확정 후. 지도가 GameState 일부인지는 D11 ❓ |
| M-8 | 인접·이동 가능 판정은 Core 제공 | 프론트는 표시만 |

### 9.3 Frontend 설계 요구 (구현 보류, 구조만)

- 좌표 ↔ 화면 변환은 **하나의 어댑터 인터페이스 뒤**에 둔다: (a) 식별자 → 월드 위치, (b) 월드 위치 → 식별자. 구현은 좌표계 확정 후이며 지금은 설계하지 않는다.
- 카메라(이동·줌)는 `ui-state`에 두고, 렌더가 읽는다. 컬링, 레이어 구성, 선택/호버 표시, 안개 표현(시야 결정 후).
- 정수 배율 줌, 보간 없는 스케일링.
- 임시 목업이 필요해지면 `mock`으로 명확히 격리하고 Core 공개 타입으로 오인되지 않게 한다 (core/ 하위 금지, 계약으로 export 금지). 단 지도 계약 확정 전 지도 구현 자체를 시작하지 않는다.

## 10. 입력 요구사항

1. 포인터 이벤트 → 화면 좌표 → (§9.3 어댑터) → 식별자. 지도 계약 확정 전 미구현.
2. 지도 상호작용 후보: 호버, 선택, 드래그 이동, 줌(정수 단계 권장). 터치·키보드 범위는 ❓ (U10, 데스크톱 우선).
3. HUD 패널이 지도 위에 겹칠 때 포인터 이벤트가 캔버스로 새지 않게 DOM이 이벤트를 소비한다.
4. UI 의도(선택, 패널, 카메라)는 `ui-state`만 갱신한다.
5. 게임 명령은 어디서든 `dispatch(command)`로 전달하고 `CommandResult`를 UI가 표시한다. 낙관적 갱신 없음(초기 버전).
6. 지도 상호작용에 쓰는 Command 종류는 Core 정의 ❓ (게임 규칙 미확정).
7. 규칙 판정(건설 가능 여부 등)은 UI가 최종 판정하지 않고 Core 결과를 따른다.

## 11. 원본 요구사항 추적 (Claude 2 원본 IC-1~11 → 정본)

| 원본 | 내용 요약 | 정본 위치 / 상태 |
|---|---|---|
| IC-1 | 코어 진입점 1개 | §4.1, ICF-01 |
| IC-2 | 불변 스냅샷, 동일 참조 | §4.2, R-3 |
| IC-3 | 단조 증가 `revision` | **Phase 1 미도입 (T-011 A)** — §4.2, §12 F-04 |
| IC-4 | 명령 타입·결과 표현은 Core | §4.1(`Command`), R-4 |
| IC-5 | 실행 위치 | 동기 Core 전제. Worker/서버는 Phase 1 제외 |
| IC-6 | 좌표계 | §9 ❓ (확정 금지) |
| IC-7 | 지도 데이터 노출 | §9.2 |
| IC-8 | 시야 계산 주체 | M-6 ❓ |
| IC-9 | 시간 모델 | §7 ❓ |
| IC-10 | 표시 문자열 소유 | 원본 값·ID는 Core, 표시 서식·메시지는 UI (R-4) |
| IC-11 | 문서 불일치(ADR-003 등) | PM 처리 (T-011 §5) |

## 12. F-04 ~ F-08 상태

| ID | 결정·상태 |
|---|---|
| F-04 revision | **Phase 1 미도입 (A).** 기준 계약은 참조 비교. 프론트는 revision을 요구·생성·저장하지 않음. 필요 확인 시 별도 승인 |
| F-05 LoadResult/SaveResult | **5종 `LoadResult`(`loaded`/`not_found`/`corrupt`/`unsupported_version`/`storage_unavailable`) + `SaveResult`(`saved`/`failed`) 채택.** 직렬화 가능, 예외 객체 비노출. 문구·복구 UI는 Frontend |
| F-06 공개 API | **`Command` 단일 명칭 (C), `SaveEnvelope` 비공개 (B).** 목록은 §4.1, 단일 기준은 Core §4.1 |
| F-07 저장 경계 | 계층 경계 채택, **IndexedDB adapter는 Frontend 담당 (D)**, 포트·형식·마이그레이션은 Core, 조립은 `app/runtime` |
| F-08 지도 | 책임 원칙만 승인 (E). **구현 보류**, 좌표계·생성·크기·시야·정적 저장 미확정 |

## 13. 미결정 사항

| ID | 내용 | 상태 | 결정 주체 |
|---|---|---|---|
| U1 | 하위 객체 참조 유지 **범위** (R-2, M-7, Core D16) | 원칙만 채택, 범위 ❓ | 지도 설계 |
| U2 | 공통 도메인 파생 값 query 소유 (Core D4) | ❓ | Claude 1 / 통합 |
| U3 | 이벤트 채널 | Phase 1 미도입으로 정리, 도입 사례 확인 시 재결정 | 총괄 |
| U4 | 틱 간격·일시정지·속도 조절 | ❓ | PM/Frontend |
| U5 | 자동 저장 시점 (Core D6), `migratedFrom` 안내 여부 | ❓ | Claude 1 / PM |
| U6 | 좌표계·맵 데이터 형태·시야·맵 크기·정적 지도 저장(D11) | ❓ → 지도 구현 보류 | 게임 설계 + Claude 1 |
| U7 | Context vs 전역 싱글턴 | 권장: Context | 최종 승인 |
| U8 | revision | **결정됨: 미도입 (A)**. 재도입은 별도 승인 | — |
| U9 | 경계 강제 도구, 프론트 테스트 도구 | 승인 스택 밖 | 총괄 |
| U10 | 반응형/모바일/터치/키보드 | ❓ | 총괄/PM |
| U11 | Pixi 메이저 버전 | ❓ | 총괄 |
| U12 | IndexedDB adapter 소유 | **결정됨: Frontend (D)**. 백업·내보내기 제공 여부는 ❓ | 총괄 |
| U13 | R-4/R-5 구체 실패 코드 목록 | Command 정의 시 확정 | Claude 1 |

**구현 전 유의:** Core 공개 API 타입 선언을 우선 구현하며, 지도 기능은 좌표계·맵 모델 합의 전까지 보류. 구조적 공유 상세 범위는 최적화 필요 시 결정.

## 14. 초기 HUD 범위 (최소)

- 상단 바(요약), 중앙 지도 영역, 우측 상세 패널. 표시 항목은 Core 스냅샷 정의 확정 후 결정. 지도 영역은 지도 계약 확정 전까지 자리표시 수준이며 지도 구현은 보류(§9).
- 하단 로그, 가문·유산 등 추가 패널은 후속 페이즈. 데스크톱 우선.
- 패널은 `useGameSnapshot`의 스냅샷에서 읽고, 쓰기는 §10 경로(Command 또는 `ui-state`)만 사용한다.

## 15. Phase 1에서 하지 않는 것

멀티플레이어, 서버 동기화, SSR, Web Worker 렌더링·코어 분리, 상태관리 라이브러리, 이벤트 버스, selector 기반 최적화, revision 필드, 지도 구현, 청크/가상화 렌더링, 낙관적 업데이트, PWA/오프라인, 사운드, i18n, UI 설정 영속화, 백업 내보내기, 다중 저장 슬롯, 워크스페이스 분리, 플러그인/모드. 필요성이 확인되면 별도 승인 작업으로 진행한다.

## 16. S2 검사 보고

```text
프로파일: S2
범위: T-011_INTEGRATION_DECISION.md (A~F approved) §3~§6 / CORE_ARCHITECTURE.md v0.3 (coordination baseline) §4.1, §5, §5.2, §8.2~§8.7, §9 / 본 문서 전체
실행: 수동 대조(승인 A~F ↔ 본 문서 반영 위치, Core §4.1 공개 API ↔ §4.1, 구독·알림 규칙, LoadResult/SaveResult kind 명칭, 저장 경계·소유, 지도 보류) + 문서 정적 점검(코드펜스 짝, 상호참조 ID, 폐기 항목 잔존 여부)
결과: PASS (문서 계약 교차검토)
발견: 중대 충돌 없음. 폐기·변경 반영: SaveEnvelope 공개 요구 제거, GameCommand 별칭 제거, revision 요구 제거, IndexedDB 소유 Frontend 확정, 지도 구현 보류 명시. 잔여: Core v0.3과 API·저장 경계·revision·Command 명칭·IndexedDB 담당·구조적 공유 원칙이 정합함. 지도 세부 모델과 실패 코드별 상세 목록은 구현 범위 확정 시 결정
미검사: Core 정리본과의 최종 정합성(미반영). import 방향 실검증·타입 검사·테스트·제한 빌드 — NOT RUN (코드 없음). S3 전체 검증 미수행(미요청)
영향받는 파일: docs/architecture/FRONTEND_ARCHITECTURE.md. 소비 측: CORE_ARCHITECTURE.md §4.1, §5.1, §8, §14
```

## 17. 변경 이력

| 날짜 | 변경 | 작성 |
|---|---|---|
| 2026-12-11 | Claude 2 원본 초안 (IC-1~11) | Claude 2 |
| 2026-12-11 | 프론트엔드 보완 초안 | ChatGPT PM |
| 2026-12-12 | T-010B: 원본·보완본 통합 정본 | Claude 2 |
| 2026-12-12 | T-011 A~F 승인 반영: Core 공개 API·구독 계약 통일, SaveEnvelope 요구 제거, IndexedDB adapter Frontend 담당 명시, 지도 구현 보류, revision 제거 | Claude 2 |
