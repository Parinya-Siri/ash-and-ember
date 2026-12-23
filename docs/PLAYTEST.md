# Ash & Ember — Playtest Guide

Instructions for the `/playtest` slash command (defined in `opencode.json` at the project root).
Goal: **the agent plays the game itself, honestly, turn by turn — then writes a QA/playtest review.**

## 0. Concurrency: multiple agents may playtest at the same time

Isolation is mandatory. Every playtest agent runs inside its own sandbox and never touches the
player's live saves or another agent's files:

- **Agent ID**: pick a unique 6-char suffix once at setup (e.g. first 6 chars of a new GUID,
  lower-case). Call it `<ID>` below.
- **Work dir** (transient plumbing): `C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\<ID>\`
  — yours alone. Contains `run-turn2.ps1` (the fast-path turn runner, §2.4) and the `timing.csv`
  it appends each turn (§3). Nothing of value lives here; it may be wiped between sessions.
- **Playtest folder** (the record — persistent, in the repo):
  `docs/playtest/<yyyyMMdd-HHmmss>-<ID>/` created at setup (§2.5). Contains `FINDINGS.md`,
  `RUNLOG.md`, `REPORT.md` (final), `evidence/`. **This folder is the source of truth for the
  playtest** — everything you discover gets written there immediately (§1 rule 6). The player and
  other agents can read it live.
- **Save sandbox**: `<workdir>\saves\`. Every game launch (including `--simulate`) MUST set
  `ASH_AND_EMBER_SAVE_DIR=<workdir>\saves` first (the runner script below does this). The game
  honors this env var; `SaveDirectoryOverride` still wins over it (tests), and unset/empty means
  the default `%APPDATA%\AshAndEmber`.
- **Seeding**: at setup, copy the live `%APPDATA%\AshAndEmber\meta.json` into the sandbox (if it
  exists) so you playtest against the player's real meta progress. If absent, the sandbox simply
  starts fresh. **Never write to the live save directory** — reading it once to seed is the only
  permitted access.
- **Resuming/taking over**: if you're continuing an existing playtest folder (your session died,
  or you're taking over another agent's run), read `FINDINGS.md` + `RUNLOG.md` FIRST and continue
  from their state. Never re-derive what's already recorded; never overwrite another agent's folder.

With isolation in place there is no backup/restore dance: your run outcomes live in your sandbox,
the player's saves are untouched, and two agents can descend simultaneously without interfering.

### Role profiles: balance review vs bug hunting

Two agents doing the same thing duplicate signal. Assign a role via arguments (§9) when running
two or more sessions — or when one session is asked for a single focus. The default (no role
argument) remains the classic full-scope playtest.

| | **balance** | **probe** |
|---|---|---|
| Mandate | Representative experience data | Adversarial bug hunting |
| Play style | Honest, normal-player decisions (§5 in full), runs to death/victory | Deliberately off-rails: edge probes first (§7), then chaotic runs |
| Records | Balance observations, naturally-encountered bugs, UX friction | Critical/Major bugs: crashes, save corruption, unwinnable states, doc-vs-code mismatches |
| Run integrity | Runs stay representative — no probing mid-run; a corrupted representative run is voided and restarted | Runs may be voided; mark them `NON-REPRESENTATIVE` in RUNLOG so they never feed balance synthesis |
| Explicitly does NOT | Probe edge cases (corrupts the dataset) | Make balance claims from its runs |

Shared rules that never change: isolation (above), recording discipline (§1 rule 6), findings
format with root cause + repro (§2.5), report structure (§8).

**Overlap rule — first to record owns the ID:** if both roles hit the same issue, the agent that
writes the finding first owns the F-ID; the other cross-references it in RUNLOG (`see F-0x in
<other playtest folder>`) instead of duplicating. Peek at the other agent's live folder when a
finding smells familiar.

**Stagger initial builds:** concurrent agents share the prod checkout's bin/obj — let the first
agent build, then the other (incremental no-op); the guide's file-lock retry (§2 step 3) covers
the rest.

### Dev/prod separation (worktrees)

The repo uses two side-by-side worktrees:

- **PROD** (branch `main`) — the released game. **Playtests run against prod only.**
- **DEV** (`D:\SYM projects\ash-and-ember-dev`, branch `dev`) — the next version and all fixes.
  Never playtest dev, never build playtest runs from the dev checkout.

Rules:

1. **Verify prod before playing**: `git branch --show-current` must return `main`. If it returns
   `dev` (or anything else), stop and ask — don't playtest unmerged code.
2. **Record the tested version**: `git rev-parse --short HEAD` goes in the FINDINGS.md header and
   the REPORT.md setup line, so every finding is tied to an exact build.
3. **Findings → dev**: fixes for playtest findings are implemented in the dev worktree
   (referencing finding IDs and the playtest folder path), tested (`dotnet test`), then
   **promoted**: merge `dev → main` and
   tag the release (e.g. `v0.2`). The next playtest round runs against the new prod.
4. **Dev-build saves are isolated**: any dev build/run sets
   `ASH_AND_EMBER_SAVE_DIR=%APPDATA%\AshAndEmber-Dev` (the dev worktree's `AshAndEmber-dev.cmd`
   does this). Dev experiments must never touch prod saves or playtest sandboxes.
5. **Folder renames**: if the prod folder is renamed after worktrees exist, run
   `git worktree repair` from both checkouts (git stores absolute paths in worktree metadata).

## 1. Ground rules (non-negotiable)

1. **You are the player.** Every in-game decision is made by you, after reading the game's actual output.
   No autonomous bot plays the game. The built-in `--simulate` balance bot is a *tuning tool* — allowed
   only in the review phase (§6), never as a substitute for playing. Under the **probe** role profile
   (§0), off-rails play is the mandate — edge probing and voided runs are expected — but rules 2–4
   still bind (no code changes, no save-peeking for advantage, never `RESET YES`), and probe runs
   make no balance claims.
2. **No game-code changes during the playtest.** You are testing, not fixing. Record suspected bugs
   and fix ideas in the report instead. (Harness/plumbing files in your work dir are fine.)
3. **Honest play.** Base decisions only on what the game shows on screen. The sandbox save files
   (`saves/run.json`, `saves/meta.json`) may be read for **QA state-consistency checks only**
   (e.g. verifying HP after a hit) — never to gain an advantage a real player wouldn't have
   (hidden enemy stats, map secrets, RNG state).
4. **Never run `RESET YES`** — not even inside your sandbox (it would destroy the seeded meta you
   are playtesting).
5. **Think out loud, briefly.** After each batch of output: 1–3 sentences of reasoning ("low HP +
   ambush risk → retreat and potion"), then act.
6. **Record as you go — never rely on memory.** This is the cardinal rule of this guide:
   - **FINDINGS.md**: the moment you spot anything noteworthy (bug, oddity, doc drift, UX friction,
     balance smell, clever design moment), append a full entry *in the same turn* — before your
     next command. Don't batch findings up; a finding not yet written down is a finding that can
     be lost (clobbered file, crashed session, compacted context).
   - **docs/BACKLOG.md** (the consolidated backlog index): in the same turn as the FINDINGS.md
     entry, append its row to the Open table — source folder, ID, severity, one-liner,
     decision-needed flag. Mark the row `(in-flight)` until your folder is committed. "Is the
     backlog empty?" is answered from that table, so it must never lag your FINDINGS.md.
   - **RUNLOG.md**: after each turn, append one terse line: what you decided, why, and what
     happened (damage taken, rooms cleared, resources spent). With the fast-path runner this is
     *pipelined*: turn N's line rides on turn N+1's call (`-RunLogLine`). That is acceptable
     discipline — it lands seconds later in the same session. FINDINGS stay same-turn immediate,
     and a major turn (death, victory, big discovery) should append its RUNLOG line right away
     instead of pipelining.
   - **evidence/**: for any confirmed bug, capture the raw repro output (see §3 capture) and
     reference it from the finding.
   - The final REPORT.md is *assembled from these files* — if it's missing something, that's a
     recording failure; fix the recording discipline, not the report.

## 2. Setup (once per playtest)

1. **Agent ID + work dir** (see §0):
   ```powershell
   $ID = [guid]::NewGuid().ToString("N").Substring(0,6)
   $wd = "C:\Users\13991\AppData\Local\Temp\opencode\ashen-play\$ID"
   New-Item -ItemType Directory -Force -Path "$wd\saves" | Out-Null
   ```
2. **Seed the sandbox** from the live meta (read-only copy). Current folder is
   `%APPDATA%\AshAndEmber`; if the pre-rename `%APPDATA%\AshenDepths` exists instead
   (migration runs on the game's first launch), seed from that:
   ```powershell
   $liveMeta = if (Test-Path "$env:APPDATA\AshAndEmber\meta.json") { "$env:APPDATA\AshAndEmber\meta.json" }
               elseif (Test-Path "$env:APPDATA\AshenDepths\meta.json") { "$env:APPDATA\AshenDepths\meta.json" }
               else { $null }
   if ($liveMeta) { Copy-Item $liveMeta "$wd\saves\meta.json" }
   ```
3. **Verify you're on prod, then build** (§0 dev/prod rules):
   ```powershell
   git branch --show-current        # must print: main
   git rev-parse --short HEAD       # record this hash in FINDINGS.md + REPORT.md
   dotnet build AshAndEmber.sln -c Release --nologo -v q
   ```
   Executable: `src\AshAndEmber.Cli\bin\Release\net8.0\ashandember.exe`
   (If another agent's build holds output files and yours fails on a file lock, wait a few seconds
   and retry once.)
4. **Write the runner script** `<workdir>\run-turn2.ps1` (per-agent; fill the two `<placeholders>`
   below when you materialize it). Fast path: dot-source it from your own shell — no child
   powershell, no temp file, no turn.txt; one tool call per turn (§3):
   ```powershell
   # run-turn2.ps1 — fast-path turn runner.
   # One call per turn:
   #   . <workdir>\run-turn2.ps1 -Commands @("look","status") -RunLogLine "- T05: scraped shrine, +25g"
   param(
       [string[]]$Commands,                                 # this turn's game commands, in order
       [string]$RunLogLine,                                 # previous turn's RUNLOG line (pipelined recording)
       [string]$RunLogFile = "<playtest-folder>\RUNLOG.md", # baked default for this playtest
       [string]$Capture,                                     # optional: also write game output to this evidence file
       [switch]$Quiet                                        # optional: pass --quiet to the game (skip session chrome)
   )
   if (-not $Commands -or $Commands.Count -eq 0) { Write-Warning "run-turn2: -Commands is required"; return }
   $exe = "<repo>\src\AshAndEmber.Cli\bin\Release\net8.0\ashandember.exe"
   $wd = $PSScriptRoot
   $env:ASH_AND_EMBER_SAVE_DIR = "$wd\saves"

   # Pipelined recording: append the previous turn's line before executing this one (§1 rule 6).
   if ($RunLogLine) { Add-Content -Path $RunLogFile -Value $RunLogLine -Encoding UTF8 }

   # Resume protocol: with a run in progress the game's first stdin line answers Continue? (yes/no).
   # Auto-prepend 'yes' unless the caller already answered explicitly. Note: only an explicit
   # 'n'/'no'/'abandon' abandons the run; anything else continues - but the line is consumed.
   $lines = @($Commands)
   if ((Test-Path "$wd\saves\run.json") -and ($lines[0] -notin @('yes','no'))) {
       $lines = @('yes') + $lines
   }

   $exeArgs = @()
   if ($Quiet) { $exeArgs = @("--quiet") }
   $sw = [System.Diagnostics.Stopwatch]::StartNew()
   if ($Capture) { $lines | & $exe @exeArgs | Tee-Object -FilePath $Capture }
   else { $lines | & $exe @exeArgs }
   $sw.Stop()
   # Per-turn timing log: run/session totals are one computation at report time (§3).
   if (-not (Test-Path "$wd\timing.csv")) { Set-Content "$wd\timing.csv" "timestamp,commands,elapsed_ms" }
   Add-Content "$wd\timing.csv" "$(Get-Date -Format o),$($Commands.Count),$($sw.ElapsedMilliseconds)"
   "=== turn elapsed: $($sw.ElapsedMilliseconds) ms ==="
   ```
   Command lists too long for one shell line? Keep a `turn.txt` in the work dir and pass
   `-Commands (Get-Content <workdir>\turn.txt)`.
5. **Start `notes.md`** — no: start the **playtest folder** (§2.5 below). The work dir holds only
   plumbing; all record-keeping lives in the repo folder.
6. **Smoke-test the harness before playing**: feed one trivial turn through the runner
   (`. <workdir>\run-turn2.ps1 -Commands @("look","quit")`) and confirm the output is real game
   output. Wrong piping or a broken runner caught here costs one turn; caught mid-run it costs
   the attempt — the 2026-12-23 session lost two attempts this way before a valid run started.
   Record the smoke result as the first RUNLOG.md line.

### 2.5 Create the playtest folder (do this BEFORE the first game launch)

```
docs/playtest/<yyyyMMdd-HHmmss>-<ID>/
├── FINDINGS.md      # header + table of contents; entries appended as discovered (§1 rule 6)
├── RUNLOG.md        # header (agent ID, sandbox path, meta snapshot at start); one line per turn
├── REPORT.md        # create now with header + "status: IN PROGRESS"; filled in at review phase
└── evidence/        # raw captured outputs (F-01-*.txt etc.), created on first need
```

`FINDINGS.md` header template:

```markdown
# Findings — playtest <yyyyMMdd-HHmmss> (agent <ID>)
Append-only. Newest entry at the bottom. IDs are permanent: F-01, F-02, ...

