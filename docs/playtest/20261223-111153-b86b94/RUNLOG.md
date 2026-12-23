# Run log — playtest 20261223-111153 (agent b86b94)

- Sandbox: `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\b86b94\saves`
- Prod build: `main @ 70809fa` (v0.3)
- Seeded meta: 44 embers, Ironclad selected, NG+0
- Scope: **floor 1 only**; purpose = latency measurement of the playtest system

## System latency measurements (harness, pre-play)

- M01 smoke via guide runner (look+quit): real game output confirmed. 2649 ms first call (cold-ish).
- M02 child `powershell -NoProfile` spawn alone: med **1001** ms (793–1001).
- M03 exe direct: 2 cmds med **752** ms; 21 cmds med **745** ms → per-command cost ≈ 0.
- M04 full runner path (look+quit): med **1825** ms → wrapper tax ≈ +1.0 s vs direct launch.
- M05 in-run (autosave active, run.json 13,304 B): resume+1 cmd med 1025 ms; resume+11 cmds med
  820 ms (single 4315 outlier, never reproduced → transient noise) → autosave imperceptible.
- M06 direct pipe from agent shell (no child PS / cmd / tempfile): 3 cmds [762,679,697];
  12 cmds [692,678,830] → steady ~0.7 s launch floor confirmed.
- Conclusion → **F-01**: the game is fast; the fixable tax is the child-powershell runner wrapper
  (~1 s/turn). The rest of a turn's wall time is agent-side (tool calls + inference).

## Run 1 — floor 1 playthrough (per-turn timing via fast path)

Run started during M05 (`enter` → floor 1; the ~14 harmless `look`s from measurement added
nothing). Play turns below use the direct-pipe fast path with the resume protocol inline.

- T01 F1 Broken Alcove (2,2): batched look+status+map+inventory → 38/38 HP, ATK 8/DEF 4, 10g,
  omen The Shrines Wake, legend now includes `M lair`. **1076 ms**
- T02: east → Storage Nook (3,2), lore stone here. **918 ms**
- T03: read tablet → "I count five shadows but only four of us." **863 ms**
- T04: north → Sunken Archive (3,1): Gilded Shrine (auto shrine-context on move — guide §3
  confirmed); stairs-guard hint visible east ("scrape of steel on stone" — polish B working). **866 ms**
- T05: choice 2 (scrape; full HP makes the -5 trap cheap, EV +12.5g) → +25g (35g). **839 ms**
- T06: east → Collapsed Stairwell (4,1): stairs room; guard pair sprang — Bleak Skeleton
  12/12 (Defensive) + Ghoul 14/14 (Aggressive). **1218 ms**
- T07: attack 1 → skeleton 6/12, +3 Block guard; ghoul hits 1 (37/38). **2141 ms** (combat-round peak)
- T08: attack 1 → 3 dmg (3 blocked), skeleton 3/12; both hit 1 (35/38). **1501 ms**
- T09: attack 1 → skeleton falls +5g, drops Rat-Fur Bracelet (+2/+1/+3); ghoul hits 1 (34/38). **1186 ms**
- T10: attack ghoul (name-targeting) → 7 dmg (7/14); ghoul hits 1 (33/38). **1023 ms**
- T11: batched attack ghoul + equip rat + status → ghoul falls +8g, Victory; bracelet on:
  ATK 10/DEF 5, 33/41 HP, 48g. **799 ms** (fastest turn — batching is free, confirmed)
- T12: quit (scope = floor 1 only; no descent). Run saved, resumable. **803 ms**

Turn timing summary (fast path): min 799 / median ~1000 / max 2141 ms — the max is a combat
round, still ~1 s of which is process startup, not game logic.

