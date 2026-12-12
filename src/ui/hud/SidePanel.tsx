import { useMemo, useState } from "react";
import {
  BUILDING_DEFINITIONS, BUILDING_QUEUE_RULES, UNIT_DEFINITIONS, UNIT_QUEUE_RULES,
  checkCoronationEligibility, type BuildingType, type UnitType, type Command,
} from "../../core";
import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useUiState, useGameSnapshot } from "../hooks/useGame";

type PanelTab = "economy" | "army" | "legacy" | "realm" | "chronicle";
const BUILDINGS = Object.keys(BUILDING_DEFINITIONS) as BuildingType[];
const UNITS = Object.keys(UNIT_DEFINITIONS) as UnitType[];
const UNIT_KEYS: UnitType[] = ["spearman", "archer", "heavy_cavalry", "siege_engine"];
const RESOURCE_NAMES: Record<string, string> = { wood: "목재", stone: "석재", iron: "철광", food: "식량", gold: "금화" };

function formatCost(cost: Record<string, number | undefined>): string {
  return Object.entries(cost).filter(([, amount]) => (amount ?? 0) > 0)
    .map(([key, amount]) => `${RESOURCE_NAMES[key] ?? key} ${amount}`).join(" · ");
}
function formatDuration(seconds: number): string {
  const minutes = Math.ceil(seconds / 60);
  return minutes > 0 ? `${minutes}분` : `${seconds}초`;
}

