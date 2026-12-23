namespace AshAndEmber.Core;

/// <summary>
/// Greedy headless bot used for balance simulation. Issues the same text commands a
/// player would, so it exercises the real command pipeline.
/// </summary>
public sealed class SimulationBot
{
    private readonly RunController _run;
    private readonly HashSet<string> _skippedRooms = new();
    private int _shopVisits;
    private int _healUses; // budget so heal-spam can never stalemate a fight
    private const int HealBudget = 12;

    public SimulationBot(RunController run)
    {
        _run = run;
    }

    /// <summary>Issues one command. Returns false once the run is over.</summary>
    public string? LastCommand { get; private set; }

    public bool Step()
    {
        if (_run.State.RunOver) return false;
        LastCommand = Decide();
        _run.Execute(LastCommand);
        return !_run.State.RunOver;
    }

    /// <summary>Returns the bot's next command without executing it (for AppController-driven tests).</summary>
    public string NextCommand() => Decide();

    private string Decide()
    {
        var s = _run.State;
        if (s.Context == RunContext.Combat) return CombatDecision();
        if (s.Context == RunContext.Shop) return ShopDecision();
        if (s.Context == RunContext.Shrine) return ShrineDecision();
        return DungeonDecision();
    }

    // ------------------------------------------------------------------

    private string CombatDecision()
    {
        var s = _run.State;
        var p = s.Player;
        var e = p.Entity;
        var cls = p.Class;
        var round = s.Combat?.Round ?? 0;
        var enemies = s.Map.Room(s.CurrentRoomId).Content.Enemies.Where(x => x.Entity.Alive).ToList();
        if (enemies.Count == 0) return "look";

        var hpPct = (double)e.Hp / e.MaxHp;

        // Hexblade at 1-2 HP: the Blood Price refuses every attack (and the
        // kill-check would issue one), so flee first — escape or die, both progress.
        if (cls.Id == "hexblade" && e.Hp <= 2) return "flee";

        // Emergency heals. Potions are finite (safe to use freely below 45%);
        // heal ABILITIES are budgeted so the bot can never stalemate.
        if (hpPct < 0.45)
        {
            var potion = p.Inventory.FirstOrDefault(i => i.Consumable is ConsumableKind.HealingPotion or ConsumableKind.GreaterHealing);
            if (potion is not null) return "use " + potion.Name.ToLowerInvariant();
            // No potion? A Draught of Dew still beats eating full damage: Regen
            // ticks chip the fight back. Finite stock, so no stalemate risk.
            var dew = p.Inventory.FirstOrDefault(i => i.Consumable is ConsumableKind.RegenDraught);
            if (dew is not null) return "use " + dew.Name.ToLowerInvariant();
        }
        if (hpPct < 0.35 && _healUses < HealBudget)
        {
            var healAbility = cls.Abilities.FirstOrDefault(a =>
                (a.Effect is AbilityEffectKind.Heal or AbilityEffectKind.HealAndDamage) &&
                a.HpCost < e.Hp - 4 && a.ManaCost <= p.Mana);
            if (healAbility is not null)
            {
                _healUses++;
                return "ability " + healAbility.Id;
            }
        }

        // Kill a wounded enemy if we can reach it (stable-slot targeting avoids
        // same-name ambiguity and renumbering after kills).
        var weakest = enemies.OrderBy(x => x.Entity.Hp).First();
        if (weakest.Entity.Hp <= e.EffectiveAttack)
            return "attack " + weakest.Slot;

        // Class-specific offense. Every branch below makes progress (attacks or
        // guaranteed-affordable abilities), so combat can never deadlock.
        switch (cls.Id)
        {
            case "ironclad":
                // Rally sustains fights against weak enemies, but not boss-level
                // pressure (rally +5 vs 8/turn damage is a losing trade).
                var threat = enemies.Sum(x => x.Entity.EffectiveAttack);
                if (hpPct < 0.45 && threat <= 6 && _healUses < HealBudget)
                {
                    _healUses++;
                    return "ability rally";
                }
                // 777111 F-02: the bot used to never touch Shield Bash / Hammer
                // Toss — the two abilities that carried every elite in human
                // playtests, making --simulate read as a far weaker player than
                // it is. Competent-but-greedy: fire them the moment they are off
                // cooldown, at the first living enemy (stable slots).
                var first = enemies[0];
                if (AbilityReady("shieldbash"))
                    return "ability shieldbash " + first.Slot;
                if (AbilityReady("hammertoss"))
                    return "ability hammertoss " + first.Slot;
                return "attack";
            case "sytheblade":
                if (p.Combo >= 3) return "ability finisher";
                return "attack";
            case "embermage":
                if (p.Mana >= 2) return "ability firebolt";
                if (p.Mana >= 1 && hpPct < 0.5 && round < 4) return "ability cinderarmor";
                return "attack";
            case "boneshepherd":
                if (s.Allies.Count < 1 && e.Hp > 18 && p.Entity.Hp > 16 && round < 4) return "ability summon";
                if (p.Entity.Hp > 9) return "ability bonespear";
                return "attack";
            case "hexblade":
                // At 1-2 HP the Blood Price refuses every attack and Defend can stalemate
                // against low-damage enemies. Flee: escape, or die trying — both progress.
                if (p.Entity.Hp <= 2) return "flee";
                // Sanguine is priced on max HP (half), so only spend it while
                // healthy enough to survive paying and the retaliation.
                if (e.Hp >= e.MaxHp / 2.0 + 8 && round >= 2)
                    return "ability sanguine";
                return "attack";
        }
        return "attack";
    }

