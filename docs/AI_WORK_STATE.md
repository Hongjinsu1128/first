# AI_WORK_STATE.md — AI 공용 작업 기억 / 인수인계

> 세션 변경·사용량 종료 시 다음 AI가 이어받는 단일 요약. 주요 작업 후 갱신한다.

- 갱신일: 2026-12-12
- 상태: **T-012 완료 / T-013 구현 완료 / T-014 통합 후보 브랜치 생성, 실행 검증 대기**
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
| T-013 | ChatGPT PM (Claude 2 코드 인계) | IMPLEMENTED | feat/T-013-frontend-shell-v2 | Core 연결·IndexedDB·Runtime 구현 완료 |
| T-014 | ChatGPT PM | IN PROGRESS | integration/T-014-first-vertical-slice | 통합 후보 생성, 실행 검증 대기 |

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
- 주요 파일:
  - `src/core/{types,store,persistence,index}.ts`
  - `src/infrastructure/persistence/indexeddb/indexedDbSaveAdapter.ts`
  - `src/app/runtime/runtime.ts`, `RuntimeContext.tsx`
  - `src/app/App.tsx`, `src/main.tsx`
  - `src/ui/hooks/useGame.ts`, `src/ui/hud/{TopBar,SidePanel}.tsx`
  - `src/rendering/pixi/{GameCanvas,createPixiApp}.tsx`
- 로드된 데이터면 Store 생성 후 진입, 저장 데이터가 없으면 명시적 새 게임 선택, 손상/미지원/저장소 오류는 덮어쓰지 않고 오류 화면.
- 사용자가 새 게임을 시작하거나 저장 데이터를 로드한 뒤 수동 저장 가능. 자동 저장 미도입.
- 지도는 placeholder. 틱 스케줄러는 실제 간격·일시정지·배속 미결정으로 미구현.
- 기존 mock 기반 앱 셸 S1 결과는 Claude 기록으로 PASS였으나 이번 Core 연결 변경분은 별도 실행 검사 전.

## 7. T-014 통합 후보
- 브랜치: `integration/T-014-first-vertical-slice`
- 최신 커밋: `c0455a3e8965c7fe1b8e707f52e349be28aea472`
- 기반: T-013 최신 구현 commit. Core 코드 및 `docs/GAMEPLAY_MVP.md` 포함.
- `.github/workflows/phase1-validation.yml` 추가: `npm ci` + `npm run build` 자동검사 의도.
- GitHub workflow run 조회 결과 현재 실행 건 없음. 따라서 빌드 PASS로 간주하지 않는다.
- 수동 S2 검토: Core import는 공개 진입점 사용, Core에 React/DOM/Pixi 의존 없음, Runtime이 동일 Store를 React/Pixi에 전달 — **수동 검토 PASS**.
- S1 TypeScript/build 실행, IndexedDB 브라우저 동작, S3는 **NOT RUN**.
- 통합 후보는 main에 병합하지 않았다.

## 8. 다음 액션
1. 통합 브랜치의 workflow가 실제 실행되도록 GitHub Actions 상태/권한 확인 또는 로컬 `npm ci && npm run build` 실행.
2. S1 통과 후 브라우저에서 IndexedDB empty → 새 게임 → 저장 → reload → loaded 복구 확인.
3. corrupt/unsupported_version/storage_unavailable가 저장을 덮어쓰지 않는지 확인.
4. 오류 수정 시 integration branch에서 수정하고 검사 결과 갱신.
5. 검증 통과 후에만 사용자에게 통합 후보 완료 보고. main은 계속 보호.

## 9. 공통 규칙
- main 직접 수정/커밋 금지. 지정 feature branch 또는 별도 integration branch 사용.
- 새 라이브러리·스택 변경은 사용자 승인 전 금지.
- 미확정 게임 규칙/수치는 임의 구현 금지.
- S1 변경분 정적검사 / S2 연결구조·인터페이스 / S3 전체 빌드·테스트.
- 실제 실행하지 않은 검사는 NOT RUN. 작업 종료 전 상태·브랜치·SHA·검사·다음 액션 기록.
