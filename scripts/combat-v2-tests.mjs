import assert from "node:assert/strict";
import { mkdtempSync, rmSync, writeFileSync, readFileSync, readdirSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { pathToFileURL } from "node:url";

const root = process.cwd();
const output = mkdtempSync(path.join(tmpdir(), "eldoria-combat-v2-"));
try {
  writeFileSync(path.join(output, "package.json"), '{"type":"module"}');
  const sources = [
    "src/core/combatV2/versions.ts",
    "src/core/combatV2/fixedPoint.ts",
    "src/core/combatV2/types.ts",
    "src/core/combatV2/parameters.ts",
    "src/core/combatV2/resolver.ts",
    "src/core/types.ts",
  ];
  const compile = spawnSync(path.join(root, "node_modules", ".bin", "tsc"), [
    ...sources, "--target", "ES2022", "--module", "ESNext", "--moduleResolution", "bundler",
    "--strict", "--skipLibCheck", "--noEmitOnError", "--ignoreConfig", "--outDir", output,
  ], { cwd: root, encoding: "utf8" });
  if (compile.status !== 0) {
    process.stderr.write(compile.stdout + compile.stderr);
    process.exit(compile.status ?? 1);
  }

  const rewriteImports = (directory) => {
    for (const entry of readdirSync(directory, { withFileTypes: true })) {
      const file = path.join(directory, entry.name);
      if (entry.isDirectory()) rewriteImports(file);
      else if (entry.name.endsWith(".js")) {
        const source = readFileSync(file, "utf8")
          .replaceAll('from "./versions"', 'from "./versions.js"')
          .replaceAll('from "./fixedPoint"', 'from "./fixedPoint.js"')
          .replaceAll('from "./parameters"', 'from "./parameters.js"')
          .replaceAll('from "../types"', 'from "../types.js"');
        writeFileSync(file, source);
      }
    }
  };
  rewriteImports(output);
  const fixed = await import(pathToFileURL(path.join(output, "combatV2", "fixedPoint.js")).href);
  const parameters = await import(pathToFileURL(path.join(output, "combatV2", "parameters.js")).href);
  const resolver = await import(pathToFileURL(path.join(output, "combatV2", "resolver.js")).href);
  const Q = 1_000_000n;

  assert.equal(fixed.decimalToQ("1.12"), 1_120_000n);
  assert.equal(fixed.decimalToQ("0.0000009"), 0n);
  assert.throws(() => fixed.decimalToQ("1e3"), TypeError);
  assert.throws(() => fixed.decimalToQ("-0.1"), TypeError);
  assert.equal(fixed.mulQ(1_500_000n, 1_500_000n), 2_250_000n);
  assert.equal(fixed.divQ(Q, 3n * Q), 333_333n);
  assert.throws(() => fixed.divQ(Q, 0n), RangeError);
  assert.equal(fixed.floorNthRoot(15n, 2), 3n);
  assert.equal(fixed.floorNthRoot(16n, 2), 4n);
  assert.equal(fixed.floorNthRoot(80n, 3), 4n);
  assert.equal(fixed.powIntegerQ(1_500_000n, 3), 3_375_000n);
  assert.equal(fixed.powRationalQ(1_500_000n, 3, 2), 1_837_117n);
  assert.equal(fixed.powRationalQ(2n * Q, 3, 2), 2_828_427n);
  assert.equal(fixed.qToDecimal(1_234_567n), "1.234567");
  assert.deepEqual(parameters.validateCombatParameterManifest(parameters.COMBAT_PARAMETER_MANIFEST), []);

  const makeStack = (stackId, ownerFactionId, unitId, quantity, state) => ({
    stackId, ownerFactionId, unitId, quantity, sourceTerritoryId: ownerFactionId + "-home",
    currentLocation: { x: 0, y: 0 }, state,
  });
  const makeInput = ({ commandType, attackerUnit, attackerCount, defenderUnit, defenderCount, wallLevel = 0, supportDefender = false }) => ({
    battleId: "cmd-test", command: {
      commandId: "cmd-test", ownerFactionId: "attacker", commandType,
      targetTerritoryId: "target", originTerritoryId: "attacker-home", arrivalGameSecondQ: 0n,
      participantCommandIds: [],
    },
    attackerStacks: [makeStack("a-1", "attacker", attackerUnit, attackerCount, "marching")],
    territory: {
      territoryId: "target", ownerFactionId: "defender", loyalty: 100,
      loyaltyRecoveryProgressSecondsQ: 0n,
      localGarrison: defenderCount > 0 && !supportDefender ? [makeStack("d-1", "defender", defenderUnit, defenderCount, "garrison")] : [],
      localBuildings: {}, wallLevel, captureProtection: { protected: false, reason: null, source: null },
      occupation: null, visualTerrainId: "plain", combatTerrainId: "plains",
    },
    fieldSupportStacks: defenderCount > 0 && supportDefender ? [makeStack("d-1", "defender", defenderUnit, defenderCount, "reserved")] : [],
    lootableResourcesQ: { wood: 0n, stone: 0n, iron: 0n, food: 0n, gold: 0n },
    rulesetVersion: "eldoria-combat/1", balanceParameterVersion: "eldoria-balance/1",
    snapshotHash: "snapshot-test",
  });
  const raid = resolver.resolveCombat(makeInput({
    commandType: "raid", attackerUnit: "spearman", attackerCount: 9,
    defenderUnit: "spearman", defenderCount: 7,
  }));
  assert.equal(raid.attackPowerQ, 315_000_000n);
  assert.equal(raid.defensePowerQ, 315_000_000n);
  assert.equal(raid.resultCode, "equal_exchange");
  assert.equal(raid.casualties.find((item) => item.stackId === "a-1").losses, 2);
  assert.equal(raid.casualties.find((item) => item.stackId === "d-1").losses, 1);

  const skirmish = resolver.resolveCombat(makeInput({
    commandType: "skirmish", attackerUnit: "ram", attackerCount: 100,
    defenderUnit: "ram", defenderCount: 90, wallLevel: 5, supportDefender: true,
  }));
  assert.equal(skirmish.attackPowerQ, 1_800_000_000n);
  assert.equal(skirmish.defensePowerQ, 1_800_000_000n);
  assert.equal(skirmish.resultCode, "even_skirmish");
  assert.equal(skirmish.casualties.find((item) => item.stackId === "a-1").losses, 22);
  assert.equal(skirmish.casualties.find((item) => item.stackId === "d-1").losses, 20);
  assert.equal(skirmish.wallDamage, 1);
  assert.equal(skirmish.loyaltyDamage, 0);
  assert.equal(skirmish.captureEligible, false);

  console.log("Combat V2 arithmetic and parameter manifest tests passed.");
} finally {
  rmSync(output, { recursive: true, force: true });
}