    private string ShopDecision()
    {
        var s = _run.State;
        var stock = s.Map.Room(s.CurrentRoomId).Content.MerchantStock;

        // Keep potions stocked (more before the boss floor).
        var potion = stock.FirstOrDefault(i => i.Consumable is ConsumableKind.HealingPotion or ConsumableKind.GreaterHealing);
        var potionCap = s.Floor >= 4 ? 4 : 3;
        var potionsCarried = s.Player.Inventory.Count(i => i.Consumable is ConsumableKind.HealingPotion or ConsumableKind.GreaterHealing);
        if (potion is not null && s.Gold >= potion.Value && potionsCarried < potionCap)
            return "buy " + (stock.IndexOf(potion) + 1);

        // Chip-damage insurance when comfortable: one Draught of Dew, never two.
        var dew = stock.FirstOrDefault(i => i.Consumable is ConsumableKind.RegenDraught);
        var carryingDew = s.Player.Inventory.Any(i => i.Consumable is ConsumableKind.RegenDraught);
        if (dew is not null && !carryingDew && s.Gold >= dew.Value + 30)
            return "buy " + (stock.IndexOf(dew) + 1);

        // With spare gold, buy a gear upgrade strictly better than what we wear.
        if (s.Gold >= 70)
        {
            var gear = stock
                .Where(i => i.Kind is ItemKind.Weapon or ItemKind.Armor or ItemKind.Trinket)
                .OrderByDescending(ItemScore)
                .FirstOrDefault();
            if (gear is not null && s.Gold >= gear.Value)
            {
                var current = gear.Kind switch
                {
                    ItemKind.Weapon => s.Player.Weapon,
                    ItemKind.Armor => s.Player.Armor,
                    _ => s.Player.Trinket,
                };
                if (current is null || ItemScore(gear) > ItemScore(current))
                    return "buy " + (stock.IndexOf(gear) + 1);
            }
        }

        _shopVisits++;
        _skippedRooms.Add(s.CurrentRoomId);
        return "leave";
    }

    /// <summary>Equip the best inventory upgrade, if any. Returns null when nothing to do.</summary>
    private string? EquipDecision()
    {
        var s = _run.State;
        var inv = s.Player.Inventory;
        for (var i = 0; i < inv.Count; i++)
        {
            var item = inv[i];
            if (item.Kind == ItemKind.Consumable) continue;
            var current = item.Kind switch
            {
                ItemKind.Weapon => s.Player.Weapon,
                ItemKind.Armor => s.Player.Armor,
                _ => s.Player.Trinket,
            };
            if (current is { Cursed: true }) continue; // game blocks replacing cursed gear
            if (current is null || ItemScore(item) > ItemScore(current))
                return "equip " + (i + 1);
        }
        return null;
    }

    private static int ItemScore(Item item) => Score(item, applyCursePenalty: true);

    /// <summary>Stats only — what the item is worth before the curse discount.
    /// Used to judge an idol's revealed offering.</summary>
    private static int RawScore(Item item) => Score(item, applyCursePenalty: false);

