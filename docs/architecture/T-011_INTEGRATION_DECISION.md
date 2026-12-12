# T-011 — Phase 1 아키텍처 통합 검토 및 결정안

- 저장소: `Hongjinsu1128/first`
- 기준 브랜치: `main` (직접 수정 금지)
- 작업 브랜치: `docs/T-011-architecture-integration`
- 검사 프로파일: **S2**
- 상태: **통합 검토 완료 — 조건부 승인안, 총괄 매니저 결정 대기**
- 범위: T-010A Core 정본과 T-010B Frontend 정본의 문서·인터페이스 대조. 코드 구현·병합 없음.

## 1. 검토 대상 및 근거

| 문서 | 기준 브랜치 | 확인된 파일 |
|---|---|---|
| Core T-010A v0.2 | `docs/T-007A-core-architecture` | `docs/architecture/CORE_ARCHITECTURE.md` |
| Frontend T-010B 정본 | `docs/T-010B-frontend-canonical` (동일 내용이 `docs/T-007B-frontend-architecture`에도 존재) | `docs/architecture/FRONTEND_ARCHITECTURE.md` |
| 갭 분석 | `docs/T-009-architecture-integration` | `docs/architecture/INTEGRATION_REVIEW.md` |
| 검사 규칙 | `docs/T-008-check-rules` | `docs/CHECK_RULES.md` |

원격 비교 결과:
- Core 브랜치: main 대비 2 commits ahead / 0 behind. 변경 파일 1개, 409줄 추가.
- Frontend 브랜치: main 대비 3 commits ahead / 0 behind. 변경 파일 1개, 280줄 추가.
- 두 작업 브랜치는 main에서 각각 분기되어 독립적이다. 서로의 문서가 자동 포함된 통합 브랜치가 아니다.
- Frontend 문서의 헤더에는 작업 브랜치가 `docs/T-007B-frontend-architecture`로 적혀 있으나, T-010B 정본을 담은 원격 브랜치명은 `docs/T-010B-frontend-canonical`이다. 두 브랜치의 비교 결과는 동일 파일·동일 변경 규모다.

## 2. 종합 판정

**PARTIAL — 설계 방향과 주요 경계는 일치하나, 일부 계약의 의미·범위가 서로 모순되거나 승인되지 않았다.**

일치 확인:
1. 승인 스택은 Vite + TypeScript + React + PixiJS이며 React 연결은 `useSyncExternalStore`.
2. Core는 순수 TypeScript이며 UI/Pixi에서 Core로만 의존한다.
3. React와 Pixi는 같은 Core Store 인스턴스를 구독한다.
4. Phase 1은 전체 스냅샷 구독, 동기 dispatch, 단일 로컬 저장 슬롯을 기본으로 한다.
5. IndexedDB 구현은 Core 밖에 두고 Runtime에서 조립한다.
6. 게임 좌표계·맵 생성·시간 모델은 아직 미결정이며 임의 확정하지 않는다.

따라서 현재 문서 상태로는 최종 아키텍처 승인 및 기능 구현 착수는 보류한다. 아래 권고 결정을 승인하면 문서 정본 통합 단계로 진행할 수 있다.

## 3. 계약별 통합 권고

### 3.1 F-04 — revision

**권고: Phase 1에서는 revision을 공개 GameState 필드로 넣지 않는다.**

근거:
- 두 문서 모두 스냅샷 참조 동일성으로 변경 감지가 가능하다는 데 동의한다.
- Frontend 정본은 정확성이 revision에 의존하지 않는다고 명시한다.
- Core의 안 A는 저장에서 revision을 제외하면서도 GameState 필드로 두므로 런타임 상태와 저장 상태의 타입·초기화 의미가 추가된다.

결정 제안:
- 기준 계약은 변경 없음 = 같은 스냅샷 참조, 변경 있음 = 새 스냅샷 참조.
- React/Pixi는 revision을 생성·저장·계산하지 않는다.
- 성능 계측 또는 디버깅 필요가 실제로 확인되면 별도 승인으로 revision을 추가한다.
- Core §5.1의 안 A/B는 향후 선택지로만 남기고 현재 구현 계약으로 사용하지 않는다.

### 3.2 F-05 — LoadResult / SaveResult

