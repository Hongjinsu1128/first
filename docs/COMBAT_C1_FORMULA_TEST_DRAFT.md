# 전투 C1 계산식·파라미터·골든 테스트 기준안

> 상태: **C1 설계 초안 / 검증 및 사용자 최종 승인 전**
> 선행 기준: `UNIFIED_COMBAT_RULEBOOK_DRAFT.md` v0.3 — C0 승인
> 범위: 순수 전투 계산과 결과 정산 계약을 수식·경계값·테스트 벡터로 구체화한다.
> 금지: 이 문서는 런타임 구현, GameState 변경, 세이브 마이그레이션을 승인하지 않는다.

## 1. C1 목적과 원칙

- 규칙의 의미는 C0에서 고정한다. C1은 그 규칙을 계산 가능한 함수로 만든다.
- 모든 계산은 정수 입력과 고정 소수점/유리수 중 하나의 명시적 정밀도 정책을 사용한다. 부동소수점 플랫폼 차이가 결과를 바꾸지 않도록 구현 전 산술 표현을 고정한다.
- 계산 엔진은 순수 함수다. 입력 스냅샷을 변경하지 않고 결과 DTO를 반환한다.
- 결과 적용은 `commandId` 기준 멱등적이며, 병력·자원·영지·충성도·연대기는 단일 트랜잭션으로 반영한다.
- 모든 파라미터는 `BalanceParameterVersion`에 포함한다. 아래 값은 초기 기준 후보이며 밸런스 패치로 바꿀 수 있다.

## 2. 정규 계산 순서

1. 입력 검증: 병력/자원/레벨 유한한 0 이상, 충성도 0~100, 지원 명령 소유권 검증.
2. 전투 참가자 및 병력 스택을 `commandId` 기준으로 잠근다.
3. 전투 지형과 적용 가능한 명령/성벽/주둔 효과를 스냅샷한다.
4. 공격·방어 전투력을 계산한다.
5. 명령별 결과 코드와 손실률을 계산한다.
6. 소유자·병종별 정수 손실을 결정론적으로 배분한다.
7. 생존 공성 병기의 공성 피해를 계산한다.
8. 허용된 명령에 한해 충성도 피해를 계산한다.
9. ASSAULT만 점령 자격을 판정한다.
10. 약탈과 식량 정산을 계산한다.
11. 귀환·주둔·대기 전이를 만든다.
12. 결과 스냅샷 전체를 원자적으로 적용한다.

## 3. 파라미터 세트 후보

### 3.1 병종 기본값

| Unit | ATK | DEF_INF | DEF_CAV | SPD | CARRY | FOOD |
|---|---:|---:|---:|---:|---:|---:|
| spearman | 35 | 45 | 70 | 6 | 40 | 1 |
| archer | 60 | 35 | 20 | 6 | 25 | 1 |
| cavalry | 95 | 20 | 45 | 14 | 80 | 2 |
| ram | 30 | 20 | 20 | 4 | 0 | 2 |
| catapult | 55 | 10 | 10 | 3 | 0 | 3 |

### 3.2 전투 파라미터

| Parameter | Candidate | Allowed range / rule |
|---|---:|---|
| raidBaseLoss | 0.25 | (0, 1] |
| raidLossCap | 0.65 | (0, 1] |
| raidRatioFloor | 0.40 | > 0 |
| raidAdvantageCap | 2.20 | >= 1 |
| skirmishCap | 0.45 | 0.40–0.50; never above 0.50 |
| assaultLossCap | 0.95 | (0, 1) |
| assaultLossExponent | 1.50 | > 0; candidate uses legacy exponent only as a starting point |
| wallDefensePerLevel | 0.04 | >= 0 |
| garrisonArcherDefense | 1.15 | >= 1; applies only to local garrison archers |
| plainsCavalryAttack | 1.12 | > 0 |
| highlandCavalryAttack | 0.88 | > 0 |
| highlandDefense | 1.12 | > 0 |
| forestArcherAttack | 1.10 | > 0 |
| forestSiegeSpeed | 0.88 | > 0 |
| snowDefense | 1.10 | > 0 |
| snowMovement | 0.90 | > 0 |
| assaultLoyaltyBase | 20 | integer 0–100 |
| assaultLoyaltySurvivorBonus | 15 | integer >= 0 |
| buildingLoyaltyDamage | 5 | integer >= 0 |
| ramWallDivisor | 4 | integer > 0; inherited from CORE SPEC siege formula |
| catapultBuildingDivisor | 5 | integer > 0; inherited from CORE SPEC siege formula |
| raidLootCarryMultiplier | 1.00 | >= 0 |

