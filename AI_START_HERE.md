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
The user selected CORE SPEC v1.0 as the target combat model (five unit types, five orders, four combat terrains). This is a design direction, not permission to implement. Foundational combat invariants must be separate from versioned balance parameters. See `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md`.

## Working rules
- Never treat archived documents as current instructions or authoritative status.
- Preserve existing saves, deterministic seed behavior, and the Godot project.
- Do not invent decisions where the canonical documents show unresolved questions.
- When implementation is resumed, use a feature branch and verify the exact commit with CI; do not claim local tests unless they were run locally.
- The user has previously authorized merging clean PRs after required checks pass, but do not merge when checks are pending or failing.
