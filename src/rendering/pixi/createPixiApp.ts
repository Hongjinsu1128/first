import { Application, Assets, Container, Graphics, Rectangle, Sprite, Text } from "pixi.js";
import initialMapUrl from "../../../docs/assets/map.png";
import type { TerrainType } from "../../core/worldGen";
import type { GameStore } from "../../core";
import type { UiStore } from "../../ui-state/uiState";

export interface PixiHandle {
  destroy(): void;
}

const TILE_SIZE = 24;
const MIN_ZOOM = 0.12;
const ISO_ANGLE = Math.PI / 4;
const ISO_VERTICAL_SCALE = 0.58;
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
  }).then(async () => {
    initialized = true;
    if (disposed) {
      app.destroy(true, { children: true });
      return;
    }
    const mapTexture = await Assets.load(initialMapUrl);
    app.canvas.dataset.mapArtwork = "loaded";
    app.canvas.dataset.mapProjection = "isometric";
    app.canvas.dataset.mapAngleDegrees = "45";
    app.canvas.dataset.mapArtworkProjection = "diamond-aligned";
    host.appendChild(app.canvas);
    app.canvas.tabIndex = 0;
    app.canvas.setAttribute("role", "application");
    app.canvas.setAttribute("aria-label", "엘도리아 대륙 지도. 방향키로 타일 선택, 드래그로 지도 이동, 휠로 확대·축소할 수 있습니다.");
    app.canvas.setAttribute("aria-keyshortcuts", "ArrowUp ArrowDown ArrowLeft ArrowRight Home End");

    const initialState = core.getSnapshot();
    const worldWidthTiles = initialState.worldWidth;
    const worldHeightTiles = initialState.worldHeight;
    app.canvas.dataset.worldWidth = String(worldWidthTiles);
    app.canvas.dataset.worldHeight = String(worldHeightTiles);
    app.canvas.dataset.worldTileCount = String(initialState.worldTiles.length);
    const cameraLayer = new Container();
    const worldLayer = new Container();
    const tileLayer = new Graphics();
    const routeLayer = new Graphics();
    const supplyLayer = new Graphics();
    const territoryLayer = new Graphics();
    const terrainDetailLayer = new Graphics();
    const markerLayer = new Container();
    const interfaceLayer = new Container();
    const heading = new Text({ text: "ELDORIA · 대륙 지도", style: { fill: "#f2e8cf", fontSize: 18, fontWeight: "bold" } });
    const details = new Text({ text: "", style: { fill: "#f2e8cf", fontSize: 13, stroke: { color: "#17232c", width: 3 } } });
    const legend = new Text({
      text: "색상: 타일 통제 세력 · 청록선: 보급 경로 · 선: 행군 경로 · 수도/마을/유적 · 휠: 확대/축소 · 드래그: 이동",
      style: { fill: "#e5dcc7", fontSize: 12, stroke: { color: "#17232c", width: 3 } },
    });
    interfaceLayer.addChild(heading, details, legend);
    worldLayer.rotation = ISO_ANGLE;
    cameraLayer.addChild(worldLayer);
    app.stage.addChild(cameraLayer, interfaceLayer);

    const worldWidth = worldWidthTiles * TILE_SIZE;
    const worldHeight = worldHeightTiles * TILE_SIZE;
    const projectedWidth = (worldWidth + worldHeight) * Math.SQRT1_2;
    const mapBackground = new Sprite(mapTexture);
    // The source artwork already contains a diamond-shaped continent. Keep its
    // orientation upright and scale its square canvas to the projected world
    // bounds; rotating it with the tile grid would turn the continent sideways.
    mapBackground.width = projectedWidth;
    mapBackground.height = projectedWidth;
    mapBackground.position.set(-projectedWidth / 2, -projectedWidth / 2);
    mapBackground.eventMode = "none";
    worldLayer.pivot.set(worldWidth / 2, worldHeight / 2);
    cameraLayer.addChildAt(mapBackground, 0);
    worldLayer.addChild(tileLayer, terrainDetailLayer, territoryLayer, supplyLayer, routeLayer, markerLayer);
    const tileByPosition = new Map(initialState.worldTiles.map((tile) => [tileKey(tile.x, tile.y), tile]));
    let lastTerrainTiles: typeof initialState.worldTiles | null = null;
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
      cameraLayer.position.set(app.screen.width / 2 + panX, app.screen.height / 2 + panY);
      cameraLayer.scale.set(zoom, zoom * ISO_VERTICAL_SCALE);
    };

    const fitWorld = () => {
      const projectedWidth = (worldWidth + worldHeight) * Math.SQRT1_2;
      const projectedHeight = projectedWidth * ISO_VERTICAL_SCALE;
      const scale = Math.min((app.screen.width - 48) / projectedWidth, (app.screen.height - 88) / projectedHeight);
      zoom = Math.max(MIN_ZOOM, Math.min(1.35, scale));
      panX = 0;
      panY = 0;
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
        text.rotation = -ISO_ANGLE;
        text.scale.set(1, 1 / ISO_VERTICAL_SCALE);
        text.position.set(centerX, centerY + 8);
        markerLayer.addChild(text);
      }
    };

    const draw = () => {
      const state = core.getSnapshot();
      const selection = ui.getSnapshot().selectedId;
      routeLayer.clear();
      supplyLayer.clear();
      territoryLayer.clear();
      markerLayer.removeChildren().forEach((child) => child.destroy());

      const tileStateByPosition = new Map(state.worldTiles.map((tile) => [tileKey(tile.x, tile.y), tile]));
      if (state.worldTiles !== lastTerrainTiles) {
        tileLayer.clear();
        terrainDetailLayer.clear();
        for (const tile of state.worldTiles) {
        const x = tile.x * TILE_SIZE;
        const y = tile.y * TILE_SIZE;
        tileLayer.rect(x + 1, y + 3, TILE_SIZE - 2, TILE_SIZE - 2).fill({ color: 0x101b1a, alpha: 0.24 });
        tileLayer.rect(x + 1, y + 1, TILE_SIZE - 2, TILE_SIZE - 2).fill({ color: TERRAIN_COLORS[tile.terrain], alpha: 0.18 });
        tileLayer.rect(x + 1, y + 1, TILE_SIZE - 2, TILE_SIZE - 2).stroke({ color: 0x263a31, alpha: 0.7, width: 0.7 });

        // Lightweight terrain glyphs make each biome readable at the 60x60 scale.
        // They are deterministic and presentation-only: no world or movement rules change.
        const variant = (tile.x * 17 + tile.y * 31) % 3;
        const detail = (color: number, alpha = 0.72, width = 1.25) =>
          terrainDetailLayer.stroke({ color, alpha, width, cap: "round", join: "round" });
        if (tile.terrain === "forest" || tile.terrain === "jungle") {
          const canopy = tile.terrain === "forest" ? 0x244d35 : 0x315d3b;
          for (let tree = 0; tree < 2; tree += 1) {
            const tx = x + 7 + tree * 9 + (variant === tree ? 2 : 0);
            const ty = y + 7 + (tree === 1 ? 3 : 0);
            terrainDetailLayer.moveTo(tx, ty + 8).lineTo(tx + 4, ty).lineTo(tx + 8, ty + 8).closePath()
              .fill({ color: canopy, alpha: 0.78 });
            terrainDetailLayer.rect(tx + 3, ty + 7, 2, 3).fill({ color: 0x72583a, alpha: 0.8 });
          }
        } else if (tile.terrain === "highland") {
          terrainDetailLayer.moveTo(x + 3, y + 17).lineTo(x + 9, y + 7).lineTo(x + 14, y + 14)
            .lineTo(x + 19, y + 5).lineTo(x + 22, y + 17);
          detail(0x5d5a49, 0.8, 1.6);
          terrainDetailLayer.moveTo(x + 7, y + 17).lineTo(x + 10, y + 12).lineTo(x + 13, y + 17);
          detail(0xd2c6a7, 0.55, 1);
        } else if (tile.terrain === "desert") {
          const offset = variant * 2;
          terrainDetailLayer.moveTo(x + 3, y + 10 + offset).lineTo(x + 8, y + 8 + offset)
            .lineTo(x + 14, y + 10 + offset).lineTo(x + 21, y + 8 + offset);
          detail(0x8d633d, 0.65, 1.1);
          terrainDetailLayer.moveTo(x + 4, y + 18).lineTo(x + 10, y + 16).lineTo(x + 17, y + 18).lineTo(x + 21, y + 16);
          detail(0xf0d39a, 0.7, 1);
        } else if (tile.terrain === "coast") {
          for (let wave = 0; wave < 2; wave += 1) {
            const wy = y + 8 + wave * 8 + variant;
            terrainDetailLayer.moveTo(x + 3, wy).lineTo(x + 8, wy - 2).lineTo(x + 13, wy)
              .lineTo(x + 18, wy - 2).lineTo(x + 21, wy);
          }
          detail(0x6e9b9b, 0.8, 1.15);
        } else if (tile.terrain === "snowfield") {
          const cx = x + 12, cy = y + 12;
          terrainDetailLayer.moveTo(cx - 5, cy).lineTo(cx + 5, cy).moveTo(cx, cy - 5).lineTo(cx, cy + 5)
            .moveTo(cx - 3.5, cy - 3.5).lineTo(cx + 3.5, cy + 3.5)
            .moveTo(cx + 3.5, cy - 3.5).lineTo(cx - 3.5, cy + 3.5);
          detail(0x718e9a, 0.65, 1);
        } else if (tile.terrain === "tundra") {
          terrainDetailLayer.circle(x + 7 + variant * 2, y + 16, 2).fill({ color: 0x71877d, alpha: 0.7 });
          terrainDetailLayer.circle(x + 17, y + 8 + variant, 1.5).fill({ color: 0xe0e7d9, alpha: 0.85 });
          terrainDetailLayer.moveTo(x + 4, y + 20).lineTo(x + 10, y + 19).lineTo(x + 14, y + 20);
          detail(0x7d9188, 0.55, 1);
        } else if (tile.terrain === "volcanic") {
          terrainDetailLayer.moveTo(x + 5, y + 4).lineTo(x + 9, y + 10).lineTo(x + 7, y + 16)
            .moveTo(x + 9, y + 10).lineTo(x + 15, y + 8).lineTo(x + 19, y + 13);
          detail(0x553d38, 0.85, 1.4);
          terrainDetailLayer.circle(x + 17, y + 19, 1.8).fill({ color: 0xd46b43, alpha: 0.8 });
        }
        }
        lastTerrainTiles = state.worldTiles;
      }

      const drawBoundary = (x1: number, y1: number, x2: number, y2: number, color: number) => {
        territoryLayer.moveTo(x1, y1).lineTo(x2, y2).stroke({ color, alpha: 0.95, width: 1.5 });
      };
      for (const tile of state.worldTiles) {
        if (!tile.ownerFactionId) continue;
        const x = tile.x * TILE_SIZE;
        const y = tile.y * TILE_SIZE;
        const color = factionColor(tile.ownerFactionId);
        territoryLayer.rect(x + 1, y + 1, TILE_SIZE - 2, TILE_SIZE - 2).fill({ color, alpha: 0.2 });
        const edges = [
          { dx: 0, dy: -1, x1: x, y1: y, x2: x + TILE_SIZE, y2: y },
          { dx: -1, dy: 0, x1: x, y1: y, x2: x, y2: y + TILE_SIZE },
          { dx: 1, dy: 0, x1: x + TILE_SIZE, y1: y, x2: x + TILE_SIZE, y2: y + TILE_SIZE },
          { dx: 0, dy: 1, x1: x, y1: y + TILE_SIZE, x2: x + TILE_SIZE, y2: y + TILE_SIZE },
        ];
        for (const edge of edges) {
          const neighbor = tileStateByPosition.get(tileKey(tile.x + edge.dx, tile.y + edge.dy));
          if (neighbor?.ownerFactionId !== tile.ownerFactionId) {
            drawBoundary(edge.x1, edge.y1, edge.x2, edge.y2, color);
          }
        }
      }

      for (const march of state.marches) {
        const color = factionColor(march.factionId);
        const supplyKeys = march.supplyConnected ? march.supplyPathTileKeys ?? [] : [];
        if (supplyKeys.length > 1) {
          const points = supplyKeys.map((key) => key.split(",").map(Number));
          supplyLayer.moveTo((points[0][0] + 0.5) * TILE_SIZE, (points[0][1] + 0.5) * TILE_SIZE);
          for (const point of points.slice(1)) supplyLayer.lineTo((point[0] + 0.5) * TILE_SIZE, (point[1] + 0.5) * TILE_SIZE);
          supplyLayer.stroke({ color: 0x54d6c2, width: 5, alpha: 0.45 });
        }
        const pathKeys = march.pathTileKeys ?? [];
        if (pathKeys.length > 1) {
          const points = pathKeys.map((key) => key.split(",").map(Number));
          routeLayer.moveTo((points[0][0] + 0.5) * TILE_SIZE, (points[0][1] + 0.5) * TILE_SIZE);
          for (const point of points.slice(1)) routeLayer.lineTo((point[0] + 0.5) * TILE_SIZE, (point[1] + 0.5) * TILE_SIZE);
        } else {
          routeLayer.moveTo((march.origin.x + 0.5) * TILE_SIZE, (march.origin.y + 0.5) * TILE_SIZE)
            .lineTo((march.destination.x + 0.5) * TILE_SIZE, (march.destination.y + 0.5) * TILE_SIZE);
        }
        routeLayer.stroke({ color, width: 2.5, alpha: 0.95 });
        routeLayer.circle((march.destination.x + 0.5) * TILE_SIZE, (march.destination.y + 0.5) * TILE_SIZE, 3.5).fill({ color });
      }

      // Crisp outer frame: the complete 60x60 tile field projects to a diamond.
      territoryLayer.moveTo(0, 0)
        .lineTo(worldWidth, 0)
        .lineTo(worldWidth, worldHeight)
        .lineTo(0, worldHeight)
        .closePath()
        .stroke({ color: 0xd8c28b, alpha: 0.95, width: 3 });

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
          const tile = tileStateByPosition.get(tileKey(x, y)) ?? tileByPosition.get(tileKey(x, y))!;
          const territory = state.territories.find((item) => item.position.x === x && item.position.y === y);
          const zoneName = ZONE_LABELS[tile.climateZone];
          details.text = `선택 좌표 (${x}, ${y}) · ${zoneName} · ${tile.terrain} · 통제 ${tile.ownerFactionId ?? "중립"}${territory ? ` · ${territory.id}` : " · 거점 없음"}`;
        } else {
          details.text = "타일을 선택하세요.";
        }
      } else {
        details.text = `게임 시간 ${Math.floor(state.elapsedSeconds)}초 · 통제 타일 ${state.worldTiles.filter((tile) => tile.ownerFactionId).length}개 · 거점 ${state.territories.filter((item) => item.ownerFactionId).length}개 · 행군 ${state.marches.length}개`;
      }

      heading.position.set(16, 14);
      details.position.set(16, 40);
      legend.position.set(16, app.screen.height - 28);
      lastCore = state;
      lastUi = ui.getSnapshot();
    };

    const screenToTile = (screenX: number, screenY: number) => {
      const local = worldLayer.toLocal({ x: screenX, y: screenY });
      return { x: Math.floor(local.x / TILE_SIZE), y: Math.floor(local.y / TILE_SIZE) };
    };

    const onKeyDown = (event: KeyboardEvent) => {
      const selectedId = ui.getSnapshot().selectedId;
      const match = selectedId?.startsWith("tile:")
        ? /^(\d+),(\d+)$/.exec(selectedId.slice(5))
        : null;
      let x = match ? Number(match[1]) : Math.floor(worldWidthTiles / 2);
      let y = match ? Number(match[2]) : Math.floor(worldHeightTiles / 2);
      switch (event.key) {
        case "ArrowUp": y -= 1; break;
        case "ArrowDown": y += 1; break;
        case "ArrowLeft": x -= 1; break;
        case "ArrowRight": x += 1; break;
        case "Home": x = 0; y = 0; break;
        case "End": x = worldWidthTiles - 1; y = worldHeightTiles - 1; break;
        default: return;
      }
      event.preventDefault();
      x = Math.max(0, Math.min(worldWidthTiles - 1, x));
      y = Math.max(0, Math.min(worldHeightTiles - 1, y));
      ui.set({ ...ui.getSnapshot(), selectedId: `tile:${x},${y}` });
      app.canvas.setAttribute("aria-label", `엘도리아 대륙 지도. 선택 좌표 ${x}, ${y}. 방향키로 이동, Home과 End로 모서리 이동.`);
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
        if (tile.x >= 0 && tile.y >= 0 && tile.x < worldWidthTiles && tile.y < worldHeightTiles) {
          ui.set({ ...ui.getSnapshot(), selectedId: `tile:${tile.x},${tile.y}` });
        }
      }
    };
    const onWheel = (event: WheelEvent) => {
      event.preventDefault();
      const bounds = app.canvas.getBoundingClientRect();
      const pointerX = event.clientX - bounds.left;
      const pointerY = event.clientY - bounds.top;
      const anchor = worldLayer.toLocal({ x: pointerX, y: pointerY });
      zoom = Math.max(MIN_ZOOM, Math.min(2.8, zoom * (event.deltaY < 0 ? 1.12 : 0.89)));
      positionWorld();
      const projectedAnchor = worldLayer.toGlobal(anchor);
      panX += pointerX - projectedAnchor.x;
      panY += pointerY - projectedAnchor.y;
      positionWorld();
    };

    app.canvas.addEventListener("keydown", onKeyDown);
    app.canvas.addEventListener("pointerdown", onPointerDown);
    app.canvas.addEventListener("pointermove", onPointerMove);
    app.canvas.addEventListener("pointerup", onPointerUp);
    app.canvas.addEventListener("pointercancel", onPointerUp);
    app.canvas.addEventListener("wheel", onWheel, { passive: false });
    removeCanvasListeners = () => {
      app.canvas.removeEventListener("keydown", onKeyDown);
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
