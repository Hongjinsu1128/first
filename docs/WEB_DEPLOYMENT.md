# ELDORIA Web Deployment

## Stable player build

The stable web build is published from `main` to GitHub Pages. Feature development continues on separate branches and is not public until merged to `main`.

Published player URL:

`https://hongjinsu1128.github.io/first/`

## One-time GitHub configuration

1. Open the repository **Settings → Pages**.
2. Under **Build and deployment**, set **Source** to **GitHub Actions**.
3. Ensure Actions are allowed to deploy Pages for this repository.
4. Merge the deployment workflow to `main`. The workflow builds, runs the combat test suite and TypeScript check, then publishes `dist`.

Initial deployment completed successfully from `main` on 2026-12-13. GitHub Actions run: https://github.com/Hongjinsu1128/first/actions/runs/49099870561. The build, artifact upload, and Pages deployment jobs all succeeded. The published URL is the address above; browser-level manual gameplay and device QA remain outstanding.

## Release safety

- A deployment is generated only from `main`.
- Pull requests and feature branches do not publish.
- The build command runs `npm run test:combat`, `tsc --noEmit`, and `vite build`.
- Browser local saves remain in each player's browser. They are not uploaded to the repository or shared between players.
- The current public build uses the existing GameState v3 and legacy live combat. Combat V2 remains isolated until integration, migration QA, and the separate G4 approval are complete.
- Keep portable JSON exports as backups before trying future versions. Do not assume a future schema migration is reversible without its release notes.
