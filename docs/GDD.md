# ASH & EMBER — Game Design Document

**Genre:** Roguelite turn-based RPG, CLI (minimal text commands)
**Platform:** Windows / any terminal, .NET 8
**Theme:** Dark fantasy dungeon crawl
**Core promise:** You won't beat the boss on run one — and you probably won't even
reach him. You'll need roughly 15 runs, each one opening with a random boon and
feeling stronger than the last — and every class should feel like a different game.

---

## 1. Pillars

1. **Death is progress.** Every run pays out Embers; the Sanctum turns death into power.
2. **Classes are mechanics, not skins.** Each class owns a unique resource and rule.
3. **The terminal is the game.** Text commands, terse atmospheric prose, no graphics.
4. **Balanced by simulation, not vibes.** A headless bot plays thousands of runs;
   the ~15-run curve is measured, not guessed.

## 2. Currencies

| Currency | Scope | Source | Sink |
|---|---|---|---|
| **Gold** | run-local | kills, caches, shrines | merchant (potions, gear, cursings) |
| **Embers** | meta (permanent) | run end: `5×floor + kills + bossDmg/10` (+150 victory), ×(1 + 0.10×Attunement) ×(1 + 0.25×NG+) | Sanctum upgrades, class unlocks |

## 3. Run structure

- **5 floors**, procedurally generated. Floors 1–4: connected room graph (9–13 rooms
  grown on a 6×4 cell lattice, always fully connected). Floor 5: a gauntlet —
  entrance → floor-4 monsters → loot cache → floor-5 monsters → Ashen Throne (boss).
- Room contents: monsters (55%), loot caches, shrines (1–2), merchants (floor 2+, 70%),
  lore stones, trapped chests, empty flavor rooms. Every run opens with a random boon
  (War Banner / Iron Hide / Ember Flask / Keen Eye), and each regular floor rolls one
  **omen** — Blood Moon (+10% enemy stats, +1 loot cache), Ember Bloom (loot one floor
  deeper, guaranteed merchant, denser monsters), Quiet Deep (−10% enemies, sparse
  monsters, no chests), or The Shrines Wake (2–3 shrines, denser monsters).
- **Elites** guard the stairs on floors 3–4 (Marrow Knight / Cinder Wraith / Bonewrought
  Colossus); a pair of floor-scaled enemies guards floors 1–2. The stairs are barred
  until the guards fall.
- **Lairs** (floors 3–4, 60% per floor, never under Quiet Deep): a mini-boss —
  Grave-Warden or Ember Matron — makes its home in one room (map symbol `M`).
  Killing it pays a lair hoard: bonus gold plus a one-floor-deeper item.
- **Stairs** always present on 1–4; deeper start options (`enter 2` needs best depth 3,
  `enter 3` needs best depth 4) add risk/reward acceleration.
- Enemy scaling by floor: HP ×(1 + 0.3×(floor−1)), ATK ×(1 + 0.25×(floor−1)).
  **The boss is exempt** — its stats are final.

## 4. The Ashen King (boss)

- 95 HP, 10 ATK, 4 DEF, 10% crit.
- **Phase 1 (>60%):** alternates Cleave (×1.1) and Ash Bolt (×0.9 + Burn 2/2turns).
- **Phase 2 (≤60%, once):** ROARS — summons 2 Ashen Thralls (31 HP, floor-5 scaled),
  gains Enrage (+30% ATK).
- **Phase 3 (≤30%, once):** Crown of Cinders ignites — damage ×1.25, attacks apply
  Burn (2/3 turns).
- Measured bot win rate with a fully invested Ironclad: **~78%**; fresh meta: **0%**,
  and fresh runs engage the King 0% of the time (the floor-5 gauntlet gates him).

## 5. Classes

