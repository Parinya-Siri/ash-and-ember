# Playtest Report — 20261223-130042 (agent 777111)
**Status**: FINAL
**Setup**: Ironclad (current Sanctum setup, seeded meta: 44 Embers, vigor/might/ward rank 1, 2 runs/2 deaths, BestDepth 5, NextSeed 1006). Arguments: none — one full run, player-like Ember decisions. Bought Vigor rank 2 (18e) and Ward rank 2 (20e) before entering, leaving 6 Embers. Prod commit under test: `dc88f1d` (tag v0.5, branch main). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\777111\saves` (seeded from live `%APPDATA%\AshAndEmber\meta.json`). Playtest folder: `docs/playtest/20261223-130042-777111/`. Live player saves were never written.

## Summary
- **Victory**: one full run, seed 1006, Ironclad — Ashen King killed in 154 turns / 34 combat rounds. Final accounting: floor 5, 14 kills, 537 gold, 101 damage dealt to the King, **+272 Embers (total 278)**, NG+1 begins.
- **No Critical or gameplay-breaking bugs.** The run played end-to-end with no crashes, no save corruption, and every shrine/merchant/combat mechanic behaving as advertised.
- **Headline findings**: one Cosmetic text bug (F-01, "The The Ashen King"), one Major tuning-tool issue (F-02: `--simulate` 0/200 wins is a bot/NG+ artefact, not game balance), one flavour Idea (F-03, tiny lore pool).
- Balance cross-checks agree the game is on target: `--simulate-progression` first wins on run 14 from fresh meta (README target ~15), and 163/163 unit tests pass.

## Run log
Condensed from RUNLOG.md (T00–T154).

- **Sanctum**: 44 Embers → Vigor 2, Ward 2 (6 left). Entered seed 1006, run boon War Banner (+1 ATK).
- **F1** (omen Shrines Wake): explored all 8 rooms; 3 untrapped chests, 1 Shrine of Old Blood (blood: −8 HP, +1 ATK), 1 Gilded Shrine (scrape → trapped, −5 HP), 1 lore reward (+2 max HP). Beat stair guards (Skeleton + Ghoul) and a Rat Warren pair. Descended at 29/51 HP.
- **F2** (omen Ember Bloom): merchant — sold 9 junk items (+127g total), bought Greater Potion + Strength Elixir. Shrine of Old Blood again (+1 ATK), Nameless Shrine gamble won (+40g), Gilded Shrine offer-gold blessing (+6 max HP). Elite stair guard (Dire Hound + Ghoul). Descended at 39/60 HP.
- **F3** (omen Blood Moon): elite Ember Matron (46 HP, burn + heal) and elite Marrow Knight (46 HP) — both taken down with Shield Bash → Hammer Toss. First trapped chest (−6 HP, coins only). Merchant: bought Studded Leather (59g), sold duplicates. Descended at 31/70 HP, ATK 21, crit 16%.
- **F4** (omen Blood Moon): elites Grave-Warden (63 HP) and Cinder Wraith (46 HP). Bronze Ring (+6 ATK/+2 DEF/+7 HP/+5% crit, Venom) found in a loot room — trinket upgrade. Descended at 37/71 HP, ATK 22, crit 21%, 453 gold.
- **F5** (linear corridor): gauntlet fight 1 (Grave-Warden 57 + Cursed Revenant 34, won by poison tick), loot room, gauntlet fight 2 (Hollow Knight 44 + Ashen Thrall 31, crit 40 kill), Greater Potion (+26 HP → 51/71), then the King: Shield Bash (19), Hammer Toss **crit 61** into phase 2 (Crown of Cinders burn + roar summons), one attack (21) — King falls. Damage dealt 101 vs 95 HP (crit overkill counts).
- Key decisions: survivability-first Sanctum spending; deterministic shrine offers over 50% gambles when HP was low, gambles when gold-rich; sold everything inferior at both merchants; used Shield Bash/Hammer Toss on every elite; drank potions before every floor ≥3 and before the King.

## Bugs found
From FINDINGS.md (full repro, root cause, scope, proposed fix, decision flag in each entry).

- **F-01 — "The The Ashen King" double article** [Cosmetic — confirmed]. Root cause: boss named `"The Ashen King"` (`Data/EnemiesData.cs:204`) + generic `$"You hit the {target.Name} …"` (`RunController.cs:1263`, and the same pattern at :909/:914/:1253/:1356/:1482). Proposed fix: strip a leading "The " at generic `the {Name}` sites (helper preferred). Decision needed: none.
- **F-02 — `--simulate` 0/200 wins misleads** [Major — confirmed]. Root cause: `Program.cs:40-45` + `Simulation.cs:389-391` silently clone the post-victory NG+1 meta; the Ironclad bot (`Simulation.cs:94-103`) never uses Shield Bash/Hammer Toss, `DungeonDecision` (`Simulation.cs:308-324`) rushes the stairs skipping off-path loot, and `ShopDecision` never sells. Proposed fix: print NG+ in the header, teach the bot the two damage abilities, optionally sell junk. Decision needed: bot as weak lower bound vs representative player (recommend: label lower bound + give it ability use).
- **F-03 — Lore pool only 2 quotes per floor band** [Idea — open]. Root cause: `Systems/GenerationSystem.cs:318-339` (2 lines per band, random pick). Proposed fix: expand to 4–5 lines per band. Decision needed: none.

**Checked and found to be by design (no finding)**: Healing Potion heals a flat +12 HP and Greater +26 at every max HP seen (60–71) — fixed `Power` in `Data/ItemsData.cs:79-85`; Alchemy is the scaling path. Lore reward fired 3/7 reads — flat 25% roll, `RunController.cs:517`. `equip <name>` with duplicate same-named rolls picks the higher-stat one (`FindInventoryItem`/`BestOf`, `RunController.cs:541-573`) — I never equipped a weaker duplicate because the inventory list shows stats, but the behaviour is safe by design.

## Balance observations
- **Progression arc is on target**: `--simulate-progression 60` from fresh meta — first boss kill on run 14 (bot spends might-first). Matches the README's ~15-run target.
- **Snapshot sweep is not comparable**: `--simulate 200` on the post-win meta gave 0 wins / avg floor 3.41 / avg 49.5 Embers/run, but that meta is NG+1 and the bot never uses Ironclad's damage abilities (F-02). Do not tune from that number alone.
- **Human economy felt comfortable**: gold 537 at the end (merchants stocked, sell prices ~50–60% of shop value); the win paid +272 Embers vs 32–68 for bot deaths — a win is a large meta spike, which is good pacing for the NG+ jump.
- **Elites are ability-gated, not HP-gated**: every elite (Matron 46, Knight 46, Warden 63, Wraith 46, King 95) fell to Shield Bash + Hammer Toss + a finishing attack; plain attacks alone were noticeably slower. F5 gauntlet is the real difficulty wall — I entered the King at 51/71 only after saving the Greater Potion.
- **Shrines all paid as advertised** (blood, gamble, gilded blessing, scrape trap, idol smash). Chests trapped 1/5 times (−6 HP, coins only) — acceptable risk.
- **Untested**: King phase 2 summons (roar announced, King died before adds acted); cursed items (I smashed both idols); `rest` (never used — potion economy made it unnecessary); Draught of Dew / Teleport Scroll / Curseling (bought only potions + elixir).

## UX & clarity notes
- **Equip is rejected inside shop context** ("BUY, SELL, or LEAVE") — you must leave the shop, equip, then return. Error message is clear, but it cost a turn; a one-line hint ("equip after leaving") or allowing equip in shop would help.
- **Idol offers use "+-1 DEF" / "+-4 HP" notation** — unclear whether this means "randomly +1 or −1" (it does, from play); spell it out ("+1 or −1 DEF") in the offer text.
- **Duplicate same-named items have different stats** (e.g. two Saint's Phalanxes: +5/+2/+6 vs +1/+1/+3). Inventory shows the stats and `equip` auto-picks the best roll, but the player isn't told that; a "(better roll)" hint or index-based equip discoverability would help.
- Map legend, prompts, status, and shrine/merchant text were clear throughout. The double-article King name (F-01) is the only presentation defect seen.

## Improvement suggestions
- **Quick wins**: F-01 article fix; print NG+ in the `--simulate` header (F-02a); clarify idol "+-" notation; allow `equip` in shop context (or hint).
- **Medium effort**: teach the Ironclad sim bot Shield Bash/Hammer Toss and junk-selling (F-02b/c) so snapshot win rates mean something; expand lore pools to 4–5 per band (F-03).
- **Bigger design ideas**: none demanded by this run — the loop (explore → shrine gamble → elite → stairs) played well. If anything, a small rest/ambush telegraph (e.g. warning when a room feels unsafe) would make `rest` a more usable decision, since I never once needed it.

## What worked well
- Shrine variety and honesty: every choice did exactly what its text promised (costs, odds, effects).
- Elite design: Shield Bash stun + block and Hammer Toss Weaken created a clean, readable rotation; poison/burn ticks visibly finished fights (F5 gauntlet fight 1).
- Merchant loop: selling junk funded a Greater Potion + Strength Elixir and a Studded Leather upgrade in one visit each.
- Save/resume: auto-save after every command and clean EOF exit made one-process-per-turn play reliable (158 launches, avg 1258 ms).
- F5 structure: two-fight gauntlet + loot room + King is a good finale shape; the crit-61 Hammer Toss into phase 2 was the run's highlight.

## Latency (optional)
158 game launches, avg 1258 ms/turn, 198.8 s total (work-dir `timing.csv`). Plumbing time only (launch + command processing), not decision time. No autosave-growth regression observed.

## Sandbox state
Final sandbox meta (live `%APPDATA%\AshAndEmber` never written): Embers 278, upgrades vigor 2 / might 1 / ward 2, Ironclad unlocked+selected, Runs 3 (wins 1, deaths 2), BestDepth 5, TotalKills 39, BossAttempts 2, BossWins 1, TotalEmbersEarned 344, NextSeed 1007, **NgPlus 1**. Sandbox `run.json` deleted on victory (back in Sanctum). `dotnet test`: 163 passed, 0 failed.
