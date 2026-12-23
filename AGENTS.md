# Ash & Ember — agent instructions

Terminal roguelite RPG (.NET 8). This checkout is the **dev worktree**.

## Two worktrees, strict roles

- **DEV** (this repo, branch `dev`) — all development happens here: fixes, features, tests.
- **PROD** (`D:\SYM projects\rogueliterpgcmd`, branch `main`) — the released game. Playtests run
  against prod only. Never commit code directly to `main`; promote by merging `dev → main` and
  tagging a release. **Versioning: patch bumps for fixes** (`v0.5.1`, `v0.5.2`, …) — bump the
  minor (`v0.6`) only for feature releases. `v0.5` was the last minor bump.

## Findings & playtests

- Playtest reports live in `docs/playtest/` on this branch — the playtest agent commits them to
  prod and auto-syncs dev (guide: `docs/PLAYTEST.md` §6). Read them before fixing bugs; fixes
  reference finding IDs (e.g. "B1", "F-03").
- `docs/BACKLOG.md` is the consolidated finding index — the single place to check what work is
  open. Playtest agents add their row in the same turn they record a finding (guide §1 rule 6);
  fixing agents move rows to Fixed (with the commit hash) and leave resolution notes in the
  source FINDINGS.md. The backlog is empty when its Open table has no actionable rows.
- Never playtest or build playtest runs from this checkout. Dev builds/runs must set
  `ASH_AND_EMBER_SAVE_DIR=%APPDATA%\AshAndEmber-Dev` (use `AshAndEmber-dev.cmd`) so dev
  experiments never touch prod saves or playtest sandboxes.

## Before committing

- `dotnet build AshAndEmber.sln -c Release` and `dotnet test` must pass (120+ tests).
- Keep changes on `dev`; push both branches to `origin` when asked.