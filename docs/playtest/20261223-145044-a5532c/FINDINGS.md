# Findings — playtest 20261223-145044 (agent a5532c)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...

- **Setup**: prod `main` @ `e76a7d1`, seeded from live `%APPDATA%\AshAndEmber\meta.json` (44 Embers, vigor/might/ward rank 1, ironclad unlocked+selected, NextSeed 1006, NgPlus 0, 2 runs/2 deaths, BestDepth 5). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\a5532c\saves`. Arguments: none (one full run, current Sanctum setup, player-like Ember decisions).

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Minor | confirmed (clarity) | Hit log prints post-block HP loss before absorbed amount — "5 damage (7 blocked)" reads as fully blocked, but 5 HP was lost (12 raw) |
| F-02 | Major | confirmed | Venom/Cinders affix applies Poison/Burn on evaded & veiled basic attacks (misses) |
| F-03 | Cosmetic | confirmed | Negative item mods display as "+-4 HP" (cursed Idol offers) |

## F-02 — Weapon affix (Venom/Cinders) applies status on a miss  [Major — confirmed]
- **When**: run 1, F4 (4,0) Chapel of Dust, Dire Hound (Veil); also F4 (4,0) vs Bone Cantor
- **Source**: `observed this run`
- **Observed**:
  ```
  > Your attack passes through smoke. The Dire Hound was never there.
  > Venom seeps into the Dire Hound. (Poison applied.)
  ```
  (Iron Locket, of Venom, equipped.) Same on normal evasion misses.
- **Expected**: a strike that misses/evades/veils applies nothing — the same rule already enforced for DamageWithStatus abilities (see B1 comment, `RunController.cs:1033-1035`).
- **Repro**: fresh sandbox, `enter`, equip any `of Venom` / `of Cinders` item (e.g. Iron Locket of Venom), basic-attack an evading/veiling enemy (Dire Hound / Cinder Wraith) until a miss prints "Venom seeps..." — happened repeatedly this run (T125, T126, T128 area).
- **Root cause**: `RunController.PlayerAttack` (line 897-906) calls `ApplyWeaponAffixOnHit(p, target)` unconditionally after `ResolveHit`; `ApplyWeaponAffixOnHit` (912-925) only checks `target.Entity.Alive`, not `result.Evaded`/`result.Veiled`. Abilities never call it at all (`DealAbilityDamage`, 1177-1190), so affix statuses only ever come from basic attacks — and those always apply.
- **Scope**: Venom (Poison) and Cinders (Burn) affixes on basic attacks vs evading/veiling enemies (Dire Hound, Cinder Wraith, Ashen King phases?). Also note: abilities with these weapons do NOT apply the affix, an inconsistency either way.
- **Proposed fix**: pass the `HitResult` into `ApplyWeaponAffixOnHit` and return early when `Evaded || Veiled` (mirror the B1 guard). Decide whether abilities should also apply weapon affixes — recommend yes for consistency, or document basic-only; either way, no affix on a miss. Add a regression test: veiled/evaded basic attack with Venom weapon applies no Poison.
- **Decision needed**: abilities apply weapon affixes too, or basic-attacks-only by design? (My recommendation: apply on any landed hit, basic or ability.)
- **Notes**: Exploitable-ish: poison a veiling Hound "for free" every other turn, worth 1 dmg/turn. Minor damage but breaks the stated evasion rule.

## F-03 — Negative mods render as "+-4 HP"  [Cosmetic — confirmed]
- **When**: run 1, Idol of the Pit offers on F2/F3/F4 (Thornmail Cuirass, Leaching Band, Martyr's Crown)
- **Source**: `observed this run`
- **Observed**: `a Thornmail Cuirass - [+2 ATK, +-4 HP, CURSED]`, `Leaching Band - [+2 ATK, +1 DEF, +-5 HP, CURSED]`, `Martyr's Crown - [+3 ATK, +-4 HP, +8% CRIT, CURSED]`
- **Expected**: `-4 HP`, `-5 HP` (signed).
- **Repro**: any Idol of the Pit offer (cursed item) — `talk` at an idol, or inspect any cursed item via `examine`.
- **Root cause**: `Item.ShortSummary()` (`src/AshAndEmber.Core/Models/Item.cs:19-22`) hard-codes `$"+{atk} ATK"`, `$"+{def} DEF"`, `$"+{hp} HP"`, `$"+{crit}% CRIT"`. Cursed items legitimately carry negative mods (`ItemsData.MakeCursed`, `src/AshAndEmber.Core/Data/ItemsData.cs:132,134,139,142,145`).
- **Scope**: all four mod lines, everywhere `ShortSummary()` is used (inventory, drops, shop, idol offers, examine).
- **Proposed fix**: format with sign-aware helper, e.g. `static string Signed(int v) => v >= 0 ? $"+{v}" : $"{v}";` and use it for ATK/DEF/HP/CRIT. Add a unit test: item with MaxHp=-4 renders "-4 HP".
- **Decision needed**: none — implement as proposed.
- **Notes**: I correctly read "+-4" as -4 in play; a new player may not.

## F-01 — Hit log wording makes blocked hits look fully blocked  [Minor — confirmed]
- **When**: run 1, F4 (1,0) Weeping Hall, Bonewrought Colossus (65 HP elite), seed 1006
- **Source**: `observed this run`
- **Observed**:
  ```
  > You brace behind your guard. +7 Block.
  > The Bonewrought Colossus hits you for 5 damage (7 blocked).
  > Slain by the Bonewrought Colossus on floor 4.
  ```
  HP trace: 24 -> Hammer took 9 (15) -> Shield Bash stunned (15) -> attack took 12 (3) -> Rally +10 took 10 (3). Death on the next hit looked impossible.
- **Expected**: the line should show raw damage and absorbed amount unambiguously, e.g. "hits you for 12 damage (7 blocked)".
- **Repro**: any blocked hit, e.g. Skeleton guard (+3 Block) on F1: `You hit the Bleak Skeleton for 6 damage (3 blocked).` — raw was 9, HP lost 6. Re-runnable: fresh sandbox, `enter`, fight any guard-raising enemy.
- **Root cause**: `CombatSystem.ResolveHit` (`src/AshAndEmber.Core/Systems/CombatSystem.cs:28-32`) is correct: `absorbed = min(Block, damage)`, `hpLost = damage - absorbed`. The loggers print `result.HpLost` (post-block) and then append `({result.BlockAbsorbed} blocked)`, so the first number is NOT the hit total. Sites: `RunController.LogHit` (line 1271-1272, player hits), `EnemyStrike` (1475-1478), `BossAct` (1540-1542). Death check itself (`EnemyStrike:1490`) is correct — HP 3 lost 5.
- **Scope**: every blocked hit against the player, by the player, and by the Ashen King.
- **Proposed fix**: in all three sites print `result.Damage` as the hit total: e.g. `hits you for {result.Damage} damage{blockText}` (and for player hits `You hit X for {result.Damage} damage{blockText}`). Optionally add ", {result.HpLost} through" when absorbed > 0. Add/extend a test asserting log text contains raw damage, or at least a `ResolveHit` test is already covered — the fix is display-only.
- **Decision needed**: none — implement as proposed.
- **Notes**: Combat math verified correct; this cost me a confused death read, and would confuse players judging Defend value. Not a combat bug.
