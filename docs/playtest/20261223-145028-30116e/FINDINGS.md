# Findings — playtest 20261223-145028 (agent 30116e)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...

Tested build: prod `main` @ `e76a7d1` (tag v0.6).

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
| F-01 | Major | confirmed | Venom/Cinders weapon affixes apply Poison/Burn even when the attack is evaded/veiled — inconsistent with the B1 landed-hit rule |
| F-02 | Cosmetic | confirmed | Negative item stats render as "+-4 HP" (stray plus before minus) in shrine/inventory/equip text |
| F-03 | Minor | confirmed | Enemy Veil message "your next strike will pass through" reads as a player buff; it actually guarantees your attack misses |
| F-04 | Minor | confirmed | Shield Bash's +4 Block is dead value in single-enemy fights: its own stun skips the only attack the block could absorb (design smell, code as-written) |
| F-05 | Cosmetic | confirmed | Status header "Combat round N" shows cumulative run turns (State.Turns), never resets, and shows out of combat |
| F-06 | Minor | confirmed | "You can't use that." when the item isn't carried — conflates not-found with not-usable |
| F-07 | Idea | open | Evasion is invisible until it whiffs: no enemy shows its EvasionChance; evasion-stacking elites feel unfair vs melee |

## F-01 — Venom/Cinders affixes apply status through evasion/veil  [Major — confirmed]
- **When**: run 1, F2–F4; most visible in the F4 Cinder Wraith fight (T113, T116, T117, T120, T125): every evaded/veiled basic attack still fired "Venom seeps into the Cinder Wraith. (Poison applied.)" and the poison ticked.
- **Source**: `observed this run`.
- **Observed**: on missed (evaded AND veiled) attacks with the Bent Spear (of Venom):
  ```
  combat> Your attack passes through smoke. The Cinder Wraith was never there.
  Venom seeps into the Cinder Wraith. (Poison applied.)
  ```
  Meanwhile the ability path explicitly gates statuses on a landed hit (B1 fix, in-code comment at RunController.cs:1033-1035: "an evaded/veiled hit lands nothing — no status, no block. Only a connecting hit afflicts and pays out.").
- **Expected**: weapon-affix statuses (Venom→Poison, Cinders→Burn) require a connecting hit, consistent with the B1 ruling and with the affix text "attacks apply Poison" (a missed attack applies nothing).
- **Repro**: any run; equip any Venom- or Cinders-affixed gear (Weapon/Armor/Trinket slot — `HasWeaponAffix` checks all three, RunState.cs:25), then attack an evasion enemy (Dire Hound F2+, any Skirmisher) until an attack is evaded/veiled; the affix line fires on the miss. Original run state is deleted (death) — evidence file is the transcription record: evidence/F-01-venom-on-miss.txt. Seed-1006-specific route: fresh sandbox with the start-of-session meta (44 embers, vigor/might/ward 1, ironclad), `enter` (seed 1006), descend to F3, take Bent Spear in Crumbled Cellar (1,1), equip, fight any Skirmisher.
- **Root cause**: `src/AshAndEmber.Core/RunController.cs:906` — `ApplyWeaponAffixOnHit(p, target);` is called unconditionally after `CombatSystem.ResolveHit`; the method (lines 912-925) checks only `target.Entity.Alive`, never `result.Evaded`/`result.Veiled`. The `HitResult` is in scope at the call site (line 897-898) but not passed.
- **Scope**: both affixes (Venom, Cinders); all three gear slots. Note: abilities never apply weapon affixes at all (`DealAbilityDamage`, lines 1177-1190, has no affix call) — presumably intentional, but worth a doc/comment. Balance tension to be aware of: pre-fix, venom-on-miss was the chip-damage lifeline vs evasion elites (it was the only damage I landed-vs-wraith besides 2 hits); the fix makes evasion elites strictly harder — that is the intended B1 consistency, flagged so the balancing agent weighs it alongside F-07.
- **Proposed fix**: gate the call on a landed hit:
  ```csharp
  // RunController.cs ~line 906 (PlayerAttack)
  if (!result.Evaded && !result.Veiled)
      ApplyWeaponAffixOnHit(p, target);
  ```
  (or pass `result` into the method and gate inside). Regression test: player with Venom weapon attacks a Veiled enemy → assert enemy has no Poison status and no "Venom seeps" line; same for Cinders/Burn on an evaded attack.