**권고: Core T-010A §8.4~8.5의 5종 LoadResult와 SaveResult를 채택한다.**

- `loaded`, `not_found`, `corrupt`, `unsupported_version`, `storage_unavailable` 구분 유지.
- 결과는 직렬화 가능한 값이며 IndexedDB 예외 객체를 노출하지 않는다.
- 저장은 `saved` / `failed` 결과로 구분한다.
- 오류 문구와 복구 UI는 Frontend 소유.
- 상위 버전 또는 손상 데이터가 자동 저장으로 덮어써지지 않도록 Runtime이 게이트를 둔다.

남은 세부사항: 하위 버전 마이그레이션 경로가 없는 경우의 분류는 실제 두 번째 스키마 버전이 생길 때 결정한다.

### 3.3 F-06 — 공개 API / 명칭

**권고: `Command`를 단일 명칭으로 채택하고 `GameCommand` 별칭은 만들지 않는다.**

Phase 1 공개 API 제안:
- 타입: `GameState`, `Command`, `CommandResult`, `GameStore`, `LoadResult`, `SaveResult`, `SaveAdapter` 및 포트 결과 타입.
- 생성/유스케이스: `createGameStore`, `createInitialState`, `loadGame`, `saveGame`.
- 지도 타입은 지도 도메인 결정 후 확정한다.
- `rules/`, Store 내부 구현, 직렬화·마이그레이션 내부 함수는 비공개.

**SaveEnvelope 공개 여부: 비공개 권고.**
- Frontend 정본 §2·§12는 공개 후보로 기재했지만, Runtime이 실제로 사용하는 것은 `loadGame/saveGame`와 포트 계약이다.
- Core가 envelope를 파싱·검증·마이그레이션하므로 프론트가 직접 소비할 필요가 없다.
- 백업 내보내기·가져오기 요구가 생기면 별도 공개 API로 설계한다.

공개 API의 최종 이름과 시그니처는 Core 문서 §4.1을 단일 기준으로 하며, 구현 전 타입 선언으로 구체화한다.

### 3.4 F-07 — IndexedDB 경계 및 소유권

**권고: 계층 경계는 채택, 구현 담당은 총괄 승인 필요.**

| 계층 | 책임 |
|---|---|
| `src/core/persistence/` | 포트 타입, 저장 형식, 직렬화·검증·마이그레이션, Load/Save 결과 |
| `src/infrastructure/persistence/indexeddb/` | IndexedDB API와 DB/object store 접근, 포트 구현 |
| `src/app/runtime/` | Core와 adapter 조립, 부트·저장 생명주기, 자동 저장 게이트 |

권고 담당:
- Claude 1: Core 포트·저장 스키마·마이그레이션.
- Claude 2: Runtime 조립·부트 UI.
- IndexedDB adapter 구현: **Claude 2 담당 권고** (브라우저 인프라 영역). 단, 총괄 매니저 승인 전 확정 아님.

### 3.5 F-08 — 지도 read model

**권고: 책임 원칙만 승인하고 구체 도메인 계약은 보류한다.**

채택할 원칙:
- 지도 규칙·ID·인접·이동 가능 판정은 Core 소유.
- 화면 좌표 변환·카메라·컬링·텍스처 매핑·렌더링은 Frontend 소유.
- Frontend는 게임 규칙을 재계산하지 않는다.
- 좌표계, 지도 생성, 맵 크기, visibility/fog-of-war, 정적 지도 저장 방식은 게임 설계 결정 전까지 미확정.
- 지도 구현 전 Core가 공개할 타입과 조회 함수의 구체 시그니처를 별도 계약으로 합의한다.

**발견한 내부 모순:**
- Core §14.3은 지도 전체에 구조적 공유와 정적 지형 참조 유지를 보장하는 문장으로 작성되어 있다.
- Core §5.2 및 D16은 하위 객체 참조 유지 보장의 범위를 아직 미결정으로 둔다.
- Core §14.3은 지도가 GameState 일부라고 전제하지만 §8.3 D11은 정적 지도 데이터의 저장/재구성 방식을 미결정으로 둔다.

