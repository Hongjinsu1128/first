import assert from "node:assert/strict";
import { mkdtempSync, rmSync, readdirSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { pathToFileURL } from "node:url";
import { performance } from "node:perf_hooks";

const root = process.cwd();
const output = mkdtempSync(path.join(tmpdir(), "eldoria-world-scheduler-"));

function collectTypeScript(directory) {
  return readdirSync(directory, { withFileTypes: true }).flatMap((entry) => {
    const file = path.join(directory, entry.name);
    if (entry.isDirectory()) return collectTypeScript(file);
    return entry.isFile() && file.endsWith(".ts") ? [file] : [];
  });
}

function rewriteImports(directory) {
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const file = path.join(directory, entry.name);
    if (entry.isDirectory()) rewriteImports(file);
    else if (entry.isFile() && file.endsWith(".js")) {
      const source = readFileSync(file, "utf8").replace(
        /(from\\s+["'])(\\.{1,2}\\/[^"']+)(["'])/g,
        (_match, prefix, specifier, suffix) =>
          `${prefix}${specifier.endsWith(".js") ? specifier : `${specifier}.js`}${suffix}`,
      );
      writeFileSync(file, source);
    }
  }
}

try {
  writeFileSync(path.join(output, "package.json"), '{"type":"module"}');
  const compile = spawnSync(path.join(root, "node_modules", ".bin", "tsc"), [
    ...collectTypeScript(path.join(root, "src", "core")),
    "--target", "ES2022", "--module", "ESNext", "--moduleResolution", "bundler",
    "--strict", "--skipLibCheck", "--noEmitOnError", "--ignoreConfig", "--outDir", output,
  ], { cwd: root, encoding: "utf8" });
  if (compile.status !== 0) {
    process.stderr.write(compile.stdout + compile.stderr);
    process.exit(compile.status ?? 1);
  }

  rewriteImports(output);
  const newGame = await import(pathToFileURL(path.join(output, "newGame.js")).href);
  const storeModule = await import(pathToFileURL(path.join(output, "store.js")).href);

  function simulateOneGameDay() {
    const initial = newGame.createInitialState({ seed: "eldoria-i8-full-world-scheduler-v1" });
    assert.equal(initial.worldWidth, 60);
    assert.equal(initial.worldHeight, 60);
    assert.equal(initial.worldTiles.length, 3_600);
    assert.equal(initial.territories.length, 52);
    assert.equal(initial.factions.length, 8);

    const store = storeModule.createGameStore(initial);
    const result = store.dispatch({ type: "AdvanceTick", dtSeconds: 86_400, speed: 1 });
    assert.equal(result.ok, true, result.ok ? undefined : result.detail);
    const finalState = store.getSnapshot();
    assert.equal(finalState.elapsedSeconds, 86_400);
    assert.equal(finalState.worldTiles.length, 3_600);
    assert.equal(finalState.factions.length, 8);
    return JSON.stringify(finalState);
  }

  const startedAt = performance.now();
  const first = simulateOneGameDay();
  const second = simulateOneGameDay();
  const elapsedMs = performance.now() - startedAt;
  assert.equal(first, second, "Identical full-world one-day simulations must produce identical state.");
  assert.ok(elapsedMs < 45_000, `Two deterministic 60x60 one-day simulations exceeded 45s (${Math.round(elapsedMs)}ms).`);
  process.stdout.write(`Full-world scheduler: 60x60, 8 factions, 52 territories, 2 x 1 game-day replay = ${Math.round(elapsedMs)}ms\\n`);
} finally {
  rmSync(output, { recursive: true, force: true });
}
