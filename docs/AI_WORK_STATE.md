# AI_WORK_STATE.md — AI 공용 작업 기억 / 인수인계

> 이 문서는 ChatGPT 사용량 종료, Claude 사용량 종료, 세션 변경 시 다음 AI가 작업을 이어받기 위한 단일 요약이다. 매 작업 시작·종료 때 갱신한다.

- 갱신일: 2026-12-12
- 상태: **Phase 1 구현 작업 배정 완료**
- 기준 저장소: `Hongjinsu1128/first`
- 현재 통합 작업 브랜치: `ops/T-012-ai-work-coordination`
- main: `e5ae8cc849c5eb3f4579fd30316d75164f5dd59a` (사용자 설정집 v0.4 포함)
- main 직접 수정 금지.

## 1. 승인/기준
- 기술: Vite + TypeScript + React + PixiJS, React 구독은 useSyncExternalStore.
- T-011 A~F 전체 승인.
- Core pure TS, UI/Pixi → Core 단방향. 동일 Core Store 인스턴스를 React/Pixi가 소비.
- Claude 1: Core, 도메인 규칙, 저장 포트·마이그레이션.
- Claude 2: React/Pixi UI, Runtime, IndexedDB adapter.
- 게임 기준: `docs/eldoria_setting_v04.md`.
- 통합 아키텍처 기준:
  - `docs/architecture/CORE_ARCHITECTURE.md`
  - `docs/architecture/FRONTEND_ARCHITECTURE.md`
  - `docs/architecture/T-011_INTEGRATION_DECISION.md`

## 2. 설정집 v0.4에서 확정된 내용
- 싱글플레이 4X, 실시간/틱 기반 전략 게임.
- 멸망한 제국의 18개 가문 유산 + 황실 유산의 이중 계승.
- 대륙 기후대: 북부 설원, 남부 열대·해안, 서부 삼림·고원, 동부 사막·화산.
- 5대 자원: 목재, 석재, 철광, 식량, 금화.
- 기본 병종: 창병, 궁수, 중기병, 공성 병기.
- 중립 마을 점령으로 가문 유산/특수 병종 계승, 중복 유산은 정예화.
- 고대 유적은 고대 수호군 격파 후 황실 병종·유물 획득.
- 왕 즉위: 거점 12+, 가문 유산 3종+, 황실 유산 1종+, 국력 점수·의식 비용.
- 휘하 세력은 독립 AI 세력으로 유지, 조공·군사 공조·보급 경유 제공.

## 3. 미확정 — 임의 구현 금지
- 맵 크기·좌표계·타일/지역 구조·생성 알고리즘·시야 규칙.
- 틱의 실제 시간 간격·일시정지/속도 조절.
- 시작 자원·생산량·건물 비용·인구·유지비 숫자.
- 병종 공격/방어/속도/적재량, 상성 배율, 전투 계산식.
- AI 성향·행동 주기·난이도, 중립 마을/유적 배치 수.
- 18개 가문 이름·각 가문 특수 병종 상세, 유물 수치.
- 국력 점수 공식·조공 비율·봉신 편입 조건.
- MVP에서 제외할 후반 기능의 우선순위.

## 4. 구현 전략 — 수직 단면 우선
1. Core Store/API와 Frontend 앱 셸을 병렬 구현.
2. 초기 앱은 지도 placeholder + HUD로 실행 가능하게 만든다.
3. 첫 수직 단면: 새 게임 초기화 → 테스트 월드/거점 상태 표시 → Core 상태 변경 구독 확인 → 로컬 저장/로드.
4. 지도 좌표/생성 및 전투·AI 밸런스는 별도 규칙 계약 후 확장.
5. 설정집의 모든 후반 기능을 한 번에 구현하지 않는다.

## 5. 작업 현황
| ID | 담당 | 상태 | 브랜치 | 결과/다음 |
|---|---|---|---|---|
| T-006 | 총괄/PM | DONE | 기록 참조 | 기술 스택 승인 |
| T-011 | PM | DONE | docs/T-011-architecture-integration | A~F 전체 승인 |
| T-012 | Claude 1 | READY | feat/T-012-core-foundation-v2 | Core 기반 + GAMEPLAY_MVP.md |
| T-013 | Claude 2 | PARTIAL | feat/T-013-frontend-shell-v2 | 앱 셸+HUD 완료(코드 `9584eb6`). Core 연결·IndexedDB·Runtime 저장 조립은 T-012 대기 → §9 |
| T-014 | PM | BLOCKED | 미생성 | T-012/T-013 후 통합·S2 |

