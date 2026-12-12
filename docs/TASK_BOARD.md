# TASK_BOARD.md — 실행 작업 보드

> 진행상황의 단일 인수인계 원천은 `docs/AI_WORK_STATE.md`. main이 아닌 작업 브랜치에서만 수정.

## 완료

### T-012 — Core 기반 구현
- 담당: ChatGPT PM (Claude 1 인계)
- 상태: **DONE — S1 PASS**
- 브랜치/커밋: `feat/T-012-core-foundation-v2` / `a0ded572f92e2a44d457a3804f379d5419e571f3`
- Core 공개 타입·Store·AdvanceTick·SaveAdapter·LoadResult/SaveResult·schema v1·`docs/GAMEPLAY_MVP.md`.
- strict TypeScript 및 Store/save-load 실행 검증 PASS. S2/S3 NOT RUN.

## 현재 작업

### T-013 — Frontend 앱 셸 + Core 연결 + IndexedDB
- 담당: ChatGPT PM (Claude 2 기존 코드 인계)
- 상태: **IMPLEMENTED / VALIDATION PENDING**
- 브랜치: `feat/T-013-frontend-shell-v2`
- 최신 커밋: `f00d439526db52c5037e685f690cb153dd8f5f0b`
- 구현: Core API 연결, mock 제거, IndexedDB SaveAdapter, Runtime boot/new-game/manual-save, LoadResult 화면 분기, HUD 저장 피드백, React/Pixi 동일 Store 구독.
- 지도 placeholder 유지. 틱 스케줄러·자동 저장은 미결정으로 미도입.
- 이번 변경분 TypeScript/build/브라우저 실행은 아직 수행하지 않음. S1/S2/S3 NOT RUN.
- 다음: T-014 검증 체크리스트 수행.

### T-014 — 첫 수직 통합 / 검증
- 담당: ChatGPT PM
- 상태: **IN PROGRESS**
- 현재: 코드 diff 및 API/구조 수동 검토. 실행 검증은 대기.
- 순서:
  1. 최신 T-013에서 `npm ci`, `npm run build` → S1.
  2. 새 게임→저장→새로고침→로드, 오류 데이터 보호 확인.
  3. Core import 방향, Core browser/framework 비의존, 동일 Store 전달 → S2.
  4. 통과 후 `integration/T-014-first-vertical-slice` 생성 및 통합.
- main 직접 수정 금지.

## 공통 규칙
- 시작 전 `AI_START_HERE.md`, `docs/AI_WORK_STATE.md`, 본인 작업 항목만 읽는다.
- 변경 파일과 직접 연결된 파일만 추가 열람한다.
- 승인 스택 외 의존성 추가 금지. 불확실한 게임 규칙은 `docs/GAMEPLAY_MVP.md`에 OPEN으로 기록.
- 실제 실행하지 않은 검사는 NOT RUN. PASS를 추정하지 않는다.
