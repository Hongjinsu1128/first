# PROJECT_STATUS.md — ELDORIA 개발 현황

- 갱신: 2026-12-12
- 단계: **Phase 1 — 첫 수직 단면 브라우저 검증**
- 저장소: `Hongjinsu1128/first`
- 운영 브랜치: `ops/T-012-ai-work-coordination`
- main 직접 수정 금지.
- 게임 설정 기준: `docs/eldoria_setting_v04.md`.

## 승인된 기술 / 구조
- Vite + TypeScript + React + PixiJS.
- React Core 구독: `useSyncExternalStore`.
- 순수 TypeScript Core, React/Pixi → Core 단방향 의존.
- React와 Pixi는 동일 Core Store 인스턴스 구독.
- IndexedDB adapter 및 Runtime 조립은 Frontend 담당.
- T-011 A~F 전체 승인 완료. 통합 기준은 `docs/architecture/` 아래 세 문서.

## 현재 상태
- [x] 웹 기술 스택 승인 (T-006)
- [x] T-011 아키텍처 A~F 승인
- [x] 설정집 v0.4 및 미결정 규칙 목록 반영
- [x] T-012 Core 최소 기반 구현 및 S1 실행 검증
- [x] T-013 앱 셸/HUD/Pixi placeholder
- [x] T-013 Core API 연결 및 mock 제거
- [x] T-013 IndexedDB adapter 및 Runtime load/new-game/manual-save 구현
- [x] T-014 통합 후보 브랜치 생성
- [x] S1: GitHub Actions `npm ci` + `npm run build` PASS
- [x] S2 수동: Core 공개 API/import 경계/동일 Store 연결 검토 PASS
- [ ] 브라우저 IndexedDB 새 게임→저장→새로고침→로드 검증
- [ ] 손상/미지원 저장 데이터 보호 검증
- [ ] 브라우저 검증 후 T-014 완료 판정

## 활성 브랜치
- Core: `feat/T-012-core-foundation-v2` — `a0ded572f92e2a44d457a3804f379d5419e571f3`.
- Frontend: `feat/T-013-frontend-shell-v2` — `f00d439526db52c5037e685f690cb153dd8f5f0b`.
- Integration: `integration/T-014-first-vertical-slice` — `c0455a3e8965c7fe1b8e707f52e349be28aea472`.

## 구현 범위 원칙
1. 설정집 v0.4에 명시된 사실만 확정 규칙으로 사용한다.
2. 지도 좌표계·크기·생성, 생산량, 틱 간격, 병종 능력치·전투식, AI 수치 등 미기재 값은 임의 확정하지 않는다.
3. 지도 세부 구현은 계약 확정 전까지 placeholder만 허용한다.
4. 자동 저장·틱 스케줄러는 정책 미결정으로 미도입. 수동 저장만 구현.
5. main 직접 수정·커밋 금지. 통합은 별도 integration branch.
6. 실제 실행한 검사만 PASS로 기록. S1/S2/S3을 구분하고 미실행은 NOT RUN.

## 작업 이어받기
최신 세부 상황은 `docs/AI_WORK_STATE.md`, 실행 순서는 `docs/TASK_BOARD.md`. 매 작업 후 문서를 함께 갱신한다.
