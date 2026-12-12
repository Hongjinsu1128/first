import { Application, Container, Graphics, Text } from 'pixi.js';
import type { Runtime } from '../../app/runtime/runtime';

export interface PixiHandle {
  destroy(): void;
}

// Pixi는 React 렌더 밖에서 명령형으로 관리한다. React 컴포넌트는 생성/정리 경계만 가진다.
// 지도는 placeholder뿐이다: 좌표계·타일 구조·지도 데이터를 가정하지 않는다(격자 그리기 금지).
// 갱신: subscribe 콜백은 더티 표시만 하고, ticker에서 스냅샷 '참조'가 바뀐 때만 반영한다.
export function createPixiApp(host: HTMLElement, runtime: Runtime): PixiHandle {
  const app = new Application();
  let disposed = false;
  let initialized = false;
  let unsubscribeCore: (() => void) | null = null;
  let unsubscribeUi: (() => void) | null = null;

  const init = app
    .init({
      resizeTo: host,
      background: '#1b2433',
      antialias: false,
      autoDensity: true,
      resolution: window.devicePixelRatio || 1,
    })
    .then(() => {
      initialized = true;
      if (disposed) {
        app.destroy(true, { children: true });
        return;
      }
      host.appendChild(app.canvas);

      const layer = new Container();
      const bg = new Graphics();
      const title = new Text({ text: '지도 placeholder', style: { fill: '#9fb3d1', fontSize: 20 } });
      const info = new Text({ text: '', style: { fill: '#c9d6ea', fontSize: 14 } });
      layer.addChild(bg, title, info);
      app.stage.addChild(layer);

      let dirty = true;
      let lastCore = runtime.core.getSnapshot();
      let lastUi = runtime.ui.getSnapshot();
      unsubscribeCore = runtime.core.subscribe(() => {
        dirty = true;
      });
      unsubscribeUi = runtime.ui.subscribe(() => {
        dirty = true;
      });

      const draw = () => {
        const { width, height } = app.screen;
        bg.clear().rect(0, 0, width, height).fill('#1b2433');
        title.position.set(Math.round(width / 2 - title.width / 2), Math.round(height / 2 - 30));
        lastCore = runtime.core.getSnapshot();
        lastUi = runtime.ui.getSnapshot();
        info.text = `MOCK 스냅샷 #${lastCore.pulse} · 선택: ${lastUi.selectedId ?? '없음'}`;
        info.position.set(Math.round(width / 2 - info.width / 2), Math.round(height / 2 + 4));
      };

      app.ticker.add(() => {
        const core = runtime.core.getSnapshot();
        const ui = runtime.ui.getSnapshot();
        if (dirty || core !== lastCore || ui !== lastUi) {
          dirty = false;
          draw();
        }
      });
      app.renderer.on('resize', () => {
        dirty = true;
      });
    });

  void init;

  return {
    destroy() {
      disposed = true;
      unsubscribeCore?.();
      unsubscribeUi?.();
      unsubscribeCore = null;
      unsubscribeUi = null;
      // 초기화가 아직 끝나지 않았다면 init 완료 콜백이 destroy를 수행한다.
      if (initialized) app.destroy(true, { children: true });
    },
  };
}
