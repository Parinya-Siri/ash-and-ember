# Backlog — consolidated finding index

Single source of truth for open work. Every playtest finding gets exactly one row here; the
source `FINDINGS.md` entry stays the detailed record (root cause, repro, evidence, proposed fix).

**The backlog is empty when the Open table has no actionable rows.** Rows under
"Not chased (by decision)" are closed by decision and do not count.

## Workflow — who does what

| When | Who | Action |
|------|-----|--------|
| Finding spotted mid-run | Playtest agent | Append the full FINDINGS.md entry **and** a row here — same turn, same commit (PLAYTEST.md §1 rule 6). While your folder is uncommitted, mark the row `(in-flight)`. |
| Fix implemented | Dev agent | Commit on `dev` referencing the finding ID; move the row to **Fixed** below with the commit hash; append the resolution note to the source FINDINGS.md. |
| Design decision due | User | Answer the row's question — options + recommendation live in its FINDINGS.md entry. |
| Release | User / dev agent | Promote `dev → main`, tag (patch = fixes only, minor = features). |

Rows are never deleted — history stays. When an `(in-flight)` folder is committed and synced,
the marker comes off; if the playtest session died first, the dev agent reconciles the row from
the committed folder.

_Last regenerated: 2026-12-23 15:20 (+08)._

## Open (actionable)

| Source | ID | Severity | One-liner | Decision needed |
|--------|----|----------|-----------|-----------------|
| 20261223-145044-a5532c (in-flight) | F-01 | Minor | Hit log prints post-block HP loss beside "(N blocked)" — reads as fully blocked | none |
| 20261223-145044-a5532c (in-flight) | F-02 | Major | Venom/Cinders affix applies Poison/Burn on evaded & veiled basic attacks (B1-class bug, affix side) | Yes — abilities apply weapon affixes too, or basic-attacks-only? (agent rec: any landed hit) |
| 20261223-145044-a5532c (in-flight) | F-03 | Cosmetic | Negative item mods render "+-4 HP" on cursed offers | none |

_Note: playtest 20261223-145028-30116e is also in-flight (nothing recorded yet); rows appear
here as soon as its agent records any._

## Fixed / resolved

| Source | ID | Severity | Fix | One-liner |
|--------|----|----------|-----|-----------|
| 2026-12-23-102129 | B1 | Major | 86d9936 | Evaded hits applied status + block (abilities) |
| 2026-12-23-102129 | B2 | Minor | 86d9936 | Equip-by-name took the first substring match |
| 2026-12-23-102129 | B3 | Minor | 86d9936 | Legacy save migration dropped run.json |
| 2026-12-23-102129 | B4 | Cosmetic | 86d9936 | "You suffers 1 poison damage." grammar |
| 2026-12-23-102129 | B5 | Cosmetic | verified | Already fixed before the report (ClassesData capitalization) |
| 20261223-111153-b86b94 | F-01 | Idea | b9cf5dd | Playtest latency: fast-path turn runner (harness/docs) |
| 20261223-112319-46f51d | F-01 | Cosmetic | dc88f1d | Map legend omitted the `.` glyph |
| 20261223-112319-46f51d | F-02 | Minor | dc88f1d | "Turns" counted combat rounds only — relabeled |
| 20261223-112319-46f51d | F-03 | Minor | dc88f1d | Shop re-indexes after purchase — warning added |
| 20261223-112319-46f51d | F-04 | Minor | dc88f1d | BossAttempts counted floor-5 deaths, not King fights |
| 20261223-112319-46f51d | F-05 | Major | dc88f1d, fc1601f | Balance: 0/200 sim — ember tuning, --simulate-progression, competent bot |
| 20261223-112514-79a38f | F-01 | Minor | dc88f1d | Enemy numbers renumbered silently after kills — stable slots |
| 20261223-112514-79a38f | F-02 | Minor | dc88f1d | Max-HP rewards silently healed — now announced |
| 20261223-112514-79a38f | F-03 | Cosmetic | dc88f1d | BossAttempts on reaching F5 (dup of 46f51d F-04) |
| 20261223-112514-79a38f | F-04 | Idea | dc88f1d, fc1601f | Sim 0% win rate (dup of 46f51d F-05) |
| 20261223-130042-777111 | F-01 | Cosmetic | d0e55c7 | "The The Ashen King" doubled article (owner of b7f62e F-05) |
| 20261223-130042-777111 | F-02 | Major | fc1601f | Sim bot never used class abilities; NG+ hidden in header |
| 20261223-130042-777111 | F-03 | Idea | 6973f01 | Lore pool 2 quotes/band — expanded + per-floor dedup |
| 20261223-130131-b7f62e | F-02 | Idea | 0b5eae2 | Affixes added zero buy/sell value — +20g premium |
| 20261223-130131-b7f62e | F-03 | Minor | e76a7d1 | Consumables showed no effect text |
| 20261223-130131-b7f62e | F-04 | Critical | e76a7d1 | DoT-tick kills skipped all death rewards incl. King victory |
| 20261223-130131-b7f62e | F-05 | Cosmetic | d0e55c7 | Doubled article (cross-ref 777111 F-01) |

## Not chased (by decision)

| Source | ID | Why |
|--------|----|-----|
| 20261223-130131-b7f62e | F-01 | Sanctum display anomaly — harness artifact during concurrent-agent activity, not a game defect. Its own entry says: do not chase unless reproduced with a raw capture. |