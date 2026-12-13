import { BUILDING_DEFINITIONS, RESOURCE_DEFINITIONS, type BuildingType } from "../../core";
import { calculateEconomyRates, RESOURCE_PRODUCTION_PER_LEVEL } from "../../core";
import { useGameSnapshot } from "../hooks/useGame";

const RESOURCE_SITES: { building: BuildingType; icon: string }[] = [
  { building: "lumber_mill", icon: "🌲" },
  { building: "quarry", icon: "⛰️" },
  { building: "iron_mine", icon: "⚒️" },
  { building: "farm", icon: "🌾" },
  { building: "trading_post", icon: "🪙" },
];

const TOWN_BUILDINGS: { building: BuildingType; icon: string; slot: string }[] = [
  { building: "barracks", icon: "⚔️", slot: "barracks" },
  { building: "stable", icon: "🐎", slot: "stable" },
  { building: "siege_workshop", icon: "🛠️", slot: "workshop" },
  { building: "wall", icon: "🧱", slot: "wall" },
  { building: "legacy_hall", icon: "🏛️", slot: "legacy" },
];

function number(value: number): string {
  return new Intl.NumberFormat("ko-KR", { maximumFractionDigits: 1 }).format(value);
}

export function VillageView({ selectedBuilding, onSelectBuilding }: {
  selectedBuilding: BuildingType;
  onSelectBuilding: (building: BuildingType) => void;
}) {
  const snapshot = useGameSnapshot();
  const player = snapshot.factions.find((faction) => !faction.aiControlled);
  if (!player) return <section className="village-view"><p>통치 세력을 찾을 수 없습니다.</p></section>;
  const rates = calculateEconomyRates(snapshot)[player.id];

  return (
    <section className="village-view" aria-label="마을 중심 화면">
      <div className="village-view-heading">
        <div><span className="village-eyebrow">YOUR DOMAIN</span><h1>{player.name}의 영지</h1></div>
        <span className="village-population">왕국 중심지 · 수도</span>
      </div>
      <div className="village-layout">
        <section className="village-production" aria-label="생산지">
          <header><span>RESOURCE FIELDS</span><h2>생산지</h2><p>자원 생산 시설</p></header>
          <div className="village-site-list">
            {RESOURCE_SITES.map(({ building, icon }) => {
              const level = player.buildings?.[building] ?? 0;
              const resource = BUILDING_DEFINITIONS[building].produces!;
              const multiplier = player.relicEffects.filter((effect) => effect.type === "resource_production").reduce((value, effect) => value * (1 + Math.max(0, effect.value)), 1);\n              const rate = level * (RESOURCE_PRODUCTION_PER_LEVEL[building] ?? 0) * multiplier;
              const base = RESOURCE_PRODUCTION_PER_LEVEL[building] ?? 0;
              return (
                <button type="button" key={building}
                  className={selectedBuilding === building ? "village-site is-selected" : "village-site"}
                  onClick={() => onSelectBuilding(building)}>
                  <span className="village-site-art" aria-hidden="true">{icon}</span>
                  <span className="village-site-copy"><strong>{BUILDING_DEFINITIONS[building].name}</strong><small>Lv. {level} · {RESOURCE_DEFINITIONS[resource].name}</small></span>
                  <span className="village-site-rate"><strong>+{number(rate)}</strong><small>/시간</small></span>
                </button>
              );
            })}
          </div>
          <div className="village-production-total"><span>시간당 순증감</span><strong>목재 {rates.wood >= 0 ? "+" : ""}{number(rates.wood)} · 석재 {rates.stone >= 0 ? "+" : ""}{number(rates.stone)} · 철 {rates.iron >= 0 ? "+" : ""}{number(rates.iron)} · 식량 {rates.food >= 0 ? "+" : ""}{number(rates.food)} · 금화 {rates.gold >= 0 ? "+" : ""}{number(rates.gold)}</strong></div>
        </section>

        <section className="village-town" aria-label="마을 건물">
          <div className="village-town-land">
            <div className="village-town-banner"><span>CAPITAL DISTRICT</span><strong>수도 중심 구역</strong></div>
            <div className="village-castle" aria-label="수도 성채">
              <span className="castle-flag">⚑</span><span className="castle-tower">🏰</span><strong>영주의 성</strong><small>수도 중심부</small>
            </div>
            {TOWN_BUILDINGS.map(({ building, icon, slot }) => {
              const level = player.buildings?.[building] ?? 0;
              return (
                <button type="button" key={building}
                  className={`village-building village-building-${slot}${selectedBuilding === building ? " is-selected" : ""}`}
                  onClick={() => onSelectBuilding(building)} aria-pressed={selectedBuilding === building}>
                  <span className="village-building-art" aria-hidden="true">{icon}</span>
                  <strong>{BUILDING_DEFINITIONS[building].name}</strong>
                  <small>Lv. {level}</small>
                </button>
              );
            })}
          </div>
          <footer className="village-town-legend"><span>건물을 선택하면 오른쪽 관리창에서 상세 정보와 건설을 확인할 수 있습니다.</span><span>건물 위치는 고정 배치</span></footer>
        </section>
      </div>
    </section>
  );
}
