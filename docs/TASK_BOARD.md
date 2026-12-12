# TASK_BOARD.md — 실행 작업 보드

> 작업 상태와 다음 담당은 `docs/AI_WORK_STATE.md`에도 함께 기록한다. main이 아닌 작업 브랜치에서만 수정.

## 현재 활성 작업

### T-012 — Core 기반 구현
- 담당: ChatGPT PM (Claude 1 사용량 종료로 인계)
- 상태: **DONE — S1 PASS**
- 브랜치: `feat/T-012-core-foundation-v2`
- 커밋: `a0ded572f92e2a44d457a3804f379d5419e571f3`
- 결과:
  - `src/core/types.ts`: 공개 계약 타입
  - `src/core/store.ts`: 초기 상태, Store, AdvanceTick, immutable snapshot, 동기 구독
  - `src/core/persistence.ts`: SaveAdapter 사용 유스케이스, schema v1, LoadResult/SaveResult
  - `src/core/index.ts`: 공개 진입점
  - `docs/GAMEPLAY_MVP.md`: 확정 설정/미결정 규칙 분리
- 검사:
  - S1 strict TypeScript 검사 PASS.
  - Store 구독·재진입·저장/로드·오류 케이스 실행 검증 PASS.
  - S2 NOT RUN (Frontend 연결 전), S3 NOT RUN (앱 셸 통합 전).
- 주의: Core GameState는 현재 tick만 포함한다. 실제 게임 엔티티·지도·경제·전투·밸런스는 계약 미승인으로 미구현.

### T-013 — Frontend 앱 셸
- 담당: Claude 2
- 상태: READY / 진행 이어서 수행
- 기준: `docs/architecture/FRONTEND_ARCHITECTURE.md`, `docs/architecture/CORE_ARCHITECTURE.md`
- 브랜치: `feat/T-013-frontend-shell-v2`
- 범위:
  1. Vite + TypeScript + React + PixiJS 앱 기초 구성.
  2. React HUD와 Pixi 캔버스 영역 분리.
  3. 지도는 placeholder만 표시. 게임 규칙·좌표·지도 생성 구현 금지.
  4. Core 미완성 mock은 임시 adapter 안에 격리. Core 타입 복제 금지.
  5. Core API 확정본을 `src/core/index.ts`에서 import하고 `useSyncExternalStore` 연결.
  6. IndexedDB adapter와 Runtime 조립. Runtime은 동일 Core Store 인스턴스를 React/Pixi에 전달하고 `AdvanceTick`을 dispatch.
- 제외: 게임 규칙·상태 타입 재정의, 지도 시뮬레이션, 새 상태관리 라이브러리.
- 검사: S1, Core 연결 후 S2.
- 완료 시 TASK_BOARD와 AI_WORK_STATE 갱신, commit SHA 기록.

### T-014 — 첫 수직 통합
- 담당: ChatGPT PM
- 상태: BLOCKED (T-013 결과 대기)
- 범위: T-012/T-013 diff 검토, API 일치, import 방향, 실제 빌드/테스트, 통합 브랜치 구성.
- 검사: S2, 실행 가능한 앱/핵심 흐름이 갖춰지면 S3.

## 공통 규칙
- 시작 전 `AI_START_HERE.md`, `docs/PROJECT_STATUS.md`, `docs/AI_WORK_STATE.md`, 본인 작업 항목만 읽는다.
- 변경 파일과 직접 연결된 파일만 추가 열람한다.
- main 직접 수정 금지. 지정 브랜치가 없으면 coordination branch에서 새 브랜치 생성.
- 승인 스택 외 의존성 추가 금지. 필요하면 근거와 대안만 제안.
- 불확실한 게임 규칙은 `docs/GAMEPLAY_MVP.md`에 OPEN으로 남기고 구현하지 않는다.
- 실제 실행하지 않은 검사는 NOT RUN. 검사 프로파일 S1/S2/S3을 임의로 상향하지 않는다.
