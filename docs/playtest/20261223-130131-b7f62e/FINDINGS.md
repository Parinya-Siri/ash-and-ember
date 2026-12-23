# Findings — playtest 20261223-130131 (agent b7f62e)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...

Tested build: prod `dc88f1d` (v0.4 playtest fixes + tuning).

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Cosmetic | open — not chasing (harness artifact) | One-off stale/mismatched Sanctum display during upgrade purchase (unresolved, likely harness artifact) |
| F-02 | Idea | fixed — 0b5eae2 | Item affixes add zero buy/sell value — economy is affix-blind |
| F-03 | Minor | fixed — e76a7d1 | Shop consumables list no effect text; Draught of Dew unevaluable pre-purchase |
| F-04 | Critical | fixed — e76a7d1 | DoT-tick kills skip all death rewards (gold/drops/kill credit); King DoT death would never trigger victory |
| F-05 | Cosmetic | fixed — d0e55c7 (owner: 777111 F-01) | Doubled article in combat messages for "The Ashen King" ("the The Ashen King") |
## F-01 — One-off stale/mismatched Sanctum display during upgrade purchase (UNRESOLVED, likely environmental)  [Cosmetic — open]
- **When**: run 1 (pre-descent), turn T03 (13:02:45), Sanctum, sandbox b7f62e.
- **Source**: observed this run.
- **Observed**: sent `upgrade ward` + `status` against meta (26 Embers, vigor 2, ward 1). Captured output showed: session banner `Embers: 44` (stale — should be 26), `Vigor rises to rank 2.` (wrong upgrade name — command was ward), and `status` showing `Embers: 26` (stale — should be 6 after the 20g purchase). The saved meta.json immediately after was CORRECT (Embers 6, vigor 2, ward 2) — i.e. the purchase itself applied properly; only the displayed text was wrong.
- **Expected**: banner reflects meta at launch (26); purchase line says `Ward rises to rank 2`; status shows post-purchase Embers (6).
- **Repro**: NOT re-runnable. Three controlled attempts afterwards (T04 `upgrade might`+`status` insufficient-funds path, T05 plain `status`, plus code inspection) all behaved correctly and consistently. Evidence files capture the CORRECT behavior of the repro attempts: evidence/F-01-repro-status.txt, evidence/F-01-repro2.txt. The anomalous output was not captured to a file (noticed in the turn result directly; transcript preserved in this playtest's session log).
- **Root cause**: no game-code defect found. `BuyUpgrade` (AppController.cs:187-210) prints `upgrade.Name` of the resolved def; `UpgradesData.Get("ward")` (UpgradesData.cs:73-83) exact-matches id `ward` → Ward. `SaveSystem` is synchronous, load-once-at-startup, no caching (SaveSystem.cs:70-92). A single process cannot print `Vigor rises` for a ward purchase. The observed output is exactly what a process would print if it had loaded the PRE-purchase meta (44, vigor 1, ward 1 — the seeded live snapshot) and processed `upgrade vigor` + `status` — a command sequence never sent in any single invocation this session.
- **Scope**: none demonstrated. If it recurs it would be a display-integrity issue (player misjudges Embers → could mis-spend).
- **Proposed fix**: none for game code. Context: a concurrent playtest agent (folder 20261223-130042-777111) was active in the same window and hit an IDENTICAL `Add-Content: Stream was not readable` harness failure at the same period (their T03/T04 notes); both agents independently patched around it. The anomaly coincides with that environmental turbulence. Best explanation: harness/output-capture or PowerShell pipeline artifact during concurrent-agent activity, not the game.
- **Decision needed**: none — do not chase as a game defect unless another agent reproduces it with a raw capture. If reproduced: capture full turn output to evidence/ immediately, note exact commands + meta.json before/after.
- **Notes**: no gameplay impact — save state stayed consistent throughout; all subsequent turns correct. Recorded for transparency per §1 rule 6.
## F-02 — Item affixes (Cinders/Venom/Leech/Aegis) add zero buy/sell value  [Idea — confirmed]
- **When**: run 1, F4 merchant (0,1), T101-T104.
- **Source**: observed this run + code verification.
- **Observed**: sold an "of Cinders" Duskbow (+3 ATK, Burn proc) and a plain Duskbow (+3 ATK) — both fetched exactly 19g. Merchant's "Pilgrim's Robes ... of Venom" priced at 39g = 15 + 1*10 + 7*2 (base formula, affix unpriced). Prior playtest (20261223-112514-79a38f) called the Cinders charm "the single most valuable item found" — power-wise true, economically worthless.
- **Expected**: either affixes add to Value (proportionate to power), or the economy is deliberately affix-blind. No stated rule either way.
- **Repro**: fresh sandbox, any merchant; sell an affixed vs plain same-base item — identical gold.
- **Root cause**: `Item.Value` set at generation from base stats only (ItemsData.cs:35 weapons `15 + attack*8`, :51 armor `15 + defense*10 + hp*2`); `Affix` (Item.cs:12) never touches Value. Sell = `Value/2` (RunController.cs:1721); merchant stock priced off same Value.
- **Scope**: all four affixes; merchant buy prices AND player sell prices; simulation item scoring already values affixes (Simulation.cs:206 +4) — economy is the outlier.
- **Proposed fix**: when an affix is rolled onto an item, add an affix premium to Value (e.g. +20-30% or flat +15-25 depending on affix strength) at generation time (LootSystem/merchant stock generation), so drops and stock prices reflect power. Regression test: affixed item Value > plain twin.
- **Decision needed**: yes — design choice: (a) price affixes into Value (recommended: makes affix drops exciting economically, matches their power), or (b) keep economy affix-blind and document it. If (a): premium size is the balance question.
- **Notes**: no run impact — informational/suggestion.
## F-03 — Shop consumables list no effect text; Draught of Dew unevaluable pre-purchase  [Minor — confirmed]
- **When**: run 1, F4 merchant (0,1), T98.
- **Source**: observed this run.
- **Observed**: stock line `[3] Draught of Dew - no enchantment - 18 gold`. Nothing tells the player what a Draught of Dew does. With 0 potions held and 28/51 HP, the buy decision (Dew 18g vs Potion 20g vs saving) was made blind. Code check: it is `RegenDraught` — Regen x3 for 3 rounds (RunController.cs:633-638, ItemsData.cs:99-100) — i.e. 9 HP over time vs the potion's instant +12. Genuinely different value proposition, invisible to the player.
- **Expected**: consumable stock lines (and ideally inventory lines) show the effect, e.g. `Draught of Dew — Regen 3 for 3 rounds — 18 gold`. QA checklist §7 "UX/information: was there enough info to make good decisions".
- **Repro**: any merchant carrying a Draught of Dew (LootSystem.cs:105 pools it into stock/loot); read the stock line.
- **Root cause**: shop/inventory lines render `item.ShortSummary()` (Item.cs:16-26) which lists stat mods + affix + cursed only — consumable effect lives in `Description`/`ConsumableKind` and is never displayed.
- **Scope**: all consumables in shop stock and inventory listings (Healing Potion's +12 is player-knowledge, not game-shown; Draught of Dew, and any future consumable, are invisible). Also affects `examine` if it uses ShortSummary (not verified).
- **Proposed fix**: append a consumable-effect snippet to the listing for `Consumable != null` items: e.g. in `ShopStockLines`/inventory rendering, add `{ConsumableKind}` effect text from a small mapping (Potion: heals 12; RegenDraught: Regen {Power} for {Power} rounds). Keep one line, no layout churn. Regression test: stock line for DraughtOfDew contains "Regen".
- **Decision needed**: none — implement as proposed (text-only change).
- **Notes**: no run impact beyond the blind purchase decision; I passed on the Dew.

## F-04 — Enemies killed by DoT ticks skip ALL death rewards; King DoT death would never count victory  [Critical — confirmed]
- **When**: run 1, F5 gauntlet fight 1 (2,3) Hall of Cinders, T122-T123, seed 1006.
- **Source**: observed this run + code verification.
- **Observed**: Venom Stalker (~15 HP) died to a poison tick during EndRound. Output: `Venom Stalker suffers 1 poison damage.` then immediately `The room falls silent. Victory.` — NO `The Venom Stalker falls! +N gold.` line, NO gold added (status check: gold unchanged 478→478), no drop roll, no kill credit. Every direct-hit kill this run showed the falls!/gold line (Ghoul +9, Skeleton +5/+6, Leech +7, Wraith +13/+14, Acolyte +13, Golem +11, Bearer +11, Matron +16+hoard).
- **Expected**: DoT kills should pay exactly like direct-hit kills (gold, drops, Kills++, message); a DoT kill on the Ashen King should trigger the victory accounting.
- **Repro**: fresh sandbox; enter run; obtain any DoT source on your side (Cinders/Venom weapon affix — e.g. equip one; LootSystem pools affixes); reduce an enemy to <=2 HP and let the DoT tick finish it during EndRound. Observed variant (this run): seed 1006, Ironclad, Serrated Dagger of Venom + Pilgrim's Robes of Venom, F5 (2,3), attack Stalker at ~16 HP, poison tick killed it. Evidence: evidence/F-04-dot-kill.txt (transcript capture).
- **Root cause**: `RunController.cs:1568-1571` (EndRound): `foreach (var enemy in LiveEnemies.ToList()) { if (!enemy.Entity.Alive) HandleEnemyDeath(enemy); }` — but `LiveEnemies` (`RunController.cs:144`) is `CurrentRoom.Content.Enemies.Where(e => e.Entity.Alive)` — it already EXCLUDES dead entities, so the inner `!Alive` check is never true and `HandleEnemyDeath` is never called for DoT deaths. The victory check at `1627` (`LiveEnemies.Count == 0`) then ends combat cleanly, masking the skip. Consequence chain in `HandleEnemyDeath` (1273-1308) all skipped: `State.Kills++` (1276), enemy removal (1277 — dead enemy stays in Content.Enemies but is invisible to LiveEnemies), gold (1278-1281), Leech heal (1283), item drops (1287-1292), mini-boss hoard (1295-1302), and — critically — `EndRun(true, ...)` for the boss (1304-1307), which grep confirms is the ONLY victory path in the codebase.
- **Scope**: every DoT kill (poison/burn ticks via StatusSystem.TickAll at 1565): normal enemies, elites, mini-bosses, AND the Ashen King. King case (untested in vivo — code-path certain): King killed by a poison/burn tick → no EndRun, no accounting, no Embers; player left in a cleared throne room with RunOver=false; only escape is abandoning the run (AppController.AbandonRun = no payout) → entire run's rewards lost. Player-side DoT deaths ARE handled correctly (1578 checks Hp<=0 directly). Ally DoT deaths handled (1572-1576).
- **Proposed fix**: iterate the UNFILTERED list in EndRound: `foreach (var enemy in CurrentRoom.Content.Enemies.ToList()) { if (!enemy.Entity.Alive) HandleEnemyDeath(enemy); }` (HandleEnemyDeath already removes from Content.Enemies and early-returns if Alive). Alternative: snapshot LiveEnemies BEFORE TickAll (`var pre = LiveEnemies.ToList();` then loop `pre`) — same effect. Recommended: the Content.Enemies version (simplest, no ordering coupling). Regression test: build run state with one enemy at 1 HP + Poison status, call the round-end path, assert gold increased + Kills incremented + `falls!` logged; second test: boss at 1 HP killed by DoT tick → assert RunOver && Victory.
- **Decision needed**: none — implement as proposed. (The fix is unambiguous; the boss-case severity alone justifies it.)
- **Notes**: this run's Stalker also skipped its drop roll and kill credit (Kills under-counted by 1 → affects the accounting summary). Gold theft is small per kill (~5-16) but systemic: EVERY DoT kill in EVERY run is affected. With Venom/Cinders builds (affix procs apply even on missed/Veiled strikes — observed T122), DoT finishes are common late-game, and the King fight is exactly where builds stack Venom.
## F-05 — Doubled article in combat messages for `The Ashen King` (`the The Ashen King`)  [Cosmetic — confirmed]
- **When**: run 1, F5 King fight (5,3), T142.
- **Source**: observed this run.
- **Observed**: `You hit the The Ashen King for 18 damage.` / `The The Ashen King is afflicted. (Stun x1, 1 turn(s))` — doubled article.
- **Expected**: `You hit The Ashen King...` or `You hit the ashen king...` — one article.
- **Repro**: any combat message template `the {name}` with an enemy whose Name starts with `The ` (Ashen King: EnemiesData.cs:204 `Name = `The Ashen King`).
- **Root cause**: message templates hardcode `the {0}` while the def Name carries its own article (e.g. RunController.cs:1263 `You hit the {target.Name}`, :1281 `The {enemy.Entity.Name} falls!`, BossAct lines). Other `The `-named entities: check `Hall of Cinders`/`The Ashen Throne` room naming (GenerationSystem.cs:257) — rooms are fine (no template article), but any future The-named enemy hits the same template.
- **Scope**: all combat log lines templated with `the {name}` for The Ashen King (hit/falls/afflicted/stun/burn/etc. — many lines per boss fight).
- **Proposed fix**: either strip/normalize the article in templates (`the ` + name.ToLowerInvariant() when name already starts with an article → skip the extra `the `), or rename the def to `Ashen King` and keep `The ` only in prose/description. Recommended: template-side helper `Article(name)` to avoid touching enemy data references.
- **Decision needed**: none — cosmetic text fix, implement as proposed.
- **Notes**: purely presentational; zero mechanical impact. OVERLAP: the concurrent playtest agent (folder `20261223-130042-777111`) recorded the same bug as their F-01 with a fuller site list (RunController.cs:909, :914, :1253, :1356, :1482 + :1263); per the §0 overlap rule, defer F-ID ownership to the first recorder (their F-01) — this entry cross-references rather than duplicates.

## Resolutions (2026-12-23, dev agent — shipped in prod v0.6, tag on e76a7d1)
- **F-01**: unchanged — per the entry's own decision, not chased as a game defect (harness artifact during concurrent-agent activity).
- **F-02**: fixed in `0b5eae2` — decision (a): +20g affix premium on generated loot (`LootSystem`), so affixed drops and merchant stock prices reflect power. Regression test in `LootTests`.
- **F-03**: fixed in `e76a7d1` — `Item.ShortSummary` now appends `ConsumableEffect()` (e.g. "Regen x3 for 3 rounds", "Heals 12 HP"), so shop stock, inventory and examine lines are evaluable pre-purchase. Test: `ConsumableListingsShowEffectText`.
- **F-04** (Critical): fixed in `e76a7d1` — `EndRound` now iterates the unfiltered `Content.Enemies` snapshot instead of the already-dead-excluding `LiveEnemies`, so DoT-tick kills pay gold/drops/kill credit/Leech/hoards exactly like direct hits, and a King DoT kill runs the victory accounting. Tests: `DotKillPaysGoldAndKillCredit`, `DotKillOnTheKingTriggersVictory`.
- **F-05**: fixed in `d0e55c7` under owner 777111 F-01 (`WithArticle` helper).
