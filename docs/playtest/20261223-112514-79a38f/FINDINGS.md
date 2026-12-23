# Findings — playtest 20261223-112514 (agent 79a38f)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...
Tested prod commit: caf632c (main). Sandbox: C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\79a38f\saves (seeded from live %APPDATA%\AshAndEmber\meta.json: 44 Embers, vigor/might/ward rank 1, ironclad unlocked+selected, NextSeed 1006, 2 runs/2 deaths, BestDepth 5).

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Minor | fixed — dc88f1d | Combat enemy numbers silently renumber after a kill; stale `attack 2` fails |
| F-02 | Minor | fixed — dc88f1d | Max-HP rewards silently also heal (Gilded +6, lore +2) with no heal line |
| F-03 | Cosmetic | fixed — dc88f1d | BossAttempts increments on reaching floor 5, even if the King is never fought |
| F-04 | Idea | addressed — dc88f1d tuning + fc1601f bot fix | --simulate 200 (Ironclad, vigor2/might1/ward2): 0% win rate, avg floor 3.67 |

## F-01 — Combat enemy numbers silently renumber after a kill  [Minor — confirmed]
- **When**: run 1, F1 Rat Warren (2,3), seed 1006 — first combat (Bleak Skeleton [1], Cave Leech [2]).
- **Source**: observed this run
- **Observed**: `attack 1` killed the Skeleton; then `attack 2` (the Leech's number from the combat banner) returned `You see no '2' here.` `look` then showed the Leech renumbered to `[1] Cave Leech - 10/10 HP`. The failed attack cost no turn (status still Turn 1, HP unchanged).
- **Expected**: either numbers stay stable for the fight, or the game re-announces renumbering / accepts the pre-kill number. A player reading the banner and acting in sequence should not need to re-`look` after every kill.
- **Repro**: fresh sandbox seeded as §header; `enter` (seed 1006); `n` (chest), `open`, `take all`, `w` (chest), `open`, `take all`, `s` (loot), `e`, `s`, `e`, `s` into Rat Warren (2,3); `attack 1` (kill Skeleton), then `attack 2`. Not re-runnable byte-for-byte without the exact loot path, but any 2-enemy room + kill-first-then-`attack 2` reproduces it deterministically from the code path below.
- **Root cause**: `src/AshAndEmber.Core/RunController.cs:1266` `HandleEnemyDeath` removes the dead enemy from `CurrentRoom.Content.Enemies` immediately; `ResolveEnemyTarget` (lines 1220-1226) resolves numeric targets against that live, now-shorter list (`enemies[index-1]`), and combat rendering enumerates the same list, so survivors renumber silently. No warning is emitted on renumber.
- **Scope**: every multi-enemy combat (basic attacks, abilities, `again`? — `again` replays last target resolution, check separately), any UI that caches numbers from a previous banner. Name targeting (`attack leech`) is unaffected.
- **Proposed fix**: assign each `EnemyInstance` a stable combat-slot ID at combat start (e.g. `CombatSlot = enemies.Count+1` stored on the instance) and resolve/render by that ID; or, simpler, on a kill log a line `The Cave Leech is now [1].` Keep name targeting as-is. Add a regression test: 2 enemies, kill #1, then `attack 2` (old number) still targets the survivor (or, if renumbering is kept, assert the renumber is announced).
- **Decision needed**: none — implement as proposed (stable slots preferred; announcement-only is the minimal acceptable fix).
- **Notes**: recoverable — re-`look` or use names. No turn/HP cost on the failed command, which is good. Also noted incidentally: Cave Leech poison (stacks 1, duration 2) ticked once then vanished from `status` — consistent with `StatusSystem.TickEntity` decrementing stacks to 0 and removing it (src/AshAndEmber.Core/Systems/StatusSystem.cs:20-31); not filed separately.

## F-02 — Max-HP rewards silently also heal  [Minor — confirmed]
- **When**: run 1, F3 (2,2) Gilded Shrine then (4,2) lore tablet, seed 1006.
- **Source**: observed this run
- **Observed**: HP was 30/55 after a potion. Gilded `choice 1` printed only `Warmth floods through you. +6 max HP.` and the lore read printed only `The words settle into your bones. +2 max HP.` Later `status` showed 38/63 — i.e. +8 HP with no heal line anywhere in between. Verified against `saves/run.json` (Hp 38, MaxHp 63) for QA state-consistency only.
- **Expected**: the log states both effects (e.g. `+6 max HP and heal 6`), or max-HP increases do not heal (design choice). Silent heals break HP bookkeeping a player does between `status` checks.
- **Repro**: any Gilded Shrine blessing roll 2 (`choice 1`, -20g) and/or a 25%-chance lore tablet (`read`) at HP below max: HP rises by the same amount as the max-HP gain, unannounced.
- **Root cause**: `src/AshAndEmber.Core/RunController.cs:1866-1869` — blessing 2 does `BaseHp += 6; RecalculateStats; CombatSystem.Heal(p.Entity, 6);` then logs only `+6 max HP`. Same pattern at `RunController.cs:513-518` (`ReadLore`): `BaseHp += 2; Heal(..., 2);` then logs only `+2 max HP`.
- **Scope**: Gilded blessing 2 and lore rewards only (checked: Old Blood pray/blood, shrine scrape — no heal). Any other `BaseHp +=` + `Heal` pair with a max-only log line would be the same defect; grep `BaseHp +=` to audit.
- **Proposed fix**: append ` (+N HP)` / a second heal line in both log messages (use the return value of `CombatSystem.Heal` so a capped heal at full HP prints the actual amount, 0 allowed). No behaviour change. Add a test: apply blessing 2 / lore reward at HP < max and assert the returned log mentions the heal (or assert Hp increased by N — the heal itself is presumably intended).
- **Decision needed**: none — implement as proposed (announce the heal). If the heal is unintended, say so and remove the two `Heal` calls instead — that is the only design fork.
- **Notes**: benign (player gained HP), but it made me suspect a state bug and check the save file mid-run.

## F-03 — BossAttempts counts reaching floor 5, not fighting the King  [Cosmetic — confirmed]
- **When**: run 1, death on F5 (4,2) before the King room; sandbox meta BossAttempts 1→2, BossWins 0.
- **Source**: observed this run
- **Observed**: I died to a Venom Stalker on floor 5 and never entered the Ashen King fight, yet `meta.json` BossAttempts incremented (seeded meta: 1; final: 2). The accounting screen itself did not claim a boss attempt.
- **Expected**: "Boss attempts" should count King encounters (entering the boss fight), or be renamed to reflect "reached floor 5".
- **Repro**: reach floor 5 and die before the King room — `BossAttempts` increments on run end.
- **Root cause**: `src/AshAndEmber.Core/AppController.cs:319` in `FinishRun`: `if (state.Floor >= 5) Meta.Stats.BossAttempts++;` — floor-based, no King-encounter flag.
- **Scope**: lifetime stats only (Sanctum banner, `status`); no gameplay effect. `BossWins` is correctly victory-gated (line 320-323).
- **Proposed fix**: track a `BossEncountered` flag set when the King combat starts (wherever the boss fight is initialised in RunController), increment only on that flag; or rename the stat/label to "Reached floor 5". Add a test: die on floor 5 pre-boss → BossAttempts unchanged (if flag approach chosen).
- **Decision needed**: none — implement as proposed (encounter flag). Renaming is the only alternative.
- **Notes**: stats-only; harmless, but it inflated my seeded history (previous owner also "attempted" the boss without necessarily fighting him).

## F-04 — Simulation: 0% win rate at current meta (Ironclad)  [Idea — confirmed]
- **When**: review phase, `--simulate 200` with sandbox meta after my run (Embers 52, Ironclad, vigor 2 / might 1 / ward 2).
- **Source**: observed this run (review phase)
- **Observed**:
  ```
  Runs: 200   Wins: 0   Win rate: 0.0 %
  Avg floor reached: 3.67   Avg embers/run: 25.4
  Floor 3: 88   Floor 4: 90   Floor 5: 22
  ```
  No runs died on floors 1-2; 11% reached floor 5; none won. My human run mirrors this: reached F5 (4,2) and died to a pre-King room at 15 HP.
- **Expected**: unknown target — README claims ~15 focused runs to kill the King. If the bot were a reasonable proxy, 0/200 at a mid-game meta (44 starting Embers, 2 prior deaths to F5) suggests the King/F5 gauntlet is over-tuned, OR the bot underplays (it never buys upgrades between runs? check SimulationRunner). Needs a decision on target win rate before tuning.
- **Repro**: `$env:ASH_AND_EMBER_SAVE_DIR=<sandbox with vigor2/might1/ward2 ironclad>; dotnet run --project src/AshAndEmber.Cli -- --simulate 200` — deterministic enough at this sample size (0/200 has a tight upper bound).
- **Root cause**: not a code defect — balance. SimulationBot (`src/AshAndEmber.Core/Simulation/Simulation.cs`) is a competent greedy bot (heals <45%, weakest-first, class abilities), so 0% is not obviously bot incompetence. Verified: `SimulationRunner.RunMany` (line 388) clones the input meta for every iteration and never spends Embers, so the meta is frozen by construction — the sim measures "win rate at exactly this meta", not a progression curve.
- **Scope**: all classes? Only Ironclad was simulated here. King phases, F5 enemy scaling, and Ember income (25.4/run avg vs my 46) all interact.
- **Proposed fix**: first check SimulationRunner's between-run Ember handling; then run `--simulate` per class and at higher upgrade tiers (e.g. vigor/might/ward 4) to find where win rate lifts off 0. Tune only after a target is agreed (e.g. 5-15% for a focused player at ~15 runs).
- **Decision needed**: yes — (1) target win rate for the bot at this meta, and (2) whether the bot should spend Embers between runs. Recommendation: bot spends like a player (survivability first), target ~10% by rank 4-5.
- **Notes**: my run earned 46 Embers (1.8x the bot average) by clearing most of every floor and buying two potions — thorough exploration pays, which the bot's skipped-room logic may undervalue.

## Resolutions (2026-12-23, dev agent — shipped in prod v0.5/v0.6)
- **F-01**: fixed in `dc88f1d` — stable combat slots (`EnemyInstance.Slot`); numeric targeting and rendering use the stable ID, surviving kills/renumbering.
- **F-02**: fixed in `dc88f1d` — max-HP rewards now announce the heal (Gilded blessing 2, lore tablets).
- **F-03**: fixed in `dc88f1d` — BossAttempts only counts real King fights.
- **F-04**: addressed in `dc88f1d` (ember tuning + `--simulate-progression`) and `fc1601f` (sim bot uses class abilities — the frozen-snapshot 0% readout was partly bot weakness). Recommendation in the entry (bot spends Embers between runs) is what `--simulate-progression` implements.
