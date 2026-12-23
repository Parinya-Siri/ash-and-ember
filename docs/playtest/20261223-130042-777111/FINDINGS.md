# Findings — playtest 20261223-130042 (agent 777111)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...
Tested version: prod `dc88f1d` (tag v0.5), branch main. Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\777111\saves` (seeded from live `%APPDATA%\AshAndEmber\meta.json`: 44 Embers, vigor/might/ward rank 1, ironclad unlocked+selected, 2 runs/2 deaths, BestDepth 5, NextSeed 1006).

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Cosmetic | fixed — d0e55c7 | "The The Ashen King" double article in combat log |
| F-02 | Major | fixed — fc1601f | `--simulate` 0/200 wins misleads: bot never uses Ironclad damage abilities, never sells, rushes stairs; silently runs NG+1 |
| F-03 | Idea | fixed — 6973f01 | Lore pool only 2 quotes per floor band — duplicates in adjacent rooms |

## F-01 — "The The Ashen King" double article in combat log  [Cosmetic — confirmed]
- **When**: run 1, F5 (5,1) The Ashen Throne, T152–T153.
- **Source**: observed this run.
- **Observed**:
  ```
  You hit the The Ashen King for 19 damage.
  The The Ashen King is afflicted. (Stun x1, 1 turn(s))
  ```
  Same pattern for other enemies whose names start with "The" would occur anywhere the generic `the {Name}` format is used.
- **Expected**: "You hit The Ashen King …" (single article).
- **Repro**: fresh sandbox, Ironclad, reach F5 boss (seed 1006 run won in 154 turns), attack the King once. Not re-runnable cheaply; evidence is the RUNLOG T152–T153 output above (raw turn output not captured to evidence/ — see Notes).
- **Root cause**: `src/AshAndEmber.Core/Data/EnemiesData.cs:204` names the boss `"The Ashen King"`, while the generic combat log at `src/AshAndEmber.Core/RunController.cs:1263` formats `$"You hit the {target.Name} …"`. Same article-doubling pattern at RunController.cs:909 (Cinders), :914 (Venom), :1253 (miss), :1356 (skeleton ally), :1482 (death line) — any enemy named with a leading "The" doubles it.
- **Scope**: all generic `the {Name}` log sites for any enemy whose `Name` begins with "The" (currently only the Ashen King in EnemiesData). Hardcoded boss lines (RunController.cs:1502/1507/1514/1599) already spell the full name correctly and are unaffected.
- **Proposed fix**: strip a leading "The " when formatting at those generic sites (small helper, e.g. `DisplayName(name)` returning name without a leading article, used in place of raw `Name` in the `the {…}` templates), OR rename the enemy to "Ashen King" and update the four hardcoded boss lines + accounting text. Prefer the helper: it protects future "The …" names. Add a test asserting the hit log for the King reads "You hit The Ashen King".
- **Decision needed**: none — implement as proposed (helper preferred).
- **Notes**: cosmetic only; no gameplay effect. Raw output was not captured to evidence/ this run (harness -Capture not used); RUNLOG entries T152–T153 quote the lines verbatim.

## F-02 — `--simulate` 0/200 wins at post-win meta misleads balance judgement  [Major — confirmed]
- **When**: review phase, after the victory (sandbox meta: NgPlus=1, vigor 2 / might 1 / ward 2, Ironclad, 278 Embers).
- **Source**: observed this run (review phase).
- **Observed**:
  ```
  Simulating with your current Sanctum progress...
  (Embers: 278, class: Ironclad, upgrades: vigor 2, might 1, ward 2)
  Runs: 200   Wins: 0   Win rate: 0.0 %
  Avg floor reached: 3.41   Avg embers/run: 49.5
  ```
  The same upgrade ranks (NG+0) were just won by hand in 154 turns. `--simulate-progression 60` from a fresh meta reached its first boss kill on run 14 (README target ~15), so the game is not unwinnable — the snapshot sweep is misleading.
- **Expected**: a `--simulate` sweep should be interpretable: it should state the NG+ cycle it is running and use a bot whose skill is known. As shipped it silently clones the post-victory NG+1 meta and plays with a bot that never uses Ironclad's two damaging abilities.
- **Repro**: win once (NG+1 begins), then `ASH_AND_EMBER_SAVE_DIR=<sandbox> dotnet run --project src/AshAndEmber.Cli -- --simulate 200` → 0 wins. Evidence: review-phase output above (not captured to evidence/ file; see Notes).
- **Root cause**: three compounding things. (1) `src/AshAndEmber.Cli/Program.cs:40-45` loads the current meta (including `NgPlus=1` after a win) and `SimulationRunner.RunMany` clones it per run (`src/AshAndEmber.Core/Simulation/Simulation.cs:389-391`) — NG+ scaling applies, but the header never prints it. (2) The Ironclad branch of `SimulationBot.CombatDecision` (`Simulation.cs:94-103`) only ever uses Rally (conditionally) and plain `attack` — it never issues `ability shieldbash` / `ability hammertoss`, the two abilities that carried every elite in my run. (3) `DungeonDecision` (`Simulation.cs:308-324`) pathfinds straight to the stairs, skipping most loot/shrine/chest rooms off the path, and `ShopDecision` (`Simulation.cs:128-169`) only buys — it never sells junk to fund potions.
- **Scope**: every `--simulate` balance readout for Ironclad (and any class whose damaging abilities the bot ignores); anyone tuning from snapshot win rates will over-nerf/over-buff. `--simulate-progression` is less affected (SpendPolicy stacks many upgrade ranks, compensating for bot weakness).
- **Proposed fix**: (a) print `NG+<n>` in the `--simulate` header (Program.cs:44). (b) Teach the Ironclad bot: Shield Bash the first living enemy when off cooldown and healthy enough, Hammer Toss when off cooldown; keep Rally for low-threat sustain. (c) Optionally sell inventory gear that scores below equipped in `ShopDecision`. Add a test that the bot issues `ability shieldbash` against a 2-enemy room. Re-run `--simulate 200` on a frozen NG+0 meta after the change and record the delta in the next playtest report.
- **Decision needed**: Is the bot intended as a *weak lower bound* (keep it dumb, label it as such) or as a *representative* player? Options: (1) keep dumb + label "lower bound" in header (recommended if the goal is a safe floor for tuning); (2) improve bot abilities/selling and treat win rate as representative. Either way (a) the NG+ header print should land — recommend (1) + ability use, i.e. a "competent but greedy" bot.
- **Notes**: not a game bug — a tuning-tool trust issue. The human win (NG+0, seed 1006) and progression first-win at run 14 suggest balance is roughly on target for Ironclad; do not use the 0/200 number alone for balance changes.

## F-03 — Lore pool is only 2 quotes per floor band  [Idea — open]
- **When**: run 1, F2 (5,0) and (4,0) both read "We sealed the lower gates…"; F4 (4,1) and (5,2) both read "The last map-maker…".
- **Source**: observed this run.
- **Observed**: 7 lore reads; 2 pairs of identical quotes in adjacent rooms. Reward (+2 max HP / +2 HP) fired 3 times.
- **Expected**: flavour text should not repeat within one floor; the reward rate looked fine.
- **Repro**: any run reaching two lore rooms on the same floor band. Root cause is the pool, not RNG: see below.
- **Root cause**: `src/AshAndEmber.Core/Systems/GenerationSystem.cs:318-339` defines exactly 2 lore lines per floor band (1-2, 3, 4-5) and picks one at random per room (`rng.Pick`, line 339). Reward is a flat 25% roll in `RunController.cs:517` — that part behaves as coded (3/7 ≈ expected).
- **Scope**: all lore rooms on all floors.
- **Proposed fix**: expand each band to 4–5 lines (no code-structure change; just data). Optional: track used quotes per floor during generation so a floor never repeats a line. Add a generation test asserting distinct lore text within one floor if tracking is added.
- **Decision needed**: none — implement as proposed (content expansion; low risk).
- **Notes**: cosmetic/flavour only.

## Resolutions (2026-12-23, dev agent — shipped in prod v0.6, tag on e76a7d1)
- **F-01**: fixed in `d0e55c7` — `RunController.WithArticle(name, sentenceStart)` renders exactly one article; applied to every generic combat-log site (also covers b7f62e F-05). Regression test: `AshenKingCombatLogNeverDoublesTheArticle`.
- **F-02**: fixed in `fc1601f` — recommended option implemented ("competent-but-greedy lower bound"): the Ironclad bot now fires Shield Bash then Hammer Toss whenever off cooldown (stable-slot targeting); `--simulate` header prints the NG+ cycle and labels the bot a LOWER BOUND. Selling gear was left out (marked optional in the finding). Delta recorded as requested: progression first kill moved run 14 → 7; fresh-meta snapshot 0/200 wins but avg floor 3.54 → 3.81, F5 reach 11% → 22%.
- **F-03**: fixed in `6973f01` — every floor band expanded from 2 to 5 quotes; `GenerateLore` tracks quotes used on the floor and draws only unused ones. Tests: per-floor uniqueness + pool depth ≥ 4 distinct quotes per band.
