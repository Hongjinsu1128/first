import assert from "node:assert/strict";
import { createServer } from "vite";

const server = await createServer({ server: { middlewareMode: true }, appType: "custom" });
try {
  const { createInitialState } = await server.ssrLoadModule("/src/core/newGame.ts");
  const { initializeAIFactions, establishVassalage, requestJointAttack, tickAIFactions, calculateVassalAcceptanceScore } =
    await server.ssrLoadModule("/src/core/aiFactions.ts");
  const { tickSimulation } = await server.ssrLoadModule("/src/core/simulation.ts");
  const { findSupplyPath, refreshMarchSupply } = await server.ssrLoadModule("/src/core/supply.ts");
  const { tickMarches } = await server.ssrLoadModule("/src/core/march.ts");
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


  // Supply BFS: the king's route may cross its own and direct-vassal territory,
  // but a hostile gap disconnects it. Coordinates are kept inside the generated map.
  const direction = playerCapital.position.x <= 44 ? 1 : -1;
  const supplyPositions = [0, 1, 2, 3].map((step) => ({
    x: playerCapital.position.x + direction * step,
    y: playerCapital.position.y,
  }));
  const supplyTerritories = [
    { ...playerCapital },
    { id: "supply_player_tile", ownerFactionId: player.id, position: supplyPositions[1], kind: "city" },
    { id: "supply_vassal_tile", ownerFactionId: hostile.id, position: supplyPositions[2], kind: "city" },
    { id: "supply_hostile_target", ownerFactionId: target.ownerFactionId, position: supplyPositions[3], kind: "city" },
  ];
  const supplyFixture = {
    ...vassalState,
    territories: supplyTerritories,
    vassalRelations: vassalState.vassalRelations,
  };
  const supplyPath = findSupplyPath(supplyFixture, player.id, supplyPositions[0], supplyPositions[3]);
  assert.deepEqual(supplyPath, [playerCapital.id, "supply_player_tile", "supply_vassal_tile"],
    "BFS must traverse own and direct-vassal territories and stop beside a hostile destination");
  const blockedSupply = {
    ...supplyFixture,
    territories: supplyTerritories.map((territory) => territory.id === "supply_player_tile"
      ? { ...territory, ownerFactionId: target.ownerFactionId }
      : territory),
  };
  assert.equal(findSupplyPath(blockedSupply, player.id, supplyPositions[0], supplyPositions[3]), null,
    "hostile territory must break the supply route");

  const unsuppliedMarch = {
    id: "supply-attrition-test",
    factionId: player.id,
    origin: supplyPositions[0],
    destination: { x: supplyPositions[0].x, y: supplyPositions[0].y + 8 },
    units: { spearman: 10 },
    status: "outbound",
    remainingSeconds: 10000,
    cargo: {},
    nextSupplyUpkeepAt: 3600,
  };
  const noFoodState = {
    ...initial,
    factions: initial.factions.map((f) => f.id === player.id
      ? { ...f, resources: { ...f.resources, food: 0 } }
      : f),
    territories: [playerCapital],
    marches: [unsuppliedMarch],
  };
  const supplyCharged = refreshMarchSupply(noFoodState, 3600);
  assert.equal(supplyCharged.marches[0].supplyConnected, false,
    "a march without a friendly route must be marked unsupplied");
  assert.equal(supplyCharged.marches[0].supplyPenaltyActive, true,
    "an unpaid hourly field ration must activate the movement penalty");
  const slowedMarch = tickMarches(supplyCharged, 3600, 1);
  assert.equal(slowedMarch.state.marches[0].remainingSeconds, 8200,
    "an unsupplied march without enough food must move at half speed");

  const fundedState = {
    ...noFoodState,
    factions: noFoodState.factions.map((f) => f.id === player.id
      ? { ...f, resources: { ...f.resources, food: 10 } }
      : f),
  };
  const fundedSupply = refreshMarchSupply(fundedState, 3600);
  assert.equal(fundedSupply.marches[0].supplyPenaltyActive, false,
    "a disconnected march with sufficient food must retain normal speed");
  assert.equal(fundedSupply.factions.find((f) => f.id === player.id).resources.food, 6,
    "hourly field ration must use the existing per-unit food upkeep rate");
  assert.equal(tickMarches(fundedSupply, 3600, 1).state.marches[0].remainingSeconds, 6400,
    "a funded disconnected march must move at normal speed");
  assert.ok(isGameState(supplyCharged), "supply route and attrition state must remain serializable");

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
