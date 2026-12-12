# PROJECT_STATUS.md — ELDORIA 개발 현황

- 갱신: 2026-12-12
- 단계: **Phase 1 — 웹 게임 기반 구현**
- 저장소: `Hongjinsu1128/first`
- 기준 브랜치: `main` (직접 수정 금지)
- 현재 작업 브랜치: `ops/T-012-ai-work-coordination`
- 게임 설정 기준: `docs/eldoria_setting_v04.md` (세계관·기능 기준, 수치 미정은 확정 금지)

## 승인된 기술 / 구조
- Vite + TypeScript + React + PixiJS
- React Core 구독: `useSyncExternalStore`
- 순수 TypeScript Core, React/Pixi → Core 단방향 의존
- React와 Pixi는 같은 Core Store 인스턴스 소비
- IndexedDB adapter 및 Runtime 조립: Claude 2
- Core 규칙·상태·저장 포트: Claude 1
- T-011 A~F 전체 승인 완료. 통합 기준 문서는 `docs/architecture/` 아래 세 문서.

## 현재 상태
- [x] 웹 기술 스택 승인 (T-006)
- [x] T-011 아키텍처 A~F 승인
- [x] 설정집 v0.4 저장소 반영
- [x] Core/Frontend/T-011 통합 기준을 작업 브랜치에 집결
- [x] AI 작업상황·인수인계 문서 생성
- [ ] Claude 1: Core 기반 구현 및 게임 규칙 미결정 목록 작성
- [ ] Claude 2: Vite/React/Pixi 앱 셸 및 기본 HUD 구현
- [ ] PM: 두 구현 브랜치 통합, S2 연결검사
- [ ] 첫 플레이 가능 세로 단면(새 게임 → 월드 표시 → 기본 상태 확인) 완성

## 구현 범위 원칙
1. 설정집 v0.4에 명시된 사실만 확정 규칙으로 사용한다.
2. 지도 좌표계·크기·생성 알고리즘, 자원 생산량, 틱 간격, 병종 능력치·전투식, AI 행동 수치 등 미기재 값은 임의 확정하지 않는다. 제안은 `docs/GAMEPLAY_MVP.md`에 별도 표기한다.
3. 먼저 Core Store/API와 프론트 앱 셸을 병렬 구현하고, 이후 연결한다.
4. 지도 세부 구현은 지도 계약이 정해지기 전까지 플레이스홀더만 허용한다.
5. 구현은 작업 브랜치에서만 한다. `main` 직접 수정·커밋 금지.
6. 실제 실행한 검사만 통과로 기록한다. 검사 프로파일은 S1/S2/S3.

## 작업 이어받기
가장 최신 상태는 `docs/AI_WORK_STATE.md`, 담당별 지시는 `docs/TASK_BOARD.md`를 확인한다. 이 두 문서만으로 이어받을 수 있게 매 작업 후 갱신한다.
