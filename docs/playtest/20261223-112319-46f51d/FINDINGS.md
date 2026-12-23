# Findings — playtest 20261223-112319 (agent 46f51d)

Prod build under test: `caf632c` (branch `main`, tag v0.4). Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Cosmetic | fixed — dc88f1d | Map legend omits the `.` glyph rendered for no-room cells |
| F-02 | Minor | fixed — dc88f1d | "Turns" stat counts only combat rounds but reads like a run turn count (status + accounting) |
| F-03 | Minor | fixed — dc88f1d | Shop stock re-indexes after each purchase; batched `buy <n>` can grab the wrong item |
| F-04 | Minor | fixed — dc88f1d | "Boss attempts" counts any run ending on floor >=5, even without facing the King |
| F-05 | Major | addressed — dc88f1d tuning + fc1601f bot fix | Balance: sim 0/200 wins, avg depth 3.54 — conflicts with README ~15-runs-to-King target |

## F-01 — Map legend omits the `.` glyph (no-room cells)  [Cosmetic — confirmed]
- **When**: run 1, F1, turns T03/T13, map command at (2,2) and (2,1), seed 1006.
- **Source**: observed this run.
- **Observed**: map renders `.` for cells beside visited rooms (e.g. row 0: `. # . . .`), but the legend line only documents `@ you  # room  > stairs  $ merchant  + shrine  ~ lore  ! chest  * loot  X monsters  M lair  ? unexplored`. `.` is unexplained.
- **Expected**: legend should explain every glyph the map can render, or the renderer should not emit undocumented glyphs.
- **Repro**: enter any run, `map` — `.` cells appear next to room clusters; legend lacks the entry. Evidence: map output in transcript T03/T13 (not captured to file; trivially re-runnable: new sandbox → enter → map).
- **Root cause**: `src/AshAndEmber.Core/RunController.cs` — `CellSymbol` line 2118 returns `"."` when `!map.Rooms.ContainsKey(id)`, while the legend built in `MapLines` line 2110 lists no `.` entry.
- **Scope**: only the dungeon map legend. All other screens list their glyphs fully.
- **Proposed fix**: append `.  (no room)` (or `· empty`) to the legend string at RunController.cs:2110, keeping column alignment. Regression test: none needed (pure string), or assert every glyph returned by CellSymbol appears in the legend string.
- **Decision needed**: none — implement as proposed.
- **Notes**: does not block play; `?` vs `.` is still distinguishable, but a first-time player cannot tell what `.` means.
## F-02 — "Turns" stat counts only combat rounds, displayed as if it were the run turn count  [Minor — confirmed]
- **When**: run 1, F2 start, `status` right after descending — "Floor 2, Turn 5" after ~30 total commands (F1 had ~25 non-combat turns).
- **Source**: observed this run.
- **Observed**: `status` shows `--- Ironclad (Floor 2, Turn 5) ---`. F1 start showed Turn 0; after 5 combat actions on F1 it showed Turn 5; on F2 with zero combats it still shows 5. The end-of-run accounting (`THE ACCOUNTING` block) also prints `Turns: N`.
- **Expected**: a player reads "Turn 5" as the run's turn count (or the floor's). It silently counts only combat rounds — exploration turns (movement, looting, shrines, shop) never increment it. Neither GDD nor README defines the metric.
- **Repro**: fresh sandbox → enter → move/loot ~10 turns without combat → `status` shows Turn 0 despite ~10 turns elapsed. Evidence: transcript T29/T30 (status outputs above).
- **Root cause**: `src/AshAndEmber.Core/RunController.cs` line 1604 — `State.Turns++` sits in combat round upkeep only (inside the end-of-combat-round method). Displayed at RunController.cs:2034 (status header) and AppController.cs:335 (accounting summary).
- **Scope**: both displays (status header, accounting). `Simulation.cs` lines 360/407 copy `state.Turns` — changing increment semantics would shift sim output, so a label change is safer than redefining the counter.
- **Proposed fix**: rename the displayed label, not the counter: status line → `(Floor {State.Floor}, Combat Rounds {State.Turns})` (RunController.cs:2034) and accounting → `Combat Rounds: {state.Turns}` (AppController.cs:335). Alternative (bigger change): increment on every player command for a true turn count — not recommended without checking sim/balance impact.
- **Decision needed**: none — implement as proposed (label rename), unless the user prefers a true turn counter.
- **Notes**: cosmetic-adjacent but misleads run summaries; severity Minor for information value, not gameplay.
## F-03 — Shop stock re-indexes after each purchase; batched `buy <n>` can grab the wrong item  [Minor — open]
- **When**: run 1, F2 merchant (5,3), T57. Intended `buy 7` (Elixir) + `buy 1` + `buy 2` (two potions); got Elixir + potion + Draught of Dew because stock shifted after the first potion purchase.
- **Source**: observed this run.
- **Observed**: stock was [1] Potion, [2] Potion, ... After `buy 1`, the second potion moved to [1] and everything shifted up; the next `buy 2` hit what had been [3] (Draught of Dew, 18g). Gold spent on an unintended item.
- **Expected**: either stable indices within a shopping session, or a guard/warning when an index now maps to a different item than when the list was first shown.
- **Repro**: fresh sandbox → reach any merchant → `look` (note indices) → `buy 1` → `buy 2` — second buy resolves against the shifted list. Evidence: T57 transcript above (three stock blocks show the shift explicitly).
- **Root cause**: shop stock is a list re-indexed on every purchase (stock display + buy resolution both use live positions). No stable item IDs in the shop command path (RunController shop handling; `BUY <n>` resolves against current stock order).
- **Scope**: shop only (buy/sell by index). Same hazard exists for `sell <n>` if a player batches sells against a stale inventory listing — inventory also re-indexes on remove.
- **Proposed fix**: cheapest: when a buy/sell shifts indices, no code change strictly needed — the post-purchase stock print already mitigates. Better UX: accept `buy <name>` partial matching like dungeon items, or print a one-line hint after an index-based buy when the bought item differs from what the pre-buy listing suggested (hard to detect without state). Recommendation: leave mechanics as-is, add a shop HELP line: "Stock renumbers after each purchase — re-check indices between buys."
- **Decision needed**: none — propose the HELP-line clarification; mechanics change optional.
- **Notes**: self-inflicted (I batched buys without re-reading stock between them); game was transparent about the shift. Minor severity because recoverable and mitigated by the stock re-print.
## F-04 — "Boss attempts" counts any run ending on floor >=5, even without facing the King  [Minor — confirmed]
- **When**: run 1, death on F5 gauntlet fight 2 (never reached the Ashen King); sandbox meta.json showed BossAttempts 1 -> 2 after the run.
- **Source**: observed this run (QA state-consistency check of sandbox meta.json).
- **Observed**: died in the floor-5 gauntlet before the boss; Sanctum stats then showed "Boss attempts: 2" (seeded 1 + this run). The run never engaged the King.
- **Expected**: "Boss attempts" should mean attempts against the Ashen King (the stat sits next to "Boss kills" and the accounting separately reports "Damage dealt to the King"). Dying in the F5 gauntlet is not a boss attempt in the natural reading.
- **Repro**: fresh sandbox -> enter -> die anywhere on floor 5 before the King fight -> check meta.json / Sanctum stats: BossAttempts incremented. Evidence: sandbox meta.json diff + transcript T133 accounting.
- **Root cause**: `src/AshAndEmber.Core/AppController.cs` line 319 in `FinishRun`: `if (state.Floor >= 5) Meta.Stats.BossAttempts++;` — floor reached, not boss engagement. Displayed at AppController.cs:167.
- **Scope**: lifetime stats only (Sanctum banner + meta.json). No gameplay effect. Existing seeded stats used the same rule, so historical numbers are consistent with the (wrong) definition.
- **Proposed fix**: count real engagements only: `if (state.Victory || state.DamageToBoss > 0) Meta.Stats.BossAttempts++;` (DamageToBoss already exists — AppController.cs:341). Edge case: dying to the King in phase 1 having dealt 0 damage would not count — acceptable, or add a dedicated `BossEngaged` flag set when the King fight starts (cleaner, touches RunController boss-fight setup). Alternative (zero-risk): rename the display to "Floor-5 attempts". Recommendation: DamageToBoss/Victory check (one-line, no new state); dedicated flag if precision matters later.
- **Decision needed**: none — implement the one-line fix; flag-based variant optional.
- **Notes**: found via sandbox meta QA (permitted state-consistency read). Live saves untouched.
## F-05 — Balance: sim win rate 0.0% (200 runs), avg depth 3.54 — conflicts with README's ~15-runs-to-King target  [Major — open]
- **When**: review phase, post-run balance sweep (`--simulate 200` against sandbox meta: vigor 2 / might 1 / ward 1 / fortune 1, Ironclad).
- **Source**: observed this run (`dotnet run -- src/AshAndEmber.Cli -- --simulate 200` with ASH_AND_EMBER_SAVE_DIR=sandbox).
- **Observed**: Wins: 0/200 (0.0%). Avg floor 3.54. Distribution: F3 113 (56.5%), F4 65 (32.5%), F5 22 (11%). Avg embers/run 24.5. My own human-style run: died on F5 gauntlet fight 2 (never saw the King) despite a strong build (ATK 19, CRIT 19%, 4 potions+Greater+dew) — and the F4 double-fight (Wraith-free: Venom Stalker + Hollow Knight) took me to 6/49.
- **Expected**: README targets ~15 focused runs to kill the King — implies a skilled player wins sometimes within ~15-30 attempts. A tuned heuristic bot scoring 0/200 with most deaths on floor 3 suggests the F3+ difficulty wall is far above the resources the game supplies.
- **Repro**: fresh sandbox seeded with any mid-meta → `=<sandbox>; dotnet run --project src/AshAndEmber.Cli -- --simulate 200`. Evidence: sweep output quoted above (also in RUNLOG T136).
- **Root cause**: not a single line — difficulty curve. Data points from the run: F3 elite (Marrow Knight 42HP) was fine, but F3-F4 rooms routinely pack 2 enemies with evasion/poison/guard mechanics (Venom Stalker 25% evasion + poison re-applies; Hollow Knight +7 guard cycles; Living Shadow); F5 gauntlet pairs 57HP+34HP then 33HP+33HP with an evade-heavy Wraith critting for 19. Potion economy (12HP/pot, ~20g) and ember income (avg 24.5/run vs 12-30/upgrade rank) lag the curve. Note: bot != skilled human (no pull control, naive shrine/gold usage), but 0/200 is below any plausible 'wins sometimes' bar.
- **Scope**: floors 3-5 enemy HP/ATK scaling, elite/gauntlet composition, potion drop rate & potency, ember income (ComputeEmbers), upgrade costs.
- **Proposed fix** (tuning, pick after decision): (a) soften F3-F4 double-room frequency/HP (+5-10% enemy HP downscale on F3-4, or fewer 2-enemy rooms); (b) raise potion drop rate or base potency 12→15; (c) raise ember income ~20-30% (ComputeEmbers) so the ~15-run target has funding; (d) re-run --simulate 200 after each change, target: bot win rate 5-15%, avg depth >=4.2.
- **Decision needed**: YES — (1) Is the sim bot an acceptable difficulty proxy, or should tuning target human playtesting? (2) Which lever(s): enemy scaling, potion economy, ember income, or gauntlet composition? (3) Should the README's ~15-run target be adjusted instead? Recommendation: treat bot as a floor (0% is too low even for a bot), apply (a)+(b) first, re-simulate.
- **Notes**: does not block any other finding; pure balance/tuning question for the user.

## Resolutions (2026-12-23, dev agent — shipped in prod v0.5/v0.6)
- **F-01**: fixed in `dc88f1d` — map legend documents the `.` glyph.
- **F-02**: fixed in `dc88f1d` — label renamed to "Combat Rounds" (counter semantics kept; sim output unaffected).
- **F-03**: fixed in `dc88f1d` — shop prints a re-numbering warning ("Stock re-numbers after each purchase — LOOK before batching BUYs").
- **F-04**: fixed in `dc88f1d` — BossAttempts only counts real King fights (Victory/DamageToBoss gate).
- **F-05**: addressed in `dc88f1d` — ember payout tuned (+7/floor ×1.3), `--simulate-progression` mode added (fresh meta, spends Embers between runs; first kill run 14), README/GDD updated. Later compounded by `fc1601f` (sim bot now uses class abilities; first kill run 7). The 0/200 snapshot number is no longer the balance readout — use progression mode.