Siege divisors preserve the CORE SPEC formula shape. C1 uses surviving siege units for damage allocation so destroyed units cannot contribute post-battle damage; this is an explicit clarification to validate with tests.

## 4. Attack and defense formula

Let `A_i` be attacker count of unit `i`, `D_j` defender count of unit `j`, `A_total = ΣA_i`, `D_total = ΣD_j`.

`targetShare(j) = D_j / D_total` when `D_total > 0`.
`attackerInfantryShare = ΣA_i / A_total` over all non-cavalry units.
`attackerCavalryShare = A_cavalry / A_total`.

`AttackPower = Σ_i [ A_i × ATK_i × Σ_j(targetShare(j) × counter(i,j)) × terrainAttackModifier(i) ]`.

`LocalGarrisonDefense = Σ_j [ localGarrisonCount_j × (attackerInfantryShare × DEF_INF_j + attackerCavalryShare × DEF_CAV_j) ]`.
`FieldSupportDefense = Σ_j [ fieldSupportCount_j × (attackerInfantryShare × DEF_INF_j + attackerCavalryShare × DEF_CAV_j) ]`.
`archerDefenseContribution = attackerInfantryShare × DEF_INF_archer + attackerCavalryShare × DEF_CAV_archer`.
`GarrisonArcherBonus = localGarrisonArcherCount × archerDefenseContribution × (garrisonArcherDefense - 1)`.
`WallBonus = LocalGarrisonDefense × wallLevel × wallDefensePerLevel`.
`DefensePower = (LocalGarrisonDefense + FieldSupportDefense + GarrisonArcherBonus + WallBonus) × terrainDefenseModifier`.

- `counter(i,j)`는 C0 상성표의 공격자 i → 대상 j 값이다. 모든 셀을 명시하며 기본값 누락을 허용하지 않는다.
- `terrainAttackModifier`는 해당 병종에 명시된 효과만 곱한다. 복수 효과의 순서는 파라미터 모듈에서 고정한다.
- `WallBonus`는 지역 주둔군에만 적용한다. 외부 지원군은 성벽 보너스를 받지 않는다.
- `GarrisonArcherBonus`는 실제 지역 주둔 궁수의 DEF 기여분에만 추가한다. 야전군/지원군 전체에 일괄 적용하지 않는다.
- 공격군이 0이면 명령 거부. 방어군이 0이면 `DefensePower=0`으로 두고 명령별 무방비 분기를 사용한다. 가상 방어군은 만들지 않는다.
- `A_total=0`인 비정상 입력은 검증 실패. `D_total=0`은 합법적인 무방비 영지일 수 있다.

## 5. 명령별 결과와 손실률

### 5.1 공통 승패

- `AttackPower > DefensePower`: 공격 우세.
- `AttackPower < DefensePower`: 방어 우세.
- 두 값이 정확히 같으면 `draw`. 양측 손실 0, 공성/충성도/점령 후속 효과 0, 영지 소유권 유지.
- 방어력이 0인 정상 무방비 대상은 동률이 아니라 공격 우세로 처리한다.

### 5.2 RAID

`attackerLossRate = clamp(raidBaseLoss / max(raidRatioFloor, PowerRatio), 0, raidLossCap)`.
`defenderLossRate = clamp(raidBaseLoss × min(raidAdvantageCap, PowerRatio), 0, raidLossCap)`.

