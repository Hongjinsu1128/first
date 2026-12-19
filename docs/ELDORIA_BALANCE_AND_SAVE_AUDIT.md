# Eldoria balance and save-compatibility audit

Audit branch: `feat/fantasy-manhwa-3d-foundation`

## 1. AI economy investment audit

The following live AI decision values are read from `PrototypeCampaignBalanceSettings.Current` and serialized in `Resources/PrototypeCampaignBalance.asset`:

- Food emergency and optional-recruitment thresholds.
- Doctrine-specific military targets and settlement-expansion targets.
- King/prestige progression thresholds (using the existing rank requirements where appropriate).
- Economic reserve floors for food, wood, stone, iron, and gold.
- Frontier-defense reserve floors and defense investment gates.
- Vassal policy response thresholds and wartime pressure.
- Settlement founding and market-completion prestige rewards.
- AI field-unit valuation and food upkeep weights.
- Expansion cooldown base/variation, abstract production land divisor, and maximum loot share.
- Legacy abstract-economy facility investment target.
- AI field-army retreat thresholds, siege-readiness thresholds, cooldowns, and post-battle recovery.
- Strategic target-selection and retreat scoring weights, terrain movement costs, capture prestige/war-score rewards, and siege damage.
- Vassal strike dispatch thresholds, troop-share factors, reserve formulas, food affordability, and casualty-driven discontent.
- Player-versus-AI battle engagement distance and capture war-score composition.
- Settlement garrison capacity, upkeep, facility yields, fortification ratings, and AI frontier/settlement/defense site-selection weights.

The shared campaign command path remains authoritative for recruitment, facility costs, construction, settlement projects, and defense costs. AI does not receive a separate price table.

## 2. Fixed-number classification

### Tunable balance — must live in the balance asset
Examples: unit power/upkeep weights, resource costs/yields, reserve thresholds, doctrine targets, construction duration, recruitment batch/cost, diplomacy scoring, growth rates, AI cooldowns and investment thresholds.

### Simulation and data invariants — intentionally remain in code
- Non-negative resource and unit validation; overflow-safe arithmetic and saturating additions.
- Array/list bounds, null checks, enum validity, and save payload structural validation.
- Deterministic hash constants, hash salts, and the order in which deterministic decisions are evaluated. Changing these changes seeded outcomes rather than merely tuning their strength.
- The configurable 2–100 sovereign range and fixed legacy nine-region compatibility arrays; the former is a scenario rule, while the latter remain legacy save-format constraints.
- Facility type IDs, command enum values, and resource-field mappings; these are serialized/API identities, not balance.
- Queue maximums and settlement-project stage count where they define command/state validity. These must be changed as a coordinated rule/schema change, not by tuning an isolated number.
- UI layout coordinates, mesh dimensions, and camera geometry; these are presentation settings, not campaign balance.
- AI state field initializers that are superseded by canonical initialization; they remain serialized fallback defaults for older/missing-field payloads and are not the active starting-kit source.

### Intentional boundary
New sovereigns begin with exactly one capital tile. Additional territory is acquired through the shared expansion command path. The separate four-tile defeated-realm reconstruction rule is not a new-game starting entitlement.

## 3. Save compatibility findings

- The campaign save schema currently writes version 7. Village-march order persistence was added in the preceding combat-foundation work; this economy change adds no serialized campaign fields.
- Restore accepts save versions 0 through 7 and rejects versions above 7. Existing pre-v2 territory, pre-v3 fractional-production, pre-v4 army-state, and v6 scenario-setting compatibility paths remain in place; this economy change adds no campaign save fields.
- Existing migrations remain in place: pre-v2 territory migration, pre-v3 fractional-production defaults, and pre-v4 army-state compatibility.
- Current and legacy version-2 JSON round-trip checks already exist in `PrototypeIntegrityValidation`.
- AI ledgers, territory queues, wars, diplomacy, armies, and endgame state remain serialized independently of the balance asset.
- The balance asset is intentionally not copied into each save. A save therefore keeps its world/progress state, while future AI choices and newly issued orders use the balance values in the currently installed build.
- Queued construction orders retain their saved remaining campaign hours. New construction orders use the current level-based settings.
- Legacy negative construction-time sentinels are normalized when construction queues are copied/restored; the removed 30-second first-upgrade exception is not reintroduced.
- Save writes retain the existing temporary-file/backup replacement flow.


## 4. Terrain specialization retirement

