namespace AshAndEmber.Core;

/// <summary>
/// Top-level controller: the Sanctum hub (between runs) and the run lifecycle
/// (start, Ember payout on death/victory, quitting, saving).
/// </summary>
public sealed class AppController
{
    public MetaState Meta { get; private set; }
    public RunController? Run { get; private set; }
    public bool ShouldQuit { get; private set; }
    public bool HasActiveRun => Run is not null && !Run.State.RunOver;

    public AppController(bool loadSavedRun = true)
    {
        Meta = SaveSystem.LoadMeta();
        if (loadSavedRun)
        {
            var savedRun = SaveSystem.LoadRun();
            if (savedRun is not null) Run = new RunController(Meta, savedRun);
        }
    }

    public List<Line> Banner()
    {
        var lines = new List<Line>
        {
            new Line("                     A S H   &   E M B E R", LineKind.Reward),
            new Line("        a roguelite descent in five floors of dark", LineKind.Flavor),
            new Line("", LineKind.Normal),
            new Line("The Sanctum of Echoes. Braziers of cold fire line the walls. Between descents,", LineKind.Flavor),
            new Line("you are here — and the Embers you carry shape what you become.", LineKind.Flavor),
            new Line("", LineKind.Normal),
        };
        lines.AddRange(SanctumStatusLines());
        lines.Add(new Line("Type HELP for commands.", LineKind.Info));
        return lines;
    }

    public List<Line> Execute(string raw)
    {
        var input = (raw ?? "").Trim();
        if (input.Length == 0) return new List<Line>();
        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var verb = parts[0].ToLowerInvariant();
        var arg = parts.Length > 1 ? string.Join(' ', parts.Skip(1)).ToLowerInvariant() : "";

        if (verb is "quit" or "exit" or "q")
        {
            if (HasActiveRun)
            {
                SaveSystem.SaveRun(Run!.State);
                ShouldQuit = true;
                return new List<Line> { new Line("You slip away from the descent. The Depths will wait for you. (Run saved.)", LineKind.Info) };
            }
            ShouldQuit = true;
            return new List<Line> { new Line("The braziers dim. Until next time.", LineKind.Flavor) };
        }

        if (HasActiveRun)
        {
            var lines = Run!.Execute(input);
            if (Run.State.RunOver) lines.AddRange(FinishRun());
            else SaveSystem.SaveRun(Run.State); // autosave every command
            return lines;
        }

        return SanctumCommand(verb, arg);
    }

    /// <summary>Abandon a saved run without Ember payout.</summary>
    public void AbandonRun()
    {
        Run = null;
        SaveSystem.DeleteRun();
    }

    // ------------------------------------------------------------------
    // Sanctum
    // ------------------------------------------------------------------

