# Playtest Report — 2026-12-23 (agent 46f51d)
**Status**: FINAL
**Setup**: Ironclad (seeded class), meta-seeded sandbox (Embers 44; vigor/might/ward r1). Pre-run Ember spend: Vigor→r2 (18), Fortune→r1 (12). Arguments: empty → one full run, player-like decisions incl. Ember spending. Prod commit under test: `caf632c` (branch `main`, tag v0.4). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\46f51d\saves`. Seeded-from meta snapshot: Embers 44, Runs 2/Wins 0/Deaths 2, BestDepth 5, TotalKills 25, NextSeed 1006. Playtest folder: `docs/playtest/20261223-112319-46f51d/`.

## Summary
- One full run: **death on Floor 5** (Hall of Cinders), gauntlet fight 2 — Wraith crit (19 dmg thru block) at 19/45 HP after an unlucky evade round. Reached the deepest content; never engaged the Ashen King. +43 Embers (total 57).
- 5 findings: 1 Major (balance: sim bot **0/200 wins**, avg depth 3.54 — conflicts with README's ~15-runs-to-King target), 3 Minor (Turns-stat semantics, shop re-index trap, BossAttempts semantics), 1 Cosmetic (map legend). All with root causes pinned.
- The run itself was clean mechanically: no crashes, no state corruption, save/resume worked across ~135 turns, meta accounting verified consistent post-run.
- Carried-over check: the morning report's equip-by-name issue is **fixed in this build** (verified by probe — BestOf picks the better same-named item).
- F4's "Quiet Deep" breather floor produced the run's hardest fight (Venom Stalker + Hollow Knight took me to 6/49) — omen promise vs reality mismatch noted under balance.

## Run log
(condensed from RUNLOG.md; seed 1006, Ironclad)
- **F1** (Shrines Wake omen, 10 rooms): full sweep. Gilded Shrine → -20g for +1 ATK blessing; Old Blood pray failed (no penalty). Geared: Iron Mace +3, Rusted Hauberk, Hex Charm. Stairs guardian pair (Skeleton+Ghoul) won with Hammer Toss focus. 80g, 41/49.
- **F2** (Ember Bloom): full sweep (12 rooms). Trap chest -9 HP. Merchant: Strength Elixir (+2 ATK perm), potions; sold 8 junk (+121g). Leech-enchanted Ashwood Club found. Guardian pair (Bone Golem + Skeleton) won, 39/49. 212g.
- **F3** (Ember Bloom again): full sweep. Nameless gamble won (+40g). Second merchant: Curseling bought, junk sold (+115g) → 404g. **Elite Marrow Knight 42HP killed in 4 actions for 7 damage** (Weaken+Stun template) — felt appropriately elite but manageable. 416g entering F4.
- **F4** (Quiet Deep): first move pulled a double (Venom Stalker evade/poison + Hollow Knight guard) — run's lowest point **6/49**; won via Rally/Stun/potion discipline. Idol of the Pit → took cursed **Martyr's Crown** (+3 ATK/-4 HP/+8% CRIT). Merchant: bought Leather Jerkin (+4% CRIT/Aegis) + Greater Healing; loot rolled **+6 ATK Rusted Shortsword** and +5 Venom dagger (depth rares). Final build ATK 19 / DEF 4 / CRIT 19%. F4 elite (Marrow Knight 44) one-shot-crit'd in 3 actions, zero damage taken.
- **F5** (Hall of Cinders): gauntlet 1 (Grave-Warden 57 + Doomcaller 34) won with caster-priority + crit Shield Bash; lair bonus +32g & Obsidian Bead. Gauntlet 2 (Wraith + Living Shadow): Hammer Toss missed (wraith evade), took 7+12 → 19/45; next round Wraith crit 19 → **death**. 18 kills, 43 combat rounds, 536g, +43 Embers.
- Post-run QA probes (deliberate, seed 1007 then abandoned): 4/4 bad-argument parser probes returned sensible errors; abandon did not pollute meta.

## Bugs found
(From FINDINGS.md — full entries with repro/root cause/scope/fix live there; F-IDs preserved for the dev fix trail.)

- **F-01 [Cosmetic — confirmed]** Map legend omits the `.` glyph (no-room cells). Root cause: `RunController.cs` — `CellSymbol` line 2118 returns `"."`, legend at line 2110 doesn't list it. Fix: append `.  (no room)` to the legend string. Decision: none.
- **F-02 [Minor — confirmed]** "Turns" stat counts only combat rounds but displays/summarizes like a run turn count (status header `RunController.cs:2034`; accounting `AppController.cs:335`; increment only at `RunController.cs:1604`). Fix: rename labels to "Combat Rounds" (safer than redefining the counter, which Simulation.cs copies). Decision: none (rename recommended).
- **F-03 [Minor — open]** Shop stock re-indexes after each purchase; batched `buy <n>` can grab a different item than intended (hit this live: intended 2nd potion, got Draught of Dew). Mitigated by post-purchase stock re-print. Fix options: HELP-line clarification (recommended) or stable item IDs/name-based buying. Decision: none — clarification proposed.
- **F-04 [Minor — confirmed]** "Boss attempts" increments for any run ending on floor ≥5 (`AppController.cs:319` in `FinishRun`), even dying in the F5 gauntlet without facing the King. Fix: `if (state.Victory || state.DamageToBoss > 0)` or a dedicated BossEngaged flag; rename alternative. Decision: none — one-line fix proposed.
- **F-05 [Major — open]** Balance: `--simulate 200` → **0 wins (0.0%)**, avg floor 3.54 (F3 113 / F4 65 / F5 22), avg embers/run 24.5. My human-style run died on F5 gauntlet fight 2 despite a strong build; F4 "breather" floor produced the run's hardest fight. Conflicts with README's "~15 focused runs to kill the King". Root cause: difficulty curve at F3-F5 vs supply (potion economy 12HP/~20g, ember income, double-enemy room composition with evade/poison/guard mechanics). Fix levers: soften F3-4 scaling/composition, potion potency/drop, +20-30% ember income; re-sim after each (target: bot 5-15% wins, avg depth ≥4.2). **Decision needed: YES** — (1) is the bot a valid difficulty proxy? (2) which levers? (3) adjust the README target instead? Recommendation: bot-as-floor, apply enemy-scaling + potion-economy levers first, re-simulate.
- **Carried-over re-verification**: morning report (2026-12-23-102129) equip-by-name issue — re-verified against `caf632c`: `FindInventoryItem`/`BestOf` (`RunController.cs:535-567`) picks the better same-named roll; probe confirmed (+3 over +2). **Fixed in this pass — no action.** (Recorded here per guide; not given a new F-ID since it dissolved.)

## Balance observations
- **Sim sweep (200 runs, sandbox meta vigor2/fortune1)**: 0.0% wins, avg depth 3.54, 56.5% of deaths on floor 3. Even discounting bot limitations (no pull control, naive gold use), 0/200 is below any plausible "wins sometimes" bar → F-05.
- **Ember income**: sim avg 24.5/run; my deep run earned 43. Upgrade costs 12-30/rank → ~1-2 ranks/run. Funding pace is plausible IF wins/deep runs happen; with the current curve most runs end F3-F4 at ~20-25 embers.
- **Difficulty spikes observed personally**: F4 first-move double (Stalker+Hollow Knight, 6/49 low point) on a floor whose omen promises sparse monsters and weaker enemies; F5 gauntlet fight 2 (Wraith evade + 12-dmg Shadow rounds) ended the run. F3 elite was well-paced (4 actions, 7 dmg taken) — the Weaken/Stun template works; elites are beatable when their mechanics are respected.
- **Potion economy**: 12 HP/pot at 20g, with F4-F5 enemies hitting 8-19/round late — potions alone can't out-pace boss/gauntlet damage; Rally (+20% max) and out-of-combat drinking were the real sustain. Leech affix (+1/kill) quietly valuable on trash-heavy floors, dead on boss.
- **Positive**: crit builds feel great (19% crit decided the F4 elite and F5 gauntlet 1); lair bonus (+32g + beaded trinket) is a lovely reward moment; depth-scaled rare rolls (+6 sword, +5 venom dagger) made F4 loot exciting.

## UX & clarity notes
- Map legend missing `.` (F-01); "Turns" mislabel (F-02); shop re-index trap (F-03) — all recorded with fixes.
- Enemy index shift after a kill ("You see no '2' here") is correct but took me a beat — the combat re-print of targets would help; minor.
- Good clarity moments: trap chest telegraphed damage precisely; shrine odds always stated; "It already poisoned you. Probably." is excellent flavor that turned out to be mechanically honest (40% on-hit poison, verified in data).
- Harness note (not a game bug): the playtest folder saw intermittent external file locks this session; recording used retry-appends. No lines lost after the fix.

## Improvement suggestions
- **Quick wins**: legend glyph (F-01), label renames (F-02, F-04), shop HELP line (F-03) — all one-liners.
- **Medium**: F-05 tuning pass (enemy scaling F3-4, potion economy, ember income) with sim re-runs as the acceptance gate; consider a "Quiet Deep means it" guarantee (e.g., no double-enemy rooms on that omen, or guarantee its loot cache early) so omens match expectations.
- **Bigger ideas**: post-kill target re-print in combat; stable shop item IDs across purchases; a stats tooltip defining "Turns"/"Boss attempts" in-game (HELP).
- **Positive design notes to keep**: Weaken/Stun vs guard-heavy elites reads beautifully; cursed-item tradeoffs (Martyr's Crown) are interesting decisions with real math behind them; lair ransack bonus; depth-scaled affix rolls.

## What worked well
- Save/resume across ~135 turns and two process-per-turn launches: zero state drift; every number I tracked (gold, HP w/ Leech procs, crit math ×2 per GDD, poison ticks, block absorption) reconciled against the code.
- The Accounting block on death is clear and actionable (embers, next affordable upgrade).
- Honest-play friendly: all odds stated up front (shrine %, plague flavor, omen effects); nothing hidden that I could verify.

## Sandbox state
Final sandbox meta: Embers 57, upgrades vigor 2 / might 1 / ward 1 / fortune 1, Ironclad, Runs 3 / Wins 0 / Deaths 3, BestDepth 5, TotalKills 43, BossAttempts 2 (see F-04), NextSeed 1007 (probe run seed 1007 abandoned — run.json deleted, stats unpolluted). No run in progress. **Live player saves were never modified** (seeded by one read-only copy at setup; all writes went to the sandbox).
