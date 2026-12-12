# TASK_BOARD.md — 실행 작업 보드

> 상세 인수인계는 `docs/AI_WORK_STATE.md`. main이 아닌 작업 브랜치에서만 수정.

## 완료

### T-012 — Core 기반 구현
- 상태: **DONE — S1 PASS**
- 브랜치/커밋: `feat/T-012-core-foundation-v2` / `a0ded572f92e2a44d457a3804f379d5419e571f3`
- Core 공개 타입·Store·AdvanceTick·SaveAdapter·LoadResult/SaveResult·schema v1·`docs/GAMEPLAY_MVP.md`.
- strict TypeScript 및 Store/save-load 실행 검증 PASS. S2/S3 NOT RUN.

### T-013 — Frontend 앱 셸 + Core 연결
- 상태: **DONE**
- 브랜치/커밋: `feat/T-013-frontend-shell-v2` / `f00d439526db52c5037e685f690cb153dd8f5f0b`
- Core 연결, mock 제거, IndexedDB adapter, Runtime boot/new-game/manual-save, 오류 화면, HUD 저장 피드백, React/Pixi 동일 Store 구독 구현.
- 지도 placeholder, 자동 저장 및 틱 스케줄러는 정책 미결정으로 미도입.

## 현재 작업

### T-014 — 첫 수직 통합 / 검증
- 담당: ChatGPT PM
- 상태: **IN PROGRESS — S1 PASS / S2 수동 PASS**
- 브랜치: `integration/T-014-first-vertical-slice`
- 커밋: `c0455a3e8965c7fe1b8e707f52e349be28aea472`
- S1: GitHub Actions run `48940821004` 성공. `npm ci`, `npm run build` 통과.
- S2 수동 검토: Core public API import, Core 순수성, 동일 Store 연결 확인 PASS. 자동 경계 검사는 NOT RUN.
- 남은 검증:
  1. 브라우저 IndexedDB empty → 새 게임 → 수동 저장 → reload → loaded 복구.
  2. corrupt/future schema 데이터 자동 덮어쓰기 방지.
  3. 문제 발견 시 수정 및 CI 재실행.
- S3 전체 시스템 검증은 아직 NOT RUN. main 병합 금지.

## 공통 규칙
- 시작 전 `AI_START_HERE.md`, `docs/AI_WORK_STATE.md`, 본인 작업 항목만 읽는다.
- 승인 스택 외 의존성 추가 금지. 불확실한 게임 규칙은 구현하지 않는다.
- 실제 실행하지 않은 검사는 NOT RUN. PASS를 추정하지 않는다.