- `PowerRatio = AttackPower / DefensePower`.
- 방어군이 0이면 공격자 손실 0, 방어자 손실 0, 약탈은 가능하다.
- 공격 전투력이 0인 입력은 거부한다. 정상 입력에서 공격자가 방어 우세이면 약탈량은 0이다.
- RAID는 성벽/건물/충성도/점령 효과가 없다. 생존 병력과 약탈품은 출발지로 귀환한다.

### 5.3 SKIRMISH

`denominator = AttackPower + DefensePower`.
`attackerLossRate = skirmishCap × DefensePower / denominator`.
`defenderLossRate = skirmishCap × AttackPower / denominator`.

- `skirmishCap` 후보 기본값 0.45, 허용 범위 0.40–0.50.
- `denominator=0`은 유효한 전투가 아니므로 명령 거부.
- 한쪽 전투력이 0이면 해당 측은 손실 0, 반대 측도 교전 성립이 안 된 것으로 처리하고 결과 코드는 `no_engagement`로 기록한다. 임의 전멸은 없다.
- 기본 충성도 피해 0, 점령 불가. 단, 부분 공성은 `siegeEffectiveness = skirmishCap`으로 허용한다. 공성 효과는 벽/건물의 명령 허용 범위와 생존 공성 병기 수량을 따른다.

### 5.4 ASSAULT / VASSAL_STRIKE

- 동률이면 `draw` 규칙을 적용한다.
- 승리 측 손실률: `min(assaultLossCap, (loserPower / winnerPower) ^ assaultLossExponent)`.
- 패배 측 손실률: 1.0.
- 패배 측 전투 참가 병력은 전멸 처리한다. 승리 측은 위 비율만큼 손실한다.
- `winnerPower=0`은 승리 분기로 진입할 수 없다. `loserPower=0`이면 승리 측 손실률 0.
- VASSAL_STRIKE는 동일 손실률을 사용하지만 실제 손실 수량은 각 소유 세력별 스택으로 배분한다.
- ASSAULT/VASSAL_STRIKE에서 공격 측이 승리한 경우 `siegeEffectiveness=1`; 공격 측이 패배하거나 draw면 0이다.
- VASSAL_STRIKE는 조건 충족 시 충성도 피해를 줄 수 있지만 점령할 수 없다. 점령은 ASSAULT에만 허용한다.

## 6. 정수 손실 배분

전체 병력 수량 `N`, 손실률 `r`에 대해 `totalLoss = floor(N × r)`.

1. 소유자·병종별 스택의 정확 손실량 `q_k = quantity_k × r`를 구한다.
2. 각 `q_k`를 floor한다.
3. `totalLoss - Σfloor(q_k)`만큼 소수 잔여가 큰 스택부터 1씩 추가한다.
4. 잔여 동률은 `factionId` 오름차순, 그다음 canonical unit ID 오름차순으로 해소한다.
5. 0 이하 수량 스택은 제외한다. 각 손실은 원래 수량을 초과하지 않는다.

이 규칙은 측 전체 손실 수량과 스택별 손실 합계를 일치시킨다. 런타임 구현에서는 부동소수점 오차가 잔여 순서를 바꾸지 않도록 고정 소수점 또는 정확 분수 비교를 사용해야 한다.

## 7. 공성·충성도·점령

### 7.1 성벽 및 건물 피해

- 공성 피해는 일반 ATK/DEF 전투력과 분리한다.
- ASSAULT에서 승리/전투 지속 조건을 만족한 경우에만 생존 공성 병기의 피해를 적용한다.
- `survivingRam = attackerRamCount - allocatedAttackerLosses.ram`; `survivingCatapult = attackerCatapultCount - allocatedAttackerLosses.catapult`.
- `wallDamage = min(currentWall, floor(survivingRam × siegeEffectiveness / (currentWall × ramWallDivisor)))` when `currentWall > 0`, otherwise 0.
- `buildingDamage = min(selectedBuildingLevel, floor(survivingCatapult × siegeEffectiveness / (selectedBuildingLevel × catapultBuildingDivisor)))` when `selectedBuildingLevel > 0`, otherwise 0.
- `siegeEffectiveness`: RAID 0; SKIRMISH의 유효 교전은 `skirmishCap`(no_engagement면 0); ASSAULT/VASSAL_STRIKE는 공격 측 승리 시 1, 그 외 0.
- 공성 병기는 각자의 대상만 피해를 준다. ram은 건물, catapult는 성벽에 피해를 주지 않는다.
- 대상이 0이면 피해 0. 음수 레벨·피해는 검증 오류다.
- 피해 대상 건물 선택 우선순위는 C1 미결: 가장 높은 레벨, 전략 중요도, 또는 명령 명시 선택 중 하나를 정해야 한다.

