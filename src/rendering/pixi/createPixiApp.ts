import { Application, Container, Graphics, Rectangle, Text } from "pixi.js";
import { generateWorld, type TerrainType } from "../../core/worldGen";
import type { GameStore } from "../../core";
import type { UiStore } from "../../ui-state/uiState";

export interface PixiHandle {
  destroy(): void;
}

const TILE_SIZE = 24;
const TERRAIN_COLORS: Record<TerrainType, number> = {
  snowfield: 0xdce8e8,
  tundra: 0xb9c9c2,
  coast: 0xd8c58d,
  jungle: 0x668b62,
  forest: 0x47724f,
  highland: 0x8b8870,
  desert: 0xc99b62,
  volcanic: 0x986b55,
};
const ZONE_LABELS = { north: "북부 설원", south: "남부 해안", west: "서부 삼림·고원", east: "동부 사막·화산" } as const;
const FACTION_COLORS = [0xd85d52, 0x5b8bd9, 0xd4a84e, 0x9a72c7, 0x4ca69a, 0xc477a0, 0x8caa58];

function factionColor(factionId: string): number {
  if (factionId === "player") return 0xf4e6a2;
  let hash = 0;
  for (const char of factionId) hash = (hash * 31 + char.charCodeAt(0)) >>> 0;
  return FACTION_COLORS[hash % FACTION_COLORS.length];
}

function tileKey(x: number, y: number): string {
  return `${x},${y}`;
}

