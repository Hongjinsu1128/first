# ELDORIA — AI Start Here

## Project state
- Repository: `Hongjinsu1128/first` (web version).
- The original Godot 4 project is preserved separately.
- Phase 1–15 implementation is complete.
- **Runtime/gameplay development is paused.** Do not change code, rules, balance values, save schemas, or existing saves unless the user explicitly resumes or authorizes that work.
- Documentation cleanup and design clarification are permitted when requested.

## Read first
1. `docs/README.md` — current document index and source-of-truth map.
2. `docs/PROJECT_STATUS.md` — current implementation baseline and pause status.
3. Read only the relevant canonical source/design document for the requested task.

## Approved combat direction
The user selected CORE SPEC v1.0 as the target combat model (five unit types, five orders, four combat terrains) and explicitly approved U1–U15 as the C0 baseline. Read `docs/UNIFIED_COMBAT_RULEBOOK_DRAFT.md` for approved C0 laws and command semantics. Read `docs/COMBAT_C1_FORMULA_TEST_DRAFT.md` for the document-level C1 design candidate (through §28, including Q arithmetic, command boundaries, G-01–G-20, migration, and resolver integration). The document design is complete as a candidate, but C1 is not yet user-approved and runtime exact-match tests remain pending. Read `docs/COMBAT_IMPLEMENTATION_PLAN_DRAFT.md` for the staged implementation/QA/migration plan; it does not authorize implementation. `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md` is the source audit.

## Working rules
- Never treat archived documents as current instructions or authoritative status.
- Preserve existing saves, deterministic seed behavior, and the Godot project.
- Distinguish approved C0 rules from unapproved C1 proposals. Where C1 gives a candidate, preserve its candidate status until the user approves it; do not silently promote it to a rule.
- When implementation is resumed, use a feature branch and verify the exact commit with CI; do not claim local tests unless they were run locally.
- The user has previously authorized merging clean PRs after required checks pass, but do not merge when checks are pending or failing.