### 7.2 충성도

- 충성도 범위는 0–100, 결과는 `clamp(currentLoyalty - loyaltyDamage, 0, 100)`.
- RAID/SKIRMISH/REINFORCE의 충성도 피해는 0. SKIRMISH는 기본 비활성 정책을 유지한다.
- ASSAULT/VASSAL_STRIKE에서 공격 측이 승리하고 방어 측 손실률이 1.0이면 `baseDrop = assaultLoyaltyBase + floor((1 - attackerLossRate) × assaultLoyaltySurvivorBonus)`; `loyaltyDamage = baseDrop + buildingDamage × buildingLoyaltyDamage`.
- 후보 파라미터: `assaultLoyaltyBase=20`, `assaultLoyaltySurvivorBonus=15`, `buildingLoyaltyDamage=5`.
- 충성도 결과는 `max(0, currentLoyalty - loyaltyDamage)`이며 한 전투에서 한 번만 적용한다. VASSAL_STRIKE는 충성도를 낮출 수 있지만 점령은 할 수 없다.

### 7.3 점령

- ASSAULT, 정상 전투 완료, 공격 측 승리, 충성도 0, 점령 보호 상태 아님을 모두 만족해야 점령.
- draw, 패배, no_engagement, 무효 명령은 점령할 수 없다.
- 점령 판정과 소유권 변경은 계산 엔진의 부수효과가 아니라 원자적 결과 적용 단계에서 처리한다.
- 영지 귀속 건물·성벽·지역 자원은 영지에 남는다. 세력 공용 자원·유산·세력 공용 건물은 자동 이전하지 않는다.
- 기존 주둔군의 항복/퇴각/해산은 미결. 이 정책이 승인되기 전 점령 후 주둔군 수량을 자동 생성·이전하지 않는다.

## 8. 약탈 배분

1. `carryCapacity = Σ(survivingUnitCount_i × CARRY_i) × raidLootCarryMultiplier`.
2. `totalLoot = min(carryCapacity, Σ lootableResource_k)`.
3. 각 자원의 정확 배분량은 `exactLoot_k = totalLoot × lootableResource_k / totalLootableResources`.
4. floor 후 잔여량을 소수 잔여가 큰 자원부터 1씩 배분한다. 동률은 canonical resource ID 오름차순.
5. 어떤 자원도 가용 보유량을 초과해 약탈할 수 없고 음수 잔액을 만들 수 없다.
6. 공격자가 패배하거나 전투가 성립하지 않으면 약탈량 0.

## 9. 행군·식량 기준

- 행군 식량은 실제 경과 게임 시간에 대해서만 부과한다: `foodCost = Σ(unitCount_i × FOOD_i × elapsedGameHours)`.
- 신규 파병은 출발 시점에 예상 경로의 유지비를 감당할 수 있는지 검증한다. 단, 전체 예상 식량을 선불 차감하지 않는다.
- 이동 중 부족이 예상되면 다음 안전 정지 타일에서 멈추고 `awaiting_supply`로 전이한다.
- 대기 중에도 식량은 경과 시간 기준으로 부과한다. 잔여 식량이 0이면 추가 차감은 0으로 제한하며 병력 사망/전투력 페널티를 자동 중첩하지 않는다.
- 보급 재개 조건은 소유 세력의 식량 공급이 다음 이동 구간의 예상 비용 이상이 되는 시점이다.
- C1 미결: 게임 시간↔tick 변환, 경로 거리 알고리즘, 안전 정지 타일 선택, 출발지/목적지 점령 시 경로 재계산.

## 10. 다세력·증원·명령 원자성