    private List<Line> SanctumCommand(string verb, string arg)
    {
        var lines = new List<Line>();
        switch (verb)
        {
            case "help":
            case "?":
                lines.Add(new Line("Sanctum commands:", LineKind.Info));
                lines.Add(new Line("  LOOK              take in the Sanctum", LineKind.Normal));
                lines.Add(new Line("  STATUS            your Embers and lifetime record", LineKind.Normal));
                lines.Add(new Line("  UPGRADES          list permanent upgrades", LineKind.Normal));
                lines.Add(new Line("  UPGRADE <name>   buy the next rank of an upgrade", LineKind.Normal));
                lines.Add(new Line("  CLASSES           list classes and unlock costs", LineKind.Normal));
                lines.Add(new Line("  UNLOCK <class>   unlock a class with Embers", LineKind.Normal));
                lines.Add(new Line("  CHOOSE <class>   select your class for the next run", LineKind.Normal));
                lines.Add(new Line("  ENTER [floor]    begin a run (optionally start deeper)", LineKind.Normal));
                lines.Add(new Line("  RESET yes        erase ALL progress", LineKind.Normal));
                lines.Add(new Line("  SAVE / QUIT", LineKind.Normal));
                return lines;

            case "look":
            case "l":
                lines.Add(new Line("The Sanctum of Echoes. Seven braziers, one for each path of power. A great", LineKind.Flavor));
                lines.Add(new Line("door of black iron faces downward. Behind it: the Depths.", LineKind.Flavor));
                lines.Add(new Line($"You carry {Meta.Embers} Embers. They whisper what they could become.", LineKind.Flavor));
                return lines;

            case "status":
            case "st":
                lines.AddRange(SanctumStatusLines());
                return lines;

            case "upgrades":
                lines.AddRange(UpgradesLines());
                return lines;

            case "upgrade":
                return BuyUpgrade(arg, lines);

            case "classes":
                lines.AddRange(ClassesLines());
                return lines;

            case "unlock":
                return UnlockClass(arg, lines);

            case "choose":
                return ChooseClass(arg, lines);

            case "enter":
                return EnterRun(arg, lines);

            case "reset":
                if (arg is "yes" or "confirm")
                {
                    SaveSystem.DeleteAll();
                    // Replace the in-memory meta too, or the next save (including
                    // the CLI's exit save) would resurrect the old progress.
                    Meta = new MetaState();
                    Run = null;
                    lines.Add(new Line("The Sanctum goes white. Everything is forgotten. Everything begins again.", LineKind.Warning));
                    return lines;
                }
                lines.Add(new Line("This erases ALL progress (Embers, upgrades, unlocks, stats). Type: RESET YES", LineKind.Warning));
                return lines;

            case "save":
                SaveSystem.SaveMeta(Meta);
                lines.Add(new Line("The Sanctum remembers. (Saved.)", LineKind.Info));
                return lines;

            default:
                lines.Add(new Line($"The Sanctum does not understand '{verb}'. Try HELP.", LineKind.Error));
                return lines;
        }
    }

    private List<Line> SanctumStatusLines()
    {
        var s = Meta.Stats;
        var cls = ClassesData.Get(Meta.SelectedClassId);
        var lines = new List<Line>
        {
            new Line($"Embers: {Meta.Embers}    Selected class: {cls.Name}" + (Meta.NgPlus > 0 ? $"    NG+{Meta.NgPlus}" : ""), LineKind.Info),
            new Line($"Runs: {s.Runs} (wins {s.Wins}, deaths {s.Deaths})   Best depth: floor {s.BestDepth}   Kills: {s.TotalKills}", LineKind.Normal),
            new Line($"Boss attempts: {s.BossAttempts}   Boss kills: {s.BossWins}", LineKind.Normal),
        };
        if (s.RunsByClass.Count > 0)
            lines.Add(new Line("Runs by class: " + string.Join(", ", s.RunsByClass.Select(kv => $"{ClassesData.Get(kv.Key).Name} x{kv.Value}")), LineKind.Normal));
        return lines;
    }

    private List<Line> UpgradesLines()
    {
        var lines = new List<Line> { new Line($"Permanent upgrades (Embers: {Meta.Embers}):", LineKind.Info) };
        foreach (var u in UpgradesData.All)
        {
            var rank = u.CurrentRank(Meta);
            var costText = u.IsMaxed(Meta) ? "MAXED" : $"next rank: {u.NextCost(Meta)} embers";
            lines.Add(new Line($"  {u.Name} [{rank}/{u.MaxRank}] — {u.Description} ({costText})", LineKind.Normal));
        }
        lines.Add(new Line("Buy with: UPGRADE <name>", LineKind.Info));
        return lines;
    }