- **Decision needed**: `none — implement as proposed` (balance impact noted in Scope; F-07 is the related design question).
- **Notes**: did not block the run. Ironically the only reliable damage source vs the Wraith (poison ticked on every miss).
- **Cross-reference (overlap rule)**: same bug independently recorded by concurrent agent a5532c as **F-02** in `docs/playtest/20261223-145044-a5532c/` (committed to main first, commit 347d21c — they own the canonical F-ID for this issue; the two root-cause analyses agree: RunController.cs:906/912-925). Their entry additionally raises the decision "should abilities also apply weapon affixes?" — their recommendation: apply on any landed hit. Merge the two decisions when fixing.

## F-02 — Negative stat text renders "+-4 HP"  [Cosmetic — confirmed]
- **When**: run 1, T56-T58 (Martyr's Crown: shrine reveal, inventory line, equip line) and T79 (Bloodiron Edge reveal "+-1 DEF").
- **Source**: `observed this run`.
- **Observed**:
  ```
  shrine> The idol's hollow breathes: a Martyr's Crown - [+3 ATK, +-4 HP, +8% CRIT, CURSED].
  > [3] Martyr's Crown - +3 ATK, +-4 HP, +8% CRIT, CURSED (EQUIP)
  ```
- **Expected**: "-4 HP" / "-1 DEF" — a single sign.
- **Repro**: any item with a negative Mod shown anywhere (shrine reveal, inventory, equip confirmation, shop stock if ever stocked). Original state deleted; transcription in evidence/F-02-plus-minus.txt. Deterministic by code: any cursed item (ItemsData.cs:132,142,145 carry negative MaxHp) triggers it on first display.
- **Root cause**: `src/AshAndEmber.Core/Models/Item.cs:19-22` — `ShortSummary()` prefixes every stat with a literal "+": `parts.Add($"+{atk} ATK")`, `$"+{def} DEF"`, `$"+{hp} HP"`, `$"+{crit}% CRIT"`. Negative values produce "+-".
- **Scope**: all four stat lines; every display path that uses ShortSummary (inventory, equip, shrine reveal, examine, shop). Same file also formats consumables (line 35-40) — those are all positive, unaffected.
- **Proposed fix**: sign-aware formatting in all four lines, e.g.:
  ```csharp
  parts.Add($"{(hp >= 0 ? "+" : "")}{hp} HP");
  ```
  (or `hp.ToString("+0;-0")`). Regression test: an item with MaxHp = -4 → ShortSummary contains "-4 HP" and never "+-".
- **Decision needed**: `none — implement as proposed`.
- **Notes**: purely presentational; no run impact.
- **Cross-reference (overlap rule)**: same bug independently recorded by concurrent agent a5532c as **F-03** in `docs/playtest/20261223-145044-a5532c/` (their entry cites `ItemsData.MakeCursed` as the negative-mod source and proposes a `Signed(int)` helper — equivalent fix). They own the canonical F-ID (committed first, 347d21c).

## F-03 — Enemy Veil message misleads ("your next strike will pass through")  [Minor — confirmed]
- **When**: run 1, F2 Dire Hound (T42) and F4 Cinder Wraith (T113, T115, T119): every veil announcement, followed by my strikes missing anyway.
- **Source**: `observed this run`.
- **Observed**:
  ```
  combat> The Cinder Wraith slips into the shadows. (Veil - your next strike will pass through.)
  combat> Your attack passes through smoke. The Cinder Wraith was never there.
  ```
  "Pass through" sounds like the player's strike penetrates (a buff); the actual mechanic (CombatSystem.cs:13-19) is: while Veil stacks > 0, EVERY attack auto-misses and consumes one stack. I read it as a buff mid-fight twice before internalizing the opposite.
- **Expected**: wording that matches the effect and mirrors the player-side Veil text style — RunController.cs:1091 (Smoke Veil): "You vanish into smoke. (Veil: dodge the next 2 attacks.)" — clear about WHO dodges WHAT.
- **Repro**: any Skirmisher enemy (Dire Hound, Wraith, Venom Stalker, Living Shadow, Cinder Wraith); wait for its 3rd-action veil (AiCounter % 3 == 2, RunController.cs:1420), then attack. Original state deleted; transcription in evidence/F-03-veil-text.txt.
- **Root cause**: `src/AshAndEmber.Core/RunController.cs:1423` — the message string itself. The code comment at 755-756 shows the design intent is visibility ("a Veil on an enemy means your next strike will pass through it, and that must be visible to plan around") — the status IS visible ([Veil x1] in combat look); only the wording misleads.
- **Scope**: one message string; affects every Skirmisher AI enemy.
- **Proposed fix**: reword, e.g. `$"{...} slips into the shadows. (Veil — it will slip past your next strike.)"` or "(Veil — your next attack will miss it.)". No logic change. Optional companion: mention Veil in HELP or a bestiary line.
- **Decision needed**: `none — implement as proposed` (wording choice open to the dev's taste).
- **Notes**: UX friction that cost me real combat turns (I kept swinging into veil expecting a hit).

## F-04 — Shield Bash's +4 Block is dead value vs a stunned single target  [Minor — confirmed]
- **When**: run 1, F2 Dire Hound (T41-T43) and F3 Dire Hound (T73-T75): bash landed → "+4 Block" gained → target stunned (skips its action) → EndRound clears Block → target's next real attack lands unabsorbed (F3: full 4 damage, 30→26 HP; status showed Block: 0 the next turn).
- **Source**: `observed this run`.
- **Observed**:
  ```
  combat> You hit the Dire Hound for 16 damage.
  The Dire Hound is afflicted. (Stun x1, 1 turn(s))
  You brace behind the shield. +4 Block.
  The Dire Hound is stunned and cannot act.
  ...next round...
  combat> The Dire Hound hits you for 4 damage.   <- full damage, block already gone
  ```
- **Expected**: a player reading "Stun it for 1 turn, and gain 4 Block" expects the block to matter. In a single-enemy fight it can never matter: the stun skips the very attack the block would absorb, and block is wiped at EndRound.
- **Repro**: Ironclad, any single-enemy fight: `ability shield bash <target>` → observe block gained, stun message, then next enemy attack lands at full value with Block: 0 in status. Deterministic; no seed needed. Transcription: evidence/F-04-block-expiry.txt.
- **Root cause**: NOT a code defect — working as coded. Round flow: player action → allies/enemies act (`AfterPlayerAction`, RunController.cs:1320-1349) → `EndRound` upkeep resets `State.Player.Entity.Block = 0` (line 1638, comment "block lasts until your next turn"). Block gained on turn N therefore only covers enemy attacks on turn N. A stunned target skips its turn-N action (EnemyAct, lines 1374-1379), so bash-then-stun always wastes the block in single-enemy fights. (In multi-enemy fights the block still covers the OTHER enemies' attacks — genuinely useful there.) Defend is unaffected (no stun; block covers the immediate enemy phase — verified working, F4 wraith fight T112-T114).
- **Scope**: Shield Bash (Ironclad) and any stun+block combination; the EndRound block reset also defines Defend's semantics (correct there).
- **Proposed fix** (options, recommendation first):
  1. (Recommended, minimal) Reword the ability text to set expectations: "Damage x1.2, Stun it for 1 turn, and gain 4 Block (blocks attacks made this round)." — ClassesData.cs ability description.
  2. Make the block persist until consumed OR until the start of your next turn AFTER an enemy phase has occurred (changes EndRound reset semantics — touches Defend and ally block too; needs careful regression coverage).
  3. Leave as-is: block is meaningful in multi-enemy fights; single-target waste is the stun's price.
- **Decision needed**: YES — design choice among options 1-3 (recommend 1; option 2 changes core defensive semantics and should be a deliberate balance decision, not a playtest-side call).
- **Notes**: no run impact beyond a wasted bonus; observed twice, consistent.

## F-05 — "Combat round N" shows cumulative run turns  [Cosmetic — confirmed]
- **When**: run 1, throughout: status header read "Combat round 6" while exploring F2 (T32), "Combat round 13" on F3, climbing to 25 by the F4 death — across combats and floors, and visible outside combat entirely.
- **Source**: `observed this run`.
- **Observed**: `--- Ironclad (Floor 2, Combat round 13) ---` while standing in a merchant room, no combat in progress.
- **Expected**: the current fight's round number when in combat; no "Combat round" claim out of combat.
- **Repro**: start a run, fight anything, then `status` outside combat — header still says "Combat round N" with N = total combat rounds so far this run. Deterministic. Transcription: evidence/F-05-combat-round.txt.
- **Root cause**: `src/AshAndEmber.Core/RunController.cs:2067` — header interpolates `State.Turns` (cumulative: incremented in EndRound, line 1634, never reset) but labels it "Combat round". The per-combat counter exists (`State.Combat.Round`, used for ability cooldowns, lines 963-968) and is not what's displayed.
- **Scope**: status header only (line 2067).
- **Proposed fix**: in combat show `State.Combat.Round`; out of combat omit the clause (or relabel to "Run turn N" if the cumulative number is wanted). Regression test: status header out of combat contains no "Combat round".
- **Decision needed**: `none — implement as proposed` (whether to keep a cumulative counter at all is the dev's call).
- **Notes**: purely presentational; mildly confusing mid-run.

## F-06 — "You can't use that." when the item isn't carried  [Minor — confirmed]
- **When**: run 1, T122: mid-combat `drink healing potion` with zero potions in inventory → "You can't use that." — read like a combat restriction ("can't use items in combat"), but the real reason was: no such item.
- **Source**: `observed this run`.
- **Observed**:
  ```
  combat> You can't use that.
  ```
  (followed by `inventory` showing no potions at all — I had drunk both earlier; the message never said so)
- **Expected**: not-found should say so, matching the parser's helpful style elsewhere ("Which one? (Healing Potion / Greater Healing Potion)", "Not enough gold (176/221).", "You can't 'ability' here. Try HELP.").
- **Repro**: fresh run, `drink healing potion` with no potion carried → "You can't use that." Deterministic. Transcription: evidence/F-06-cant-use.txt.
- **Root cause**: `src/AshAndEmber.Core/RunController.cs:594` — the not-found path (FindInventoryItem returned null, not ambiguous) emits the same string as the found-but-not-consumable path (line 599). The two failure modes are indistinguishable to the player.
- **Scope**: `UseConsumable` (594 vs 599); the equip path likely shares the pattern ("You can't equip that.", lines 662/667 — verify when fixing).
- **Proposed fix**: differentiate: not-found → `$"You aren't carrying {arg}."` (or "No Healing Potion in your pack."); wrong-kind → keep "You can't use that." (or sharpen to "That can't be used."). Mirror for equip if applicable.
- **Decision needed**: `none — implement as proposed`.
- **Notes**: cost me one confused turn mid-fight (no turn was consumed by the failed command — good).

## F-07 — Evasion is invisible until it whiffs  [Idea — open]
- **When**: run 1, F2 hound (3 of 4 attacks evaded) and F4 Cinder Wraith (2 hits in ~9 attacks; 0-for-7 start). Enemies carry hidden `EvasionChance` (EnemiesData: rot rat 10, dire hound 25, wraith 30, venom stalker 20, living shadow 35, cinder wraith 25) plus the Skirmisher Veil cycle (guaranteed dodge every 3rd action).
- **Source**: `observed this run`.
- **Observed**: nothing in combat UI (look/examine/status) reveals an enemy's evasion or its veil rhythm beyond the log line; my first two evasion enemies felt like buggy misses until I connected the dots across floors. The wraith fight (F4 elite, stairs-guard) was the run's hardest moment purely because hit probability was opaque — I couldn't decide between "grind attacks", "defend-cycle", or "flee" on real information.
- **Expected** (design suggestion, not a defect): players should be able to plan around evasion. Options: show `EvasionChance` in examine/combat look (e.g. "Cinder Wraith - 38/38 HP [ELITE] [Veil x1] - evades 25%"); or a bestiary/HELP line explaining Skirmisher veil rhythm; or soften elite evasion (cinder wraith 25 + veil + burn-on-hit 40% is a lot stacked on one elite — see balance observations).
- **Repro**: n/a (design observation). Evidence: F2/F3/F4 combat transcripts in RUNLOG (T38-T45, T73-T78, T110-T127).
- **Root cause**: n/a — `EnemyDef.EvasionChance` exists (EnemiesData.cs) and is applied in CombatSystem.cs:10, but never surfaced in any display path (RunController combat look/examine/status lines).
- **Scope**: combat UI (look/examine), possibly HELP/bestiary; balance tuning of Skirmisher elites is adjacent (F-01's fix makes evasion strictly worse for players).
- **Proposed fix**: add evasion to the combat look line for enemies that have it (or all): `EnemiesData` value → RunController combat look formatter. Small, informative, no balance change.
- **Decision needed**: YES — (a) surface evasion numbers, (b) explain veil rhythm in HELP, (c) tune elite evasion down, (d) leave as-is (mystery is part of the roguelike). Recommendation: (a)+(b), keep (c) for the balance agent's simulate data.
- **Notes**: contributed directly to the run's death (mismanaged fight economy vs the wraith while learning its rhythm the hard way).