- Settlement terrain specialization has been removed from current gameplay. New capitals, neutral villages, heirloom settlements, successor capitals, and player-founded settlements store the legacy specialization field as -1.
- Every new sovereign capital starts with the same level-2 farm; every newly founded settlement starts with the same level-1 farm. No terrain category selects a different starting specialist facility.
- Settlement passive production no longer adds a tier/development bonus based on terrain classification. Production comes from the tile's natural terrain yield and completed facilities.
- Player/AI facility site selection no longer prefers settlements by terrain specialization. It uses settlement maturity, prosperity/development, current facility level, and queue load.
- Existing save fields and obsolete balance-asset thresholds are retained for compatibility, but old specialization values are ignored by production and facility planning.
- Natural tile terrain yields (plain/forest/highland/snow) remain part of the world economy; this change removes settlement specialization, not the terrain map itself.

## 6. Active short-session playtest profile

The checked-in `Resources/PrototypeCampaignBalance.asset` currently uses an accelerated **short-session test profile**. This is a temporary test configuration, not the intended release balance. The balance asset remains the runtime source of truth; this section records why its active values differ from the normal baseline.

| Area | Active test values | Purpose |
|---|---|---|
| Starting treasury (identical kit for every sovereign) | Wood 600, Stone 500, Iron 350, Food 3,000, Gold 600 | Let every faction test construction, recruitment, and expansion immediately |
| Facility hourly yields | Farm 6, Pasture 3, Lumberyard 6, Quarry 3, Mine 3; Market 0 gold | Market is an exchange facility, not a gold producer |
| Construction work | Base 1h; levels 2–5: 1h, 2h, 3h, 4h | Exercise queueing and upgrades without long waits |
| Facility costs | Reduced to roughly half of the normal asset values | Allow testing several facility types |
| Field recruitment costs | Reduced; unit batch sizes and upkeep rules unchanged | Exercise multiple unit types while retaining resource trade-offs |
| Settlement garrison costs | Reduced; recruitment batch sizes unchanged | Test settlement defense recruitment |
| Settlement project | Wood 15, Stone 8, Gold 10 | Make settlement development testable early |
| Frontier claim | Wood 5, Food 3, Gold 2 | Exercise neutral-settlement/territory expansion early |
| Settlement growth | Tier multiplier 3, neighbor multiplier 4, prosperity support threshold 1 and support delta 2 | Make growth/prosperity feedback easier to observe |
| AI expansion cadence | Base 1 campaign hour + variation 1 | Observe AI expansion sooner |
| AI prolonged-war/stalemate checks | 24h; 16h / 12h / 8h | Reach AI war-resolution paths sooner |
| Treaty durations | Alliance 12h, other treaties 8h | Exercise diplomacy in shorter tests |

The profile deliberately does **not** remove unit upkeep, disable costs, change unit batch sizes, alter combat power/loss formulas, change faction count, or change deterministic generation. All sovereigns continue to receive the same starting resource bundle. Geography-dependent production remains distinct from equal starting treasury.

To restore the previous baseline, restore the prior values in `PrototypeCampaignBalance.asset` using version control; do not copy this temporary profile into a release build without a separate balance review. Existing saves retain their state, but future orders and AI decisions use the currently installed balance asset.



## 7. Gold income and market exchange

- Gold income is calculated from the sovereign's total owned settlement population plus the sum of lord-castle levels across those settlements. The active short-session profile uses 1 gold per 1,000 population per campaign hour and 3 gold per lord-castle level per hour.
- Population is aggregated across the whole owned territory before division, so several small settlements do not lose their combined population remainder.
- Market levels do not add gold income. A completed market unlocks exchange; the sum of market levels across the realm determines the maximum lots in one order.
- Active exchange rates per lot: pay 10 gold for 15 wood, 12 stone, 8 iron, or 30 food. A level-1 market supports up to 5 lots per order.
- Player and AI use the same PrototypeMarketExchangeRules transaction. Failed trades leave every resource unchanged. AI only exchanges when it has a market, holds gold above its reserve, and a material/food reserve is short.
- Diplomacy treaty income remains a separate diplomatic income source; it is not settlement/market production.

## 8. Validation boundary

The Editor menu 'Eldoria/Validation/Run Market and Gold Income Checks' checks exchange rates, market gating, order capacity, transactional failure behavior, and that population/castle levels—not market levels—determine gold income. The full Unity compile, all Editor validation suites, and live campaign playtest are still required in the Unity environment.


Editor validation coverage includes AI nation administration, campaign JSON round-trip, legacy payload compatibility, territory construction queues, cross-system integrity, and the new market/gold-income checks. The new economy settings are serialized in PrototypeCampaignBalance.asset; no campaign save fields were added. The balance class and asset must remain field-for-field aligned, and the asset must remain free of duplicate keys.

Repository review can verify source structure and serialized setting coverage. It cannot substitute for opening the project in Unity, compiling scripts/shaders, running the full Editor validation menu, or playing a campaign. Those runtime checks remain pending in the Unity environment.
