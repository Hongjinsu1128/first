# T-009 — Phase 1 아키텍처 통합 갭 분석

- 기준 저장소: \`Hongjinsu1128/first\`
- 기준 브랜치: \`main\` (문서 비교용; main 수정 없음)
- 검토 대상:
  - Claude 1: \`docs/architecture/CORE_ARCHITECTURE.md\` @ \`docs/T-007A-core-architecture\`
  - Claude 2 원본: \`docs/FRONTEND_ARCHITECTURE.md\` @ \`docs/phase1-frontend-architecture\`
  - PM 보완본: \`docs/architecture/FRONTEND_ARCHITECTURE.md\` @ \`docs/T-007B-frontend-architecture\`
  - 검사 규칙: \`docs/CHECK_RULES.md\` @ \`docs/T-008-check-rules\`
- 검사 프로파일: S2 — 연결구조 검사
- 판정: **PARTIAL — 통합 승인 보류**

## 1. 결론

승인된 스택(Vite + TypeScript + React + PixiJS + \`useSyncExternalStore\`)과 Core 순수 TS, \`UI/Pixi → Core\` 단방향 의존 원칙은 문서 간 일치한다.

다만 프론트엔드 문서 중복, Core 계약 누락, 저장 어댑터 경계 불일치, 지도 도메인 모델 부재가 있어 통합 승인 및 지도 구현 착수는 보류한다.

## 2. 문서 정본 및 중복 문제 (F-01)

현재 프론트엔드 설계가 두 파일로 존재한다.

| 문서 | 브랜치 | 성격 |
|---|---|---|
| \`docs/FRONTEND_ARCHITECTURE.md\` | \`docs/phase1-frontend-architecture\` | Claude 2 원본. Core 경계 요구사항, revision, 지도 좌표/데이터/시야 요구 포함 |
| \`docs/architecture/FRONTEND_ARCHITECTURE.md\` | \`docs/T-007B-frontend-architecture\` | PM 보완본. React/Pixi 연결, 저장/로드 UI, ICF-01~08 비교 포함 |

권고:
1. Claude 2 원본의 프론트엔드 요구사항을 보존한다.
2. PM 보완본의 React/Pixi lifecycle, 저장 오류 UI, ICF 대조 등 유효한 보완사항을 원본에 병합한다.
3. 최종 정본은 \`docs/architecture/FRONTEND_ARCHITECTURE.md\` 하나로 통일한다.
4. 기존 두 파일/브랜치는 통합 검토가 끝날 때까지 삭제·덮어쓰기하지 않는다. 통합 후 구 문서는 superseded 표시 또는 별도 보존한다.

## 3. Core 계약 갭

### F-04 — Snapshot revision 누락

Claude 2 원본은 스냅샷의 단조 증가 \`revision\`을 요구한다. Core 문서는 immutable snapshot과 참조 안정성은 규정하지만 revision 필드를 정의하지 않는다.

권고: Core 소유 \`GameState\` 또는 별도 Snapshot envelope에 revision을 둘지 Claude 1이 제안한다. 의미는 상태 변경 시 증가, 변경이 없으면 유지. React/Pixi가 이를 중복 계산하지 않게 한다. 정확한 위치/타입은 Claude 1 제안 후 승인한다.

### F-05 — Load 결과 타입 누락

Core 문서는 저장 없음/손상/미지원 버전을 구분해 반환한다고 설명하지만 구체적인 공개 결과 타입과 오류 코드 계약이 없다. Frontend는 오류별 복구 UI를 설계했으므로 연결 계약이 필요하다.

권고: Claude 1이 성공/저장 없음/손상 또는 파싱 실패/미지원 상위 버전/저장소 접근 실패를 구분하는 serializable LoadResult 계약을 제안한다. 실제 IndexedDB 예외 객체를 Core 공개 타입에 노출하지 않는다. UI 메시지 매핑은 Frontend 소유다.

### F-06 — 공개 API 목록 누락

Core는 \`core/index.ts\`만 외부 공개 경로로 정하지만 실제 export 목록이 없다.

권고: Claude 1이 Phase 1 public API 목록을 명시한다. 최소 검토 항목: GameState/Snapshot, GameCommand, CommandResult, GameStore 계약, SaveEnvelope/LoadResult, 저장 포트 타입. 내부 rules/store 구현은 공개하지 않는다. 최종 목록은 Core 소유, Frontend 소비.

## 4. 저장 어댑터 경계 (F-07)

문서상 책임이 모호하다.
- Core 문서: \`src/core/persistence/\`에 저장 어댑터·직렬화·마이그레이션을 함께 배치한 구조로 읽힐 수 있음.
- Frontend 문서: IndexedDB 구현을 \`src/infrastructure/persistence/indexeddb/\`에 배치.

권고 구조:
- \`src/core/persistence/\`: 저장 포트(interface), SaveEnvelope/LoadResult 계약, 순수 직렬화 규칙 및 migration 정책. 브라우저 API/IndexedDB import 금지.
- \`src/infrastructure/persistence/indexeddb/\`: IndexedDB 구현(adapter). 브라우저 API 접근은 여기서만 수행.
- Runtime composition(\`src/app/runtime/\`)이 Core 포트와 IndexedDB adapter를 조립.
- 소유권: Core는 포트/스키마/마이그레이션 규칙 소유. Frontend/Infrastructure 담당은 IndexedDB adapter 및 앱 생명주기 연결. 구현 파일 소유 담당은 총괄 승인 후 역할표에 반영.

## 5. 지도 모델 갭 (F-08)

Claude 2 원본에서 지도 렌더/입력 구현을 막는 Core 요구사항이 확인된다.
- 좌표계: 정사각 격자 또는 헥스, 좌표와 ID 표현.
- 지도 데이터: 타일/지역 데이터, 지형 종류 식별자, 지역 ID 매핑.
- 시야: visibility/fog-of-war를 Core가 제공할지, 렌더 계층이 계산할지.
- 지도 크기·경계·인접 관계·화면 좌표 변환에 필요한 최소 정보.

권고:
1. Claude 1이 게임 규칙에 필요한 지도 도메인 모델과 공개 read model 계약을 제안한다.
2. Claude 2는 렌더 요구사항(좌표→화면 변환 입력, 타일/지역 표시, 선택/포인터 역변환, 시야 표시)을 정리한다.
3. 좌표계(정사각/헥스), 맵 생성 방식, visibility 규칙은 게임 설계 결정이므로 임의 확정하지 않는다.
4. 지도 계약 합의 전 Pixi 지도 구현은 착수하지 않는다. 임시 목업은 실제 Core 계약으로 오인되지 않게 별도 mock으로 격리한다.

## 6. 추가 정합성 판단

- Core immutable snapshot + stable reference: 양 문서 호환.
- Claude 2 원본 selector/revision 요구와 PM 보완본의 초기 전체 스냅샷 구독 권고: selector는 초기 제외 가능하나 revision 계약은 별도 해결 필요.
- Core의 sync dispatch와 Claude 2 원본의 async/Worker 수용 브리지 가정: 현재 승인된 개인용 순수 TS Core 기준은 동기 dispatch 제안이다. Worker/서버 실행은 Phase 1 범위에서 제외하되, 실행 위치 변경 시 계약을 재검토한다.
- ICF-04 이벤트 채널: 초기 상태 구독만 사용 권고 유지. 단, 애니메이션/로그에 필요한 순간 이벤트 사례가 확인되면 별도 결정.
- ICF-05 시간 모델: 미결정 유지. Pixi ticker는 렌더링 전용으로 둔다.

## 7. 프로젝트 운영 문서의 후속 정합성 수정

현재 \`main\`의 \`docs/DECISIONS.md\`, \`docs/DEVELOPMENT_RULES.md\`, \`docs/PROJECT_STATUS.md\`, \`docs/TASK_BOARD.md\`에는 기술 스택 미결정/Phase 0 상태가 남아 있다. 이는 T-006 승인 및 Phase 1 설계 진행 상태와 불일치한다.

권고: 아키텍처 통합 승인 후 PM이 해당 운영 문서를 갱신한다. 본 작업에서는 main 및 운영 문서를 수정하지 않는다.

## 8. 다음 작업 분배

### T-010A — Claude 1: Core 계약 보완
- F-04 revision 계약
- F-05 LoadResult 및 오류 코드 계약
- F-06 core/index.ts public API 목록
- F-07 Core persistence port/schema/migration과 IndexedDB adapter 경계
- F-08 지도 도메인 read model(좌표/ID/타일·지역/인접/visibility 소유권) 제안
- 설계 문서만 수정. 게임 기능 구현 금지.

### T-010B — Claude 2: Frontend 정본 통합 및 지도 소비 요구
- Claude 2 원본 요구를 보존하고 PM 보완본의 유효한 내용을 단일 정본으로 통합
- F-04~F-07 소비 계약 요구 확인
- F-08 지도 렌더/입력 요구사항 명시
- 좌표계/게임 규칙을 임의 확정하지 말 것. 설계 문서만.

### T-011 — PM 통합
- 두 결과 대조, 중복 정본 정리 제안, 계약 충돌 제거
- 사용자 승인안 작성
- 승인 전 구현 금지

## 9. 검사 기록

- 프로파일: S2
- 확인: 실제 GitHub 원격의 Claude 1 Core 문서, Claude 2 원본 문서, PM 보완본, CHECK_RULES 및 main 운영 문서.
- 확인된 브랜치: \`docs/T-007A-core-architecture\`, \`docs/T-007B-frontend-architecture\`, \`docs/T-008-check-rules\`, \`docs/phase1-frontend-architecture\`, \`main\`.
- 미실행: 코드 빌드/타입 검사/런타임 테스트. 설계 문서 단계이며 실행 코드가 없음.
- 결과: **PARTIAL**. 갭 분석 완료, 계약 보완 및 총괄 승인 대기.
