# Playtest Report — 20261223-112514 (agent 79a38f)
**Status**: FINAL
**Setup**: Ironclad, upgrades bought this session: Vigor 1→2 (18 Embers) + Ward 1→2 (20 Embers), 44→6 Embers before entering. Arguments: empty (one full run, current Sanctum setup, player-like Ember spending). Prod commit under test: `caf632c` (main). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\79a38f\saves` (seeded from live `%APPDATA%\AshAndEmber\meta.json`: 44 Embers, vigor/might/ward rank 1, ironclad, NextSeed 1006, 2 runs/2 deaths, BestDepth 5). Playtest folder: `docs/playtest/20261223-112514-79a38f/`. Seed played: 1006.

## Summary
- One full run, Ironclad, seed 1006: cleared floors 1–4, died on floor 5 (4,2) to a Venom Stalker with 2 HP left against a Hollow Knight — the King was never fought. Final accounting: floor 5, 21 kills, 63 turns, 373 gold, **+46 Embers** (sandbox total 52).
- No crashes, no save corruption, no unwinnable states. All 162 tests pass. The game is in good shape mechanically; the friction is small UX/stat issues.
- 4 findings: 2 Minor (combat renumbering, silent heals), 1 Cosmetic (BossAttempts definition), 1 Idea/balance (0% bot win rate at this meta — meta is frozen in the sim by design).
- Review phase: `--simulate 200` on the post-run sandbox meta: 0 wins, avg floor 3.67, avg 25.4 Embers/run.

## Run log
- **Sanctum**: spent 38/44 Embers on Vigor 2 + Ward 2 (survivability first). Sytheblade (75) unaffordable; stayed Ironclad.
- **F1 (seed 1006, War Banner +1 ATK, omen Shrines Wake)**: two chests + loot rooms built ATK to 13; Old Blood shrine: blood (−8 HP, +1 ATK run); Gilded scrape lost (−5 HP). Stair guards (Skeleton+Ghoul) cleared, potion used (23→35). ATK 13, DEF 6, HP 35/55 at descent.
- **F2 (Shrines Wake)**: idol smashed (+20g), Old Blood pray failed, trapped chest −8 HP for +7g. Rest (+14) ambushed by Leech+Plague Bearer; cleared. Lair-free sweep; stair guards Plague Bearer + Bone Golem (crit kill). ATK 13, DEF 7, HP 39/55 at descent.
- **F3 (Quiet Deep)**: idol smashed, Gilded offer → +6 max HP, lore +2 max HP (both silently healed too — F-02). Elite Cinder Wraith solo (misses hurt, Burn carried it). Merchant: bought Iron Mace +4 (47g) + Greater Potion (45g), sold 4 junk items. ATK 14, HP 30/63 at descent.
- **F4 (Shrines Wake)**: Grave-Warden lair (57 HP, crit finish) dropped a Cinders Hex Charm (+4/+1/+8) — equipped, ATK 16. Elite Cinder Wraith 42 HP cleared; second merchant bought 2 potions; 3-enemy room (Cantor summoned a Rot Rat) cleared at 10 HP via a potion. ATK 16, DEF 7, CRIT 10%, HP 30/68 at descent.
- **F5**: Venom Stalker + Flame Acolyte (Rally saved me at 7 HP), Bent Spear +5 found (ATK 17), then Hollow Knight 44 + Venom Stalker 35 at HP 15 — died to the Stalker at 2 HP. The King fight and the F5 second room were never reached.

## Bugs found
### F-01 — Combat enemy numbers silently renumber after a kill  [Minor — confirmed]
- Repro: any 2-enemy room; kill #1, then `attack 2` → `You see no '2' here.` Survivor is silently renumbered to [1]. Failed attack costs no turn.
- Root cause: `src/AshAndEmber.Core/RunController.cs:1266` `HandleEnemyDeath` removes the dead enemy from `CurrentRoom.Content.Enemies`; `ResolveEnemyTarget` (1220-1226) indexes that live list, and rendering enumerates the same list.
- Scope: every multi-enemy combat (attacks/abilities). Name targeting unaffected.
- Proposed fix: stable combat-slot IDs on `EnemyInstance`, or announce renumbering on kill. Add regression test (kill #1, `attack 2` still works / renumber announced).
- Decision needed: **none** — implement as proposed (stable slots preferred).
- Evidence: FINDINGS.md F-01 (raw output in RUNLOG T27–T30; no capture file — defect is deterministic from the code path).

### F-02 — Max-HP rewards silently also heal  [Minor — confirmed]
- Repro: Gilded `choice 1` blessing 2 (`+6 max HP`, also heals 6) and 25% lore tablets (`+2 max HP`, also heals 2) — HP rose 30→38/63 with no heal line.
- Root cause: `src/AshAndEmber.Core/RunController.cs:1866-1869` (blessing 2) and `513-518` (`ReadLore`) call `CombatSystem.Heal` but log only the max-HP gain.
- Scope: Gilded blessing 2 + lore rewards only; audit other `BaseHp +=` + `Heal` pairs.
- Proposed fix: log the actual healed amount (from `Heal`'s return value) alongside the max-HP line. No behaviour change.
- Decision needed: **none** — announce the heal (remove the `Heal` calls only if the heal is judged unintended).

### F-03 — BossAttempts counts reaching floor 5, not fighting the King  [Cosmetic — confirmed]
- Repro: reach F5, die before the King room → `BossAttempts` still increments (1→2 this run).
- Root cause: `src/AshAndEmber.Core/AppController.cs:319` — `if (state.Floor >= 5) Meta.Stats.BossAttempts++;` in `FinishRun`.
- Scope: lifetime stats only; `BossWins` is correctly victory-gated.
- Proposed fix: increment on a `BossEncountered` flag set when the King combat starts (or rename the stat).
- Decision needed: **none** — encounter flag preferred.

### F-04 — Simulation: 0% win rate at current meta  [Idea — confirmed]
- Observed: `--simulate 200` (post-run meta: vigor 2, might 1, ward 2, Ironclad) → 0 wins, avg floor 3.67, 88 F3 / 90 F4 / 22 F5, avg 25.4 Embers/run. My human run (floor 5, +46 Embers) mirrors the reach, not the win.
- Root cause (verified, not a defect): `SimulationRunner.RunMany` clones the meta per iteration (`src/AshAndEmber.Core/Simulation/Simulation.cs:388`) and never spends Embers — the sim measures a frozen meta, not progression.
- Proposed fix: give the sim a between-run Ember-spending policy, then measure win rate per class / upgrade tier before tuning the King.
- Decision needed: **yes** — (1) target bot win rate, (2) should the bot spend Embers between runs? Recommendation: bot spends survivability-first, target ~10% by upgrade rank 4–5.

## Balance observations
- Difficulty curve felt fair floors 1–4 with thorough exploration: every floor's stair guard was beatable, elites were spiky but survivable with Burn/abilities. The F5 pre-King gauntlet (two rooms, HP 15 entering the second) is where the run died — consistent with the sim (only 11% reach F5, 0% win).
- Ember income: 46/run for a thorough human run vs 25.4 bot average — exploration and shop visits pay. 44 starting Embers bought exactly two rank-2 upgrades; Sytheblade (75) stays out of reach for ~2 good runs.
- Potion economy: normal +12, Greater +26. Rests heal +14 with a real ambush risk (1 ambush in 2 rests this run; net still positive). Trapped chests can be poor value (−8 HP for +7g once).
- Enemy heals (+7/+8 "knits its wounds") and Veil/evasion misses are the main frustration sources; Burn affix (Cinders) was the single most valuable item found — it ticks through misses and Veil.

## UX & clarity notes
- Combat renumbering (F-01) is the main papercut: use names or re-`look` after every kill.
- Silent heals (F-02) break HP bookkeeping between `status` checks.
- Batching worked well: `brief` mode, the runner's resume `yes`, and safe rejection of out-of-context commands (movement in shrine/shop, `down` with no stairs, `Solid rock` blocks) all behaved clearly.
- Enemy HP/ATK are visible in combat banners; `status` shows ATK/DEF/CRIT — enough to decide. What was missing: no way to know enemy DEF/block behaviour in advance (block values only appear when hit).
- Same-named items with different stats (Hex Charm +3 vs +2 HP, Saint's Phalanx +3 ATK vs +1 ATK) forced inventory scanning; `equip <n>` by number is precise but brittle after sells.

## Improvement suggestions
- **Quick wins**: F-01 renumber announcement / stable slots; F-02 heal lines; F-03 encounter flag.
- **Medium effort**: sim Ember-spending policy + per-class win-rate table; show enemy DEF in the combat banner (or on `examine`).
- **Bigger design ideas**: a cursed-item preview cost/benefit readout before accepting idol offers (I smashed all 3 idols — the curse is opaque); a "clear floor" reward for sweeping every room (the bot's skipped rooms cost it ~20 Embers/run vs a human sweep).

## What worked well
- The pipe-play loop is genuinely playable turn by turn; autosave between launches, `--quiet`, and `brief` kept turns fast (~0.7–1.0 s).
- Combat verbs, abilities (Shield Bash stun, Hammer Toss weaken, Rally heal), shrines with real risk/reward, and the merchant economy all felt coherent. Burn affix and the lair loot drop were highlights.
- Death accounting was clear and honest: floor, kills, turns, gold, Embers earned, and a suggested next upgrade.

## Sandbox state
Final sandbox meta: Embers 52, vigor 2 / might 1 / ward 2, ironclad, Runs 3, Wins 0, Deaths 3, BestDepth 5, TotalKills 46, BossAttempts 2, TotalEmbersEarned 118, NextSeed 1007. `run.json` deleted on death as designed. **Live player saves were never modified** (read-only seed copy of `%APPDATA%\AshAndEmber\meta.json` only). Tests: 162/162 passed.
