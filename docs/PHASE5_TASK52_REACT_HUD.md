# Phase 5 – Task 5.2: React HUD 및 제어 패널

## 구현 범위
- 상단 HUD: 게임 시간, 일시정지/재개, 1x·5x·20x 배속, IndexedDB 저장 상태 및 전투 자동 일시정지 알림.
- 우측 내정 패널: 5대 자원, 건물 레벨 및 건설 대기열, 건물 건설 명령.
- 병력 패널: 기본 병종 훈련 수량 지정, 훈련 명령 및 대기열 상태.
- 지도 선택 연동: 선택 좌표에 영토가 있으면 소유자/종류를 표시하고 창병 출정 명령 제공.
- 왕/봉신: 왕 즉위, 선택 세력 봉신 편입, 봉신 합동 공격 요청.
- 유산 요약 및 전투 결과/패권 달성 상태 표시.

## Core 연결
UI는 게임 규칙을 직접 계산하지 않고 GameStore.dispatch를 통해 명령을 전달합니다. EnqueueBuilding, EnqueueUnitTraining, DispatchMarch를 공개 명령에 추가했으며 기존 Coronate, EstablishVassalage, RequestJointAttack를 사용합니다. Store는 기존 순수 규칙 함수에 위임하고 자원·건물·유산·왕위 조건을 검증합니다.

## 알려진 범위 및 후속 개선
- 출정 UI는 선택한 비소유 영토에 창병 최대 10명을 보내는 기본 명령입니다. 병종별 편성, 정찰 선택은 후속 개선 범위입니다.
- 봉신 편입은 Core의 왕위/관계 조건을 따릅니다.
- 전투 연대기는 Runtime이 보유한 최근 미확인 전투 알림을 표시합니다. 영구 연대기 저장/필터링은 별도 기능입니다.
- 건물 및 훈련 비용/시간은 Core의 provisional balance 규칙을 그대로 사용합니다.

## 검증
GitHub Actions TypeScript Check 및 Production Build로 검증합니다.
