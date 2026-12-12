import { useGameSnapshot } from '../hooks/useGame';

export function TopBar() {
  const snapshot = useGameSnapshot();
  return (
    <header className="hud-top">
      <strong>ELDORIA</strong>
      <span className="hud-note">앱 셸 · 자원/틱 표시는 Core 스냅샷 정의 확정 후</span>
      <span className="hud-spacer" />
      <span className="hud-mock">MOCK 스냅샷 #{snapshot.pulse}</span>
    </header>
  );
}
