import { Application, Container, Graphics, Text } from "pixi.js";
import type { GameStore } from "../../core";
import type { UiStore } from "../../ui-state/uiState";

export interface PixiHandle {
  destroy(): void;
}

// 지도 도메인 계약 전까지 지도는 자리표시자만 렌더링한다.
export function createPixiApp(host: HTMLElement, core: GameStore, ui: UiStore): PixiHandle {
  const app = new Application();
  let disposed = false;
  let initialized = false;
  let unsubscribeCore: (() => void) | null = null;
  let unsubscribeUi: (() => void) | null = null;

  const init = app.init({
    resizeTo: host,
    background: "#1b2433",
    antialias: false,
    autoDensity: true,
    resolution: window.devicePixelRatio || 1,
  }).then(() => {
    initialized = true;
    if (disposed) {
      app.destroy(true, { children: true });
      return;
    }
    host.appendChild(app.canvas);

    const layer = new Container();
    const bg = new Graphics();
    const title = new Text({ text: "ELDORIA · 월드 화면 준비 중", style: { fill: "#9fb3d1", fontSize: 20 } });
    const info = new Text({ text: "", style: { fill: "#c9d6ea", fontSize: 14 } });
    layer.addChild(bg, title, info);
    app.stage.addChild(layer);

    let dirty = true;
    let lastCore = core.getSnapshot();
    let lastUi = ui.getSnapshot();

    unsubscribeCore = core.subscribe(() => { dirty = true; });
    unsubscribeUi = ui.subscribe(() => { dirty = true; });

    const draw = () => {
      const { width, height } = app.screen;
      bg.clear().rect(0, 0, width, height).fill("#1b2433");
      title.position.set(Math.round(width / 2 - title.width / 2), Math.round(height / 2 - 30));
      lastCore = core.getSnapshot();
      lastUi = ui.getSnapshot();
      info.text = `게임 시간 ${Math.floor(lastCore.elapsedSeconds)}초 · 선택: ${lastUi.selectedId ?? "없음"}`;
      info.position.set(Math.round(width / 2 - info.width / 2), Math.round(height / 2 + 4));
    };

    app.ticker.add(() => {
      const nextCore = core.getSnapshot();
      const nextUi = ui.getSnapshot();
      if (dirty || nextCore !== lastCore || nextUi !== lastUi) {
        dirty = false;
        draw();
      }
    });
    app.renderer.on("resize", () => { dirty = true; });
  });

  void init;

  return {
    destroy() {
      disposed = true;
      unsubscribeCore?.();
      unsubscribeUi?.();
      unsubscribeCore = null;
      unsubscribeUi = null;
      if (initialized) app.destroy(true, { children: true });
    },
  };
}
