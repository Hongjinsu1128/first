import { RESOURCE_DEFINITIONS } from "../../core";
import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useStoreSnapshot } from "../hooks/useStoreSnapshot";
import { useGameSnapshot } from "../hooks/useGame";

function formatGameTime(totalSeconds: number): string {
  const s = Math.floor(totalSeconds);
  const h = Math.floor(s / 3600);
  const m = Math.floor((s % 3600) / 60);
  return `${h}시간 ${String(m).padStart(2, "0")}분 ${String(s % 60).padStart(2, "0")}초`;
}

const RESOURCE_ORDER = ["wood", "stone", "iron", "food", "gold"] as const;

export function TopBar() {
  const runtime = useRuntime();
  const runtimeState = useStoreSnapshot(runtime.state);
  const snapshot = useGameSnapshot();
  const player = snapshot.factions.find((faction) => !faction.aiControlled);
  const saveLabel = runtimeState.saveStatus === "saving" ? "저장 중…"
    : runtimeState.saveStatus === "saved" ? "저장 완료"
      : runtimeState.saveStatus === "failed" ? "저장 실패" : "";

  return (
    <header className="hud-top">
      <div className="hud-brand"><strong>ELDORIA</strong><span>{player?.name ?? "세력 없음"}</span></div>
      <div className="hud-resource-bar" aria-label="보유 자원">
        {RESOURCE_ORDER.map((key) => (
          <div className="hud-resource" key={key} title={RESOURCE_DEFINITIONS[key].description}>
            <span>{RESOURCE_DEFINITIONS[key].name}</span>
            <strong>{Math.floor(player?.resources[key] ?? 0).toLocaleString("ko-KR")}</strong>
          </div>
        ))}
      </div>
      <span className="hud-spacer" />
      <span className="hud-game-time">⌛ {formatGameTime(snapshot.elapsedSeconds)}</span>
      <div className="hud-time-controls" aria-label="게임 시간 제어">
        <button type="button" onClick={() => runtime.setPaused(!runtimeState.paused)} aria-pressed={runtimeState.paused}>
          {runtimeState.paused ? "재개" : "일시정지"}
        </button>
        {[1, 5, 20].map((speed) => (
          <button key={speed} type="button" className={runtimeState.speed === speed ? "is-selected" : undefined}
            onClick={() => runtime.setSpeed(speed as 1 | 5 | 20)} aria-pressed={runtimeState.speed === speed}>
            {speed}x
          </button>
        ))}
      </div>
      {saveLabel && <span className="hud-save-status" role="status" aria-live="polite">{saveLabel}</span>}
      <button type="button" onClick={() => void runtime.save()} disabled={runtimeState.saveStatus === "saving"}>저장</button>
      {runtimeState.battleNotifications.length > 0 && (
        <section className="hud-battle-alert" role="alert" aria-live="assertive">
          <strong>{runtimeState.speed === 20 ? "전투 발생 — 20x 진행이 자동 일시정지되었습니다." : "전투 결과가 기록되었습니다."}</strong>
          <ul>{runtimeState.battleNotifications.map((event) => (
            <li key={event.marchId}>{event.territoryId}: {event.winner === "attacker" ? "공격군 승리" : "방어군 승리"}{event.captured ? " · 영토 점령" : ""}</li>
          ))}</ul>
          <button type="button" onClick={runtime.clearBattleNotifications}>알림 닫기</button>
        </section>
      )}
    </header>
  );
}
