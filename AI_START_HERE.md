# Eldoria AI Development Guide

## Active project
- Unity 6 project in `unity/` is the only active game runtime.
- Open the Unity project from the `unity/` directory.
- Active branch: `feat/fantasy-manhwa-3d-foundation`.

## Development rules
- Make game changes in Unity C# and Unity assets.
- Keep game rules deterministic: the same seed and command sequence must produce the same result.
- Player and AI must use the same validated command path.
- Do not introduce parallel simulation or economy systems.
- Preserve existing save compatibility unless a migration is explicitly designed.
- UI-only state must not be persisted.
- All new player-facing UI text must be Korean.
- Do not add unrelated runtimes, deployment targets, or tooling.

## Core design
- Strategic map owns territory, settlements, diplomacy, armies, and expansion.
- Domestic settlement UI owns building management and facility levels.
- Neutral villages are real settlement records, not decorative map objects.
- Every sovereign starts with equal initial resources and territory.
- Avoid decorative objects that can be mistaken for gameplay systems.

## Verification
- Run Unity compilation and Editor validation when an available Unity environment permits.
- Clearly distinguish static source checks from Unity compile and runtime testing.
- Never claim a Unity test passed unless it was actually executed.
