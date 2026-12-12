const assert = require("node:assert/strict");
const { test } = require("node:test");
const { generateWorld } = require("../.test-dist/core/worldGen.js");
const { enqueueUnitTraining } = require("../.test-dist/core/queues.js");

test("all eight generated imperial ruins unlock their matching guard unit", () => {
  const world = generateWorld("imperial-ruin-unit-id-regression");
  assert.equal(world.ruins.length, 8);

  for (const [index, ruin] of world.ruins.entries()) {
    const suffix = String(index + 1).padStart(2, "0");
    const legacyId = `imperial_legacy_${suffix}`;
    const unitId = `imperial_guard_${suffix}`;

    assert.equal(ruin.imperialLegacy.id, legacyId);
    assert.equal(ruin.imperialLegacy.specialUnitId, unitId);

    const state = {
      schemaVersion: 1,
      worldSeed: world.seed,
      elapsedSeconds: 0,
      marches: [],
      territories: [],
      factions: [{
        id: "player",
        name: "Player",
        resources: { wood: 1000, stone: 1000, iron: 1000, food: 1000, gold: 1000 },
        queues: { buildings: [], units: [] },
        legacyProgress: { houseLegacyLevels: {}, imperialLegacyIds: [legacyId] },
        relicEffects: [],
        units: {},
        buildings: { legacy_hall: 1 },
      }],
    };

    const queued = enqueueUnitTraining(state, "player", unitId, 1, `queue-${suffix}`);
    assert.equal(queued.factions[0].queues.units[0].unitType, unitId);
  }
});
