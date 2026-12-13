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
          .replaceAll('from "./fixedPoint"', 'from "./fixedPoint.js"');
        writeFileSync(file, source);
      }
    }
  };
  rewriteImports(output);
  const fixed = await import(pathToFileURL(path.join(output, "combatV2", "fixedPoint.js")).href);
  const parameters = await import(pathToFileURL(path.join(output, "combatV2", "parameters.js")).href);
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

  console.log("Combat V2 arithmetic and parameter manifest tests passed.");
} finally {
  rmSync(output, { recursive: true, force: true });
}
