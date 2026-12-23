# Findings — playtest 20261223-111153 (agent b86b94)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...

**Scope note**: scoped system test requested by the player — measure the responsiveness of the
playtest pipe loop (where time actually goes: game process vs harness vs agent turn), playing
floor 1 only. Not a full QA/balance run.

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Idea | confirmed — fix adopted | Playtest latency measured: game is fast (~0.7 s/launch, ~0/command); the ~1 s child-PowerShell wrapper tax + agent loop dominate perceived slowness |

## F-01 — Playtest pipe-loop latency: measured breakdown; harness wrapper tax is the fixable part  [Idea — confirmed]
- **When**: this playtest's setup phase (pre-play), prod `70809fa` (v0.3), sandbox `b86b94`.
- **Source**: observed this run (player reported playtest "feels slow"; asked for a measurement).
- **Observed** (medians of 3 runs each, ms):
  - Child `powershell -NoProfile` spawn alone: **~1001** (793–1001) — the harness floor per turn.
  - Game exe direct, 2 commands: **752** (636–752). Same launch with 21 commands: **745** (624–672)
    → **per-command cost ≈ 0**; batched stdin lines are essentially free.
  - Full guide runner path (`run-turn.ps1` via child powershell): **1825** (1687–1825)
    → the wrapper adds ~1.0 s over launching the exe directly.
  - In-run autosave (every command serializes + writes the 13,304-byte run.json): resume+1 cmd
    med 1025 vs resume+11 cmds med 820 (one 4315 outlier, never reproduced; likely AV/IO noise)
    → **autosave imperceptible**.
  - Direct pipe from the agent's own shell (no child powershell, no cmd, no temp file):
    3 cmds [762, 679, 697]; 12 cmds [692, 678, 830] → steady ~0.7 s launch floor.
- **Expected**: n/a — measurement, not a defect. The game itself responds in single-digit ms per
  command; nothing in the game's hot path (parse → execute → print → autosave) is slow.
- **Repro**: methodology in RUNLOG.md (M01–M06); measurement script was transient
  (`<workdir>\measure.ps1`). Any machine can re-run the same six measurements.
- **Root cause**: not game code. Per-turn wall time = agent tool-call overhead + LLM inference
  (seconds, dominant) + harness plumbing (child powershell ~1 s + exe launch ~0.7 s via the
  guide's runner). The guide's `run-turn.ps1` is invoked through a fresh `powershell -NoProfile`
  child process every turn; that spawn is the largest *fixable* component.
- **Scope**: every playtest turn on every machine; affects all agents using PLAYTEST.md §2.4/§3.
- **Proposed fix** (harness/docs only, no game code):
  1. **Fast path in the guide**: launch the exe directly from the agent's own shell with piped
     stdin instead of spawning the runner through a child powershell — saves ~1.0 s/turn
     (~35–50% of the plumbing tax). Resume protocol inline: prepend `yes` when `saves\run.json`
     exists (one `Test-Path` in the same shell line). Evidence capture when needed: redirect the
     pipe to a file instead of `Tee-Object`.
  2. **Batch aggressively**: per-command cost is ~0, so the safe-to-batch list (§3) can be applied
     even more liberally — e.g. all info commands + a known-empty move in one turn.
  3. Optionally document the expected budget in PLAYTEST.md §3: game+plumbing < 1 s/turn via the
     fast path; everything else in a turn is agent-side latency, not the game.
- **Decision needed**: update PLAYTEST.md (§2.4/§3) with the fast path + batching note?
  Recommendation: yes — it is docs-only and cuts per-turn plumbing time in half.
- **Notes**: floor-1 playthrough continued on the same sandbox run using per-turn timing; see
  RUNLOG.md T-lines for real-world turn costs.
- **Resolution (2026-12-23)**: player approved the fast path. PLAYTEST.md revised in the commit
  accompanying this note: §2.4 now materializes `run-turn2.ps1` (dot-sourced fast path, pipelined
  RUNLOG line, per-turn timing), §3 rewritten around one-tool-call turns with the measured latency
  budget and loosened-but-safe batching rules, §5 gained a `brief` token-thrift note. Runner
  validated before committing: resume protocol, missing-`-Commands` guard, 1073 ms turn, and
  Unicode-safe RUNLOG append (file bytes verified; only the IBM437 console *display* mangles
  non-ASCII, the data path is intact).
