# Playtest Report — 2026-12-23 (agent b86b94)
**Status**: FINAL
**Scope**: system-latency test (floor 1 only), requested by the player: "the playtest feels
slow — is the game slow to answer the agent?" Measures where wall-clock time actually goes in
the pipe-play loop, with a floor-1 playthrough as the real-world sample.

**Setup**: prod `main @ 70809fa` (v0.3), sandbox `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\b86b94\saves`,
seeded from live meta (44 embers, Ironclad, NG+0, no upgrades spent). Play turns used the
direct-pipe fast path (see F-01); measurement turns used the guide's `run-turn.ps1`.

## Summary

- **The game is not the bottleneck.** A warm game launch costs ~0.7 s and each command inside a
  launch costs essentially nothing (21 commands took the same time as 2). Per-command autosave
  (13 KB JSON) is imperceptible.
- **The fixable tax is the harness wrapper**: the guide's runner path spawns a child
  `powershell -NoProfile` per turn (~0.8–1.0 s on this machine) on top of the game launch —
  ~1.8 s/turn total vs ~0.8 s via a direct pipe from the agent's own shell. **F-01**.
- **The dominant per-turn cost is agent-side**: tool-call round trips + model inference between
  them (seconds). No game or harness change can remove it; batching more commands per turn is
  the lever, and batching is free (F-01 measurement).
- Floor-1 playthrough (12 turns) validated the whole loop: resume protocol, lore, shrine,
  combat pair (Defensive + Aggressive AI), drop + equip, name-targeting, batching, autosave,
  clean quit. No game bugs observed. v0.3 features visible in play: stairs-guard LOOK hint,
  `M lair` map legend entry.
- Balance sweep (`--simulate 200`) skipped deliberately: this run is scoped to system latency,
  and balance bounds are already covered by the test suite's simulation tests (153 passing).

## Measurement results (medians of 3 runs, ms)

| Layer | Cost | Notes |
|---|---|---|
| Child `powershell -NoProfile` spawn | ~1001 | harness floor per turn via the guide runner |
| Game exe launch (warm), 2 cmds | ~752 | .NET startup + banner + save load |
| Game exe launch (warm), 21 cmds | ~745 | **per-command cost ≈ 0** |
| Full guide runner path | ~1825 | wrapper tax ≈ +1.0 s vs direct |
| In-run command (autosave active) | ~820–1025 | 13,304-byte run.json per command; one 4315 outlier, never reproduced (transient AV/IO noise) |
| Direct pipe from agent shell | ~680–760 | fast path; 3 cmds and 12 cmds identical |
| Real play turns (fast path) | 799–2141 | median ~1000; max = a combat round |

## Run log

Condensed from RUNLOG.md: Ironclad, floor 1, seed per sandbox. Entered at Broken Alcove (2,2),
read lore, scraped the Gilded Shrine (+25g), fought the stairs-guard pair in Collapsed Stairwell
(4,1) — focused the Defensive skeleton through its block, killed both in 5 combat turns for
−5 HP total, looted Rat-Fur Bracelet (+2/+1/+3), quit at the stairs without descending (scope).
Final state: 48g, 33/41 HP, run saved and resumable.

## Bugs found

None in the game. One harness finding:

- **F-01** [Idea — confirmed]: playtest latency breakdown. Root cause of the *fixable* share:
  the runner is invoked through a fresh child powershell per turn (~1 s spawn) plus `cmd /c`
  and a temp file. Proposed fix (docs-only): PLAYTEST.md §2.4/§3 gains a fast path — pipe the
  turn file straight into the exe from the agent's own shell (prepend `yes` inline when
  `run.json` exists), redirect to a file instead of `Tee-Object` when capturing evidence.
  Secondary recommendations: batch aggressively (per-command cost is ~0, so the safe-batch list
  can be applied liberally), and document the expected budget (< 1 s game+plumbing per turn;
  the rest is agent-side). **Decision needed**: adopt the fast path in PLAYTEST.md? (Recommended: yes.)

## Balance observations

Not in scope. One incidental data point: the floor-1 guard pair (Bleak Skeleton + Ghoul) cost
a full-HP Ironclad 5 HP over 5 rounds — appropriately gentle for floor 1.

## UX & clarity notes

- Stairs-guard hint and `M lair` legend (v0.3) both appeared correctly in play.
- Every launch re-renders the resume prompt + full banner (~15 lines) before the first command.
  Harmless for latency, but noisy when piping many turns; a future `--quiet` flag for scripted
  sessions could reduce output volume (suggestion only — not a defect).

## Improvement suggestions

1. **Quick win**: adopt the F-01 fast path in PLAYTEST.md (~1 s saved per turn, docs-only).
2. **Quick win**: state in PLAYTEST.md that batched commands are ~free — agents should batch
   info sweeps and known-safe moves instead of one command per turn.
3. **Bigger idea (optional)**: a `--quiet`/`--no-banner` CLI flag for scripted play sessions.
4. **Not recommended**: keeping a game process alive across turns (named-pipe harness) — saves
   ~0.7 s/turn but adds real complexity and loses the crash-isolation the process-per-turn
   design gives. The agent loop dominates turn time anyway.

## What worked well

- The pipe-play loop itself: resume protocol, autosave-after-every-command, and EOF clean exit
  all behaved exactly as documented across 12 turns + 8 measurement launches.
- Batching paid off immediately: the fastest turn (799 ms) carried 3 commands.
- Name-targeting (`attack ghoul`, `equip rat`) made mid-combat decisions unambiguous.

## Sandbox state

Floor-1 run saved in the sandbox (stairs room, resumable; 48g, 33/41 HP, Rat-Fur Bracelet
equipped). Live player saves were never modified (meta seeded by read-only copy).
