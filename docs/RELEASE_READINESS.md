# Release Readiness Checklist

## Automated validation
- [ ] Phase 9 state integrity and corrupt-state rejection
- [ ] Phase 10 portable save export/import and browser round-trip
- [ ] Phase 12 deterministic battle report and chronicle consistency
- [ ] Phase 13 diplomacy thresholds and persistent chronicle visibility
- [ ] Phase 14 60-tick deterministic AI long-run replay
- [ ] Phase 15 hegemony, victory recording, idempotence, and save round-trip
- [ ] TypeScript check and production build
- [ ] Runtime Browser Smoke Test
- [ ] T8 Battle Arrival Browser E2E

## Manual release checks
- [ ] Start a fresh game and confirm the map/HUD load without browser console errors.
- [ ] Use keyboard map navigation, mouse drag/zoom, and mobile/tablet layouts.
- [ ] Queue a building and unit training; dispatch a march and observe battle/return.
- [ ] Save, export, reload, import the export, and verify the game resumes paused.
- [ ] Review vassal acceptance score, tribute policy/effective rate, pending joint attack, and persistent political history.
- [ ] Confirm AI faction status and recent session actions are visible.
- [ ] Confirm victory eligibility, victory screen/status, Chronicle event, and portable save restoration.
- [ ] Review all deferred ruleset and compatibility issues before public release.

## Compatibility baseline
- GameState schema v3.
- World dimensions, climate zones, factions, unit roster, and legacy definitions remain as documented in PROJECT_STATUS.md.
- Godot source project is outside this web release validation scope.

## Known deferred items
- CORE SPEC battle orders (raid/skirmish/assault/reinforce/vassal_strike) and the related unit/terrain/loyalty/garrison data-model reconciliation.
- Setting/CORE SPEC/web implementation differences in world dimensions, region concepts, faction counts, legacy counts, unit types, and combat/economy values.
- Any balance changes or schema migrations requiring design approval.

A checked CI suite is evidence of code validation, not a production deployment or a substitute for final manual release approval.