    private List<Line> BuyUpgrade(string arg, List<Line> lines)
    {
        var upgrade = UpgradesData.Get(arg);
        if (upgrade is null)
        {
            lines.Add(new Line($"No upgrade named '{arg}'. Try UPGRADES to list them.", LineKind.Warning));
            return lines;
        }
        if (upgrade.IsMaxed(Meta))
        {
            lines.Add(new Line($"{upgrade.Name} is already at maximum rank.", LineKind.Info));
            return lines;
        }
        var cost = upgrade.NextCost(Meta);
        if (Meta.Embers < cost)
        {
            lines.Add(new Line($"{upgrade.Name} rank {upgrade.CurrentRank(Meta) + 1} costs {cost} Embers. You carry {Meta.Embers}.", LineKind.Warning));
            return lines;
        }
        ProgressionSystem.BuyUpgrade(upgrade, Meta);
        SaveSystem.SaveMeta(Meta);
        lines.Add(new Line($"{upgrade.Name} rises to rank {upgrade.CurrentRank(Meta)}. The change settles into your bones.", LineKind.Reward));
        return lines;
    }

    private List<Line> ClassesLines()
    {
        var lines = new List<Line> { new Line($"Classes (Embers: {Meta.Embers}):", LineKind.Info) };
        foreach (var cls in ClassesData.All)
        {
            var unlocked = Meta.UnlockedClasses.Contains(cls.Id);
            var selected = Meta.SelectedClassId == cls.Id;
            var status = selected ? "SELECTED" : unlocked ? "unlocked" : $"{cls.UnlockCost} embers to unlock";
            lines.Add(new Line($"  {cls.Name} — {cls.Description}", LineKind.Normal));
            lines.Add(new Line($"      {status}. Passive: {cls.PassiveDescription}", LineKind.Normal));
        }
        lines.Add(new Line("UNLOCK <class> to buy, CHOOSE <class> to select.", LineKind.Info));
        return lines;
    }

    private List<Line> UnlockClass(string arg, List<Line> lines)
    {
        var cls = FindClass(arg);
        if (cls is null)
        {
            lines.Add(new Line($"No class named '{arg}'. Try CLASSES.", LineKind.Warning));
            return lines;
        }
        if (Meta.UnlockedClasses.Contains(cls.Id))
        {
            lines.Add(new Line($"The {cls.Name} already answers to you.", LineKind.Info));
            return lines;
        }
        if (Meta.Embers < cls.UnlockCost)
        {
            lines.Add(new Line($"The {cls.Name} demands {cls.UnlockCost} Embers. You carry {Meta.Embers}.", LineKind.Warning));
            return lines;
        }
        ProgressionSystem.UnlockClass(cls, Meta);
        SaveSystem.SaveMeta(Meta);
        lines.Add(new Line($"A shadow peels off the wall and steps beside you. The {cls.Name} is yours.", LineKind.Reward));
        return lines;
    }

    private List<Line> ChooseClass(string arg, List<Line> lines)
    {
        var cls = FindClass(arg);
        if (cls is null)
        {
            lines.Add(new Line($"No class named '{arg}'. Try CLASSES.", LineKind.Warning));
            return lines;
        }
        if (!Meta.UnlockedClasses.Contains(cls.Id))
        {
            lines.Add(new Line($"The {cls.Name} has not answered yet. UNLOCK it first.", LineKind.Warning));
            return lines;
        }
        Meta.SelectedClassId = cls.Id;
        SaveSystem.SaveMeta(Meta);
        lines.Add(new Line($"You take up the {cls.Name}'s path. ({cls.PassiveDescription})", LineKind.Info));
        return lines;
    }

    private static ClassDef? FindClass(string arg)
    {
        if (string.IsNullOrWhiteSpace(arg)) return null;
        return ClassesData.All.FirstOrDefault(c =>
            c.Id.Equals(arg, StringComparison.OrdinalIgnoreCase) ||
            c.Name.Equals(arg, StringComparison.OrdinalIgnoreCase) ||
            c.Name.ToLowerInvariant().StartsWith(arg));
    }

