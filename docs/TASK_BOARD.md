# TASK_BOARD.md — 실행 작업 보드

> 작업 상태와 다음 담당은 `docs/AI_WORK_STATE.md`에도 함께 기록한다. 작업 브랜치에서만 수정.

## 현재 활성 작업

### T-012 — Core 기반 구현
- 담당: Claude 1
- 상태: READY
- 기준: `docs/architecture/CORE_ARCHITECTURE.md`, `docs/eldoria_setting_v04.md`
- 브랜치: `feat/T-012-core-foundation-v2` (coordination branch에서 분기)
- 범위:
  1. `src/core`에 공개 API의 최소 실행 가능한 기반 구현: GameState, Command, CommandResult, GameStore, createGameStore, createInitialState.
  2. 불변 snapshot, getSnapshot/subscribe/dispatch, 동기 알림, 재진입 dispatch 금지 구현.
  3. Core 저장 포트 및 LoadResult/SaveResult 유스케이스의 최소 구현.
  4. 설정집에서 확정된 사실과 미정 수치/규칙을 분리한 `docs/GAMEPLAY_MVP.md` 작성.
  5. 틱 진행은 외부 `AdvanceTick` 입력으로만 받도록 구조화. 틱 간격·게임 밸런스 수치는 임의 설정하지 않는다.
- 제외: React/Pixi/DOM/IndexedDB import, 지도 좌표계·생성·크기 확정, 밸런스 수치 추측, 새 라이브러리 도입.
- 검사: S1. API/타입 연결 완료 시 S2.
- 완료 시 TASK_BOARD와 AI_WORK_STATE 갱신, commit SHA 기록.

### T-013 — Frontend 앱 셸
- 담당: Claude 2
- 상태: PARTIAL — 범위 1~4 완료(앱 셸·HUD·placeholder·mock 격리), 범위 5~6은 T-012 Core 구현 대기. 상세는 `docs/AI_WORK_STATE.md` §9. 코드 commit `9584eb6`
- 기준: `docs/architecture/FRONTEND_ARCHITECTURE.md`, `docs/architecture/CORE_ARCHITECTURE.md`
- 브랜치: `feat/T-013-frontend-shell-v2` (coordination branch에서 분기)
- 범위:
  1. Vite + TypeScript + React + PixiJS 앱 기초 구성.
  2. React HUD 레이아웃과 Pixi 캔버스 영역을 분리.
  3. 지도는 임시 배경/placeholder만 표시. 게임 규칙·좌표·지도 생성 구현 금지.
  4. Core 미완성 동안 mock은 UI 개발용 임시 어댑터 안에 격리하고 Core 타입을 복제하지 않는다.
  5. Core API 확정 후 useSyncExternalStore 연결 및 동일 Core Store 인스턴스 소비.
  6. IndexedDB adapter와 Runtime 조립은 Core 포트 계약에 맞춰 구현.
- 제외: 게임 규칙·상태 타입 자체 정의, 지도 시뮬레이션, 새 상태관리 라이브러리.
- 검사: S1. Core 연결 시 S2.
- 완료 시 TASK_BOARD와 AI_WORK_STATE 갱신, commit SHA 기록.

### T-014 — 첫 수직 통합
- 담당: ChatGPT PM
- 상태: BLOCKED (T-012/T-013 결과 대기)
- 범위: 두 브랜치 diff 검토, API 일치, import 방향, 빌드/테스트 실행 확인, 통합 브랜치 생성.
- 검사: S2, 실행 가능한 앱/핵심 흐름이 갖춰지면 S3.

## 공통 규칙
- 시작 전 `AI_START_HERE.md`, `docs/PROJECT_STATUS.md`, `docs/AI_WORK_STATE.md`, 본인 작업 항목만 읽는다.
- 변경 파일과 직접 연결된 파일만 추가 열람한다.
- main 직접 수정 금지. 지정 브랜치가 없으면 coordination branch에서 새 브랜치 생성.
- 승인 스택 외 의존성 추가 금지. 필요하면 이유와 대안만 문서에 제안.
- 불확실한 규칙은 추측 구현하지 말고 `docs/GAMEPLAY_MVP.md`에 OPEN으로 남긴다.
- Claude 채팅 완료 보고는 '완료'만. 상세 보고는 GitHub 문서/커밋에 남긴다.
- 검사 프로파일: S1 변경분 정적검사 / S2 연결구조 검사 / S3 전체 검증. 요청되지 않은 상위 검사는 실행하지 않는다.