| ID | Severity | Status | One-liner |
|----|----------|--------|-----------|
```

Each finding entry (append immediately on discovery):

```markdown
## F-01 — <one-line title>  [<severity: Critical|Major|Minor|Cosmetic|Idea> — <open|confirmed|retracted>]
- **When**: run/turn/where (e.g. "run 1, F1 Broken Alcove, seed 1002")
- **Source**: `observed this run`, or `carried over from <date/report ID>`. A carried-over
  finding must be re-verified against the current prod build BEFORE reporting: if the code
  already fixes it, record it as `retracted — fixed in pass <hash>` with the evidence. (The
  2026-12-23 report carried one stale finding that a previous pass had already fixed.)
- **Observed**: what actually happened (paste the relevant output lines)
- **Expected**: what should happen (cite GDD/README/code if known)
- **Repro**: exact commands, re-runnable from a fresh sandbox — seed, class, meta state, then
  the command sequence. Never cite a voided/discarded run as the repro: if its state is gone,
  rebuild it or write "not re-runnable; evidence file is the record". Evidence file if
  captured (evidence/F-01-*.txt).
- **Root cause**: read the code and pin the exact location (file + method/line) — not just a guess.
  Code reading is allowed; only changes are forbidden (§1 rule 2).
- **Scope**: what ELSE the same root cause touches (other abilities, items, rooms, screens).
  The fixing agent uses this to choose between a per-case patch and a shared-code fix.
