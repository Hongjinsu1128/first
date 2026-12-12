# TASK_BOARD.md — 실행 작업 보드

> 작업 상태와 다음 담당은 `docs/AI_WORK_STATE.md`에도 함께 기록한다. main이 아닌 작업 브랜치에서만 수정.

## 현재 활성 작업

### T-012 — Core 기반 구현
- 담당: ChatGPT PM (Claude 1 사용량 종료로 인계)
- 상태: **DONE — S1 PASS**
- 브랜치: `feat/T-012-core-foundation-v2`
- 커밋: `a0ded572f92e2a44d457a3804f379d5419e571f3`
- 결과: Core 공개 타입·Store·AdvanceTick·SaveAdapter·LoadResult/SaveResult·schema v1·`docs/GAMEPLAY_MVP.md` 구현.
- 검사: strict TypeScript S1 PASS, Store 및 저장/로드 실행 검증 PASS. S2/S3 NOT RUN.
- 주의: GameState는 현재 tick만 포함. 실제 게임 규칙·엔티티·지도·경제·전투는 OPEN.

### T-013 — Frontend 앱 셸 및 Core 연결
- 담당: Claude 2
- 상태: **PARTIAL — 앱 셸 완료, Core 연결/저장 구현 재개 가능**
- 브랜치: `feat/T-013-frontend-shell-v2`
- 최신 문서 커밋: `d8c2f8a53f1a92c1d2df335f224d1562f690b3ed`; 코드 커밋 `9584eb6`.
- 완료: Vite/TS/React/Pixi 셸, HUD, 지도 placeholder, useSyncExternalStore, 동일 Store 전달 구조, 격리된 mock.
- 미완:
  1. Core 준비됨. `src/core/index.ts` API로 coreSeam 교체하고 mock 및 mock 문구 제거.
  2. `src/infrastructure/persistence/indexeddb/`에 Core `SaveAdapter` 구현.
  3. Runtime에서 LoadResult 5종 부트 흐름, 저장 게이트, SaveResult UI 전달.
  4. S2 연결구조 검사.
- Core feature commit을 Frontend branch에 넣는 방식은 PM 지시를 따를 것. main 수정 금지.
- 틱 스케줄러는 실제 간격·일시정지·배속 미결정으로 보류. Pixi ticker는 렌더 전용.
- 기존 T-013 S1: TypeScript/Vite build/Playwright 확인 PASS(Claude 기록). Core 연결 후 S1/S2 재검사.

### T-014 — 첫 수직 통합
- 담당: ChatGPT PM
- 상태: BLOCKED (T-013 미완)
- 범위: Core/Frontend branch diff 검토, 통합 브랜치 생성, API/import 경계, 실제 빌드·테스트 확인.
- 검사: S2, 핵심 흐름이 갖춰지면 S3.

## 공통 규칙
- 시작 전 `AI_START_HERE.md`, `docs/PROJECT_STATUS.md`, `docs/AI_WORK_STATE.md`, 본인 작업 항목만 읽는다.
- 변경 파일과 직접 연결된 파일만 추가 열람한다.
- main 직접 수정 금지. 지정 브랜치에서만 작업.
- 승인 스택 외 의존성 추가 금지. 불확실한 게임 규칙은 `docs/GAMEPLAY_MVP.md`에 OPEN으로 남긴다.
- 실제 실행하지 않은 검사는 NOT RUN. 검사 프로파일 S1/S2/S3을 임의로 상향하지 않는다.
