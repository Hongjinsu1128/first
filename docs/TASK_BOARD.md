# TASK_BOARD.md — 실행 작업 보드

> 상세 인수인계는 `docs/AI_WORK_STATE.md`. main이 아닌 작업 브랜치에서만 수정.

## 완료

### T-012 — Core 기반 구현
- 상태: **DONE — S1 PASS**
- 브랜치/커밋: `feat/T-012-core-foundation-v2` / `a0ded572f92e2a44d457a3804f379d5419e571f3`
- Core 공개 API·Store·AdvanceTick·SaveAdapter·LoadResult/SaveResult·schema v1·`docs/GAMEPLAY_MVP.md`.
- strict TypeScript 및 Store/save-load 실행 검증 PASS. S2/S3 NOT RUN.

### T-013 — Frontend 앱 셸 + Core 연결
- 상태: **IMPLEMENTED**
- 브랜치/커밋: `feat/T-013-frontend-shell-v2` / `f00d439526db52c5037e685f690cb153dd8f5f0b`
- Core 연결, mock 제거, IndexedDB adapter, Runtime boot/new-game/manual-save, 오류 화면, HUD 저장 피드백, React/Pixi 동일 Store 구독 구현.
- 지도 placeholder, 자동 저장 및 틱 스케줄러는 정책 미결정으로 미도입.
- 이번 변경분 S1 실행검사 NOT RUN.

## 현재 작업

### T-014 — 첫 수직 통합 / 검증
- 담당: ChatGPT PM
- 상태: **IN PROGRESS — 통합 후보 생성, 검증 대기**
- 브랜치: `integration/T-014-first-vertical-slice`
- 최신 커밋: `c0455a3e8965c7fe1b8e707f52e349be28aea472`
- T-013 코드 + Core + `docs/GAMEPLAY_MVP.md` + 빌드 CI workflow 포함.
- 수동 S2 검토: public Core import, Core purity, 동일 Store 전달 확인 PASS.
- S1 TypeScript/build, 브라우저 저장/로드, S3 NOT RUN.
- 다음:
  1. GitHub Actions workflow 실제 실행 여부 확인 또는 로컬 `npm ci && npm run build`.
  2. IndexedDB 새 게임→저장→새로고침→로드 시나리오.
  3. 손상/미지원 데이터 보호 확인.
  4. 실행 결과에 따라 수정 및 최종 검증.
- main 병합 금지.

## 공통 규칙
- 시작 전 `AI_START_HERE.md`, `docs/AI_WORK_STATE.md`, 본인 작업 항목만 읽는다.
- 승인 스택 외 의존성 추가 금지. 미확정 게임 규칙은 구현하지 않는다.
- 실제 실행하지 않은 검사는 NOT RUN. PASS를 추정하지 않는다.
