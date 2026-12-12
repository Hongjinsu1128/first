import { useRuntime } from '../../app/runtime/RuntimeContext';
import { MOCK_PULSE } from '../../app/runtime/coreSeam';
import { useGameSnapshot, useUiState } from '../hooks/useGame';

export function SidePanel() {
  const { core, ui } = useRuntime();
  const snapshot = useGameSnapshot();
  const { selectedId } = useUiState();
  const selected = snapshot.sites.find((s) => s.id === selectedId) ?? null;

  return (
    <aside className="hud-side">
      <h2>상세 패널</h2>
      <p className="hud-note">선택은 ui-state(표현 상태)이며 Pixi와 공유됩니다.</p>
      <ul className="hud-list">
        {snapshot.sites.map((site) => (
          <li key={site.id}>
            <button
              type="button"
              aria-pressed={site.id === selectedId}
              onClick={() => ui.set({ selectedId: site.id === selectedId ? null : site.id })}
            >
              {site.label}
            </button>
          </li>
        ))}
      </ul>
      <p>{selected ? `선택됨: ${selected.label}` : '선택 없음'}</p>
      <hr />
      <p className="hud-note">개발용(mock): 같은 Store 인스턴스를 React와 Pixi가 구독하는지 확인</p>
      <button type="button" onClick={() => core.dispatch(MOCK_PULSE)}>
        mock 상태 변경
      </button>
    </aside>
  );
}
