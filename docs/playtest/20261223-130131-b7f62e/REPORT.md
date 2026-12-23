# Playtest Report — 20261223-130131 (agent b7f62e)
**Status**: FINAL
**Setup**: Ironclad (current selected class), upgrades bought this session: Vigor 1→2 (18 Embers) + Ward 1→2 (20 Embers), 44→6 Embers before entering. Arguments: empty (one full run, current Sanctum setup, player-like Ember spending). Prod commit under test: `dc88f1d` (main, "v0.4 playtest fixes + tuning: first kill run 22 to 14"). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\b7f62e\saves` (seeded read-only from live `%APPDATA%\AshAndEmber\meta.json`: 44 Embers, vigor/might/ward rank 1, ironclad, NextSeed 1006, 2 runs/2 deaths, BestDepth 5). Playtest folder: `docs/playtest/20261223-130131-b7f62e/`. Seed played: 1006. Concurrent agent: `20261223-130042-777111` (same seed/build path; they won their run — see Balance observations).

## Summary
- One full run, Ironclad, seed 1006: floors 1–4 **fully explored** (every shrine, chest, lore tablet, elite and lair), floor 5 gauntlet cleared, King engaged (53/95 damage — brought him to ~44%), fled at 3 HP, died to a second rest-ambush. Final accounting: floor 5, 18 kills credited (19 actual — F-04 under-count), 51 combat rounds, 543 gold, **+75 Embers (total 81)**.
- **F-04 (Critical)**: enemies killed by DoT ticks skip ALL death rewards — gold, drops, kill credit, message. Root cause pinned: EndRound's DoT-death loop iterates `LiveEnemies` (already filtered to alive), so it can never fire. The same path skips `EndRun(true)` — a King killed by poison/burn would never count victory (only escape: abandon = zero payout). Observed live: a Venom Stalker poison-tick kill paid nothing.
- 5 findings total: 1 Critical (F-04), 1 Minor (F-03 consumable text), 1 Idea (F-02 affix economy), 2 Cosmetic (F-05 article doubling — overlaps concurrent agent's F-01; F-01 one-off display anomaly, unresolved, likely harness artifact).
- The concurrent agent (777111) **won the same seed** — the King is beatable; my `--simulate-progression 60` puts the first boss kill at **run 14**, exactly the README's ~15-run target (v0.4 tuning from run 22 confirmed).
- No crashes, no save corruption, no unwinnable states beyond F-04's boss edge case. 163/163 tests pass. Live player saves never touched.

## Run log
Condensed from RUNLOG.md (152 runner turns, T01–T153; seed 1006, War Banner +1 ATK, omen per floor):
- **Sanctum**: 38/44 Embers on Vigor 2 + Ward 2 (survivability-first, mirroring the prior F5-reaching build).
- **F1 (Shrines Wake, 65% monsters)**: two untrapped chests (Hauberk/Mace/Totem gear chain → ATK 11), Old Blood blood-offering (−8 HP, +1 ATK), lore +2/+2, Gilded blessing (+5% CRIT), stair pair (Skeleton+Ghoul) cleared, Rat Warren (Leech CRIT-killed one-shot; Skeleton block mechanic learned). Descent: ATK 13, HP 33/51.
- **F2 (Quiet Deep)**: loot + Golem/Hound fight (first ability use: Hammer Toss one-shot Hound, Shield Bash one-shot Ghoul), stair pair (Plague Bearer applied poison + "mutation" — DoT exchange learned), potion before descent. Descent: ATK 14, HP 38/51.
- **F3 (Shrines Wake)**: Nameless whisper-heal (+8), trapped chest (−5 HP for +7g — bad trade, prior report's pattern repeated), Idol of the Pit smashed (+20g; revealed Martyr's Crown evaluated as a losing swap), Old Blood #2 (+1 ATK), **elite Cinder Wraith** (Burn-on-me mechanic; Duskbow of Cinders dropped+equipped), **Grave-Warden lair** (CRIT Hammer Toss 37 opener; +35g hoard; zero damage taken). Descent: ATK 14, HP 41/51 after potion.
- **F4 (Quiet Deep)**: triple room (Acolyte+Golem+Stalker, 89 HP — won at 28/51 via Shield Bash/spare management; **Serrated Dagger of Venom +5 dropped+equipped**), merchant (2 potions + Pilgrim's Robes of Venom; all junk sold by name, +271g), Gilded blessing (+6 max HP/heal — prior F-02 fix verified in-game), stair elite Wraith **one-shot by CRIT Hammer Toss (45)**, full-HP rest before F5. Descent: ATK 16, HP 60/60, gold 430.
- **F5 (no omen — gauntlet)**: fight 1 Ember Matron+Venom Stalker (CRIT HT 47 one-shot Matron; lair ransack +32g & Widow's Axe; Stalker **DoT-killed by poison tick → F-04 manifested**: no gold/message/credit); fight 2 Cursed Revenants ×2 (stun-duration misread → 5/60 HP crisis → Rally line survived at ~10 HP); rest-ambush #1 (Ashen Berserker 53 — won the attrition fight via weaken/stun at ~10 HP); **King fight at 10/60**: SB stun opener, defend-blocked Cleave, Rally buffer, HT/SB rotation to 42/95, Phase 2 (thralls+enrage) chip to 3/60, **fled successfully**, rest-ambush #2 (Stalker+Berserker at 18/60) → flee failed (crit 15 + 14) → **death**. King left alive at 42/95 in the throne room (persists in run state).
- Cause of death: failed 50% flee vs Stalker CRIT + Berserker at 18/60 HP, 0 potions (ledger: 5 acquired, 5 used — RUNLOG-authoritative).

## Bugs found
From FINDINGS.md (full entries with repro/root-cause/fix there; F-IDs preserved for the dev fix trail):

### F-04 — DoT-tick kills skip ALL death rewards; King DoT death never counts victory  [Critical — confirmed, observed this run]
- Observed: F5 Stalker died to a poison tick — no `falls! +gold` line, gold unchanged (478→478), no drop, no kill credit (accounting Kills 18 vs 19 actual).
- Root cause: `RunController.cs:1568-1571` (EndRound) loops `LiveEnemies.ToList()` checking `!Alive` — but `LiveEnemies` (line 144) filters `.Where(e => e.Entity.Alive)`, so the branch is unreachable. `HandleEnemyDeath` (1273-1308) skipped entirely: Kills++, gold, drops, mini-boss hoard, Leech heal, and the **only `EndRun(true)` in the codebase** (1306). Victory check at 1627 still ends combat, masking the skip. King DoT death ⇒ no accounting, no Embers, soft-stuck cleared throne room (only abandon = zero payout).
- Scope: every DoT kill, every run; boss case untested in vivo (code-path certain). Player-side DoT deaths and ally deaths ARE handled (1578, 1572-1576).
- Fix: iterate `CurrentRoom.Content.Enemies.ToList()` in EndRound instead of `LiveEnemies`. Regression tests: DoT kill pays gold+Kills; boss DoT kill ⇒ RunOver && Victory.
- Decision needed: **none** — implement as proposed.
- Evidence: evidence/F-04-dot-kill.txt, evidence/run1-accounting.txt, evidence/run1-death-raw.txt.

### F-03 — Shop consumables list no effect text  [Minor — confirmed, observed this run]
- `Draught of Dew - no enchantment - 18 gold` — effect (Regen 3 ×3 rds, RunController.cs:633-638) invisible; buy decision blind. Stock/inventory render `ShortSummary()` (Item.cs:16-26) which omits consumable effects.
- Fix: append effect snippet for `Consumable != null` items in listings. Test: stock line contains "Regen". Decision needed: **none**.

### F-02 — Item affixes add zero buy/sell value  [Idea — confirmed, observed + code-verified]
- Affixed Duskbow sold identical to plain (19g); merchant prices off base-stat `Value` (ItemsData.cs:35,51); `Affix` (Item.cs:12) never touches it. Prior report called Cinders items "the single most valuable item found" — economically worthless.
- Fix guideline: affix premium on Value at generation (+15-25 flat or +20-30%). **Decision needed: yes** — (a) price affixes in (recommended; matches power, sim scoring already does — Simulation.cs:206) or (b) keep affix-blind economy and document it. Premium size is the balance question.

### F-05 — "the The Ashen King" doubled article  [Cosmetic — confirmed; OVERLAP: concurrent agent's F-01 owns the ID]
- Templates `the {Name}` (RunController.cs:1263 et al.) + def name `"The Ashen King"` (EnemiesData.cs:204). Their finding lists all sites (909, 914, 1253, 1356, 1482). Fix: article helper or rename def. Decision needed: **none**. Cross-referenced per §0 overlap rule.

### F-01 — One-off stale/mismatched Sanctum display during upgrade purchase  [Cosmetic — open, UNRESOLVED]
- T03 output showed pre-purchase banner (44), "Vigor rises" for a ward purchase, stale status (26) — while the save file was correct (6, ward 2). Not reproducible in 3 controlled attempts; code paths verified sound (BuyUpgrade prints resolved def's Name; SaveSystem synchronous, no cache). Output matches a *different* command sequence against the seeded meta — concurrent-agent activity overlapped the window (both agents hit identical `Add-Content: Stream was not readable` harness failures then). Best explanation: harness/output-capture artifact, not the game. Recorded for transparency; **do not chase unless reproduced with raw capture**. Decision needed: none.

Also noted (no finding, covered elsewhere): lore pool repetition observed at F3 (4,1)/(5,3) — concurrent agent's F-03 owns it; `State.DamageToBoss` ignores DoT ticks on the King (accounting showed 53 = direct hits only) — cosmetic stat inaccuracy, same DoT-tracking family as F-04 (noted in evidence/run1-accounting.txt).

## Balance observations
- **Frozen sim** (`--simulate 200`, post-run sandbox meta: vigor 2/might 1/ward 2, 81 Embers): 0 wins, avg floor 3.67, F5 reach 11% (22/200), avg 42.5 Embers/run. Identical distribution to the prior playtest (same frozen ranks — the sim doesn't spend Embers, and the concurrent agent's F-02 additionally documents bot-policy weaknesses: no Ironclad abilities used, no selling, stairs-rush).
- **Progression sim** (`--simulate-progression 60` — new in dc88f1d): first boss kill **run 14** (victory run: +276 Embers, might6/vigor6/ward5). Matches the README "~15 focused runs to kill the King" target; the v0.4 tuning (run 22→14) is confirmed by measurement. This is the headline positive: the intended arc now exists and is measurable.
- **Human reach vs kill**: I reached F5 and put 53/95 into the King on run 3 with rank-1/2 upgrades; the concurrent agent won the same seed with better late-fight rolls (CRIT 61 Hammer Toss + Greater Potion +26). The King is hard-but-fair; the win window exists for well-rolled runs and the progression arc for persistent ones.
- **F5 lethality spikes**: both F5 rests ambushed (2/2; 35% each — unlucky but the ambushes were Berserker-class lethal at my HP). The forced flee→rest→ambush loop is punishing; after fleeing a boss, the next rest is a second coin-flip on death. Consider an ambush cooldown after a boss flee, or weaker F5 ambush tables.
- **Ember income**: +75 for a thorough F5 run (vs prior report's 46, sim bot's 42.5) — income scales with depth/kills/boss damage. 81 total after one run means Sytheblade (75) is now affordable — a real choice opens up.
- **Potion economy**: 5 acquired / 5 used / 0 at death — tight but functional; merchant potions at 20g are fair value.
- **Trapped chests**: −5 HP for +7g again (F3) — second report in a row of negative-EV trap chests; consider buffing contents or softening trap damage.
- **Rest mechanics**: once-per-room confirmed (QA checklist item behaves); +14-15 per rest.

## UX & clarity notes
- **DoT kills are silent** (F-04's worst UX face): no message at all — the player cannot tell they just lost gold/drops/credit; the accounting then under-reports Kills (18 vs 19). Any fix should also make the kill visible.
- **Lingering DoT after the killing blow**: the gauntlet's last Revenant-fight poison ticks took me 6→2 HP *after* my finishing hit, during EndRound — nearly cost the run. Mechanically consistent, but players finishing fights at low HP deserve a beat of clarity (e.g. statuses clearing on combat end, or a warning).
- **Block vs statuses**: a blocked hit still applies on-hit statuses (poison through block observed; King's Burn through Defend likewise). Consistent with "the hit landed" semantics, but untested player expectation is usually "blocked = prevented". Worth a tooltip/GDD line either way.
- Consumable effect text (F-03) and the article doubling (F-05/their F-01) as above.
- Lore pool repetition (their F-03): identical quote in two adjacent F3 rooms.
- **What helped**: shop "stock re-numbers after each purchase — LOOK before batching" warning (prevented a mis-buy); name-based selling (batched 9 items safely); the resume-`yes` protocol; `brief` mode; combat banners showing enemy HP/affix telegraphs ("raises a guard", "mutates", "slips into the shadows") made every fight readable.

## Improvement suggestions
Prioritized:
- **Quick wins**: F-04 one-line fix (+ the two regression tests); F-03 consumable effect text; F-05/article helper.
- **Medium**: affix pricing (F-02 — needs the design decision); lingering-DoT clarity on combat end; ambush cooldown after boss flee (F5 fairness).
- **Bigger ideas**: DamageToBoss should count DoT ticks (stat honesty); trapped-chest EV pass; consider surfacing affix power in the accounting (e.g. "affixed items found") to make drops feel valuable.

## What worked well
- The progression simulation now lands the designed ~15-run arc (run 14 first kill) — tuning verified by measurement, and the new mode answers the prior playtest's open question about bot Ember-spending.
- Mechanical solidity: 163/163 tests, zero crashes, perfect save integrity across 152 turns; every shop/shrine/combat subsystem behaved as documented (renumber warnings, once-per-room rest, block pools, stun/weaken/veil interactions, DoT-through-miss).
- Floor identities via omens (Quiet Deep vs Shrines Wake) genuinely changed play style per floor.
- Affix drops created real build progression (Duskbow of Cinders → Serrated Dagger of Venom → Robes of Venom) — loot felt meaningful.
- The concurrent agent's same-seed victory proves the difficulty ceiling is reachable — the game is hard, not unfair.

## Latency
152 runner turns, avg 1310 ms/turn, ~199 s total plumbing time (timing.csv). One `Add-Content: Stream was not readable` harness failure mid-run (runner patched to .NET AppendAllText; timing row lost — plumbing only). No autosave growth observed.

## Sandbox state
Final sandbox meta: Embers 81; vigor 2/might 1/ward 2; ironclad selected; Runs 3, Wins 0, Deaths 3, BestDepth 5, TotalKills 43, BossAttempts 2, NextSeed 1007, NgPlus 0. run.json deleted on death (accounting completed); the throne-room state (King alive at 42/95) was discarded with the run. Live player saves were never modified — read once for seeding at setup; verified untouched after the run (meta.json LastWriteTime 10:20:54, pre-dating this session's first launch).