    private static int Score(Item item, bool applyCursePenalty)
    {
        var score = 0;
        if (item.Mods.TryGetValue(StatMod.Attack, out var atk)) score += atk * 3;
        if (item.Mods.TryGetValue(StatMod.Defense, out var def)) score += def * 3;
        if (item.Mods.TryGetValue(StatMod.MaxHp, out var hp)) score += hp;
        if (item.Mods.TryGetValue(StatMod.CritChance, out var crit)) score += crit;
        if (item.Affix is AffixKind.Cinders or AffixKind.Venom or AffixKind.Leech or AffixKind.Aegis) score += 4;
        if (item.Cursed && applyCursePenalty) score -= 12;
        return score;
    }

    private string ShrineDecision()
    {
        var s = _run.State;
        var room = s.Map.Room(s.CurrentRoomId);
        var shrine = ShrinesData.Get(room.Content.ShrineId);
        var hpPct = (double)s.Player.Entity.Hp / s.Player.Entity.MaxHp;

        string choice;
        switch (shrine.Id)
        {
            case "blood":
                // +1 ATK for 8 HP is strong when healthy.
                choice = hpPct > 0.65 ? "choice 1" : "choice " + shrine.Choices.Count;
                break;
            case "gilded":
                choice = s.Gold >= 25 ? "choice 1" : "choice " + shrine.Choices.Count;
                break;
            case "idol":
                // The idol reveals its offering (C10). Take it only when the raw
                // stats clearly beat the status quo and we are healthy enough to
                // absorb the drawback; otherwise smash for the guaranteed gold.
                choice = "choice 2";
                var offer = s.Map.Room(s.CurrentRoomId).Content.ShrineOffer;
                if (offer is not null && hpPct >= 0.65 && RawScore(offer) >= 10)
                {
                    var slot = offer.Kind switch
                    {
                        ItemKind.Weapon => s.Player.Weapon,
                        ItemKind.Armor => s.Player.Armor,
                        _ => s.Player.Trinket,
                    };
                    if (slot is null || RawScore(offer) > RawScore(slot) + 6)
                        choice = "choice 1";
                }
                break;
            case "nameless":
                choice = "choice 2"; // small safe heal
                break;
            default:
                choice = "choice " + shrine.Choices.Count;
                break;
        }

        // Stepping away does not consume the shrine; remember to skip it next pass.
        if (choice == "choice " + shrine.Choices.Count) _skippedRooms.Add(room.Id);
        return choice;
    }

    private string DungeonDecision()
    {
        var s = _run.State;
        var room = s.Map.Room(s.CurrentRoomId);
        var content = room.Content;
        var p = s.Player;
        var hpPct = (double)p.Entity.Hp / p.Entity.MaxHp;

        // Handle room features (skipping already-declined features avoids decision loops).
        var skipped = _skippedRooms.Contains(room.Id);
        switch (content.Kind)
        {
            case RoomContentType.Loot when !content.Consumed:
                return "take all";
            case RoomContentType.TrappedChest when !content.Consumed && !skipped:
                if (hpPct > 0.7) return "open";
                _skippedRooms.Add(room.Id);
                break;
            case RoomContentType.Lore when !content.Consumed:
                return "read";
            case RoomContentType.Merchant when !content.Consumed && !skipped:
                return "talk";
            case RoomContentType.Shrine when !content.Consumed && !skipped:
                return "talk";
        }

        // Heal up when hurt. Potions are safe; REST carries a 35% ambush roll
        // (floor-scaled enemies!), so only rest when genuinely hurt. Floors 4-5:
        // top up before the throne so the boss fight is not a damaged stalemate.
        var noLiveEnemies = !CurrentRoomHasLiveEnemies();
        var potionThreshold = s.Floor >= 5 ? 0.7 : s.Floor >= 4 ? 0.6 : 0.5;
        if (hpPct < potionThreshold)
        {
            var potion = p.Inventory.FirstOrDefault(i => i.Consumable is ConsumableKind.HealingPotion or ConsumableKind.GreaterHealing);
            if (potion is not null) return "use " + potion.Name.ToLowerInvariant();
            // No potion: a Draught of Dew out of combat persists into the next
            // fight — free chip-damage insurance while walking the map.
            var dew = p.Inventory.FirstOrDefault(i => i.Consumable is ConsumableKind.RegenDraught);
            if (dew is not null) return "use " + dew.Name.ToLowerInvariant();
        }
        // Rest is once per room; resting again would just repeat the refusal.
        if (hpPct < 0.45 && noLiveEnemies && s.RestedRoomKey != $"{s.Floor}:{room.Id}") return "rest";

        // Equip upgrades found in the inventory.
        var equipCommand = EquipDecision();
        if (equipCommand is not null) return equipCommand;

        // Move toward the goal.
        var map = s.Map;
        string goalId = s.Floor >= 5
            ? map.Rooms.Values.First(r => r.Content.Kind == RoomContentType.BossArena).Id
            : map.StairsId;

        var path = map.FindPath(s.CurrentRoomId, goalId);
        if (path is { Count: > 1 })
        {
            var nextId = path[1];
            var next = map.Room(nextId);
            // Fight anything blocking the way.
            var blockers = next.Content.Enemies.Where(e2 => e2.Entity.Alive).ToList();
            if (blockers.Count > 0)
            {
                // Moving into them starts combat automatically.
            }
            var dir = DirectionBetween(room, next);
            if (dir.HasValue) return "go " + dir.Value.ToString().ToLowerInvariant();
        }

        // At the goal.
        if (s.Floor < 5 && content.Kind == RoomContentType.Stairs)
            return "down";
        if (s.Floor >= 5 && content.Kind == RoomContentType.BossArena)
            return "look"; // boss fight starts on entry

        // No path found (shouldn't happen on a connected map): nudge somewhere.
        foreach (var (dir, nextId) in room.Exits)
        {
            if (!map.Room(nextId).Visited)
                return "go " + dir.ToString().ToLowerInvariant();
        }
        var firstExit = room.Exits.Keys.First();
        return "go " + firstExit.ToString().ToLowerInvariant();
    }

