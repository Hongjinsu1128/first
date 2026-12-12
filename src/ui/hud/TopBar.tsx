import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useGameSnapshot } from "../hooks/useGame";

export function TopBar() {
  const { save } = useRuntime();
  const snapshot = useGameSnapshot();

  return (
    <header className="hud-top">
      <strong>ELDORIA</strong>
      <span className="hud-note">초기 플레이 기반</span>
      <span className="hud-spacer" />
      <span>진행 단계 {snapshot.tick}</span>
      <button type="button" onClick={() => void save()}>저장</button>
    </header>
  );
}