- **Proposed fix**: the exact solution so the next agent can implement it with minimal
  investigation: the concrete change (file, what to change, edge cases, regression test to add) —
  as code or pseudocode if possible. If several approaches are viable, give a guideline: the
  options plus your recommendation.
- **Decision needed**: `none — implement as proposed`, or the exact question(s) the user must
  answer (design/balance/scope choices), each with options and your recommendation.
- **Notes**: context, whether it blocked/corrupted anything
```

Severity calibration — judge by run impact, not gut feel:

| Severity | Meaning |
|----------|---------|
| Critical | crash, save corruption/loss, run made unwinnable, data loss |
| Major | changes combat/run outcomes or breaks a stated rule (e.g. a status applying through evasion) |
| Minor | wrong or friction-y but recoverable — the player can work around it (e.g. equip picks the wrong same-named item) |
| Cosmetic | text, grammar, presentation only |
| Idea | design suggestion, not a defect |

`RUNLOG.md` line template (one per turn, terse):

```markdown
- T04 F1 (2,0) Gilded Shrine: chose scrape (EV+ at 10g) → trap -5HP. 812ms. [F-02]
```

(`[F-0x]` cross-references findings mentioned in that turn; the `812ms` is the runner's
`=== turn elapsed ===` value — a standard field, copy it from the output.)

`REPORT.md` starts as:

```markdown
# Playtest Report — <date> (agent <ID>)
**Status**: IN PROGRESS  ← flip to FINAL at review phase
```

## 3. The pipe-play loop

The game is fully scriptable without modification:

- The CLI reads commands from **stdin**; when stdin ends (EOF) it **auto-saves and exits cleanly**
  ("The braziers gutter out. (Auto-saved.)").
- During a run the game **auto-saves after every command** (`saves/run.json`), so state survives
  between process launches. Launching the exe once per turn is fine (~0.7 s warm startup).
- **Latency budget** (measured on prod v0.3 — playtest 20261223-111153-b86b94, finding F-01):
  game launch ~0.7 s; **per-command cost inside one launch ≈ 0** (21 commands took the same wall
  time as 2); per-command autosave imperceptible. A turn's wall time = one game launch + agent-side
  inference/tool round trips. Batch fat, launch lean. (The old runner spawned a child powershell
  per turn — ~1.0 s of pure wrapper tax on top of the launch; the fast path removes it.)

**Each turn — one tool call:**

1. Dot-source the runner from your own shell: commands inline, the previous turn's RUNLOG line
   pipelined along (§1 rule 6):
   ```powershell
   . <workdir>\run-turn2.ps1 -Commands @("look","status","map") -RunLogLine "- T05: scraped the Gilded Shrine (+25g)"
   # when capturing evidence for a finding, add:
   #   -Capture "<playtest-folder>\evidence\F-01-repro.txt"
   ```
   - If `saves/run.json` exists, the game first asks `Continue? (yes/no)` → the runner
     auto-prepends `yes` for you. The prompt consumes the first stdin line even though a
     non-answer now safely continues the descent.
   - The runner ends with `=== turn elapsed: N ms ===` — copy it into the RUNLOG line (standard
     field, §2.5). Every turn is also appended to `<workdir>\timing.csv`
     (`timestamp,commands,elapsed_ms`), so run/session totals are one computation at report
     time. These are plumbing times (launch + command processing), not agent decision time.
   - Add `-Quiet` to suppress session chrome (banner, resume-prompt text, EOF farewell — ~15
     lines ≈ 200 tokens per turn). Command output and the stdin protocol are unchanged (the
     resume answer is still consumed). Handy for long exploration stretches; leave it off when
     evidence files should look like a player's session.
2. **Read the output.** Prompt tokens (`sanctum> `, `> `, `combat> `, `shop> `, `shrine> `) mark
   which context each command ran in. Colors are disabled when redirected — plain text only.
3. **Record (§1 rule 6): append any finding NOW** — its own call; findings are never pipelined.
   Then think → decide the next commands + this turn's RUNLOG line → next call.

**Batching rules** (efficiency vs. honesty). Turns — not commands — are the expensive unit (see
the latency budget above), so batch aggressively within the honesty limits:

- **Safe to batch** when later commands don't depend on unseen results: `look`, `map`, `status`,
  `inventory`, `take all`, `help`, movement chains through rooms you already know are safe.
- **A move into an unknown room goes LAST in a batch.** It can auto-switch context (monsters →
  combat; unconsumed shrine → shrine context); anything after it must be valid in whatever
  context results. Known-empty moves earlier in the same batch are fine.
- **Never batch decisions that depend on outcomes**: combat actions, shrine `choice`, shop `buy`,
  `rest` (35% ambush!), `open` (trapped chests), `enter`. One at a time.

**Run lifecycle:** a run ends with the `=== THE ACCOUNTING ===` block (death or victory); the
sandbox `run.json` is then deleted and you're back in the Sanctum. Between runs you may spend
Embers like a real player (§5) and `enter` again if the arguments call for more runs. Start a new
`## Run N` section in RUNLOG.md for each run.