- 전투 잠금 시점에 참가 세력, 병력 스택, 영지 소유자, 충성도, 성벽/건물, 지형, 적용 효과를 snapshot한다.
- 잠금 후 도착한 증원은 현재 전투에서 제외하고 다음 별도 명령/전투로 처리한다.
- 손실과 식량 비용은 병력 소유 세력에 귀속한다. 종주국이 봉신 병력을 소유한 것으로 합산하지 않는다.
- 지원군은 실제 출발 주둔지에서 예약/차감한다. 전투 종료 후 생존자는 원 출발지로 귀환한다. 영구 주둔은 별도 이전 명령.
- `commandId` 중복 적용은 결과를 다시 계산하거나 중복 차감하지 않고 이미 확정된 결과를 반환한다.
- 병력·자원·영지·충성도·연대기 중 하나라도 적용 실패 시 전체 결과를 롤백한다.

## 11. 골든 테스트 벡터

아래 수치는 C1 후보 파라미터로 계산한 고정 기준 벡터다. 구현 전 이 표의 결과를 독립 계산기로 재현하고, 코드 구현 후 모든 필드를 exact match 해야 한다.

### Vector G-01 — 상성 가중 공격/방어

| Input | Value |
|---|---:|
| Attacker | spearman 10, archer 5 |
| Defender | spearman 8, cavalry 2 |
| Terrain / wall | plains / 0 |
| AttackPower | 746.5 |
| DefensePower | 450.0 |
| PowerRatio | 1.6588888889 |

계산: 창병 상성 가중치 `0.8×1.00 + 0.2×1.35 = 1.07`; 궁수 `0.8×1.30 + 0.2×1.00 = 1.24`. 방어는 공격군이 전부 비기병이므로 DEF_INF 사용.

### Vector G-02 — RAID 손실 정수화

| Input | Value |
|---|---:|
| PowerRatio | 1.6588888889 |
| Attacker loss rate | 0.15070328198 |
| Defender loss rate | 0.41472222222 |
| Attacker total loss | 2 |
| Attacker losses | spearman 1, archer 1 |
| Defender total loss | 4 |
| Defender losses | spearman 3, cavalry 1 |

### Vector G-03 — SKIRMISH 상한 손실

| Input | Value |
|---|---:|
| skirmishCap | 0.45 |
| Attacker loss rate | 0.16924362725 |
| Defender loss rate | 0.28075637275 |
| Attacker total loss | 2 |
| Attacker losses | spearman 1, archer 1 |
| Defender total loss | 2 |
| Defender losses | spearman 2, cavalry 0 |

### Vector G-04 — ASSAULT 승리 측 손실

| Input | Value |
|---|---:|
| assaultLossExponent | 1.50 |
| assaultLossCap | 0.95 |
| Winner power | 746.5 |
| Loser power | 450.0 |
| Winner loss rate | 0.46803038904 |
| Winner total loss | 7 |
| Winner losses | spearman 5, archer 2 |
| Loser losses | all 10 defenders |

### Vector G-05 — 동률

| Input | Value |
|---|---:|
| AttackPower | 500 |
| DefensePower | 500 |
| Result | draw |
| Attacker / defender losses | 0 / 0 |
| Siege / loyalty / capture | 0 / 0 / no |
| Territory owner | unchanged |

### Vector G-06 — 무방비 RAID

| Input | Value |
|---|---:|
| Attacker | spearman 2 |
| Defender | none |
| Result | unopposed_raid |
| Attacker losses | 0 |
| Defender losses | 0 |
| Loot capacity | 80 |
| Available resources | 30 |
| Total loot | 30 |

### Vector G-07 — 약탈 비례 배분

| Input | Value |
|---|---:|
| Available resources | gold 100, food 50, wood 50 |
| Carry capacity | 100 |
| Total loot | 100 |
| Gold / food / wood loot | 50 / 25 / 25 |

### Vector G-08 — 병력 보존

| Input | Value |
|---|---:|
| Initial stack | spearman 10 |
| Loss rate | 0.25 |
| Loss | 2 |
| Survivors | 8 |
| Invariant | 10 = 2 + 8 |

