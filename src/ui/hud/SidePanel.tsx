import { useState } from "react";
import { BUILDING_DEFINITIONS, UNIT_DEFINITIONS } from "../../core/constants";
import type { BuildingType, UnitType } from "../../core/types";
import { useUiState, useGameSnapshot } from "../hooks/useGame";
import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useStoreSnapshot } from "../hooks/useStoreSnapshot";

const RESOURCES = [["wood","목재"],["stone","석재"],["iron","철광"],["food","식량"],["gold","금화"]] as const;
const BUILDINGS = Object.keys(BUILDING_DEFINITIONS) as BuildingType[];
const UNITS = Object.keys(UNIT_DEFINITIONS) as UnitType[];

export function SidePanel() {
  const runtime = useRuntime();
  const { selectedId } = useUiState();
  const runtimeState = useStoreSnapshot(runtime.state);
  const snapshot = useGameSnapshot();
  const [quantity, setQuantity] = useState(5);
  const [message, setMessage] = useState("");
  const player = snapshot.factions.find((faction) => !faction.aiControlled);
  if (!player || !runtimeState.core) return <aside className="hud-side"><h2>상세 패널</h2></aside>;

  const selectedPosition = selectedId?.startsWith("tile:") ? selectedId.slice(5).split(",").map(Number) : null;
  const selectedTerritory = selectedPosition && selectedPosition.length === 2 ? snapshot.territories.find(t => t.position.x === selectedPosition[0] && t.position.y === selectedPosition[1]) : undefined;
  const playerTerritories = snapshot.territories.filter(t => t.ownerFactionId === player.id).length;
  const targetFaction = selectedTerritory?.ownerFactionId ? snapshot.factions.find(f => f.id === selectedTerritory.ownerFactionId) : undefined;
  const run = (command: Parameters<typeof runtimeState.core.dispatch>[0]) => {
    const result = runtimeState.core!.dispatch(command);
    setMessage(result.ok ? "명령을 실행했습니다." : result.detail ?? "명령을 실행하지 못했습니다.");
  };
  const makeId = (prefix: string) => `${prefix}-${Date.now()}-${Math.floor(Math.random()*100000)}`;

  return (
    <aside className="hud-side">
      <h2>통치 및 명령</h2>
      <section className="hud-section"><h3>{player.name} {player.isKing ? "· 왕" : ""}</h3>
        <p>보유 영토 {playerTerritories}곳 · 진행 행군 {snapshot.marches.filter(m=>m.factionId===player.id).length}개</p>
        <ul className="hud-list">{RESOURCES.map(([key,label])=><li key={key}>{label}: {Math.floor(player.resources[key])}</li>)}</ul>
      </section>
      <section className="hud-section"><h3>내정 · 건설</h3>
        <div className="hud-action-list">{BUILDINGS.map(type=><button key={type} type="button" onClick={()=>run({type:"EnqueueBuilding",factionId:player.id,buildingType:type,queueId:makeId(type)})}>{BUILDING_DEFINITIONS[type].name} 건설 (Lv.{player.buildings?.[type]??0})</button>)}</div>
        <ul className="hud-list">{player.queues.buildings.map(q=><li key={q.id}>{BUILDING_DEFINITIONS[q.buildingType].name} Lv.{q.targetLevel} · {Math.ceil(q.remainingSeconds)}초</li>)}</ul>
      </section>
      <section className="hud-section"><h3>병영 · 병력</h3>
        <label>훈련 수량 <input type="number" min={1} max={1000} value={quantity} onChange={e=>setQuantity(Math.max(1,Math.min(1000,Number(e.target.value)||1)))}/></label>
        <div className="hud-action-list">{UNITS.map(type=><button key={type} type="button" onClick={()=>run({type:"EnqueueUnitTraining",factionId:player.id,unitType:type,quantity,queueId:makeId(type)})}>{UNIT_DEFINITIONS[type].name} 훈련 ({player.units[type]??0})</button>)}</div>
        <ul className="hud-list">{player.queues.units.map(q=><li key={q.id}>{q.unitType} ×{q.quantity} · {Math.ceil(q.remainingSeconds)}초</li>)}</ul>
      </section>
      <section className="hud-section"><h3>선택 영토 · 출정</h3>
        <p>{selectedTerritory ? `${selectedTerritory.id} · ${selectedTerritory.kind} · ${targetFaction?.name??"중립"}` : selectedId??"지도에서 타일을 선택하세요."}</p>
        {selectedTerritory && selectedTerritory.ownerFactionId !== player.id && <button type="button" onClick={()=>run({type:"DispatchMarch",factionId:player.id,marchId:makeId("player-march"),destination:selectedTerritory.position,units:{spearman:Math.min(10,player.units.spearman??0)}})} disabled={(player.units.spearman??0)<1}>창병 최대 10명 출정</button>}
        {selectedTerritory && targetFaction && targetFaction.id!==player.id && player.isKing && <><button type="button" onClick={()=>run({type:"EstablishVassalage",overlordFactionId:player.id,vassalFactionId:targetFaction.id})}>선택 세력 봉신 편입</button><button type="button" onClick={()=>run({type:"RequestJointAttack",overlordFactionId:player.id,targetTerritoryId:selectedTerritory.id})}>봉신 합동 공격 요청</button></>}
        <button type="button" onClick={()=>runtime.ui.set({selectedId:null})}>선택 해제</button>
      </section>
      <section className="hud-section"><h3>유산 · 왕위</h3>
        <p>가문 유산 {Object.values(player.legacyProgress.houseLegacyLevels).filter(v=>(v??0)>0).length}종 · 황실 유산 {player.legacyProgress.imperialLegacyIds.length}종</p>
        <button type="button" onClick={()=>run({type:"Coronate",factionId:player.id})} disabled={!!player.isKing}>왕 즉위 의식</button>
      </section>
      <section className="hud-section"><h3>전투 연대기</h3>
        {runtimeState.battleNotifications.length===0 ? <p className="hud-note">새 전투 기록이 없습니다.</p> : <ul className="hud-list">{runtimeState.battleNotifications.map((event,i)=><li key={event.marchId+i}>{event.territoryId}: {event.winner==="attacker"?"공격군 승리":"방어군 승리"}{event.captured?" · 점령":""}</li>)}</ul>}
        {runtimeState.battleNotifications.length>0 && <button type="button" onClick={runtime.clearBattleNotifications}>기록 확인</button>}
      </section>
      {snapshot.victory && <section className="hud-section"><h3>패권 달성</h3><p>{snapshot.victory.winnerFactionId} · {snapshot.victory.summary.controlledTerritoryCount}개 영토</p></section>}
      {message && <p className="hud-feedback" role="status">{message}</p>}
    </aside>
  );
}