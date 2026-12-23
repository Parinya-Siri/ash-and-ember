# ASH & EMBER

A roguelite turn-based RPG that lives entirely in your terminal. Descend five floors
of a dark fantasy dungeon, die, harvest your deeds into **Embers**, grow stronger in
the **Sanctum** between runs — and slowly become capable of killing the Ashen King.

Designed around a simple promise: **you are not supposed to win the first run.**
Every descent opens with a random boon and a different floor layout, the throne sits
behind a two-fight gauntlet, and Sanctum ranks land hard enough that each run should
feel stronger than the last — a focused player falls the King in roughly 15 runs.

## Quick start

Requires the .NET 8 SDK.

```powershell
# play
dotnet run --project src/AshAndEmber.Cli

# or build a standalone executable
dotnet build -c Release
.\src\AshAndEmber.Cli\bin\Release\net8.0\ashandember.exe

# run the test suite (unit tests + balance simulations)
dotnet test

# simulate 300 bot runs with your current Sanctum progress (balance tuning tool)
dotnet run --project src/AshAndEmber.Cli -- --simulate 300

# simulate the full progression arc from a fresh meta (Embers spent between runs)
dotnet run --project src/AshAndEmber.Cli -- --simulate-progression 60

# scripted/pipe-play session: suppress banner + resume-prompt chrome (--quiet / -q)
dotnet run --project src/AshAndEmber.Cli -- --quiet
```

Saves live in `%APPDATA%\AshAndEmber\` (meta progress + one resumable run).
`RESET YES` in the Sanctum wipes everything.

## How to play

You interact by typing commands. In the Sanctum:

```
sanctum> upgrades          # list permanent upgrades + costs
sanctum> upgrade might     # buy the next rank
sanctum> classes           # list classes and unlock costs
sanctum> unlock sytheblade # buy a class with Embers
sanctum> choose sytheblade # select it for the next run
sanctum> enter             # begin a run (enter 2 / enter 3 once unlocked)
```

In the dungeon:

```
> look            # survey the room
> map             # ASCII chart of the floor
> go north        # move (or just: n / s / e / w)
> take all        # loot a room
> talk            # merchant / shrine
> rest            # heal once per room, but 35% chance of an ambush
> down            # descend the stairs
> status          # character sheet
> help            # contextual command list
```

In combat:

```
combat> attack 2          # hit enemy #2 (LOOK lists them; names work too)
combat> again             # repeat your last attack
combat> ability finisher  # class ability (ABILITIES lists them)
> ability firebolt 2  # ...optionally target enemy #2 or a name
combat> defend            # gain block
combat> use healing potion
combat> flee
```

## The five classes

Each class bends a different rule — they are not stat reskins:

| Class | Cost | Mechanic |
|---|---|---|
| **Ironclad** | free | Tanky baseline. Defend grants bonus block; Rally heals; Shield Bash stuns. |
| **Sytheblade** | 75 | Combo builds on every hit; spend it on a scaling Finisher or Smoke Veil (dodge 2 attacks). |
| **Embermage** | 200 | Mana regenerates each round; fire, block, and siphon spells. Weak early, strong ceiling. |
| **Bone Shepherd** | 325 | Pays all abilities in HP (Grave Tithe); raises skeleton allies that taunt enemies. |
| **Hexblade** | 500 | Blood Price: every attack costs 1 HP but hits +35%; Sanguine Circle trades half your HP for a huge strike; Crimson Cascade sprays blood at every enemy. |

## The loop

1. **Descend** — 5 procedurally generated floors: monsters, elites guarding stairs,
   mini-boss lairs with hoards, loot, shrines with risky choices, merchants, lore,
   trapped chests.
2. **Die** (usually) — your deeds harden into Embers: `5 × floor reached + kills
   + boss damage ÷ 10` (+150 for victory), scaled by Ember Attunement.
3. **Invest** — buy permanent ranks (Vigor, Might, Ward, Fortune, Alchemy,
   Attunement, Head Start) and unlock classes in the Sanctum.
4. **Repeat** — each run opens with a random boon, and you reach deeper, kill
   harder things, and earn more. The Ashen King (3 phases, thrall summons, enrage,
   burning crown) sits behind a floor-5 gauntlet and falls around run ~15 for a
   focused player. Deeper run starts (`enter 2`, `enter 3`) unlock as you prove
   yourself.
5. **NG+** — every victory raises the cycle: enemies and the King get stronger
   (+15% HP / +10% ATK per cycle, boss +20% / +10%), but Embers pay +25% per
   cycle. Each cycle also scars your opening run (Bloodied Opening, Cursed
   Inheritance, Ember Debt — cycling): the Depths remember, and they compensate.

## Architecture

```
src/AshAndEmber.Core/    Pure game logic — zero Console usage, fully headless.
                         Models, data tables, systems (combat, generation, loot,
                         status, progression, save), RunController (text-command
                         engine), Simulation (greedy bot + runner).
src/AshAndEmber.Cli/     Thin shell: prompt loop, subtle ANSI-free coloring,
                         --simulate balance mode. ~200 lines.
tests/AshAndEmber.Tests/ xUnit: combat math, generation connectivity, class
                         mechanics, loot, saves, progression, full-run flow
                         through AppController, and balance simulations
                         (fresh-meta win rate, endgame win rate, the 30-run arc).
```

Design rule: **Core never touches the console.** The CLI and the simulation bot
drive the exact same `RunController.Execute(string)` pipeline, so what the bot
balances is literally what the player experiences.

See [docs/GDD.md](docs/GDD.md) for the full design document.