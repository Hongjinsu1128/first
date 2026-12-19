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
- The 45–54 starting-faction guard and fixed legacy nine-region compatibility arrays; these are current format/world constraints.
- Facility type IDs, command enum values, and resource-field mappings; these are serialized/API identities, not balance.
- Queue maximums and settlement-project stage count where they define command/state validity. These must be changed as a coordinated rule/schema change, not by tuning an isolated number.
- UI layout coordinates, mesh dimensions, and camera geometry; these are presentation settings, not campaign balance.
- AI state field initializers that are superseded by canonical initialization; they remain serialized fallback defaults for older/missing-field payloads and are not the active starting-kit source.

### Intentional boundary
The four-tile opening-core guarantee is a world-generation/AI progression contract shared by the opening map layout and AI expansion planner. It remains a rule until the world-generation contract is redesigned as a whole.

## 3. Save compatibility findings

- The campaign save schema remains version 5. This audit does not add or remove serialized campaign fields.
- Existing restore logic accepts versions 0 through 5 and rejects versions above 5.
- Existing migrations remain in place: pre-v2 territory migration, pre-v3 fractional-production defaults, and pre-v4 army-state compatibility.
- Current and legacy version-2 JSON round-trip checks already exist in `PrototypeIntegrityValidation`.
- AI ledgers, territory queues, wars, diplomacy, armies, and endgame state remain serialized independently of the balance asset.
- The balance asset is intentionally not copied into each save. A save therefore keeps its world/progress state, while future AI choices and newly issued orders use the balance values in the currently installed build.
- Queued construction orders retain their saved remaining campaign hours. New construction orders use the current level-based settings.
- Legacy negative construction-time sentinels are normalized when construction queues are copied/restored; the removed 30-second first-upgrade exception is not reintroduced.
- Save writes retain the existing temporary-file/backup replacement flow.


## 4. Active short-session playtest profile

The checked-in `Resources/PrototypeCampaignBalance.asset` currently uses an accelerated **short-session test profile**. This is a temporary test configuration, not the intended release balance. The balance asset remains the runtime source of truth; this section records why its active values differ from the normal baseline.

| Area | Active test values | Purpose |
|---|---|---|
| Starting treasury (identical kit for every sovereign) | Wood 600, Stone 500, Iron 350, Food 3,000, Gold 600 | Let every faction test construction, recruitment, and expansion immediately |
| Facility hourly yields | Farm 6, Pasture 3, Lumberyard 6, Quarry 3, Mine 3, Market 6 | Make the effect of a completed facility visible within a short session |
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

## 5. Validation boundary


Editor validation coverage exists for the AI nation administration, campaign JSON round-trip, legacy v2 payload shape, territory construction queues, and cross-system integrity. This audit adds checks for AI tuning configuration, configurable AI unit valuation, and configurable post-battle recovery. The short-session profile changes only serialized balance values and does not add save fields. The balance class and Resources asset currently contain 569 matching serialized tuning fields; the asset was checked for duplicate keys.

Static repository checks can verify source structure and serialized setting coverage. They cannot substitute for opening the project in Unity, compiling scripts/shaders, running the full Editor validation menu, or playing a campaign. Those runtime checks remain pending in the Unity environment.
