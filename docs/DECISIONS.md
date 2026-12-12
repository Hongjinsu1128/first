# DECISIONS.md — 승인 결정 기록

## ADR-001 — 웹 버전 전환 및 Godot 프로젝트 보존
- 상태: 승인
- Godot 4 프로젝트는 중단·보존한다. 웹 버전은 `Hongjinsu1128/first`에서 독립 개발한다.

## ADR-002 — AI 협업 체계
- 상태: 승인
- 총괄 매니저: 사용자 / 총괄 PM: ChatGPT / Core: Claude 1 / Frontend: Claude 2.
- Gemini는 현 팀 구성에서 제외.
- GitHub가 공용 기준점이다. 작업은 브랜치에서 진행하고 main 직접 수정은 금지.
- 채팅 보고보다 GitHub 작업 문서·커밋을 우선한다. 작업 중단 시 `docs/AI_WORK_STATE.md`를 갱신해 임시 AI가 즉시 이어받을 수 있게 한다.

## ADR-003 — 웹 기술 스택
- 상태: 승인 (T-006)
- Vite + TypeScript + React + PixiJS.
- React 상태 연결은 `useSyncExternalStore`.
- Zustand 등 별도 상태관리 라이브러리는 Phase 1 도입하지 않는다.

## ADR-004 — Phase 1 아키텍처 통합
- 상태: 승인 (T-011 A~F 전체 승인, 2026-12-12)
- revision 미도입, `Command` 단일 명칭, SaveEnvelope 비공개.
- Core는 저장 포트·형식·마이그레이션 소유, Claude 2는 IndexedDB adapter 및 Runtime 조립.
- Phase 1 이벤트 채널 미도입.
- immutable snapshot + 참조 동일성, listener 동기 알림, 재진입 dispatch 금지.
- Core는 게임 규칙·지도 도메인 소유, Frontend는 화면 좌표·카메라·렌더링 소유.
- 지도 구체 모델·좌표계·생성·크기·시야는 게임 규칙 문서에서 확정 전까지 구현 보류.

## ADR-005 — 게임 설정 기준
- 상태: 활성 기준 문서
- `docs/eldoria_setting_v04.md`를 세계관과 기능 범위의 기준으로 사용한다.
- 설정집에 없는 수치·공식·세부 규칙은 확정하지 않는다. PM 제안은 제안으로 표시하고 구현 전 게임 규칙 문서에서 구분한다.