export function SidePanel() {
  const runtime = useRuntime();
  const { selectedId } = useUiState();
  const snapshot = useGameSnapshot();
  const [tab, setTab] = useState<PanelTab>("economy");
  const [buildingType, setBuildingType] = useState<BuildingType>("farm");
  const [unitType, setUnitType] = useState<UnitType>("spearman");
  const [quantity, setQuantity] = useState(5);
  const [marchUnits, setMarchUnits] = useState<Record<UnitType, number>>({
    spearman: 0, archer: 0, heavy_cavalry: 0, siege_engine: 0,
  });
  const [feedback, setFeedback] = useState("");

  const player = snapshot.factions.find((faction) => !faction.aiControlled);
  const playerId = player?.id;
  const selectedCoordinates = selectedId?.startsWith("tile:")
    ? selectedId.slice(5).split(",").map(Number) : null;
  const selectedTerritory = selectedCoordinates?.length === 2
    ? snapshot.territories.find((territory) =>
      territory.position.x === selectedCoordinates[0] && territory.position.y === selectedCoordinates[1])
    : undefined;
  const selectedTileText = selectedCoordinates
    ? `좌표 ${selectedCoordinates[0]}, ${selectedCoordinates[1]}`
    : "지도에서 타일을 선택하세요.";
  const coronation = useMemo(() => {
    if (!player || player.isKing) return null;
    try { return checkCoronationEligibility(snapshot, player.id); } catch { return null; }
  }, [snapshot, player]);

  const runCommand = (command: Command, success: string) => {
    const core = runtime.state.getSnapshot().core;
    if (!core) return;
    const result = core.dispatch(command);
    setFeedback(result.ok ? success : result.detail ?? "명령을 처리하지 못했습니다.");
  };

  const submitBuilding = () => {
    if (!playerId || !player) return;
    const queueId = `ui-building-${playerId}-${buildingType}-${Math.floor(snapshot.elapsedSeconds)}-${(player.buildings?.[buildingType] ?? 0)}-${player.queues.buildings.length}`;
    runCommand({ type: "EnqueueBuilding", factionId: playerId, buildingType, queueId }, `${BUILDING_DEFINITIONS[buildingType].name} 건설 대기열에 추가했습니다.`);
  };
  const submitTraining = () => {
    if (!playerId) return;
    const queueId = `ui-training-${playerId}-${unitType}-${Math.floor(snapshot.elapsedSeconds)}-${player?.queues.units.length}`;
    runCommand({ type: "EnqueueUnitTraining", factionId: playerId, unitType, quantity, queueId }, `${UNIT_DEFINITIONS[unitType].name} ${quantity}명 훈련을 시작했습니다.`);
  };
  const submitMarch = () => {
    if (!playerId || !selectedTerritory) return;
    const total = Object.values(marchUnits).reduce((sum, value) => sum + value, 0);
    if (total < 1) { setFeedback("출정할 병력을 1명 이상 지정하세요."); return; }
    const marchId = `ui-march-${playerId}-${selectedTerritory.id}-${Math.floor(snapshot.elapsedSeconds)}-${snapshot.marches.length}`;
    runCommand({ type: "DispatchMarch", factionId: playerId, targetTerritoryId: selectedTerritory.id, units: marchUnits, marchId }, `${selectedTerritory.id} 방향으로 출정했습니다.`);
  };

  const tabs: { id: PanelTab; label: string }[] = [
    { id: "economy", label: "내정" }, { id: "army", label: "병영" },
    { id: "legacy", label: "유산" }, { id: "realm", label: "통치" },
    { id: "chronicle", label: "연대기" },
  ];

  if (!player) return <aside className="hud-side"><h2>세력 정보 없음</h2></aside>;

  return (
    <aside className="hud-side">
      <div className="hud-side-heading">
        <div><span className="hud-eyebrow">왕국 관리</span><h2>{player.name}{player.isKing ? " · 왕국" : ""}</h2></div>
        <span className="hud-territory-count">{snapshot.territories.filter((item) => item.ownerFactionId === player.id).length} 거점</span>
      </div>
      <nav className="hud-tabs" aria-label="관리 패널">
        {tabs.map((item) => <button key={item.id} type="button" className={tab === item.id ? "is-selected" : ""}
          aria-pressed={tab === item.id} onClick={() => { setTab(item.id); setFeedback(""); }}>{item.label}</button>)}
      </nav>
      <div className="hud-panel-content">
        {tab === "economy" && (
          <section>
            <h3>건물 건설</h3>
            <label className="hud-field">건물 종류
              <select value={buildingType} onChange={(event) => setBuildingType(event.target.value as BuildingType)}>
                {BUILDINGS.map((id) => <option key={id} value={id}>{BUILDING_DEFINITIONS[id].name} (Lv.{player.buildings?.[id] ?? 0})</option>)}
              </select>
            </label>
            <p className="hud-cost">{formatCost(BUILDING_QUEUE_RULES[buildingType]((player.buildings?.[buildingType] ?? 0) + 1).cost)}</p>
            <p className="hud-muted">예상 건설 시간 {formatDuration(BUILDING_QUEUE_RULES[buildingType]((player.buildings?.[buildingType] ?? 0) + 1).durationSeconds)}</p>
            <button type="button" className="hud-primary" onClick={submitBuilding}>건설 대기열 추가</button>
            <h3>건설 대기열</h3>
            {player.queues.buildings.length === 0 ? <p className="hud-muted">진행 중인 건설이 없습니다.</p> : (
              <ul className="hud-queue">{player.queues.buildings.map((entry) => <li key={entry.id}>
                <strong>{BUILDING_DEFINITIONS[entry.buildingType].name} Lv.{entry.targetLevel}</strong>
                <span>{formatDuration(entry.remainingSeconds)} 남음</span>
              </li>)}</ul>
            )}
          </section>
        )}
        {tab === "army" && (
          <section>
            <h3>병력 훈련</h3>
            <label className="hud-field">병종
              <select value={unitType} onChange={(event) => setUnitType(event.target.value as UnitType)}>
                {UNITS.map((id) => <option key={id} value={id}>{UNIT_DEFINITIONS[id].name}</option>)}
              </select>
            </label>
            <label className="hud-field">훈련 수량
              <input type="number" min="1" max="100" value={quantity} onChange={(event) => setQuantity(Math.max(1, Math.min(100, Number(event.target.value) || 1)))} />
            </label>
            <p className="hud-cost">{formatCost(Object.fromEntries(Object.entries(UNIT_QUEUE_RULES[unitType].cost).map(([key, value]) => [key, (value ?? 0) * quantity])) as Record<string, number>)}</p>
            <p className="hud-muted">예상 훈련 시간 {formatDuration(UNIT_QUEUE_RULES[unitType].durationSeconds * quantity)} · 병종별 건물 및 유산 해금 조건 적용</p>
            <button type="button" className="hud-primary" onClick={submitTraining}>훈련 시작</button>
            <h3>보유 병력</h3>
            <ul className="hud-stat-list">{UNIT_KEYS.map((id) => <li key={id}><span>{UNIT_DEFINITIONS[id].name}</span><strong>{player.units[id] ?? 0}</strong></li>)}</ul>
            <h3>훈련 대기열</h3>
            {player.queues.units.length === 0 ? <p className="hud-muted">진행 중인 훈련이 없습니다.</p> : (
              <ul className="hud-queue">{player.queues.units.map((entry) => <li key={entry.id}>
                <strong>{UNIT_DEFINITIONS[entry.unitType as UnitType]?.name ?? entry.unitType} × {entry.quantity}</strong>
                <span>{formatDuration(entry.remainingSeconds)} 남음</span>
              </li>)}</ul>
            )}
            <h3>선택 거점 출정</h3>
            <p className="hud-muted">{selectedTileText} {selectedTerritory ? `· ${selectedTerritory.id}` : ""}</p>
            {selectedTerritory && <p className="hud-muted">소유: {snapshot.factions.find((f) => f.id === selectedTerritory.ownerFactionId)?.name ?? "중립"}</p>}
            {UNIT_KEYS.map((id) => <label className="hud-number-row" key={id}>
              <span>{UNIT_DEFINITIONS[id].name} (보유 {player.units[id] ?? 0})</span>
              <input type="number" min="0" max={player.units[id] ?? 0} value={marchUnits[id]}
                onChange={(event) => setMarchUnits((current) => ({ ...current, [id]: Math.max(0, Math.min(player.units[id] ?? 0, Number(event.target.value) || 0)) }))} />
            </label>)}
            <button type="button" className="hud-primary" disabled={!selectedTerritory || selectedTerritory.kind === "capital"} onClick={submitMarch}>선택 거점으로 출정</button>
          </section>
        )}
        {tab === "legacy" && (
          <section>
            <h3>가문 유산</h3>
            <p className="hud-muted">계승한 유산은 Core 상태의 해금 단계 기준으로 표시합니다.</p>
            {Object.entries(player.legacyProgress.houseLegacyLevels).filter(([, level]) => (level ?? 0) > 0).length === 0
              ? <p className="hud-muted">계승한 가문 유산이 없습니다.</p>
              : <ul className="hud-queue">{Object.entries(player.legacyProgress.houseLegacyLevels).filter(([, level]) => (level ?? 0) > 0).map(([id, level]) =>
                <li key={id}><strong>{id.replace("house_", "가문 ")}</strong><span>정예화 Lv.{level}</span></li>)}</ul>}
            <h3>황실 유산</h3>
            {player.legacyProgress.imperialLegacyIds.length === 0 ? <p className="hud-muted">계승한 황실 유산이 없습니다.</p> :
              <ul className="hud-queue">{player.legacyProgress.imperialLegacyIds.map((id) => <li key={id}><strong>{id}</strong></li>)}</ul>}
            <h3>황실 유물 효과</h3>
            {player.relicEffects.length === 0 ? <p className="hud-muted">활성화된 유물 효과가 없습니다.</p> :
              <ul className="hud-queue">{player.relicEffects.map((effect, index) => <li key={`${effect.type}-${index}`}><strong>{effect.type}</strong><span>{effect.value}</span></li>)}</ul>}
          </section>
        )}
        {tab === "realm" && (
          <section>
            <h3>왕 즉위</h3>
            {player.isKing ? <p className="hud-success">왕위에 올랐습니다.</p> : coronation ? (
              <>
                <p className="hud-muted">CORE SPEC v1.0 기준 즉위 요건</p>
                <ul className="hud-requirements">
                  {Object.entries(coronation.requirements).map(([key, requirement]) => {
                    const labels: Record<string, string> = { settlements: "거점", regionsControlled: "통제 권역", prestige: "명성", houseLegacies: "가문 유산", imperialLegacies: "황실 유산" };
                    const label = labels[key] ?? key;
                    const current = requirement.current;
                    const required = requirement.required;
                    return <li key={key}><span>{label}</span><strong className={requirement.met ? "is-met" : ""}>{String(current)} / {String(required)}</strong></li>;
                  })}
                </ul>
                <button type="button" className="hud-primary" disabled={!coronation.eligible}
                  onClick={() => runCommand({ type: "Coronate", factionId: player.id }, "즉위 의식이 완료되었습니다.")}>즉위 의식 진행</button>
              </>
            ) : <p className="hud-muted">즉위 조건을 계산할 수 없습니다.</p>}
            <h3>봉신 세력</h3>
            {(snapshot.vassalRelations ?? []).filter((relation) => relation.overlordFactionId === player.id).length === 0
              ? <p className="hud-muted">휘하 봉신이 없습니다.</p>
              : <ul className="hud-queue">{(snapshot.vassalRelations ?? []).filter((relation) => relation.overlordFactionId === player.id).map((relation) => {
                const faction = snapshot.factions.find((item) => item.id === relation.vassalFactionId);
                return <li key={relation.vassalFactionId}><strong>{faction?.name ?? relation.vassalFactionId}</strong><span>공납 {Math.round(relation.tributeRate * 100)}%</span></li>;
              })}</ul>}
            <h3>독립 세력 편입</h3>
            {snapshot.factions.filter((faction) => faction.id !== player.id && faction.aiControlled
              && !(snapshot.vassalRelations ?? []).some((relation) => relation.vassalFactionId === faction.id)).map((faction) => (
              <div className="hud-action-row" key={faction.id}><span>{faction.name}</span>
                <button type="button" disabled={!player.isKing} onClick={() => runCommand({
                  type: "EstablishVassalage", overlordFactionId: player.id, vassalFactionId: faction.id,
                }, `${faction.name} 세력을 봉신으로 편입했습니다.`)}>봉신 편입</button>
              </div>
            ))}
            <h3>합동 공격 명령</h3>
            <p className="hud-muted">{selectedTerritory ? selectedTerritory.id : "지도에서 적대 영토를 선택하세요."}</p>
            <button type="button" disabled={!player.isKing || !selectedTerritory || !snapshot.vassalRelations?.some((r) => r.overlordFactionId === player.id)}
              onClick={() => selectedTerritory && runCommand({ type: "RequestJointAttack", overlordFactionId: player.id, targetTerritoryId: selectedTerritory.id }, "봉신에게 합동 공격을 요청했습니다.")}>선택 영토 합동 공격 요청</button>
          </section>
        )}
        {tab === "chronicle" && (
          <section>
            <h3>전투 및 행군 기록</h3>
            {snapshot.victory && <div className="hud-victory"><strong>패권 정복 달성</strong><span>승리 세력: {snapshot.victory.winnerFactionId}</span><span>점령 거점: {snapshot.victory.summary.controlledTerritoryCount}</span></div>}
            <h4>진행 중인 행군</h4>
            {snapshot.marches.length === 0 ? <p className="hud-muted">진행 중인 행군이 없습니다.</p> :
              <ul className="hud-queue">{snapshot.marches.map((march) => <li key={march.id}>
                <strong>{snapshot.factions.find((f) => f.id === march.factionId)?.name ?? march.factionId}</strong>
                <span>{march.status === "outbound" ? "진격 중" : "귀환 중"} · {formatDuration(march.remainingSeconds)}</span>
                <span className="hud-muted" role="status">
                  보급: {march.supplyConnected === undefined ? "확인 대기" : march.supplyConnected ? "연결됨" : "단절"}
                  {march.supplyPenaltyActive ? " · 식량 부족으로 이동 속도 50% 감소" : ""}
                </span>
                {march.supplyPathTerritoryIds && march.supplyPathTerritoryIds.length > 0
                  && <span className="hud-muted">보급 경로 {march.supplyPathTerritoryIds.length}개 거점</span>}
              </li>)}</ul>}
            <h4>최근 전투 알림</h4>
            {runtime.state.getSnapshot().battleHistory.length === 0 ? <p className="hud-muted">새로운 전투 알림이 없습니다.</p> :
              <ul className="hud-queue">{runtime.state.getSnapshot().battleHistory.slice(-20).map((event) => <li key={event.marchId}>
                <strong>{event.territoryId}</strong><span>{event.winner === "attacker" ? "공격군 승리" : "방어군 승리"}{event.captured ? " · 점령" : ""}</span>
              </li>)}</ul>}
          </section>
        )}
      </div>
      {feedback && <p className="hud-feedback" role="status" aria-live="polite">{feedback}</p>}
      <div className="hud-selection-footer">
        <span>{selectedTileText}</span>
        <button type="button" onClick={() => { runtime.ui.set({ selectedId: null }); setFeedback(""); }}>선택 해제</button>
      </div>
    </aside>
  );
}