## 4. Command reference (from source — verify surprises with in-game `help`)

| Context | Verbs |
|---|---|
| Sanctum | `look`, `status`, `upgrades`, `upgrade <name>`, `classes`, `unlock <class>`, `choose <class>`, `enter [floor]`, `save`, `quit` |
| Dungeon (global) | `help`/`?`, `status`/`st`, `inventory`/`inv`/`i`, `map`, `examine`/`x`/`inspect <what>`, `save`, `brief` (toggles compact room text) |
| Dungeon (room) | `look`/`l`, `go <dir>` or bare `n`/`s`/`e`/`w` (also `move`, `go down`), `down`/`stairs`/`descend`, `take`/`get`/`loot [all\|item]`, `drop <item>`, `rest`, `talk`, `open`, `leave`, `read`, `use`/`drink <item>`, `equip <item>`, `unequip <slot>` |
| Combat | `attack <#\|name>`/`a`/`hit`/`kill`, `again` (repeat last attack), `look`/`l`, `ability <name> [#\|name]`/`cast`, `abilities`/`spells`, `defend`/`def`/`block`, `use`/`drink <item>`, `flee`/`run` |
| Shop | `buy <#>`, `sell <#>`, `leave`/`done`, `look` |
| Shrine | `choice <n>`/`choose <n>` (last numbered choice is always "leave"), `leave`, `look` |