## 6. 최신 커밋 / 파일
- 운영 통합 브랜치: `ops/T-012-ai-work-coordination`
- 아키텍처 기준 문서 3종을 coordination branch에 집결했고, Core/Frontend 간 승인 계약을 갱신했다.
- 코드 소스는 아직 main에 없음. 구현 작업은 T-012/T-013 feature branches에서 시작.
- 최신 coordination commit: 아래 링크의 브랜치 HEAD 확인. 변경 파일: AI_START_HERE.md, docs/AI_WORK_STATE.md, docs/DECISIONS.md, docs/PROJECT_STATUS.md, docs/TASK_BOARD.md, docs/architecture/* 3종.

## 7. 다음 AI가 즉시 할 일
1. 이 문서와 `docs/TASK_BOARD.md`에서 본인 태스크 확인.
2. 해당 브랜치가 없으면 coordination branch를 기준으로 생성.
3. 본인 담당 파일만 수정·추가. 다른 담당 영역 침범 금지.
4. 완료/중단 전 이 문서의 작업 상태·commit SHA·검사 결과·다음 액션 갱신.
5. ChatGPT PM이 부재하면 승인된 아키텍처·설정집 범위 안에서 진행하고, 새 게임 규칙/의존성/스택 결정은 OPEN으로 남긴다.

## 8. 검사/정직성
- S1: 변경분 정적검사. S2: 타입/API/import/상태 연결. S3: 전체 빌드·테스트·통합.
- 실제 실행하지 않은 검사는 NOT RUN.
- 구현하지 않은 기능을 완료라고 쓰지 않는다.
- main은 변경하지 않는다.

## 9. T-013 진행 기록 (Claude 2)
- 브랜치: `feat/T-013-frontend-shell-v2` (기준 `d9903ed`). 코드 commit: `9584eb6`. 상태: **PARTIAL**.

### 완료 (범위 1~4)
- Vite 8 + TypeScript 7 + React 19 + PixiJS 8 앱 기초. 추가 의존성 없음(`@vitejs/plugin-react` 미사용, JSX는 Vite 내장 변환).
- 구조: `src/app/{App,runtime}`, `src/ui/{hud,hooks}`, `src/rendering/pixi`, `src/ui-state`, `src/dev-mocks`.
- HUD: 상단 바 / 중앙 Pixi 영역 / 우측 패널. 캔버스 위 겹침 없음.
- Pixi: 단색 배경 + 텍스트 placeholder만. 좌표계·격자·지도 데이터 가정 없음. 생성/정리·구독 해제 짝 보장(StrictMode 이중 마운트 확인).
- 상태 연결: `useSyncExternalStore` 전체 스냅샷 훅 1개(`useStoreSnapshot`)를 Core Store와 `ui-state`가 공용. Runtime이 Store를 React 밖에서 한 번 생성해 React(Context)와 Pixi(인자)에 같은 인스턴스 전달. Pixi는 ticker에서 스냅샷 참조 비교로 갱신.
- mock 격리: `src/dev-mocks/mockCore.ts`(Mock* 이름, Core 타입 복제 없음) + 단일 이음새 `src/app/runtime/coreSeam.ts`. 교체 지점은 coreSeam의 TODO(T-012) 3곳.

### 검사
- S1 tsc `--noEmit`: PASS. `vite build`: PASS(500kB 청크 경고만, pixi 포함 번들).
- 브라우저 실행 확인(Playwright, 프로덕션 preview + dev StrictMode): 캔버스 1개, 콘솔 오류 0, mock dispatch가 상단 바(React)와 Pixi 텍스트에 반영, 거점 선택(ui-state)이 패널과 Pixi에 반영.
- S2: NOT RUN (Core 실제 API 없음, mock만 연결됨). 단위 테스트: 없음(테스트 도구 미승인, U9).

### 미완 (T-012 Core 완료 후)
1. `coreSeam.ts`를 `src/core/index.ts`로 교체: `GameStore`/`GameState`/`Command`, `loadGame`/`createInitialState`/`createGameStore`. 이후 `src/dev-mocks/`와 `MOCK_PULSE`, HUD의 mock 문구 삭제.
2. `src/infrastructure/persistence/indexeddb/`: Core `SaveAdapter` 포트 구현(Core 타입이 없어 미작성. 타입 복제 금지 때문).
3. Runtime 부트 흐름: `loadGame` 5종 결과 화면, 자동 저장 게이트, `SaveResult` UI 전달.
4. S2 연결구조 검사.

### OPEN (임의 구현하지 않음)
- 진행 틱 스케줄러: 틱 간격·일시정지·배속 미확정이라 미구현. Pixi ticker는 렌더 전용 유지.
- 지도 좌표계·타일 구조·시야, 아트/타일 크기, 반응형·터치, 테스트 도구, 경계 강제 도구(U9).

### 다음 AI 즉시 할 일
1. `git fetch` 후 `feat/T-012-core-foundation-v2`에 `src/core`가 있는지 확인. 있으면 위 미완 1→2→3 순서로 진행(본 브랜치에 Core 병합/체리픽 방법은 PM 지시 확인, 없으면 Core 브랜치를 본 브랜치로 병합하지 말고 PM에 문의).
2. 없으면 T-013 추가 작업 없음. T-012 완료 대기.
