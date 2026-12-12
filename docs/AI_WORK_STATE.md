# AI_WORK_STATE.md — AI 공용 작업 기억 / 인수인계

> 세션 변경·사용량 종료 시 다음 AI가 이어받는 단일 요약. 주요 작업 후 갱신한다.

- 갱신일: 2026-12-12
- 상태: **T-012 완료 / T-013 Core·IndexedDB·Runtime 구현 완료, 실행 검사 대기**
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
- 설정 기준 `docs/eldoria_setting_v04.md`; 아키텍처는 `docs/architecture/` 3개 정본.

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
| T-013 | ChatGPT PM (Claude 2 기존 코드 인계) | IMPLEMENTED / VALIDATION PENDING | feat/T-013-frontend-shell-v2 | Core 연결·IndexedDB·Runtime 구현. 새 코드 S1/S2 실행검사 대기 |
| T-014 | ChatGPT PM | IN PROGRESS | 아직 미생성 | T-013 검증 후 통합 브랜치 및 수직 단면 확인 |

## 5. T-012 완료 기록
- 브랜치 `feat/T-012-core-foundation-v2`, 커밋 `a0ded572f92e2a44d457a3804f379d5419e571f3`.
- 파일: `src/core/types.ts`, `store.ts`, `persistence.ts`, `index.ts`, `docs/GAMEPLAY_MVP.md`.
- 최소 GameState(tick), createInitialState, createGameStore, AdvanceTick, immutable snapshot, 동기 구독, unsubscribe, 재진입 차단, SaveAdapter, LoadResult 5종, SaveResult, schema v1.
- strict TypeScript S1 및 Store/save-load 실행 검증 PASS. S2/S3 NOT RUN.
- GameState는 현재 tick만 포함. 실제 게임 규칙/엔티티/지도/경제/전투는 미구현.
- schema 하위 버전 migration 경로는 아직 없어 `corrupt/migrate`.

## 6. T-013 구현 기록
- 브랜치: `feat/T-013-frontend-shell-v2`
- 최신 코드 커밋: `f00d439526db52c5037e685f690cb153dd8f5f0b`
- 변경: Core 공개 API 파일 4개를 브랜치에 추가, 기존 mock seam/mock 삭제, IndexedDB SaveAdapter 구현, Runtime boot/new-game/save 흐름, LoadResult별 화면, HUD 저장 피드백, React/Pixi 동일 Core Store 구독.
- 주요 파일:
  - `src/core/{types,store,persistence,index}.ts`
  - `src/infrastructure/persistence/indexeddb/indexedDbSaveAdapter.ts`
  - `src/app/runtime/runtime.ts`, `RuntimeContext.tsx`
  - `src/app/App.tsx`, `src/main.tsx`
  - `src/ui/hooks/useGame.ts`, `src/ui/hud/{TopBar,SidePanel}.tsx`
  - `src/rendering/pixi/{GameCanvas,createPixiApp}.tsx`
- Boot: 로드된 데이터면 Store 생성 후 진입, 저장 데이터가 없으면 명시적 새 게임 선택, 손상/미지원/저장소 오류는 덮어쓰지 않고 오류 화면.
- 저장: 사용자가 명시적으로 새 게임을 시작했거나 기존 게임을 로드한 뒤 수동 저장 가능. 자동 저장은 미도입.
- 지도는 placeholder. 틱 스케줄러는 실제 간격·일시정지·배속 미결정으로 미구현.
- 이전 mock 기반 앱 셸 S1 결과는 Claude 기록으로 PASS였으나, 이번 Core 연결 변경분은 별도 실행 검사 전이다.
- **검사 정확성:** 이번 코드의 TypeScript/build/브라우저 실행은 이 세션에서 실행하지 못했으므로 S1/S2/S3 모두 NOT RUN. 코드/경계 수동 검토만 수행.
- T-013은 구현 완료 상태이나 검증 완료로 간주하지 않는다.

## 7. T-014 다음 액션
1. T-013 최신 커밋에서 `npm ci`, `npm run build` 실행해 S1 확인.
2. 실행 가능하면 브라우저에서 IndexedDB empty → 새 게임 → 저장 → reload → loaded 복구 흐름 확인.
3. corrupt/unsupported_version/storage_unavailable가 저장을 덮어쓰지 않는지 확인.
4. S2: Core import가 `src/core/index.ts`로만 향하는지, Core에 browser/React/Pixi import가 없는지, 동일 Store가 React/Pixi에 전달되는지 확인.
5. 이상 없으면 `integration/T-014-first-vertical-slice` 브랜치를 만들고 feature 변경을 통합. main은 건드리지 않는다.
6. 실제 실행하지 않은 검사는 NOT RUN으로 남긴다.

## 8. 공통 규칙
- main 직접 수정/커밋 금지. 지정 feature branch 또는 별도 integration branch 사용.
- 새 라이브러리·스택 변경은 사용자 승인 전 금지.
- 미확정 게임 규칙/수치는 임의 구현 금지.
- S1 변경분 정적검사 / S2 연결구조·인터페이스 / S3 전체 빌드·테스트.
- 작업 종료 전 본 문서와 TASK_BOARD에 상태·브랜치·SHA·검사·다음 액션 기록.