Notes: names are matched case-insensitively; some commands accept partial/alias forms. When unsure
what a room/object accepts, use in-game `help` or `look` — discovering via the game is also QA data.

## 5. Play discipline (how a competent player decides)

- **Info first**: after entering a run and after every context change: `look` + `status` (+ `map`
  when routing). Know your HP before every fight.
- **Token thrift**: during exploration-heavy stretches, `brief` compacts room text — it drops
  only the ambient description line (shrine choices, combat lines, and lore results are
  unaffected). Fewer tokens per turn = faster inference and slower context growth. Switch back
  off when you want full room text for flavor notes.
- **Loot everything** you can carry; gold matters for the merchant; potions are life.
- **HP thresholds**: below ~40% consider `rest` (only in a room you trust — ambush risk) or a potion;
  below ~25% fight defensively (`defend`, abilities that mitigate) or flee if possible.
- **Shrines**: read the choices; risky options usually pay. Decide like a player, note the gamble
  in RUNLOG (and FINDINGS if the shrine's text/math looks wrong).
- **Merchant**: buy what fixes your weakness (weapon > armor > potions usually), sell loot you won't use.
- **Stairs**: elites guard them (floors 3–4; floors 1–2 have a scaled pair). Assume a fight before
  `down`. Prep before descending.
- **Floor 5**: two-fight gauntlet then the Ashen King (3 phases). Arrive with potions, note phase behavior.
- **Between runs** (if playing multiple): spend Embers sensibly (survivability first early on; the
  README targets ~15 focused runs to kill the King), then re-enter.
- **On death**: don't rage-quit. Read the accounting, note what killed you in RUNLOG, plan, continue
  if the arguments allow more runs.

## 6. Review phase (after the run(s))

1. **Balance sweep** (must run with the sandbox env var set so it uses YOUR sandbox meta —
   which reflects the runs you actually played):
   ```powershell
   $env:ASH_AND_EMBER_SAVE_DIR = "<workdir>\saves"
   dotnet run --project src/AshAndEmber.Cli -- --simulate 200
   ```
   Record win rate, average depth, Ember income (append as a finding/idea if notable).
2. **Optional regression check** if a bug looks like a code defect: `dotnet test`.
3. **Assemble REPORT.md from the recorded material** — re-read FINDINGS.md, RUNLOG.md, evidence/;
   the report is synthesis, not reconstruction. Verify every finding has: severity (matching the
   calibration table), a repro that re-runs from a fresh sandbox (not a citation of a voided run),
   root cause (exact code location), scope, a proposed fix, a Decision-needed flag, and (ideally)
   evidence. Carried-over findings must have been re-verified against the current prod build.
   Fill any gaps by reading the code NOW — the goal is that the fixing agent on dev does the
   least investigation possible.
   Triage the findings table (confirm/retract anything that dissolved on
   reflection — mark it, don't delete it).
4. **Flip REPORT.md status to FINAL**, fill in the format below.
5. **Commit the playtest folder to `main`** — docs-only commit; reports are prod records tied to
   the tested commit hash (code fixes still go through `dev`, never straight to main):
   ```powershell
   git add docs/playtest/<folder>
   git commit -m "playtest: <one-line outcome> (prod <hash>)"
   ```
6. **Sync the dev worktree** so findings are immediately available where fixes get implemented.
   The dev branch is checked out in the dev worktree, so run the merge from the prod worktree:
    ```powershell
    git -C "D:\SYM projects\ash-and-ember-dev" merge main -m "Sync from prod: playtest <folder>"
    ```
   If the merge fails (conflict, or uncommitted changes in the dev worktree), do NOT force it —
   leave dev untouched and tell the user in the chat summary that dev needs a manual
   `git merge main`.
7. **Summarize in chat**: headline bugs by severity, top 3 suggestions, run outcome, folder path,
   decisions the user needs to make (or `none`), and whether the dev sync succeeded.

## 7. QA checklist (observe throughout play — record hits in FINDINGS.md immediately)

- **Parser quirks**: ambiguous verb prefixes, case handling, bad-argument errors (`attack 99`,
  `go sideways`, `take nonexistent`, `choice 0`), unknown-command messages.
- **State integrity**: after suspicious events compare visible vs saved state — HP clamping at 0/Max,
  dead enemies still acting, gold/embers going negative, item duplication, `rest` twice in one room,
  blocked/stunned entities behaving as described.
- **Combat math**: damage vs stated ATK/DEF; block absorbing correctly; crits firing at stated rate;
  ability costs/effects matching class descriptions (Ironclad defend bonus, Sytheblade combo cap, etc.).
- **Text & presentation**: typos, inconsistent naming, map alignment, truncated/wrapped lines,
  prompts appearing in wrong contexts, duplicate or missing output.
- **Doc consistency**: GDD/README claims vs observed behavior (costs, percentages, room counts).
- **Balance feel**: resource curves, potion economy, ambush frequency, difficulty spikes (which floor
  killed you and why), Ember income vs upgrade costs, class viability.
- **UX/information**: was there enough info to make good decisions (enemy HP? your HP? map legend?
  what did you *wish* the game told you)?
- **Edge probes** (label them as deliberate probes in the finding): rest at 1 HP, flee attempts,
  shop with 0 gold, using items in wrong contexts, quitting mid-combat and resuming.

## 8. REPORT.md format (final report, assembled from the folder's records)

```markdown
# Playtest Report — <date> (agent <ID>)
**Status**: FINAL
**Setup**: class, upgrades bought, arguments used, prod commit under test
(`git rev-parse --short HEAD`), sandbox path, seeded-from meta snapshot, playtest folder path.

## Summary
3–5 bullets: how the run went, headline findings.

## Run log
Condensed from RUNLOG.md: floor reached, cause of death/victory, turns, notable rooms/fights,
key decisions and why. (Seeds are fine to include — useful for repro.)

## Bugs found
From FINDINGS.md: ID, severity, repro steps, observed vs expected, root cause (exact code location),
scope, proposed fix, Decision-needed flag (or `none`), evidence file references. Keep the F-IDs
and each finding's source (observed/carried-over): dev fix commits reference them, so the
report → fix trail stays unbroken.

## Balance observations
What felt too easy/hard/flat, with evidence (numbers from the run + --simulate output).

## UX & clarity notes
What confused you, what info was missing, text/presentation issues.

## Improvement suggestions
Prioritized: quick wins / medium effort / bigger design ideas. (Include positive design notes.)

## What worked well
Don't only list problems — note what played great.

## Latency (optional)
One line when timing is relevant: avg ms/turn + session total (from timing.csv), and any
regression observed (e.g. autosave growth). Plumbing time only — see §3.

## Sandbox state
Final sandbox meta/run summary. (Live player saves were never modified.)
```

## 9. Handling `/playtest` arguments

`$ARGUMENTS` is free-form — interpret intent. Examples:

- *(empty)* → one full run, current setup, player-like Ember decisions.
- `3 runs` → play three runs, spending Embers between them; one report covering all.
- `sytheblade` / `ironclad only` → honor class constraints (unlock/choose if affordable; note if not).
- `no upgrades` / `fresh meta` → don't seed from the live meta; start the sandbox fresh
  (note the constraint in the report).
- `review only` → skip playing; review code/docs/GDD and produce a static report in the folder
  instead (say so in the REPORT.md header; still use FINDINGS.md/RUNLOG.md conventions where they fit).
- `balance` → Role Profile (§0): representative honest runs only; no edge probing; balance
  observations are the headline.
- `probe` → Role Profile (§0): adversarial session; runs may be voided and are marked
  NON-REPRESENTATIVE; the report makes no balance claims.
Roles compose with the constraints above (e.g. `probe hexblade only`, `balance 3 runs`).
