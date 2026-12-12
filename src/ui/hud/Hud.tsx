import { GameCanvas } from '../../rendering/pixi/GameCanvas';
import { SidePanel } from './SidePanel';
import { TopBar } from './TopBar';

// 레이아웃: 상단 바 / 중앙 지도 영역(Pixi) / 우측 패널. HUD는 캔버스 위에 겹치지 않는다.
export function Hud() {
  return (
    <div className="hud-root">
      <TopBar />
      <main className="hud-map">
        <GameCanvas />
      </main>
      <SidePanel />
    </div>
  );
}
