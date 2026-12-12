import assert from "node:assert/strict";
import { createServer } from "vite";

const server = await createServer({ server: { middlewareMode: true }, appType: "custom" });
try {
  const { createInitialState } = await server.ssrLoadModule("/src/core/newGame.ts");
  const { initializeAIFactions, establishVassalage, requestJointAttack, tickAIFactions, calculateVassalAcceptanceScore } =
    await server.ssrLoadModule("/src/core/aiFactions.ts");
  const { tickSimulation } = await server.ssrLoadModule("/src/core/simulation.ts");
  const { isGameState } = await server.ssrLoadModule("/src/core/storage.ts");
  const { checkCoronationEligibility, performCoronation, getWorldRegionId } = await server.ssrLoadModule("/src/core/kingdom.ts");
  const { generateWorld } = await server.ssrLoadModule("/src/core/worldGen.ts");

  const initial = createInitialState({ seed: "phase4-task42-ai-regression" });
  const player = initial.factions.find((f) => !f.aiControlled);
  const aiFactions = initial.factions.filter((f) => f.aiControlled);
  assert.ok(player, "new game must have a human-controlled faction");
  assert.ok(aiFactions.length > 0, "new game must initialize independent AI factions");
  assert.ok(aiFactions.every((f) => f.nextAiDecisionAt === 0), "AI decisions must be due at game start");

  const firstTick = tickSimulation(initial, { dtSeconds: 1 });
  assert.ok(firstTick.aiEvents.some((event) => event.kind === "ai_building_queued"),
    "central simulation tick must invoke autonomous AI decisions");
  assert.ok(firstTick.state.factions.filter((f) => f.aiControlled)
    .some((f) => f.queues.buildings.length > 0 || f.queues.units.length > 0),
    "AI factions must enqueue autonomous production");

  const factions = initial.factions.map((f) => f.id === player.id
    ? { ...f, isKing: true, units: { ...f.units, spearman: 100 } }
    : { ...f, units: { ...f.units, spearman: 20 } });
  const hostile = initial.factions.find((f) => f.id !== player.id);
  assert.ok(hostile, "fixture needs a hostile faction");
  const playerCapital = initial.territories.find((t) => t.ownerFactionId === player.id && t.kind === "capital");
  const hostileCapital = initial.territories.find((t) => t.ownerFactionId === hostile.id && t.kind === "capital");
  assert.ok(playerCapital && hostileCapital, "fixture needs both capitals");
  const territories = initial.territories.map((t) => t.id === hostileCapital.id
    ? { ...t, position: { x: playerCapital.position.x + 1, y: playerCapital.position.y } }
    : t);
  let vassalState = { ...initial, factions, territories };
  assert.ok(calculateVassalAcceptanceScore(vassalState, player.id, hostile.id) >= 100,
    "strong adjacent vassal candidate must meet the provisional acceptance threshold");
  vassalState = establishVassalage(vassalState, player.id, hostile.id);
  vassalState = {
    ...vassalState,
    vassalRelations: vassalState.vassalRelations.map((relation) => ({
      ...relation, nextTributeAt: 0,
    })),
  };
  const tribute = tickAIFactions(vassalState, 0);
  assert.ok(tribute.events.some((event) => event.kind === "tribute_paid"),
    "vassal must pay tribute when its interval is due");
  assert.ok(tribute.state.factions.find((f) => f.id === player.id).resources.wood
    > vassalState.factions.find((f) => f.id === player.id).resources.wood,
    "tribute must transfer resources to the overlord");

  const target = initial.territories.find((t) => t.ownerFactionId !== null
    && t.ownerFactionId !== player.id && t.ownerFactionId !== hostile.id);
  assert.ok(target, "fixture needs a third-party hostile territory");
  const ordered = requestJointAttack(vassalState, player.id, target.id);
  const joint = tickAIFactions(ordered, 0);
  assert.ok(joint.events.some((event) => event.kind === "joint_attack_dispatched"),
    "vassal must dispatch troops after a joint-attack order");
  assert.ok(joint.state.marches.some((march) => march.factionId === hostile.id
    && march.destination.x === target.position.x && march.destination.y === target.position.y),
    "joint-attack march must target the requested territory");

  assert.ok(isGameState(joint.state), "AI/vassal state must remain serializable and valid");

  const world = generateWorld(initial.worldSeed);
  const regionA = getWorldRegionId(1, 1, world.width, world.height);
  const regionB = getWorldRegionId(world.width - 2, world.height - 2, world.width, world.height);
  const coronationTerritories = Array.from({ length: 8 }, (_, index) => ({
    id: "coronation_" + index,
    ownerFactionId: player.id,
    position: index < 4
      ? { x: 1 + index, y: 1 }
      : { x: world.width - 2 - (index - 4), y: world.height - 2 },
    kind: index === 0 ? "capital" : "village",
  }));
  assert.notEqual(regionA, regionB, "coronation fixture must span two regions");
  const coronationFaction = {
    ...player,
    prestige: 1200,
    legacyProgress: {
      houseLegacyLevels: Object.fromEntries(Array.from({ length: 5 }, (_, i) => ["house_" + String(i + 1).padStart(2, "0"), 1])),
      imperialLegacyIds: ["imperial_legacy_01", "imperial_legacy_02"],
    },
  };
  const coronationState = {
    ...initial,
    factions: initial.factions.map((f) => f.id === player.id ? coronationFaction : f),
    territories: coronationTerritories,
  };
  const eligibility = checkCoronationEligibility(coronationState, player.id);
  assert.equal(eligibility.eligible, true, "CORE SPEC thresholds must permit coronation at exact limits");
  const crowned = performCoronation(coronationState, player.id);
  assert.equal(crowned.factions.find((f) => f.id === player.id).isKing, true,
    "eligible faction must be crowned");
  assert.equal(crowned.factions.find((f) => f.id === player.id).resources.gold,
    coronationFaction.resources.gold, "CORE SPEC coronation does not define an undocumented ceremony cost");
  const belowPrestige = {
    ...coronationState,
    factions: coronationState.factions.map((f) => f.id === player.id ? { ...f, prestige: 1199 } : f),
  };
  assert.equal(checkCoronationEligibility(belowPrestige, player.id).eligible, false,
    "one point below the prestige threshold must block coronation");
  console.log("PASS: AI initialization, autonomous production, tribute, joint attack, coronation thresholds, and state validation");
} finally {
  await server.close();
}
