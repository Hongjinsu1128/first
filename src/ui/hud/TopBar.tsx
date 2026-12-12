import { useRuntime } from "../../app/runtime/RuntimeContext";
import { useStoreSnapshot } from "../hooks/useStoreSnapshot";
import { useGameSnapshot } from "../hooks/useGame";

// 수동 시간 진행 단위(초). 실제 틱 간격·일시정지·배속은 설정집에서 미확정(OPEN)이므로 자동 스케줄러는 없다.
const MANUAL_ADVANCE_SECONDS = 60;

function formatGameTime(totalSeconds: number): string {
  const s = Math.floor(totalSeconds);
  const h = Math.floor(s / 3600);
  const m = Math.floor((s % 3600) / 60);
  return `${h}시간 ${String(m).padStart(2, "0")}분 ${String(s % 60).padStart(2, "0")}초`;
}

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
      <span>게임 시간 {formatGameTime(snapshot.elapsedSeconds)}</span>
      <button type="button" onClick={() => runtimeState.core?.dispatch({ type: "AdvanceTick", dtSeconds: MANUAL_ADVANCE_SECONDS })}>
        +{MANUAL_ADVANCE_SECONDS}초 진행 (수동)
      </button>
      <span className="hud-note" role="status" aria-live="polite">{saveLabel}</span>
      <button type="button" onClick={() => void runtime.save()} disabled={runtimeState.saveStatus === "saving"}>
        저장
      </button>
    </header>
  );
}
