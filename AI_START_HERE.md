# AI_START_HERE.md — ELDORIA 공통 시작 안내

## 가장 먼저 읽을 것
1. `docs/PROJECT_STATUS.md` — 현재 단계와 승인 기술
2. `docs/AI_WORK_STATE.md` — 최신 진행상황·브랜치·다음 액션·인수인계
3. `docs/TASK_BOARD.md` — 본인 담당 작업만
4. 작업 내용이 게임 규칙에 닿을 때만 `docs/eldoria_setting_v04.md`
5. 작업에 직접 필요한 아키텍처 문서만 추가로 읽는다.

저장소 전체를 매번 탐색하지 않는다. `AI_WORK_STATE.md`가 최신 작업 기억이며, 상태가 다르면 가장 최근 커밋을 확인하고 PM에게 문서 갱신한다.

## 팀
- 총괄 매니저: 사용자 (최종 승인)
- 총괄 PM: ChatGPT (분배·검수·통합·문서 관리)
- Core: Claude 1
- Frontend: Claude 2

## 운영
- GitHub 문서와 커밋이 공용 기준점. 채팅 보고보다 문서 갱신 우선.
- main 직접 수정 금지. 지정된 작업 브랜치 또는 새 feature branch에서만 작업.
- Claude는 완료 시 채팅에 `완료`만 출력하고, 변경 요약·검사·commit SHA·남은 일은 `docs/AI_WORK_STATE.md`와 작업 문서에 기록한다.
- 사용량 종료/세션 중단 전에는 반드시 현재 파일, 완료 항목, 미완료 항목, 실패/검사 결과, 정확한 다음 작업을 `docs/AI_WORK_STATE.md`에 기록한다.
- 인수인계받은 임시 AI는 전체 저장소를 다시 읽지 말고 해당 문서와 본인 작업의 변경 파일만 확인한 뒤 이어서 진행한다.
- 불확실한 게임 규칙은 임의 확정하지 말고 OPEN으로 기록한다.
- 승인 스택 외 라이브러리·서비스 도입 금지.