    private static Direction? DirectionBetween(Room from, Room to)
    {
        if (to.Col == from.Col + 1 && to.Row == from.Row) return Direction.East;
        if (to.Col == from.Col - 1 && to.Row == from.Row) return Direction.West;
        if (to.Col == from.Col && to.Row == from.Row + 1) return Direction.South;
        if (to.Col == from.Col && to.Row == from.Row - 1) return Direction.North;
        return null;
    }

    private bool CurrentRoomHasLiveEnemies() =>
        _run.State.Map.Room(_run.State.CurrentRoomId).Content.Enemies.Any(e => e.Entity.Alive);

    /// <summary>True when the ability is usable now (off cooldown), mirroring
    /// RunController's gate. 777111 F-02.</summary>
    private bool AbilityReady(string abilityId)
    {
        var s = _run.State;
        var def = s.Player.Class.Abilities.FirstOrDefault(a => a.Id == abilityId);
        if (def is null || def.Cooldown <= 0) return true;
        if (s.Combat is null) return true;
        return !s.Combat.AbilityLastUsedRound.TryGetValue(abilityId, out var lastUsed)
            || s.Combat.Round - lastUsed >= def.Cooldown;
    }
}

public sealed class SimRunResult
{
    public int FloorReached { get; set; }
    public bool Victory { get; set; }
    public int Kills { get; set; }
    public int Turns { get; set; }
    public int EmbersEarned { get; set; }
    public int CommandsIssued { get; set; }
    public string ClassId { get; set; } = "";
}

public sealed class SimulationReport
{
    public int Runs { get; set; }
    public int Wins { get; set; }
    public double WinRate => Runs == 0 ? 0 : (double)Wins / Runs;
    public double AvgFloor { get; set; }
    public double AvgEmbers { get; set; }
    public Dictionary<int, int> FloorHistogram { get; set; } = new();
    public List<SimRunResult> Results { get; set; } = new();
}

/// <summary>Runs the bot N times against the real game engine and aggregates results.</summary>
public static class SimulationRunner
{
    public static SimulationReport RunMany(int runCount, MetaState meta, int startSeed = 1, int maxCommands = 4000, int startFloor = 1)
    {
        var report = new SimulationReport { Runs = runCount };
        var floorSum = 0;
        var emberSum = 0;

        for (var i = 0; i < runCount; i++)
        {
            var m = SaveSystem.Clone(meta);
            m.NextSeed = startSeed + i;
            var run = new RunController(m, m.NextSeed, startFloor);
            var bot = new SimulationBot(run);

            var commands = 0;
            while (!run.State.RunOver && commands < maxCommands)
            {
                bot.Step();
                commands++;
            }

            var state = run.State;
            var embers = ProgressionSystem.ComputeEmbers(state, m);
            var result = new SimRunResult
            {
                FloorReached = state.Floor,
                Victory = state.Victory,
                Kills = state.Kills,
                Turns = state.Turns,
                EmbersEarned = embers,
                CommandsIssued = commands,
                ClassId = state.Player.ClassId,
            };
            report.Results.Add(result);
            report.FloorHistogram[state.Floor] = report.FloorHistogram.GetValueOrDefault(state.Floor, 0) + 1;
            if (state.Victory) report.Wins++;
            floorSum += state.Floor;
            emberSum += embers;
        }

        report.AvgFloor = runCount == 0 ? 0 : (double)floorSum / runCount;
        report.AvgEmbers = runCount == 0 ? 0 : (double)emberSum / runCount;
        return report;
    }