### Vector G-09 — ASSAULT 공성 피해

| Input | Value |
|---|---:|
| survivingRam | 20 |
| currentWall | 5 |
| ramWallDivisor | 4 |
| wallDamage | 1 |
| survivingCatapult | 20 |
| selectedBuildingLevel | 4 |
| catapultBuildingDivisor | 5 |
| buildingDamage | 1 |

### Vector G-10 — ASSAULT 충성도 피해

| Input | Value |
|---|---:|
| attackerLossRate | 0.46803038904 |
| defenderLossRate | 1.0 |
| assaultLoyaltyBase | 20 |
| assaultLoyaltySurvivorBonus | 15 |
| buildingDamage | 1 |
| buildingLoyaltyDamage | 5 |
| loyaltyDamage | 32 |
| currentLoyalty | 60 |
| nextLoyalty | 28 |
| captured | no |

## 12. 필수 경계·속성 테스트

- 병력 수량 0, 모든 공격 병력 0, 방어 병력 0, 한쪽 전투력 0, 양측 전투력 동률.
- NaN/Infinity/음수/소수 병력/누락된 병종 ID/미등록 지형/충성도 100 초과.
- 성벽 0, 성벽 최대 허용값, 건물 0, 대상 건물 선택 동률, 성벽 보정이 외부 지원군에 적용되지 않는지.
- 병종 스택 하나, 다섯 병종 모두, 여러 소유 세력의 동일 병종 스택.
- 총 손실 0, 총 손실 1, 전멸 손실, 가장 큰 잔여 동률, 총 손실이 모든 스택 합계와 같은지.
- 약탈 가용 자원 0, 운반 능력 0, 단일 자원, 자원 잔여 동률, 총 보유량보다 운반량이 큰 경우.
- FOOD 0 병종, 경과 시간 0, 정확히 식량이 소진되는 틱, 부족 예상, 보급 재개.
- 동일 `commandId` 재적용, 두 전투가 동일 영지를 동시에 잠금 시도, 잠금 후 증원 도착.
- 계산 결과 적용 도중 각 단계에서 강제 실패를 주입해 전부 롤백되는지 확인.

## 13. C1 미결정 목록 및 통과 조건

다음 항목은 현재 기준안에서 후보로 제시했으나 최종 확정 전이다.

1. `assaultLossExponent=1.50` 초기값 승인 및 고정소수점 정밀도.
2. 공성추/투석기 피해 공식의 0레벨 경계와 건물 대상 선택 규칙.
3. ASSAULT/VASSAL_STRIKE 충성도 피해 후보 계수와 충성도 회복 규칙.
4. 신규 월드의 영지별 loyalty/garrison 초기 생성표.
5. 식량 계산의 tick 환산, 경로 거리, 안전 정지 타일, 보급 재개.
6. 점령 시 기존 주둔군 항복/퇴각/해산.
7. coast/volcanic 지형 생성 표본과 매핑 검증.
8. 명령 동시성 및 동일 tick 처리 순서.

C1 통과 조건:

- 위 미결정 목록이 모두 명시적으로 결정되거나, 런타임 범위에서 제외된다는 사실이 명시된다.
- G-01~G-10이 독립 계산으로 재현되고 구현 언어의 exact expected 값으로 고정된다.
- 모든 경계 테스트와 병력/자원/원자성 불변식 테스트가 통과한다.
- 규칙 버전, 파라미터 버전, 저장 스키마 버전의 분리 및 마이그레이션 계획이 검증된다.
- 사용자가 C1 완료를 확인하고 별도로 구현을 승인하기 전까지 런타임 코드는 변경하지 않는다.

## 14. 다음 단계

1. G-01~G-08의 계산을 독립적으로 재검산한다.
2. C1 미결정 8개 항목을 확정 가능한 것과 별도 정책 결정이 필요한 것으로 나눈다.
3. 수식/테스트 기준을 반영한 C1 후속 개정본을 작성한다.
4. C1 설계 PR의 자동 검증을 통과시킨다.
5. 결과를 검토받은 뒤에만 C1 완료 여부를 선언한다.
