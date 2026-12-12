# AI_WORK_STATE.md — AI 공용 작업 기억 / 인수인계

> 세션 변경·사용량 종료 시 다음 AI가 이어받는 단일 요약. 주요 작업 후 갱신한다.

- 갱신일: 2026-12-12
- 상태: **T-012 DONE / T-013 IMPLEMENTED / T-014 통합 후보 S1 PASS·S2 수동 PASS, 브라우저 검증 대기**
- 저장소: `Hongjinsu1128/first`
- 운영 문서 브랜치: `ops/T-012-ai-work-coordination`
- main 기준: `e5ae8cc849c5eb3f4579fd30316d75164f5dd59a`
- main 직접 수정 금지.

## 1. 승인 기준
- Vite + TypeScript + React + PixiJS. React 구독은 `useSyncExternalStore`.
- T-011 A~F 전체 승인.
- Core pure TypeScript. UI/Pixi → Core 단방향. React/Pixi는 동일 Core Store 인스턴스 구독.
- Core는 벽시계를 직접 읽지 않고 `AdvanceTick` 명령만 처리.
- IndexedDB adapter 및 Runtime 조립은 Frontend 담당.
- 설정 기준 `docs/eldoria_setting_v04.md`; 아키텍처 정본은 `docs/architecture/` 3개 문서.

## 2. 설정집 확정 사실
- 싱글플레이 4X, 실시간/틱 기반 전략 게임.
- 멸망한 제국의 18개 가문 유산 + 황실 유산 이중 계승.
- 북부 설원, 남부 열대·해안, 서부 삼림·고원, 동부 사막·화산.
- 자원: 목재, 석재, 철광, 식량, 금화. 병종: 창병, 궁수, 중기병, 공성 병기.
- 중립 마을 점령으로 가문 유산/특수 병종 계승, 중복 유산은 정예화.
- 고대 유적 수호군 격파 후 황실 병종·유물 획득.
- 왕 즉위 조건: 거점 12+, 가문 유산 3종+, 황실 유산 1종+, 국력 점수·의식 비용.
- 휘하 세력은 독립 AI 세력으로 조공·군사 공조·보급 경유 제공.

## 3. 미결정 — 임의 구현 금지
맵 크기/좌표/생성/시야, 틱 간격/일시정지/배속/계절, 시작 자원·병력, 경제·건물·인구·유지비, 병종 능력치·전투 공식, AI, 가문별 유산/특수 병종, 유적·유물 수치, 국력 점수·조공·봉신 조건, MVP 실제 게임플레이 범위.

## 4. 작업 현황
| ID | 담당 | 상태 | 브랜치 | 결과 |
|---|---|---|---|---|
| T-006 | 사용자/PM | DONE | 기록 참조 | 스택 승인 |
| T-011 | PM | DONE | docs/T-011-architecture-integration | A~F 전체 승인 |
| T-012 | ChatGPT PM (Claude 1 인계) | DONE | feat/T-012-core-foundation-v2 | Core 최소 기반, S1 실행 검증 PASS |
| T-013 | ChatGPT PM (Claude 2 코드 인계) | DONE | feat/T-013-frontend-shell-v2 | Core 연결·IndexedDB·Runtime 구현, 통합 브랜치에서 S1 PASS |
| T-014 | ChatGPT PM | IN PROGRESS | integration/T-014-first-vertical-slice | S1 PASS, S2 수동 PASS, 브라우저 IndexedDB 검증 대기 |

## 5. T-012 완료 기록
- 브랜치 `feat/T-012-core-foundation-v2`, 커밋 `a0ded572f92e2a44d457a3804f379d5419e571f3`.
- Core 공개 타입·Store·AdvanceTick·SaveAdapter·LoadResult 5종·SaveResult·schema v1·`docs/GAMEPLAY_MVP.md`.
- strict TypeScript S1 및 Store/save-load 실행 검증 PASS. S2/S3 NOT RUN.
- GameState는 현재 tick만 포함. 실제 게임 규칙/엔티티/지도/경제/전투는 미구현.
- schema 하위 버전 migration 경로는 아직 없어 `corrupt/migrate`.

## 6. T-013 구현 기록
- 브랜치: `feat/T-013-frontend-shell-v2`
- 최신 커밋: `f00d439526db52c5037e685f690cb153dd8f5f0b`
- 구현: Core 공개 API 연결, mock seam/mock 제거, IndexedDB SaveAdapter, Runtime boot/new-game/manual-save, LoadResult별 화면, HUD 저장 피드백, React/Pixi 동일 Store 구독.
- 로드된 데이터면 Store 생성 후 진입, 저장 데이터가 없으면 명시적 새 게임 선택, 손상/미지원/저장소 오류는 덮어쓰지 않고 오류 화면.
- 사용자가 새 게임을 시작하거나 저장 데이터를 로드한 뒤 수동 저장 가능. 자동 저장 미도입.
- 지도는 placeholder. 틱 스케줄러는 실제 간격·일시정지·배속 미결정으로 미구현.

## 7. T-014 통합 후보 / 검사
- 브랜치: `integration/T-014-first-vertical-slice`
- 최신 커밋: `c0455a3e8965c7fe1b8e707f52e349be28aea472`
- 포함: T-013 최신 구현, Core API, `docs/GAMEPLAY_MVP.md`, `.github/workflows/phase1-validation.yml`.
- **S1 PASS:** GitHub Actions run `48940821004` 성공. `npm ci` 및 `npm run build` (tsc + Vite production build) 모두 성공.
- **S2 수동 검토 PASS:** Frontend는 Core 공개 진입점만 import, Core에는 React/DOM/Pixi 의존 없음, Runtime이 동일 Store를 React와 Pixi에 전달.
- **S2 자동 경계 검사 NOT RUN.** 별도 lint/architecture test 도구는 승인되지 않아 추가하지 않음.
- **브라우저 IndexedDB 시나리오 NOT RUN:** empty → new game → save → reload → loaded, corrupt/future-version 보호 확인 필요.
- **S3 NOT RUN:** 전체 플레이 가능한 게임 범위가 아니므로 build 외 전체 시스템 테스트 미실행.
- main에 병합하지 않았다.

## 8. 다음 액션
1. 브라우저에서 IndexedDB empty → 새 게임 → 수동 저장 → 새로고침 → loaded 복구 확인.
2. 저장 문자열을 손상시키거나 future schema로 넣은 경우 자동 덮어쓰기 없이 오류 화면을 보이는지 확인.
3. 발견된 문제를 integration branch에서 수정하고 CI 재실행.
4. 브라우저 시나리오 통과 후 T-014 첫 수직 단면 검증 완료로 기록. main은 계속 보호.

## 9. 공통 규칙
- main 직접 수정/커밋 금지. 지정 feature branch 또는 별도 integration branch 사용.
- 새 라이브러리·스택 변경은 사용자 승인 전 금지.
- 미확정 게임 규칙/수치는 임의 구현 금지.
- S1 변경분 정적검사 / S2 연결구조·인터페이스 / S3 전체 빌드·테스트.
- 실제 실행하지 않은 검사는 NOT RUN. 작업 종료 전 상태·브랜치·SHA·검사·다음 액션 기록.
