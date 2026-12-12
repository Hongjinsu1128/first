import { useUiState, useGameSnapshot } from "../hooks/useGame";
import { useRuntime } from "../../app/runtime/RuntimeContext";

const RESOURCE_LABELS = [
  ["wood", "목재"],
  ["stone", "석재"],
  ["iron", "철광"],
  ["food", "식량"],
  ["gold", "금화"],
] as const;

export function SidePanel() {
  const { ui } = useRuntime();
  const { selectedId } = useUiState();
  const snapshot = useGameSnapshot();
  const player = snapshot.factions.find((faction) => !faction.aiControlled);
  const ownedCount = player
    ? snapshot.territories.filter((territory) => territory.ownerFactionId === player.id).length
    : 0;

  return (
    <aside className="hud-side">
      <h2>상세 패널</h2>
      <p className="hud-note">지도 화면·건설·출정 UI는 후속 작업(Phase 5)입니다.</p>
      {player && (
        <>
          <h3>{player.name}</h3>
          <ul className="hud-list">
            {RESOURCE_LABELS.map(([key, label]) => (
              <li key={key}>{label}: {Math.floor(player.resources[key])}</li>
            ))}
          </ul>
          <p>보유 거점 {ownedCount}곳 · AI 세력 {snapshot.factions.length - 1}개</p>
        </>
      )}
      <p>{selectedId ? `선택 대상: ${selectedId}` : "선택된 대상 없음"}</p>
      <button type="button" onClick={() => ui.set({ selectedId: null })}>선택 해제</button>
    </aside>
  );
}