    private List<Line> EnterRun(string arg, List<Line> lines)
    {
        var floor = 1;
        if (!string.IsNullOrWhiteSpace(arg))
        {
            if (!int.TryParse(arg, out floor) || floor < 1)
            {
                lines.Add(new Line("Enter where? Type ENTER, or ENTER 2 / ENTER 3 to start deeper (once unlocked).", LineKind.Warning));
                return lines;
            }
            if (!ProgressionSystem.CanStartFloor(Meta, floor))
            {
                lines.Add(new Line(ProgressionSystem.StartFloorRequirement(floor), LineKind.Warning));
                return lines;
            }
        }

        var seed = Meta.NextSeed++;
        SaveSystem.SaveMeta(Meta);
        Run = new RunController(Meta, seed, floor);
        return Run.OpeningLines;
    }

    // ------------------------------------------------------------------
    // Run end: Ember payout + lifetime stats
    // ------------------------------------------------------------------

    private List<Line> FinishRun()
    {
        var run = Run!;
        var state = run.State;

        var embers = ProgressionSystem.ComputeEmbers(state, Meta);
        Meta.Embers += embers;
        Meta.Stats.TotalEmbersEarned += embers;
        Meta.Stats.Runs++;
        Meta.Stats.BestDepth = Math.Max(Meta.Stats.BestDepth, state.Floor);
        Meta.Stats.TotalKills += state.Kills;
        var classKey = state.Player.ClassId;
        Meta.Stats.RunsByClass[classKey] = Meta.Stats.RunsByClass.GetValueOrDefault(classKey, 0) + 1;
        // A boss attempt means actually fighting the King (damage dealt or
        // victory), not merely reaching floor 5 and dying in the gauntlet.
        if (state.DamageToBoss > 0) Meta.Stats.BossAttempts++;
        if (state.Victory)
        {
            Meta.Stats.Wins++;
            Meta.Stats.BossWins++;
            Meta.NgPlus++; // the Depths return harder — and pay more Embers
        }
        else
        {
            Meta.Stats.Deaths++;
        }

        var summary = new List<Line>
        {
            new Line("", LineKind.Normal),
            new Line("=== THE ACCOUNTING ===", LineKind.Info),
            new Line($"Floor reached: {state.Floor}   Kills: {state.Kills}   Combat rounds: {state.Turns}   Gold: {state.Gold}", LineKind.Normal),
        };
        // Restate how the run ended: in pipe-play the killing blow scrolls away
        // fast, and the accounting is what the player remembers by.
        if (!string.IsNullOrEmpty(state.EndMessage))
            summary.Add(new Line(state.EndMessage, state.Victory ? LineKind.Reward : LineKind.Error));
        if (state.DamageToBoss > 0)
            summary.Add(new Line($"Damage dealt to the King: {state.DamageToBoss}", LineKind.Normal));
        summary.Add(new Line($"Embers earned: +{embers} (total: {Meta.Embers})", LineKind.Reward));
        // Point at the next purchase so the death immediately becomes a plan.
        var affordable = UpgradesData.All
            .Where(u => ProgressionSystem.CanBuyUpgrade(u, Meta))
            .OrderBy(u => u.NextCost(Meta)).FirstOrDefault();
        if (affordable is not null)
            summary.Add(new Line($"You can afford: UPGRADE {affordable.Id} (rank {affordable.CurrentRank(Meta) + 1}, {affordable.NextCost(Meta)} Embers) — {affordable.Description}", LineKind.Info));
        else
        {
            var next = UpgradesData.All.Where(u => !u.IsMaxed(Meta)).OrderBy(u => u.NextCost(Meta)).FirstOrDefault();
            if (next is not null)
                summary.Add(new Line($"Next rank within reach: {next.Name} ({next.NextCost(Meta)} Embers — {next.NextCost(Meta) - Meta.Embers} to go).", LineKind.Info));
        }
        if (state.Victory)
            summary.Add(new Line($"NG+{Meta.NgPlus} begins. The Depths will be crueler — and richer.", LineKind.Info));
        else
            summary.Add(new Line("Spend them well. The Depths are patient.", LineKind.Flavor));

        SaveSystem.SaveMeta(Meta);
        SaveSystem.DeleteRun();
        Run = null;
        return summary;
    }
}