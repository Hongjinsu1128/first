import { chromium } from "playwright";

const browser = await chromium.launch({ headless: true });
const context = await browser.newContext();
const page = await context.newPage();
const pageErrors = [];
page.on("pageerror", (error) => pageErrors.push(error.message));

function readGameSeconds(text) {
  const match = text.match(/(?:게임 시간\s*)?(?:⌛\s*)?(\d+)시간\s*(\d+)분\s*(\d+)초/);
  if (!match) throw new Error("Unexpected game-time label: " + text);
  return Number(match[1]) * 3600 + Number(match[2]) * 60 + Number(match[3]);
}

async function gameSeconds() {
  return readGameSeconds(await page.locator(".hud-game-time").innerText());
}

try {
  await page.goto("http://127.0.0.1:4173", { waitUntil: "networkidle" });
  await page.getByRole("heading", { name: "새로운 여정" }).waitFor();
  await page.getByRole("button", { name: "새 게임 시작" }).click();
  await page.locator(".hud-game-time").waitFor();
  const mapCanvas = page.locator(".map-host canvas");
  await mapCanvas.waitFor({ state: "visible", timeout: 10000 });
  const mapSize = await mapCanvas.evaluate((canvas) => ({ width: canvas.width, height: canvas.height }));
  if (mapSize.width <= 0 || mapSize.height <= 0) throw new Error("World map canvas has no renderable size");

  await page.getByRole("button", { name: "통치" }).click();
  await page.getByRole("heading", { name: "작위 및 통치 권한" }).waitFor();
  await page.getByRole("heading", { name: "왕 즉위" }).waitFor();
  await page.getByRole("heading", { name: "대영주 승급 조건" }).waitFor();

  await page.getByRole("button", { name: "연대기" }).click();
  await page.getByRole("heading", { name: "세계 연대기" }).waitFor();
  await page.getByTestId("world-chronicle").getByLabel("분류").selectOption("military");
  await page.getByTestId("world-chronicle").getByLabel("세력").waitFor();
  await page.getByRole("button", { name: "통치" }).click();

  const initial = await gameSeconds();
  await page.waitForTimeout(1500);
  const afterNormalSpeed = await gameSeconds();
  if (afterNormalSpeed <= initial) throw new Error("1x did not advance game time");

  await page.getByRole("button", { name: "일시정지" }).click();
  const pausedAt = await gameSeconds();
  await page.waitForTimeout(1300);
  const stillPausedAt = await gameSeconds();
  if (stillPausedAt !== pausedAt) throw new Error("Game time advanced while paused");

  await page.getByRole("button", { name: "재개" }).click();
  await page.getByRole("button", { name: "5x" }).click();
  const fiveXStart = await gameSeconds();
  await page.waitForTimeout(1300);
  const fiveXEnd = await gameSeconds();
  if (fiveXEnd - fiveXStart < 3) throw new Error("5x speed too slow: " + (fiveXEnd - fiveXStart) + "s in 1.3s");

  await page.getByRole("button", { name: "20x" }).click();
  const twentyXStart = await gameSeconds();
  await page.waitForTimeout(1200);
  const twentyXEnd = await gameSeconds();
  if (twentyXEnd - twentyXStart < 10) throw new Error("20x speed too slow: " + (twentyXEnd - twentyXStart) + "s in 1.2s");

  await page.getByRole("button", { name: "일시정지" }).click();
  await page.getByRole("button", { name: "재개" }).waitFor();
  const savedTime = await gameSeconds();
  await page.getByRole("button", { name: "저장", exact: true }).click();
  await page.getByText("저장 완료", { exact: true }).waitFor({ timeout: 5000 });

  const [saveDownload] = await Promise.all([
    page.waitForEvent("download"),
    page.getByRole("button", { name: "내보내기", exact: true }).click(),
  ]);
  const exportedSavePath = await saveDownload.path();
  if (!exportedSavePath) throw new Error("Portable save export did not produce a file");

  await page.reload({ waitUntil: "networkidle" });
  await page.locator(".hud-game-time").waitFor();
  const restoredTime = await gameSeconds();
  if (restoredTime < savedTime) throw new Error("Save restore lost elapsed time: saved " + savedTime + ", restored " + restoredTime);

  await page.getByRole("button", { name: "일시정지" }).click();
  page.once("dialog", (dialog) => void dialog.accept());
  await page.getByRole("button", { name: "가져오기", exact: true }).click();
  await page.locator('input[type="file"]').setInputFiles(exportedSavePath);
  await page.getByText("저장 파일을 불러왔습니다. 게임은 일시정지 상태입니다.", { exact: true }).waitFor({ timeout: 5000 });
  await page.getByRole("button", { name: "재개" }).waitFor();

  await page.getByRole("button", { name: "일시정지" }).waitFor();
  await page.getByRole("button", { name: "1x" }).waitFor();
  if (pageErrors.length) throw new Error("Browser runtime errors: " + pageErrors.join("; "));

  console.log(JSON.stringify({
    result: "PASS",
    checks: ["new game", "Pixi world map canvas", "governance HUD and promotion requirements", "world chronicle panel and filters", "1x progression", "pause", "5x speed", "20x speed", "manual save", "portable save export", "reload restore", "portable save import", "default controls after reload"],
    savedGameSeconds: savedTime,
    restoredGameSeconds: restoredTime,
  }, null, 2));
} finally {
  await browser.close();
}
