# AI_WORK_STATE.md — AI 공용 작업 기억 / 인수인계

> 세션 변경·사용량 종료 시 다음 AI가 이어받는 단일 요약. 주요 작업 후 갱신한다.

- 갱신일: 2026-12-12
- 상태: **T-012 Core 기반 구현 완료 / T-013 Frontend 작업 대기**
- 기준 저장소: `Hongjinsu1128/first`
- 운영 문서 브랜치: `ops/T-012-ai-work-coordination`
- main 기준: `e5ae8cc849c5eb3f4579fd30316d75164f5dd59a`
- main 직접 수정 금지.

## 1. 승인 기준
- 기술: Vite + TypeScript + React + PixiJS, React 상태 연결은 `useSyncExternalStore`.
- T-011 A~F 전체 승인.
- Core pure TypeScript, UI/Pixi → Core 단방향. React/Pixi는 동일 Core Store 인스턴스를 소비.
- Core는 벽시계를 직접 읽지 않으며 `AdvanceTick` 명령으로만 진행.
- IndexedDB adapter 및 Runtime 조립은 Claude 2 담당.
- 설정 기준: `docs/eldoria_setting_v04.md`.
- 아키텍처 기준: `docs/architecture/CORE_ARCHITECTURE.md`, `FRONTEND_ARCHITECTURE.md`, `T-011_INTEGRATION_DECISION.md`.

## 2. 설정집 확정 사실
- 싱글플레이 4X, 실시간/틱 기반 전략 게임.
- 멸망한 제국의 18개 가문 유산 + 황실 유산의 이중 계승.
- 북부 설원, 남부 열대·해안, 서부 삼림·고원, 동부 사막·화산.
- 자원 5종: 목재, 석재, 철광, 식량, 금화.
- 기본 병종: 창병, 궁수, 중기병, 공성 병기.
- 중립 마을 점령으로 가문 유산/특수 병종 계승, 중복 유산은 정예화.
- 고대 유적의 수호군 격파 후 황실 병종·유물 획득.
- 왕 즉위 조건: 거점 12+, 가문 유산 3종+, 황실 유산 1종+, 국력 점수·의식 비용.
- 휘하 세력은 독립 AI 세력으로 유지하며 조공·군사 공조·보급 경유 제공.

## 3. 미결정 — 임의 구현 금지
- 맵 크기·좌표계·타일/지역 구조·생성·시야.
- 틱 실제 간격·일시정지·속도·날짜/계절.
- 시작 위치/거점/자원/병력, 생산량·비용·인구·유지비.
- 병종 능력치·상성·전투 공식.
- AI 행동·난이도, 중립 마을/유적 배치.
- 가문 이름·특수 병종·유산 효과·유물 수치.
- 국력 점수·조공 비율·봉신 조건.
- MVP 실제 게임플레이 범위.

## 4. 구현 전략
1. Core Store/API와 Frontend 앱 셸을 병렬 구현.
2. 첫 수직 단면: 새 게임 초기화 → 임시 화면 표시 → Core 구독 → 로컬 저장/로드.
3. 지도/전투/AI/경제 규칙은 별도 계약과 승인 후 확장.
4. 확정되지 않은 숫자·게임 규칙을 임의로 넣지 않는다.

## 5. 작업 현황
| ID | 담당 | 상태 | 브랜치 | 결과/다음 |
|---|---|---|---|---|
| T-006 | PM/사용자 승인 | DONE | 기록 참조 | 기술 스택 승인 |
| T-011 | PM | DONE | docs/T-011-architecture-integration | A~F 전체 승인 |
| T-012 | ChatGPT PM (Claude 1 사용량 종료로 인계) | DONE | feat/T-012-core-foundation-v2 | Core 최소 기반 구현 및 S1 통과 |
| T-013 | Claude 2 | READY | feat/T-013-frontend-shell-v2 | 앱 셸·HUD·Pixi·Runtime·IndexedDB |
| T-014 | ChatGPT PM | BLOCKED | 미생성 | T-013 완료 후 통합·S2 |

## 6. T-012 완료 기록
- 구현 브랜치: `feat/T-012-core-foundation-v2`
- 구현 커밋: `a0ded572f92e2a44d457a3804f379d5419e571f3`
- 변경 파일:
  - `src/core/types.ts`
  - `src/core/store.ts`
  - `src/core/persistence.ts`
  - `src/core/index.ts`
  - `docs/GAMEPLAY_MVP.md`
- 구현:
  - 최소 `GameState`는 `tick`만 포함. 초기값 0.
  - `AdvanceTick` dispatch, immutable snapshot, 동기 구독 알림, idempotent unsubscribe.
  - listener 내부 재진입 dispatch는 예외로 차단.
  - Core 소유 SaveAdapter 포트, LoadResult 5종, SaveResult, schema v1 직렬화·검증·로드.
  - 이전 schema migration 경로는 아직 없으므로 낮은 버전은 `corrupt/migrate`.
  - 게임 규칙·미확정 값은 `docs/GAMEPLAY_MVP.md`에서 OPEN으로 분리.
- 검사:
  - S1 TypeScript strict 정적 검사: PASS (`tsc --noEmit --strict --target ES2020 --moduleResolution bundler --module ESNext`).
  - 실행 검증: Store 초기값/스냅샷 참조 안정성/동기 알림/unsubscribe 중복 호출/reentrant dispatch/save-load 왕복/corrupt/future schema 케이스 PASS.
  - S2 통합 검사: NOT RUN (T-013 연결 전).
  - S3 전체 빌드: NOT RUN (프로젝트 앱 셸 미완성).
- 주의:
  - 실제 게임 엔티티·경제·지도·전투는 의도적으로 미구현.
  - `createInitialState()`는 옵션 없이 최소 상태를 만든다. 옵션 내용은 도메인 계약 승인 전 OPEN.
  - Runtime은 `AdvanceTick`을 dispatch해야 하며 Core에 타이머/벽시계 기능을 추가하지 않는다.

## 7. 활성 브랜치 / 다음 액션
- Core 구현 브랜치: `feat/T-012-core-foundation-v2` — 위 커밋까지 반영.
- Frontend 구현 브랜치: `feat/T-013-frontend-shell-v2` — Claude 2 작업 이어서 진행.
- 운영 문서 브랜치: `ops/T-012-ai-work-coordination`.
- 다음 AI/PM:
  1. `AI_START_HERE.md`, 본 문서, `TASK_BOARD.md`를 읽는다.
  2. T-013 브랜치의 실제 파일·커밋을 확인한다.
  3. Core API 사용 시 `src/core/index.ts`만 import하도록 확인한다.
  4. T-013 완료 후 T-014에서 두 브랜치 diff/API/import 방향/빌드·테스트를 검증한다.
  5. Core 타입 변경이 필요하면 Frontend와 계약을 먼저 맞춘다.
- 이전 브랜치 `feat/T-012-core-foundation`, `feat/T-013-frontend-shell`은 사용하지 않는다.

## 8. 공통 운영·검사 규칙
- main 직접 수정 금지. 작업은 지정 feature branch에서만 수행.
- 새 라이브러리·스택 변경은 사용자 승인 전 금지.
- 작업 범위와 직접 연결된 파일만 읽고 수정.
- S1 변경분 정적검사 / S2 연결구조·API·import 검사 / S3 전체 빌드·테스트.
- 실제 실행하지 않은 검사는 NOT RUN. 결과를 추정해 PASS로 기록하지 않는다.
- 각 작업 종료 전 본 문서와 TASK_BOARD에 상태, 브랜치, commit SHA, 검사 결과, 다음 액션 기록.
