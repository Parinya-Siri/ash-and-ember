# Playtest Report — 20261223-145044 (agent a5532c)
**Status**: FINAL
**Setup**: Ironclad (current Sanctum setup; seeded 44 Embers, vigor/might/ward rank 1, NextSeed 1006, NgPlus 0). Pre-run Ember spend: Vigor r2 (18E) + Might r2 (20E). Arguments: none — one full run, player-like decisions. Prod commit `e76a7d1` (`main`). Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\a5532c\saves`. Playtest folder: `docs/playtest/20261223-145044-a5532c/`.

## Summary
- One run, seed 1006, died on Floor 4 to the Bonewrought Colossus (elite stair warden) at 3 HP — a fair death, but the hit that killed me looked fully blocked (F-01, display wording).
- Earned +53 Embers (59 total). Reached F4, 13 kills, 37 combat rounds.
- One real bug: Venom/Cinders affixes apply Poison/Burn on missed/veiled basic attacks (F-02, Major). Two clarity issues: blocked-hit log wording (F-01) and "+-4 HP" cursed-item display (F-03).
- The run felt good: loot progression (Iron Locket of Venom, +6 ATK trinket) mattered, elites were one-shot-able with crits, and the F4 Colossus was a genuine wall at low HP with no potions.

## Run log
- **F1** (Shrines Wake): Old Blood shrine (blood, +1 ATK), Gilded scrape (+25g), cleared all rooms, stair guards (Skeleton+Ghoul) for 1 HP. Equipped Iron Mace, Hex Charm. HP 32/49.
- **F2** (Ember Bloom): merchant — Strength Elixir (+2 ATK). Gilded blessing (+5% crit). Stair guards (Hound+Ghoul) — Hound evaded/Veiled repeatedly. Bronze Ring trinket. HP 35/50, gold 149.
- **F3** (Blood Moon, +10% enemies): Old Blood again (+1 ATK). Trapped chest (-6 HP). Elite Ember Matron one-shot by Hammer Toss crit (50 dmg). Merchant — Serrated Dagger (+4 ATK), potion. Elite Cinder Wraith: Veil + burn, won at 14 HP, no potions left.
- **F4** (Shrines Wake): rested (+12, then +13), merchant — 2 potions. Iron Locket of Venom (+6 ATK/+1 DEF/+6 HP/+3% crit) was the run-defining trinket. Elite Grave-Warden (57 HP) won at 11 HP via Rally. Equipped Saint's Phalanx by mistake (trinket, not armor) — displaced Locket; fled Colossus, re-equipped, rested once, then lost the rematch at 3 HP.

## Bugs found
### F-02 — Weapon affix applies status on a miss [Major]
Repro: equip an `of Venom`/`of Cinders` item, basic-attack a veiling/evading enemy until a miss prints "Venom seeps...". Root cause: `RunController.PlayerAttack` (line 906) calls `ApplyWeaponAffixOnHit` unconditionally; it only checks `Alive`, not `Evaded`/`Veiled` (912-925). Proposed fix: pass `HitResult`, return early on Evaded/Veiled (mirror the B1 guard at 1033-1035); add regression test. **Decision needed**: should abilities also apply weapon affixes (currently only basic attacks do)? Recommendation: yes, on any landed hit.

### F-01 — Blocked-hit log wording [Minor]
`"hits you for 5 damage (7 blocked)"` — 5 is post-block HP loss, raw was 12. Combat math is correct (`CombatSystem.ResolveHit:28-32`). Fix: print `result.Damage` in `LogHit` (1271-72), `EnemyStrike` (1475-78), `BossAct` (1540-42). Decision needed: none.

### F-03 — "+-4 HP" cursed display [Cosmetic]
`Item.ShortSummary()` (`Models/Item.cs:19-22`) hard-codes `+` for negative mods from `ItemsData.MakeCursed`. Fix: sign-aware formatting. Decision needed: none.

## Balance observations
- `--simulate 200` (sandbox meta, Ironclad, vigor/might r2, ward r1): **3.5% win rate, avg floor 4.40, avg 60.2 Embers/run**. 104/200 reached F5 but only 7 won — the King gauntlet is the wall, not the descent. (Bot is a stated lower bound; my honest run died F4.)
- Potion economy was tight: I ended F3 with 0 potions and F4 fights were decided by Rally + rest-once-per-room. Rest (+12-13 HP) is a strong, safe heal when no ambush — consider whether ambush frequency is visible enough.
- Crits carried the run (Matron and Berserker one-shot at 50 dmg). Fortune (+2% crit) looks genuinely valuable.
- Trapped chests: 3 of 5 opened were trapped (-6, -6, -9 HP) for coins only. Safe chests gave items. Trap rate feels high for a small reward.

## UX & clarity notes
- F-01/F-03 above. Also: the Veil text "your next strike will pass through" reads as if the strike will go through the veil and hit — it actually misses. Worth rewording to "the next strike against them will miss".
- `equip <name>` silently picks the best same-named item (good — `FindInventoryItem`/`BestOf`); the equip line prints the full summary, so this was never confusing in practice.
- Merchant stock renumbering after each buy is announced in the shop banner; I re-`look`ed each time, fine.
- `use Healing Potion` with none in inventory prints only "You can't use that." — acceptable, but "You have no Healing Potion." would be kinder.

## Improvement suggestions
- **Quick wins**: F-01, F-03 display fixes; Veil wording.
- **Medium**: F-02 affix-on-hit guard + test; decide ability/affix interaction.
- **Bigger**: King phase tuning review given 3.5% bot wins vs 52% reaching F5; consider whether F4 stair elites need a potion-economy relief valve (e.g. guaranteed potion drop from lairs).

## What worked well
- Shrines with real trade-offs (blood for ATK, scrape gamble, blessing) and the Idol of the Pit's reveal-before-decide design.
- Loot scaling by floor (Iron Locket of Venom on F4) made exploration feel rewarding; elite lair hoards paid off.
- Flee-to-previous-room, one-rest-per-room, and autosave between launches all worked cleanly. 172/172 tests pass.

## Latency (optional)
150 runner invocations, avg 1371 ms/turn, 205.6 s total plumbing (launch + command processing only).

## Sandbox state
Final sandbox meta: 59 Embers, vigor/might r2, ward r1, 3 runs / 3 deaths, NextSeed 1007, no run in progress. Live player saves were never modified (seed was a read-only copy).