| Class | Unlock | HP/ATK/DEF/CRIT | Resource | Identity |
|---|---|---|---|---|
| Ironclad | free | 34/5/2/5% | — | Unshakeable: Defend +2 block. Rally (heal 20% max HP, CD 3), Hammer Toss (×1.35 + Weaken, CD 2), Shield Bash (×1.2 + Stun + 4 Block, CD 3). The forgiving baseline. |
| Sytheblade | 75 | 24/6/1/10% | Combo (0–5) | Killer's Rhythm: attacks build Combo. Finisher (spend all: ×(0.8+0.5/combo)), Smoke Veil (2 combo: dodge next 2 attacks). |
| Embermage | 200 | 22/4/1/5% | Mana (max 6, +1/round) | Kindled Mana. Fire Bolt (2: ×1.6+Burn 3/2), Cinder Armor (1: 8 Block +2/floor), Siphon Life (3: ×1.25, heal dealt). |
| Bone Shepherd | 325 | 28/5/1/5% | HP costs (Grave Tithe) | Bone Spear (4 HP: ×1.5), Summon Skeleton (6 HP: taunt ally, max 2), Drain Life (5 HP: ×1.25, heal dealt). |
| Hexblade | 500 | 30/6/1/8% | Blood Price | All melee costs 1 HP, deals +35%. Sanguine Circle: cost half max HP, ×2.8 + Vulnerable. Crimson Cascade: 3 HP, ×1.1 to ALL enemies (CD 2). |

## 6. Combat rules

- Turn flow: **player → allies (skeletons) → enemies → end-of-round ticks**.
- Damage: `ATK × multiplier × variance(0.85–1.15) − DEF`, min 1; crits ×2;
  Vulnerable +50% taken; Weaken −30% / Enrage +30% attack.
- **Block** absorbs before HP; resets at the start of your next turn. Defend = 5 block
  (+class/affix bonuses). Using an item in combat costs the turn.
- **DoTs (Poison/Burn) refresh, they do not stack additively** — repeated applications
  snowball into unwinnable spirals otherwise. (Learned the hard way in balance sims.)
- Veil (Smoke Veil) negates attacks, consuming a charge.
- Flee: 50% (Sytheblade 65%); failure costs the turn. Success returns to the previous
  room; if there is none, you stay and gasp.
- Enemies: AI templates — Aggressive, Defensive (block/attack rotation), Caster
  (opener debuff, self-heal below 40%), Skirmisher (evasion + every third turn it
  slips into the shadows: Veil dodges your next attack), Summoner (Bone Cantor:
  every third turn it calls in a Rat — max 2 per fight, 4-enemy hard cap),
  Boss (phases). On-hit status effects with per-enemy chance. Enemy statuses are
  visible in combat.
- Targeting: `attack 2` (index) or `attack ghoul` (name substring; ambiguity asks).
  Abilities take an optional target too: `ability firebolt 2` / `ability finisher ghoul`.
  `again` repeats the last attack. All costs are validated before any resource is
  spent, so a rejected ability is free.

## 7. Items

- Slots: weapon / armor / trinket. Rarity: common → uncommon → rare (rare chance
  scales with depth). Affixes: Cinders (Burn on hit), Venom (Poison on hit),
  Leech (+1 HP on kill), Aegis (+1 Defend block).
- **Cursed items** (idol shrines, rare): big stats, real drawbacks (−max HP, −DEF).
  Cannot be unequipped, replaced, or sold until purged with a **Curseling**.
- Consumables: Healing Potion (12), Greater Healing (26), Strength Elixir (+2 ATK
  permanent this run), Curseling, Teleport Scroll (skip a floor; barred on floor 5),
  Draught of Dew (merchant: Regen ×3 for 3 rounds — heals 3 HP per end-of-round tick).
- Alchemy upgrade boosts potion potency +25%/rank. Fortune boosts gold +5%/rank.

## 8. Shrines & events

- **Shrine of Old Blood:** −8 HP → +1 ATK this run; or pray (50% +5 max HP).
- **Gilded Shrine:** −20 gold → random blessing (+1 ATK / +6 HP / +5% crit);
  or scrape coin (50% +25 gold / 50% −5 HP trap).
- **Idol of the Pit:** reveals its cursed offering (name + stats) before you decide —
  take it, or smash for +20 gold. Gravewhisper's ATK scales with floor depth (+3 on
  floors 1–2, +4 on 3+).
- **Nameless Shrine:** gamble −10 gold (50% +40); or whisper a secret (+8 HP).
- **Trapped chests:** open (50% needles 5–9 dmg / 50% loot) or leave.
- **Lore stones:** atmosphere; 25% chance of +2 max HP.
- **Merchants:** potions, gear, cursings, scrolls. Buy/sell (50% value; cursed goods refused).

## 9. Sanctum (meta progression)

