# ELDORIA — Korean Fantasy Manhwa Art Direction

Status: approved visual direction for the 3D prototype  
Target: Windows single-player grand strategy  
Engine target: Unity 6 + URP (prototype gate; see 3D rebuild plan)

## 1. Art direction statement

Build a high-fantasy world that feels like a premium Korean fantasy webtoon brought into a navigable 3D strategy world.

The target is **not** cute chibi, flat 2D anime, photorealistic historical simulation, or generic low-poly mobile art. It combines:
- the dramatic composition, expressive silhouettes, rich color design, and polished character rendering associated with Korean fantasy manhwa;
- the readable geography and elevated strategic camera of a grand-strategy game;
- convincing 3D volume, lighting, terrain height, architecture, and unit motion.

Use original ELDORIA visual designs. References are for broad visual language only; do not reproduce a living artist's signature style, copyrighted characters, logos, or identifiable compositions.

## 2. Visual pillars

1. **Illustrated world, real depth** — at strategic zoom the map reads like a cohesive fantasy illustration; when zoomed in, terrain, structures, and units reveal real 3D volume.
2. **Elegant, dramatic fantasy** — strong silhouettes, layered costumes and armor, ornate but legible architecture, atmospheric distance, controlled highlights.
3. **Natural geography** — forests, ridgelines, rivers, valleys, coastlines, and settlements blend organically. The simulation may remain tile/data based, but visible borders must not turn the world into a rigid checkerboard.
4. **Strategic readability** — terrain, ownership, armies, cities, and selectable targets remain distinguishable at normal gameplay zoom.
5. **Consistent art language** — units, buildings, terrain, VFX, and UI share a coherent palette, material response, and level of detail.

## 3. Rendering direction

- Unity 6 with URP is the initial target for the visual vertical slice.
- Prefer stylized PBR materials with hand-painted texture detail and a restrained toon ramp. Avoid a hard, uniform cel-shaded look.
- Use selective outlines only where they improve silhouette/readability (selected units, important characters, high-contrast edges); do not outline every object by default.
- Use soft key lighting, atmospheric perspective, contact shadows, restrained bloom, and region-specific color grading.
- Use layered terrain materials and authored transition masks so biome boundaries do not appear as square tile seams.
- Use GPU instancing/LOD and simplified distant representations for large army and settlement counts.
- Keep visual effects dramatic but short and readable; do not obscure the strategic state.

## 4. Camera and presentation

- Default: elevated three-quarter/isometric strategy camera with perspective kept subtle enough for map readability.
- Support pan, zoom, and rotation; clamp pitch and zoom to preserve orientation and avoid disorienting perspective.
- At far zoom: emphasize region silhouettes, biome masses, rivers, mountain chains, borders, and settlement markers.
- At middle zoom: show settlement silhouettes, roads, forests, terrain relief, and army formations.
- At close zoom: reveal building details, unit armor, banners, animation, and local environmental effects.
- Camera transitions must be smooth and must not change simulation state.

## 5. Asset language

### Terrain
- Broad, readable landforms with visible elevation.
- Forests built from clustered tree silhouettes with variation in scale, hue, and density.
- Mountain ranges formed as connected geographic features, not isolated identical cones.
- Rivers follow continuous watersheds and widen naturally toward lowlands.
- Coastlines and biome transitions use irregular shapes and layered blending.

### Settlements and structures
- Distinct silhouettes for village, town, castle, fortress, and capital.
- Architecture should feel like one coherent fantasy civilization while allowing regional variants.
- Upgrade levels should change the visible structure, not only a numeric badge.
- Banners and faction colors should be readable without overwhelming the environment.

### Units
- No generic identical tokens as the final presentation.
- Distinct silhouettes and equipment for each canonical unit role (spearmen, archers, cavalry, rams, and catapults).
- Armies are represented as player-directed formations, standards, and unit types; there is no individual general/commander character progression system in the current game scope.
- Formation scale and faction banners communicate army strength and ownership at strategic zoom.
- Close zoom may show individual animated soldiers; far zoom uses optimized formations/representations.
- Unit visual identity must map to simulation unit IDs, not become a second source of gameplay truth.

### UI
- Strategic UI should frame the world rather than cover it.
- Use refined dark fantasy panels, parchment/metal accents, restrained ornament, crisp typography, and clear hierarchy.
- Avoid oversized mobile-game buttons, excessive gradients, and decorative clutter.
- Keep all critical information accessible without requiring close camera zoom.

## 6. Palette and mood

- Natural base palette: deep forest greens, mineral slate, warm earth, muted river blues.
- Faction and magical accents: jewel tones used selectively.
- Warm highlights for settlements and human activity; cooler atmospheric distance for remote regions.
- Night, weather, and seasonal states must preserve strategic legibility.

## 7. Prototype acceptance checklist

The first visual slice is accepted only if:
- [ ] The configurable continent reads as a continuous fantasy landscape, not a flat checkerboard.
- [ ] Hills, ridges, forest clusters, a river, and a settlement have visible height and coherent transitions.
- [ ] The camera can pan, zoom, and rotate without losing map orientation.
- [ ] The far/middle/close zoom levels each communicate the correct level of detail.
- [ ] A small army formation is visually consistent with the terrain and does not look pasted on.
- [ ] The scene has a polished Korean fantasy manhwa mood without copying a specific existing work.
- [ ] The scene remains performant with representative map density; performance targets are recorded in the prototype report.
- [ ] The simulation data remains separate from visual GameObjects and materials.

## 8. Non-goals for the first slice

- Full campaign implementation.
- Final character roster or cinematic combat.
- Final UI redesign.
- Multiplayer.
- Rewriting combat, economy, diplomacy, vassal, or save rules.

## 9. Current scope clarification

ELDORIA does not require a Three Kingdoms-style individual general roster or general character progression. The strategic fantasy identity comes from faction banners, medieval settlements and castles, unit formations, territorial expansion, diplomacy, and vassal politics. Visual work should prioritize the world, settlement architecture, armies as formations, and readable political geography rather than introducing general characters as a new gameplay system.
