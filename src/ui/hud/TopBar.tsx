import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useStoreSnapshot } from "../hooks/useStoreSnapshot";
import { useGameSnapshot } from "../hooks/useGame";

export function TopBar() {
  const runtime = useRuntime();
  const runtimeState = useStoreSnapshot(runtime.state);
  const snapshot = useGameSnapshot();

  const saveLabel = runtimeState.saveStatus === "saving"
    ? "저장 중…"
    : runtimeState.saveStatus === "saved"
      ? "저장 완료"
      : runtimeState.saveStatus === "failed"
        ? "저장 실패"
        : "저장";

  return (
    <header className="hud-top">
      <strong>ELDORIA</strong>
      <span className="hud-note">초기 플레이 기반</span>
      <span className="hud-spacer" />
      <span>진행 단계 {snapshot.tick}</span>
      <span className="hud-note" role="status" aria-live="polite">{saveLabel}</span>
      <button type="button" onClick={() => void runtime.save()} disabled={runtimeState.saveStatus === "saving"}>
        저장
      </button>
    </header>
  );
}
