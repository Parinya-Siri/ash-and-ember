# Playtest Report — 2026-12-23 (agent 30116e)
**Status**: FINAL
**Setup**: Ironclad, current Sanctum setup per brief (no pre-run purchases; arguments empty = one full run, player-like decisions incl. Ember spending). Prod commit under test: `e76a7d1` (branch `main`, tag v0.6). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\30116e\saves`. Seeded from live `%APPDATA%\AshAndEmber\meta.json` (read-only): 44 Embers, vigor/might/ward rank 1, ironclad unlocked+selected, 2 runs/0 wins/best depth 5, NextSeed 1006, NG+ 0. Playtest folder: `docs/playtest/20261223-145028-30116e/`.

## Summary
- **Run 1 ended in death on Floor 4** (Cinder Wraith elite, stairs guard): 8 kills, 33 combat rounds, 319 gold, +47 Embers. The run was competitive through F3 — full exploration of every floor, strong economy (320g banked entering F4), good loot (Bent Spear of Venom, Phalanx +3/+1/+8) — but the F4 elite's evasion stack (25% base + Veil cycle) plus burn and an emptied potion pocket ended the push. I died at 7 HP with the wraith at ~1 HP.
- **7 findings filed**: 1 Major (F-01: Venom/Cinders affixes apply status through evasion/veil — violates the game's own B1 landed-hit rule), 3 Minor (F-03 misleading Veil text, F-04 Shield Bash block dead value vs stunned targets, F-06 conflated "can't use" message), 2 Cosmetic (F-02 "+-4 HP" text, F-05 cumulative "Combat round" counter), 1 Idea (F-07 evasion invisible to the player).
- **No Critical issues**: no crashes, no save corruption, no item duplication or loss. Every suspicion was investigated and dissolved: trinket swaps return the displaced item, enemy drops auto-loot into inventory, the "vanished" potion was my own miscount (drunk two turns earlier), combat math matches the code exactly (±15% variance, DEF subtraction, block absorption). One RUNLOG observation ("isolated room on F2") was retracted after code verification — I had misread the map.
- **Balance sweep** (`--simulate 200`, sandbox meta): win rate **1.5%** (3/200), avg floor **4.29**, avg Embers/run **54.0**; deaths cluster on F4 (35% of runs) and the F5 gauntlet (94/200 reached F5). The bot is a documented lower bound, but F4–F5 is clearly the balance wall.
- **Positive design notes**: the cursed-item ecosystem (revealed stats + Curseling escape hatch), lore rooms that sometimes grant +2 max HP, omen-driven floor variety, and an item-resolution parser that handled every ambiguity gracefully.

## Run log
Condensed from RUNLOG.md (128 turns + setup; full detail there). Seed 1006.

- **F1** (boon War Banner +1 ATK; omen *The Shrines Wake*): full exploration (10 rooms). Two heavy chests (Iron Mace, Bone Totem equipped), Gilded Shrine offering → +5% crit, Shrine of Old Blood → +1 ATK for 8 HP. Stairs guarded by the floor-1 pair (Skeleton + Ghoul) — won with Hammer Toss/Shield Bash economy. Ended 77g.
- **F2** (omen *Ember Bloom* — deeper loot, guaranteed merchant, 70% monsters): full exploration. Merchant visit: sold all carried gear (+134g → 256g), bought Strength Elixir (+2 ATK) and Greater Potion. Idol of the Pit: accepted the cursed **Martyr's Crown** (+3 ATK/-4 HP/+8% crit) — curse-lock verified by design; later lifted with a bought Curseling. Second shrine: scrape → trap (-5 HP). Stairs pair (Dire Hound + Ghoul) — the hound's evasion/Veil rhythm was my first lesson in it.
- **F3** (omen *Blood Moon*): full exploration. Second merchant: Curseling (curse lifted), Padded Tunic of the Leech (+1/+6), sold 8 fodder items (297g). Found **Bent Spear of Venom** (+5 ATK/+5% crit/poison) — the run's best loot. Nameless Shrine gamble lost (-10g, honest text). Idols: smashed the strictly-worse Bloodiron Edge (+20g). Stairs elite **Marrow Knight** (46 HP) beaten: Hammer Toss → basics → CRIT 27 finish.
- **F4** (omen *Quiet Deep*): explored, shrine offering (+6 max HP), strong loot roll (Phalanx +3/+1/+8 equipped over Crown for survivability; Venom Jerkin kept as option). Then the stairs-guard **Cinder Wraith** (38 HP, evasion 25 + Veil cycle + burn-on-hit): I went 0-for-7 on attacks before landing two hits, burned down to 13 HP, drank both potions (Greater at 19 HP, Healing earlier on F3), and died at 7 HP having reduced the wraith to ~1 HP.
- **Key decisions**: accepted the crown knowing the cost (paid off through F3); skipped the Teleport Scroll (F3 content unexplored — scroll would have wasted the floor); potion timing — both potions consumed by the F4 elite, arriving at the hardest fight with an empty pocket. The F4 elite is where the run died; everything before was solid.

## Bugs found
Full detail, repro, root cause, scope, proposed fix and decision-needed flags in FINDINGS.md; evidence transcriptions in evidence/. IDs are permanent — dev fixes should reference them.

| ID | Sev | One-liner | Root cause (exact location) | Decision needed |
|----|-----|-----------|------------------------------|-----------------|
| F-01 | Major | Venom/Cinders affixes apply Poison/Burn even when the attack is evaded/veiled — inconsistent with the B1 landed-hit ruling (RunController.cs:1033-1035) | `RunController.cs:906` — `ApplyWeaponAffixOnHit` called unconditionally; method (912-925) never checks `result.Evaded/Veiled` | none |
| F-02 | Cosmetic | Negative stats render "+-4 HP" / "+-1 DEF" everywhere items are listed | `Item.cs:19-22` — `ShortSummary()` prefixes every stat with literal "+" | none |
| F-03 | Minor | Enemy Veil text "your next strike will pass through" reads as a player buff; it guarantees your attack misses | `RunController.cs:1423` — message string; mechanic itself (CombatSystem.cs:13-19) works as designed | none (wording choice) |
| F-04 | Minor | Shield Bash's +4 Block is dead value in single-enemy fights: its own stun skips the only attack the block could absorb; EndRound wipes block | Not a code defect — working as coded: `RunController.cs:1638` (Block reset at EndRound) + `1374-1379` (stun skip) + `1041-1045` (block gated on landed bash). Design smell | **YES** — options: (1 recommended) reword ability text; (2) change block persistence semantics (touches Defend/alls); (3) leave as-is |
| F-05 | Cosmetic | "Combat round N" shows cumulative run turns (State.Turns), never resets, displayed out of combat | `RunController.cs:2067` — header interpolates `State.Turns` (cumulative, line 1634) instead of `State.Combat.Round` | none |
| F-06 | Minor | "You can't use that." when the item isn't carried — same string as found-but-not-usable | `RunController.cs:594` vs `599` — two failure modes, one message | none |
| F-07 | Idea | Evasion is invisible until it whiffs: `EvasionChance` (10-35 across Skirmishers) never surfaced in any UI; evasion-stacking elites feel unfair vs melee | n/a — `EnemyDef.EvasionChance` applied at `CombatSystem.cs:10`, never displayed | **YES** — (a recommended) show evasion in combat look/examine; (b) HELP/bestiary note on veil rhythm; (c) tune elite evasion down; (d) leave as mystery |

Regression baseline: `dotnet test` — **172/172 passed** at `e76a7d1` (clean starting point for fixes).

## Balance observations
- **The F4 elite wall**: Cinder Wraith stacks evasion 25 + Skirmisher Veil (guaranteed dodge every 3rd action) + burn-on-hit 40%×2. My hit rate: 2 of ~9 attacks. F2's hound (evasion 25 + Veil) went 1-of-4. For a melee class with no accuracy tool, outcomes are luck-dominated — I could not make an informed "grind vs defend vs flee" decision (see F-07). Sim floor distribution agrees: 70/200 runs die on F4, and of the 94 reaching F5 only 3 win.
- **Potion economy**: merchants on F2/F3 restocked well (potions 20g/45g against ~300g/run income), but F4–F5 have no guaranteed merchant and the elite gauntlet costs ~2 potions per descent. I arrived at the F4 stairs-guard with an empty pocket. Consider: a floor-4 merchant chance, or cheaper potions, or the Head Start upgrade mattering more.
- **Ember income vs costs**: 47 Embers for a depth-4 death (sim average 54/run) vs upgrade costs 12-30 and class unlocks 75-500. README targets ~15 focused runs to kill the King; at ~50/run that's ~750 Embers — enough for 1-2 unlocks + ranks, which feels right IF win rates improve. The 1.5% bot floor suggests the King (95 HP, 3 phases, thrall summons) is reached but rarely beaten by naive play — acceptable for a "floor", worth watching with human playtests.
- **Enemy scaling math verified** (no defect): hound 17 HP (F2) → 23 (F3, Blood Moon ×1.1) ✓; wraith 38 (F4, Quiet Deep ×0.9) ✓; Marrow Knight 46 (F3) ✓. Early-RUNLOG "expected damage" discrepancies were variance (±15%) + enemy DEF, confirmed against `CombatSystem.ResolveHit`.
- **Blood Moon "one extra loot cache"** exists in code (`GenerationSystem.cs:186`) but is indistinguishable in play — the omen's promise isn't perceptible. Minor idea: make the extra cache visually/log-wise notable.

## UX & clarity notes
- **What confused me** (all filed): the Veil message (F-03 — I read it as a buff twice before internalizing the opposite, burning real combat turns), "You can't use that." (F-06), "Combat round" (F-05), "+-" text (F-02).
- **Missing info**: enemy evasion (F-07); poison duration semantics (venom poison ticks once then expires — `StatusSystem` stacks=1, duration 2 — the "of Venom" text undersells/oversells depending on reading); my own status durations were only visible after checking `status` mid-fight.
- **What was clear and good**: guard warnings ("scrape of steel on stone") give fair advance notice of stair fights; enemy HP + statuses visible in combat look; stable enemy slot numbers survive deaths; shop's "Stock re-numbers after each purchase — LOOK before batching BUYs" warning is honest and correct; failed commands (out-of-combat `ability`, shop `use`, invalid item) consume no turn.

## Improvement suggestions
Prioritized:
1. **Quick wins** (each < 1h): F-02 sign-aware stat formatting; F-05 header counter (`State.Combat.Round` in combat, omit out); F-06 distinct not-carried message; F-03 Veil reword.
2. **Medium**: F-01 landed-hit gate for weapon affixes (+ regression tests — note the balance tension: it makes evasion elites strictly harder, weigh alongside F-07c); F-07a show `EvasionChance` in combat look/examine; F-04 option 1 (ability text expectations).
3. **Bigger design ideas**: F-04 option 2 (block persistence — deliberate balance decision, touches Defend); evasion-elite tuning pass informed by `--simulate` (the 1.5% floor + my 0-for-9 wraith fight suggest Skirmisher elites are the F3-F5 difficulty spike); a perceptible Blood Moon extra-cache; F4-F5 potion access.

## What worked well
- **Cursed items are excellent design**: the Idol reveals exact stats + flavor ("It gives far more than it takes. That is the curse."), the curse-lock is real and communicated ("It will not come off until it is purged."), and the Curseling (30g) is a genuine escape hatch. Both idol decisions this run (accept Crown / smash Edge) were informed, meaningful, and the mechanics behaved exactly as advertised.
- **Lore rooms can reward** (+2 max HP, 25% — hit 2 of 3 reads): delightful, and the quote pool respects the no-repeat-within-floor rule (777111 F-03 fix visible).
- **Omens make floors feel distinct**: Ember Bloom's guaranteed merchant + deeper loot tier, Quiet Deep's chest safety, Blood Moon's aggressive economy — each changed my route decisions.
- **Item resolution (B2) worked perfectly**: "drink healing potion" with both potion types carried resolved by exact-name-first; trinket swaps return the displaced item; same-name rolls pick the better stats. Never once lost or double-gave an item.
- **Honest failure text**: gamble loss ("The stone swallows your gold and says nothing"), traps, and rejected commands all told the truth without eating turns.

## Latency
132 runner turns, avg **1393 ms/turn** (game launch + commands + autosave; plumbing only), session pipe total ≈ 184 s. No autosave growth or latency regression observed across 4 floors. (timing.csv in work dir.)

## Sandbox state
Final sandbox meta: 91 Embers, 3 runs / 0 wins / 3 deaths (2 seeded + this run), best depth 5, kills 33, embers earned 119, NextSeed 1007, NG+ 0. `run.json` deleted at death (returned to Sanctum); `--simulate 200` ran against this sandbox and did not mutate the meta. **Live player saves were never modified** (single read-only seed copy at setup).