    /// <summary>Buys affordable ranks in priority order until nothing is
    /// affordable. The focused-player policy used by the progression arc.</summary>
    public static void SpendPolicy(MetaState meta)
    {
        var priority = new[] { "might", "vigor", "ward", "fortune", "alchemy" };
        var bought = true;
        while (bought)
        {
            bought = false;
            foreach (var id in priority)
            {
                var upgrade = UpgradesData.Get(id);
                if (upgrade is not null && ProgressionSystem.CanBuyUpgrade(upgrade, meta))
                {
                    ProgressionSystem.BuyUpgrade(upgrade, meta);
                    bought = true;
                }
            }
        }
    }

    public sealed class ProgressionResult
    {
        public int? FirstWinRun { get; set; }
        public int RunsPlayed { get; set; }
        public List<string> Log { get; set; } = new();
    }

    /// <summary>Plays the meta-progression arc from a fresh meta: run after run,
    /// banking Embers and spending them between runs, until the first boss kill
    /// or the run cap. Unlike <see cref="RunMany"/>, the meta is NOT frozen —
    /// this measures the ~15-run arc, not a snapshot win rate.</summary>
    public static ProgressionResult RunProgression(int maxRuns = 60, int startSeed = 10000)
    {
        var meta = new MetaState();
        var result = new ProgressionResult();
        for (var runNum = 1; runNum <= maxRuns; runNum++)
        {
            var run = new RunController(meta, startSeed + runNum, 1);
            var bot = new SimulationBot(run);
            var guard = 0;
            while (!run.State.RunOver && guard++ < 4000) bot.Step();

            var embers = ProgressionSystem.ComputeEmbers(run.State, meta);
            meta.Embers += embers;
            meta.Stats.BestDepth = Math.Max(meta.Stats.BestDepth, run.State.Floor);
            meta.Stats.Runs++;

            if (runNum <= 10 || runNum % 5 == 0 || run.State.Victory)
            {
                result.Log.Add($"run {runNum,2}: floor {run.State.Floor}, +{embers} embers " +
                    $"(total {meta.Embers}), upgrades: " +
                    string.Join(" ", meta.UpgradeRanks.Where(kv => kv.Value > 0).Select(kv => $"{kv.Key}{kv.Value}")) +
                    (run.State.Victory ? "  *** VICTORY ***" : ""));
            }

            result.RunsPlayed = runNum;
            if (run.State.Victory)
            {
                result.FirstWinRun = runNum;
                break;
            }
            SpendPolicy(meta);
        }
        return result;
    }

    public static string FormatProgression(ProgressionResult result, string title = "")
    {
        var sb = new System.Text.StringBuilder();
        if (title.Length > 0) sb.AppendLine(title);
        foreach (var line in result.Log) sb.AppendLine(line);
        sb.AppendLine(result.FirstWinRun is null
            ? $"No boss kill within {result.RunsPlayed} runs."
            : $"First boss kill: run {result.FirstWinRun.Value} (of {result.RunsPlayed} played).");
        return sb.ToString();
    }

    public static string FormatReport(SimulationReport report, string title = "")
    {
        var sb = new System.Text.StringBuilder();
        if (title.Length > 0) sb.AppendLine(title);
        sb.AppendLine($"Runs: {report.Runs}   Wins: {report.Wins}   Win rate: {report.WinRate:P1}");
        sb.AppendLine($"Avg floor reached: {report.AvgFloor:F2}   Avg embers/run: {report.AvgEmbers:F1}");
        sb.AppendLine("Floor distribution:");
        foreach (var (floor, count) in report.FloorHistogram.OrderBy(kv => kv.Key))
        {
            var bars = new string('#', Math.Min(60, count * 60 / Math.Max(1, report.Runs)));
            sb.AppendLine($"  Floor {floor}: {count,5}  {bars}");
        }
        return sb.ToString();
    }
}