export function createPixiApp(host: HTMLElement, core: GameStore, ui: UiStore): PixiHandle {
  const app = new Application();
  let disposed = false;
  let initialized = false;
  let unsubscribeCore: (() => void) | null = null;
  let unsubscribeUi: (() => void) | null = null;
  let removeCanvasListeners: (() => void) | null = null;

  const init = app.init({
    resizeTo: host,
    background: "#17232c",
    antialias: true,
    autoDensity: true,
    resolution: window.devicePixelRatio || 1,
  }).then(() => {
    initialized = true;
    if (disposed) {
      app.destroy(true, { children: true });
      return;
    }
    host.appendChild(app.canvas);

    const initialState = core.getSnapshot();
    const world = generateWorld(initialState.worldSeed);
    const worldLayer = new Container();
    const tileLayer = new Graphics();
    const routeLayer = new Graphics();
    const territoryLayer = new Graphics();
    const markerLayer = new Container();
    const interfaceLayer = new Container();
    const heading = new Text({ text: "ELDORIA · 대륙 지도", style: { fill: "#f2e8cf", fontSize: 18, fontWeight: "bold" } });
    const details = new Text({ text: "", style: { fill: "#f2e8cf", fontSize: 13, stroke: { color: "#17232c", width: 3 } } });
    const legend = new Text({
      text: "● 수도  ◆ 중립 마을  ▲ 고대 유적     휠: 확대/축소 · 드래그: 이동",
      style: { fill: "#e5dcc7", fontSize: 12, stroke: { color: "#17232c", width: 3 } },
    });
    interfaceLayer.addChild(heading, details, legend);
    worldLayer.addChild(tileLayer, routeLayer, territoryLayer, markerLayer);
    app.stage.addChild(worldLayer, interfaceLayer);

    const worldWidth = world.width * TILE_SIZE;
    const worldHeight = world.height * TILE_SIZE;
    const tileByPosition = new Map(world.tiles.map((tile) => [tileKey(tile.x, tile.y), tile]));
    let zoom = 1;
    let panX = 0;
    let panY = 0;
    let dirty = true;
    let lastCore = core.getSnapshot();
    let lastUi = ui.getSnapshot();
    let dragging = false;
    let dragMoved = false;
    let pointerStart = { x: 0, y: 0 };
    let panStart = { x: 0, y: 0 };

    const positionWorld = () => {
      worldLayer.position.set(panX, panY);
      worldLayer.scale.set(zoom);
    };

    const fitWorld = () => {
      const scale = Math.min((app.screen.width - 48) / worldWidth, (app.screen.height - 88) / worldHeight);
      zoom = Math.max(0.45, Math.min(1.35, scale));
      panX = (app.screen.width - worldWidth * zoom) / 2;
      panY = (app.screen.height - worldHeight * zoom) / 2 + 12;
      positionWorld();
    };

    const addMarker = (x: number, y: number, color: number, symbol: string, label: string) => {
      const marker = new Graphics();
      const centerX = x * TILE_SIZE + TILE_SIZE / 2;
      const centerY = y * TILE_SIZE + TILE_SIZE / 2;
      if (symbol === "capital") {
        marker.circle(centerX, centerY, 7).fill({ color }).stroke({ color: 0x20252a, width: 2 });
      } else if (symbol === "village") {
        marker.rect(centerX - 5, centerY - 5, 10, 10).fill({ color: 0xe8d5a5 }).stroke({ color: 0x4c4230, width: 1.5 });
      } else {
        marker.moveTo(centerX, centerY - 8).lineTo(centerX + 7, centerY + 6).lineTo(centerX - 7, centerY + 6).closePath()
          .fill({ color: 0x9f83c5 }).stroke({ color: 0x30243d, width: 1.5 });
      }
      markerLayer.addChild(marker);
      if (label) {
        const text = new Text({ text: label, style: { fill: "#fff4d8", fontSize: 9, stroke: { color: "#26312d", width: 2 } } });
        text.anchor.set(0.5, 0);
        text.position.set(centerX, centerY + 8);
        markerLayer.addChild(text);
      }
    };

    const draw = () => {
      const state = core.getSnapshot();
      const selection = ui.getSnapshot().selectedId;
      tileLayer.clear();
      routeLayer.clear();
      territoryLayer.clear();
      markerLayer.removeChildren().forEach((child) => child.destroy());

      for (const tile of world.tiles) {
        const x = tile.x * TILE_SIZE;
        const y = tile.y * TILE_SIZE;
        tileLayer.rect(x, y, TILE_SIZE, TILE_SIZE).fill(TERRAIN_COLORS[tile.terrain]);
        tileLayer.rect(x, y, TILE_SIZE, TILE_SIZE).stroke({ color: 0x52665c, alpha: 0.22, width: 0.55 });
      }

      for (const territory of state.territories) {
        const { x, y } = territory.position;
        const color = territory.ownerFactionId ? factionColor(territory.ownerFactionId) : 0x9b9b86;
        territoryLayer.rect(x * TILE_SIZE + 1, y * TILE_SIZE + 1, TILE_SIZE - 2, TILE_SIZE - 2)
          .fill({ color, alpha: territory.ownerFactionId ? 0.18 : 0.035 });
        if (territory.ownerFactionId) {
          territoryLayer.rect(x * TILE_SIZE + 1, y * TILE_SIZE + 1, TILE_SIZE - 2, TILE_SIZE - 2)
            .stroke({ color, alpha: 0.95, width: 2 });
        }
      }

      for (const march of state.marches) {
        const color = factionColor(march.factionId);
        const fromX = (march.origin.x + 0.5) * TILE_SIZE;
        const fromY = (march.origin.y + 0.5) * TILE_SIZE;
        const toX = (march.destination.x + 0.5) * TILE_SIZE;
        const toY = (march.destination.y + 0.5) * TILE_SIZE;
        routeLayer.moveTo(fromX, fromY).lineTo(toX, toY).stroke({ color, width: 2.5, alpha: 0.95 });
        routeLayer.circle(toX, toY, 3.5).fill({ color });
      }

      for (const territory of state.territories) {
        const faction = state.factions.find((item) => item.id === territory.ownerFactionId);
        if (territory.kind === "capital") addMarker(territory.position.x, territory.position.y, factionColor(territory.ownerFactionId ?? "player"), "capital", faction?.name ?? "");
        else if (territory.kind === "village") addMarker(territory.position.x, territory.position.y, 0xe8d5a5, "village", "");
        else if (territory.kind === "ruin") addMarker(territory.position.x, territory.position.y, 0x9f83c5, "ruin", "");
      }

      if (selection?.startsWith("tile:")) {
        const [x, y] = selection.slice(5).split(",").map(Number);
        if (Number.isInteger(x) && Number.isInteger(y) && tileByPosition.has(tileKey(x, y))) {
          territoryLayer.rect(x * TILE_SIZE + 1, y * TILE_SIZE + 1, TILE_SIZE - 2, TILE_SIZE - 2)
            .stroke({ color: 0xffffff, width: 3 });
          const tile = tileByPosition.get(tileKey(x, y))!;
          const territory = state.territories.find((item) => item.position.x === x && item.position.y === y);
          const zoneName = ZONE_LABELS[tile.climateZone];
          details.text = `선택 좌표 (${x}, ${y}) · ${zoneName} · ${tile.terrain}${territory ? ` · ${territory.id} / ${territory.ownerFactionId ?? "중립"}` : " · 미점유 타일"}`;
        } else {
          details.text = "타일을 선택하세요.";
        }
      } else {
        details.text = `게임 시간 ${Math.floor(state.elapsedSeconds)}초 · 영토 ${state.territories.filter((item) => item.ownerFactionId).length}개 · 행군 ${state.marches.length}개`;
      }

      heading.position.set(16, 14);
      details.position.set(16, 40);
      legend.position.set(16, app.screen.height - 28);
      lastCore = state;
      lastUi = ui.getSnapshot();
    };

    const screenToTile = (screenX: number, screenY: number) => {
      const localX = (screenX - panX) / zoom;
      const localY = (screenY - panY) / zoom;
      return { x: Math.floor(localX / TILE_SIZE), y: Math.floor(localY / TILE_SIZE) };
    };

    const onPointerDown = (event: PointerEvent) => {
      if (event.button !== 0) return;
      dragging = true;
      dragMoved = false;
      pointerStart = { x: event.clientX, y: event.clientY };
      panStart = { x: panX, y: panY };
      app.canvas.setPointerCapture(event.pointerId);
    };
    const onPointerMove = (event: PointerEvent) => {
      if (!dragging) return;
      const dx = event.clientX - pointerStart.x;
      const dy = event.clientY - pointerStart.y;
      if (Math.abs(dx) + Math.abs(dy) > 4) dragMoved = true;
      if (dragMoved) {
        panX = panStart.x + dx;
        panY = panStart.y + dy;
        positionWorld();
      }
    };
    const onPointerUp = (event: PointerEvent) => {
      if (!dragging) return;
      dragging = false;
      if (!dragMoved) {
        const bounds = app.canvas.getBoundingClientRect();
        const tile = screenToTile(event.clientX - bounds.left, event.clientY - bounds.top);
        if (tile.x >= 0 && tile.y >= 0 && tile.x < world.width && tile.y < world.height) {
          ui.set({ ...ui.getSnapshot(), selectedId: `tile:${tile.x},${tile.y}` });
        }
      }
    };
    const onWheel = (event: WheelEvent) => {
      event.preventDefault();
      const bounds = app.canvas.getBoundingClientRect();
      const pointerX = event.clientX - bounds.left;
      const pointerY = event.clientY - bounds.top;
      const oldZoom = zoom;
      zoom = Math.max(0.35, Math.min(2.8, zoom * (event.deltaY < 0 ? 1.12 : 0.89)));
      const worldX = (pointerX - panX) / oldZoom;
      const worldY = (pointerY - panY) / oldZoom;
      panX = pointerX - worldX * zoom;
      panY = pointerY - worldY * zoom;
      positionWorld();
    };

    app.canvas.addEventListener("pointerdown", onPointerDown);
    app.canvas.addEventListener("pointermove", onPointerMove);
    app.canvas.addEventListener("pointerup", onPointerUp);
    app.canvas.addEventListener("pointercancel", onPointerUp);
    app.canvas.addEventListener("wheel", onWheel, { passive: false });
    removeCanvasListeners = () => {
      app.canvas.removeEventListener("pointerdown", onPointerDown);
      app.canvas.removeEventListener("pointermove", onPointerMove);
      app.canvas.removeEventListener("pointerup", onPointerUp);
      app.canvas.removeEventListener("pointercancel", onPointerUp);
      app.canvas.removeEventListener("wheel", onWheel);
    };

    app.stage.eventMode = "static";
    app.stage.hitArea = new Rectangle(0, 0, app.screen.width, app.screen.height);
    fitWorld();

    let firstDraw = true;
    unsubscribeCore = core.subscribe(() => { dirty = true; });
    unsubscribeUi = ui.subscribe(() => { dirty = true; });
    app.ticker.add(() => {
      const nextCore = core.getSnapshot();
      const nextUi = ui.getSnapshot();
      if (dirty || firstDraw || nextCore !== lastCore || nextUi !== lastUi) {
        dirty = false;
        firstDraw = false;
        draw();
      }
    });
    app.renderer.on("resize", () => {
      app.stage.hitArea = new Rectangle(0, 0, app.screen.width, app.screen.height);
      fitWorld();
      dirty = true;
    });
  });

  void init;

  return {
    destroy() {
      disposed = true;
      unsubscribeCore?.();
      unsubscribeUi?.();
      removeCanvasListeners?.();
      unsubscribeCore = null;
      unsubscribeUi = null;
      removeCanvasListeners = null;
      if (initialized) app.destroy(true, { children: true });
    },
  };
}