| Upgrade | Effect | Ranks | Cost curve |
|---|---|---|---|
| Vigor | +4 HP/rank | 8 | 8 → 110 |
| Might | +1 ATK/rank | 8 | 10 → 112 |
| Ward | +1 DEF/rank | 6 | 10 → 80 |
| Fortune | +2% crit, +5% gold/rank | 5 | 12 → 85 |
| Alchemy | +25% potion potency/rank | 3 | 15 → 55 |
| Ember Attunement | +10% Embers/rank | 4 | 20 → 100 |
| Head Start | extra starting potion | 1 | 30 |

Full tree ≈ 1700 Embers; class unlocks ≈ 1100 more. A focused winning path
(Might/Vigor/Ward/Fortune/Alchemy ≈ 700) is reachable around run 12–17.

## 10. The measured ~15-run arc

Simulated focused player (bot policy: priority-buy Might→Vigor→Ward→Fortune→Alchemy,
never unlocks classes, Ironclad only), 60-run cap. Each run also opens with a random
boon (War Banner / Iron Hide / Ember Flask / Keen Eye) and the throne sits behind a
floor-5 gauntlet (floor-4 monsters → loot → floor-5 monsters → King):

| Runs | What happens |
|---|---|
| 1–6 | Die on floors 3–4. ~32–52 Embers/run; 1–2 ranks bought per run. |
| 7–13 | Floor 5 becomes reachable; deaths in the gauntlet. Income ~51–68/run. |
| **14** | **First boss kill** (measured 2026-12-23, post-tuning Ember payout). |

The bot plays conservatively; a human should land near run 12–15.
Tests: `ProgressionArcTests.FocusedPlayerBeatsBossInAboutFifteenRuns` (bounds 10–30) and
`SimulationTests.ProgressionSimulationFirstKillInTargetWindow` (bounds 12–15, via
`--simulate-progression`).

## 11. Saves

JSON in `%APPDATA%\AshAndEmber\`: `meta.json` (Embers, ranks, unlocks, lifetime
stats, seed counter, NG+ level) + `run.json` (autosaved after every command while
a run is active; resumable, including the RNG position; deleted on
death/victory/abandon). Corrupt saves fall back gracefully. `RESET YES` wipes the
folder and the in-memory meta, so progress cannot resurrect on the next save.

## 12. Testing & balance tooling

- **Unit tests:** combat math, block/veil/status semantics, generation connectivity
  and determinism, every class mechanic, loot sanity, cursed-item rules, save
  round-trips, progression gating, full AppController flows.
- **Balance simulations:** `SimulationRunner.RunMany` — fresh meta (win rate 0,
  avg floor ~3, King engaged 0% of runs), endgame meta (win rate ~78–89%),
  all-class progress scans, deep-start coverage (`startFloor` 2–3), deadlock
  detection (command cap).
- **CLI:** `ashandember --simulate N` runs the bot against your saved progress
  (meta frozen — a snapshot, not progression); `ashandember --simulate-progression
  [maxRuns]` plays the fresh-meta arc with Ember spending between runs; `--quiet`
  (`-q`) suppresses banner/resume-prompt chrome for scripted pipe-play sessions
  (stdin protocol unchanged — the resume answer is still consumed).

## 13. NG+

Every victory raises the NG+ cycle (shown in the Sanctum). All enemies scale
+15% HP / +10% ATK per cycle (the Ashen King: +20% HP / +10% ATK, plus +1 DEF
per 2 cycles), and Ember income scales +25% per cycle — harder, but richer.
Runs started after a victory carry the NG+ level in `RunState`.

**NG+ scars** — each cycle also twists the run's opening (cycling through three,
on top of the usual random boon): **Bloodied Opening** (start at 60% HP; +2 ATK,
+20 gold), **Cursed Inheritance** (a random cursed item starts in your pack;
+15 gold), **Ember Debt** (+2 ATK, +1 DEF; start with 0 gold). Cycle 1 →
Bloodied, cycle 2 → Cursed Inheritance, cycle 3 → Ember Debt, cycle 4 →
Bloodied again, and so on.

## 14. Known limits / future work

- Single save slot; no cloud sync.
- Enemy variety could grow (more elites, mid-floor mini-bosses).
- Rest is once per room (prevents the rest → ambush → flee heal loop); fleeing
  with no previous room still costs the turn via the enemy phase.