# Backlog — consolidated finding index

The single place to check what work is open (AGENTS.md convention). Playtest agents add rows in
the same turn they record a finding (PLAYTEST.md §1 rule 6); fixing agents move rows to **Fixed**
(with the commit hash) and leave resolution notes in the source FINDINGS.md. The backlog is empty
when the Open table has no actionable rows.

Sources consolidated 2026-12-23 from the two concurrent playtests of prod `e76a7d1` (v0.6):
- **30116e** — `docs/playtest/20261223-145028-30116e/` (findings F-01…F-07)
- **a5532c** — `docs/playtest/20261223-145044-a5532c/` (findings F-01…F-03)

Source folders' F-IDs are folder-scoped (the two agents used the same IDs for different findings);
backlog rows carry their own B-IDs and cite sources. Fixes happen in the **dev** worktree
(`D:\SYM projects\ash-and-ember-dev`, branch `dev`); reference B-IDs + finding IDs in fix commits.
Baseline: 172/172 tests pass at `e76a7d1`.

## Open

| ID | Sev | Item | Source | Root cause → fix | Decision needed |
|----|-----|------|--------|------------------|-----------------|
| B-01 | Major | Weapon affixes (Venom/Cinders) apply Poison/Burn on evaded/veiled attacks — violates the B1 landed-hit rule | 30116e F-01 = a5532c F-02 (a5532c committed first; they own the canonical F-ID) | `RunController.cs:906` calls `ApplyWeaponAffixOnHit` unconditionally; gate on `!result.Evaded && !result.Veiled` (mirror 1033-1035) + regression test | rides with B-03 |
| B-02 | Minor | Blocked-hit log prints post-block loss first — "hits you for 5 damage (7 blocked)" reads as fully blocked (raw was 12) | a5532c F-01 | display-only: print `result.Damage` in `LogHit` (1271-72), `EnemyStrike` (1475-78), `BossAct` (1540-42); math correct (`CombatSystem.cs:28-32`) | none |
| B-03 | — | Should abilities also apply weapon affixes? (currently basic-attacks-only; `DealAbilityDamage` never calls the affix path) | a5532c F-02 decision | options: (a) apply on any landed hit — a5532c recommends (a); (b) keep basic-only, document it | **YES** — rec (a) |
| B-04 | Cosmetic | Negative stats render "+-4 HP" / "+-1 DEF" everywhere items are listed | 30116e F-02 = a5532c F-03 | `Item.cs:19-22` `ShortSummary()` hard-codes "+" on all four stat lines; sign-aware format (e.g. `Signed(int)` helper) + test | none |
| B-05 | Minor | Enemy Veil text "(Veil — your next strike will pass through.)" reads as a player buff; it guarantees the attack misses | 30116e F-03; a5532c UX note agrees | reword `RunController.cs:1423`, e.g. "(Veil — the next strike against it will miss.)"; match player-side clarity at 1091 | none |
| B-06 | Cosmetic | "Combat round N" shows cumulative run turns (State.Turns), never resets, displayed out of combat | 30116e F-05 | `RunController.cs:2067` — use `State.Combat.Round` in combat, omit clause out of combat | none |
| B-07 | Minor | "You can't use that." when the item isn't carried — conflates not-found with not-usable | 30116e F-06; a5532c UX note ("You have no Healing Potion." kinder) | `RunController.cs:594` vs `599` — differentiate messages; mirror for equip (662/667) if applicable | none |
| B-08 | Minor | Shield Bash's +4 Block is dead value vs a stunned single target (stun skips the only attack the block could absorb; EndRound wipes block — working as coded, design smell) | 30116e F-04 | options: (a) reword ability text to set expectations; (b) change block persistence (touches Defend/alls); (c) leave as-is (block works in multi-enemy fights) | **YES** — rec (a); (b) only as deliberate balance pass |
| B-09 | Idea | Evasion invisible until it whiffs — `EvasionChance` (10-35, Skirmishers) never surfaced; melee can't plan (30116e went 0-for-7 vs F4 Wraith) | 30116e F-07 | options: (a) show evasion in combat look/examine; (b) HELP/bestiary note on veil rhythm; (c) tune elites down (→ B-13); (d) mystery | **YES** — rec (a)+(b) now, hold (c) for B-13 |
| B-10 | Balance | F4–F5 potion economy / elite relief valve — both runs hit the F4 stairs-guard elite with empty potion pockets; no guaranteed merchant F4/F5 | both reports (a5532c: 0 potions end of F3; suggestion: guaranteed lair potion drop or merchant access) | design pass; re-run `--simulate` after | **YES** — which relief valve |
| B-11 | Balance | King gauntlet tuning review — ~52% of bot runs reach F5, ~3.5% win; the gauntlet is the wall, not the descent | both sims (30116e: 1.5% wins/avg floor 4.29; a5532c: 3.5%/4.40, 104 reached F5, 7 won) | tuning pass on F5 gauntlet + King phases; bot = lower bound, human playtests weigh in | **YES** — scope |
| B-12 | Balance | Trapped-chest trap rate high for reward — 3 of 5 opened trapped (-6/-6/-9 HP) for coins only; safe chests gave items | a5532c balance observations | tuning pass (trap rate vs reward, or telegraphing) | none |
| B-13 | Balance | Skirmisher elite evasion tuning — evasion 25 + Veil cycle + burn-on-hit makes F3/F4 stairs-guards luck-dominated for melee | 30116e F-07c; both runs died F4 | tune after B-09 decision; re-run `--simulate` to verify | none (follows B-09) |
| B-14 | Idea | Blood Moon "extra loot cache" imperceptible in play — mechanic exists (`GenerationSystem.cs:186`) but unnoticeable | 30116e observation | make the extra cache notable (log line / visible marker) | none |
| B-15 | Idea | Rest safety visibility — rest (+12-13 HP, once/room) is a strong safe heal; is the 35% ambush risk visible enough where it matters? | a5532c balance observations | UX/tuning pass | none |

**Suggested bundling**: B-04/05/06/07 = one text/display PR (closes four records); B-01+02 = one
combat-log correctness PR (both touch the same loggers); B-03 decides alongside B-01.

## Fixed

*(none yet — this index starts 2026-12-23)*

Historical: earlier playtest findings (b86b94, 46f51d, 79a38f, 777111, b7f62e) were resolved in
commits d0e55c7, fc1601f, 6973f01, e76a7d1, 0b5eae2 and marked resolved in 738aa23 — pre-index,
no rows needed. See those folders' FINDINGS.md/REPORT.md for details.

## Positive notes worth preserving (don't "fix" these)

- Cursed-item ecosystem: reveal-before-decide (Idol of the Pit), curse-lock communicated, Curseling escape hatch — praised by both agents.
- Lore rooms granting +2 max HP (25%) — delightful; no-repeat quote pool working (777111 F-03 fix visible).
- Omen-driven floor variety changed route decisions in both runs.
- Item resolution (B2): exact-name-first + "Which one?" + BestOf tie-break — flawless; trinket swaps return displaced items; drops auto-loot.
- Failed commands consume no turn; honest failure text (gamble/trap messages).