통합 권고:
- 우선 불변 스냅샷과 변경 없는 하위 객체의 참조 유지 원칙을 계약으로 채택하되, 구체적인 보장 범위는 지도 모델 확정 때 명시한다.
- 지도 정적 데이터의 저장 위치·재구성 정책을 정하기 전에는 지도 전체가 GameState에 포함된다고 확정하지 않는다.
- 지도 구현은 위 결정 완료 전까지 금지한다.

## 4. 추가 연결 계약 권고

| 항목 | 통합 권고 | 상태 |
|---|---|---|
| Store API | `getSnapshot()`, `subscribe(listener)`, `dispatch(command)` | 채택 권고 |
| 알림 | 상태 확정 후 동기 알림, 알림 시점에 새 snapshot 조회 가능 | 채택 권고 |
| unsubscribe | 중복 호출 안전 | 채택 권고 |
| listener 재진입 | listener 안에서 dispatch 금지 | 채택 권고 |
| 이벤트 채널 | Phase 1 미도입. 필요 사례 확인 후 별도 승인 | 채택 권고 |
| 파생 데이터 | 규칙·검증용은 Core, 표시 전용은 Frontend | 채택 권고 |
| 시간 진행 | 시간 모델 확정 전 구현 보류. Pixi ticker는 렌더 전용 | 미결정 유지 |
| UI 공유 상태 | 선택·카메라·패널 등 표현 상태만 `ui-state`에서 관리 | 채택 권고 |

## 5. 승인 후 문서 정리 계획

총괄 매니저가 본 문서의 결정안을 승인하면 다음 순서로 진행한다.

1. Claude 1: Core 문서에 승인된 계약 반영 및 §5.1/§14.3 등 모순 정리.
2. Claude 2: Frontend 정본에 SaveEnvelope 공개 요구 제거, 승인된 API·구독 계약 반영.
3. PM: 두 정본 상호 대조, 중복·구 문서 superseded 표시 제안.
4. 운영 문서(`DECISIONS.md`, `PROJECT_STATUS.md`, `TASK_BOARD.md` 등)는 아키텍처 승인 후 별도 변경.
5. 구현 착수 전 총괄 최종 승인. 이 단계에서는 아직 코드 작성 금지.

## 6. 총괄 매니저 결정 필요

아래 항목만 승인하면 된다.

| ID | 결정 | PM 권고 |
|---|---|---|
| A | Phase 1 revision | 미도입 |
| B | SaveEnvelope | Core 내부 비공개 |
| C | Command 명칭 | `Command` |
| D | IndexedDB adapter 구현 담당 | Claude 2 |
| E | 지도 구조적 공유 범위 | 불변 스냅샷 + 변경 없는 하위 객체 참조 유지 원칙, 상세 범위는 지도 설계 시 확정 |
| F | 나머지 연결 계약(Store 알림·unsubscribe·이벤트 미도입·UI state) | §4 권고 채택 |

**승인 전 금지:** main 직접 수정·병합, 기능 코드 구현, 좌표계·맵 생성·시간 모델 임의 확정, 새 라이브러리 도입.

## 7. S2 검사 기록

```text
프로파일: S2
범위: Core T-010A v0.2, Frontend T-010B 정본, T-009 갭 분석, CHECK_RULES.md
실행: 원격 파일 조회, main 대비 브랜치 비교, 공개 API·저장·지도·Store 데이터 흐름 수동 대조
결과: PARTIAL
발견:
- revision은 기준선 참조 비교로 충분하나 Core 제안의 저장 제외·타입 의미 추가 결정 필요
- SaveEnvelope 공개 여부 불일치
- Command/GameCommand 명칭 불일치
- 지도 구조적 공유 범위 D16과 §14.3 보장 문구 충돌
- 지도 GameState 포함 전제와 D11 저장 방식 미결정 충돌
- IndexedDB adapter 담당 미확정
미검사:
- 코드 import/type/build/test: 문서 단계이며 실행 코드가 없어 NOT RUN
- S3 전체 검증: 미요청
영향 파일: 문서 3종 대조. 본 작업은 통합 검토 문서만 생성.
```

## 8. 변경 이력

| 날짜 | 변경 |
|---|---|
| 2026-12-12 | T-011 통합 검토 및 총괄 승인안 작성 |
