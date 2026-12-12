import { useUiState } from "../hooks/useGame";
import { useRuntime } from "../../app/runtime/RuntimeContext";

export function SidePanel() {
  const { ui } = useRuntime();
  const { selectedId } = useUiState();

  return (
    <aside className="hud-side">
      <h2>상세 패널</h2>
      <p className="hud-note">지도·거점 시스템은 게임 규칙 확정 후 연결됩니다.</p>
      <p>{selectedId ? `선택 대상: ${selectedId}` : "선택된 대상 없음"}</p>
      <button type="button" onClick={() => ui.set({ selectedId: null })}>선택 해제</button>
    </aside>
  );
}
