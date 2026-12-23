using AshAndEmber.Core;

namespace AshAndEmber.Cli;

public static class Program
{
    private static bool _colorEnabled;

    public static int Main(string[] args)
    {
        _colorEnabled = !Console.IsOutputRedirected && Environment.UserInteractive;
        var quiet = QuietRequested(args); // --quiet: scripted-session chrome suppression (see helper)
        SaveSystem.MigrateLegacySaves(); // one-time copy from the pre-rename %APPDATA%\AshenDepths

        // Progression simulation: ashandember --simulate-progression [maxRuns]
        // Fresh meta, Embers banked and spent between runs — measures the
        // ~15-run arc, unlike --simulate which freezes your saved meta.
        if (args.Length >= 1 && args[0].Equals("--simulate-progression", StringComparison.OrdinalIgnoreCase))
        {
            var maxRuns = 60;
            if (args.Length >= 2 && (!int.TryParse(args[1], out maxRuns) || maxRuns < 1))
            {
                Console.Error.WriteLine("Usage: ashandember --simulate-progression [maxRuns]");
                return 1;
            }
            Console.WriteLine("Simulating the progression arc from a fresh meta (bot spends Embers between runs)...");
            var result = SimulationRunner.RunProgression(maxRuns);
            Console.WriteLine(SimulationRunner.FormatProgression(result, "=== PROGRESSION SIMULATION ==="));
            return 0;
        }

        // Balance simulation mode: ashandember --simulate 300
        if (args.Length >= 2 && args[0].Equals("--simulate", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(args[1], out var count) || count < 1)
            {
                Console.Error.WriteLine("Usage: ashandember --simulate <runCount>");
                return 1;
            }
            var meta = SaveSystem.LoadMeta();
            Console.WriteLine("Simulating with your current Sanctum progress...");
            var upgradeSummary = meta.UpgradeRanks.Where(kv => kv.Value > 0)
                .Select(kv => $"{kv.Key} {kv.Value}");
            // 777111 F-02: state the NG+ cycle (the meta is cloned as-is, so a
            // post-victory save silently simulates scaled enemies) and label the
            // bot for what it is — a lower bound, not a skilled human.
            Console.WriteLine($"(Embers: {meta.Embers}, NG+: {meta.NgPlus}, class: {ClassesData.Get(meta.SelectedClassId).Name}, upgrades: {string.Join(", ", upgradeSummary)})");
            Console.WriteLine("Bot: competent-but-greedy LOWER BOUND — never a skilled human. Read win rates as a floor.");
            var report = SimulationRunner.RunMany(count, meta);
            Console.WriteLine(SimulationRunner.FormatReport(report, "=== BALANCE SIMULATION ==="));
            return 0;
        }

        var app = new AppController();

        // Resume prompt if a run was saved. --quiet suppresses the prompt TEXT only:
        // the answer consumption below is stdin protocol (the runner prepends 'yes')
        // and must happen whether or not anything is displayed.
        if (app.HasActiveRun)
        {
            if (!quiet)
                PrintLines(new List<Line>
                {
                    new("A descent is already in progress (floor " + app.Run!.State.Floor + "). Continue? (yes/no)", LineKind.Info),
                });
            var answer = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (ShouldAbandonRun(answer))
            {
                app.AbandonRun();
                if (!quiet)
                    PrintLines(new List<Line> { new("You leave the saved descent to the dark. (Run abandoned.)", LineKind.Info) });
            }
            else if (answer is not ("y" or "yes"))
            {
                // Anything that isn't a clear refusal continues the descent.
                if (!quiet)
                    PrintLines(new List<Line> { new("Continuing the descent. (Answer 'no' to abandon.)", LineKind.Info) });
            }
        }

        if (!quiet) PrintLines(app.Banner());

        var history = new List<string>();
        while (!app.ShouldQuit)
        {
            var prompt = PromptFor(app);
            Console.Write(prompt);
            var input = ReadInput(prompt, history);
            if (input is null)
            {
                // EOF (Ctrl+Z / piped input exhausted): save and leave.
                if (app.HasActiveRun) SaveSystem.SaveRun(app.Run!.State);
                SaveSystem.SaveMeta(app.Meta);
                if (!quiet)
                {
                    Console.WriteLine();
                    Console.WriteLine("The braziers gutter out. (Auto-saved.)");
                }
                break;
            }

            try
            {
                var lines = app.Execute(input);
                PrintLines(lines);
            }
            catch (Exception ex)
            {
                PrintLines(new List<Line> { new($"The depths shudder: {ex.Message}", LineKind.Error) });
            }
        }

        SaveSystem.SaveMeta(app.Meta);
        return 0;
    }

    /// <summary>
    /// Resume-prompt safety: only an explicit refusal abandons a saved run.
    /// Anything else - garbage, empty lines, EOF, or a piped command meant
    /// for the game - continues the descent. (Five playtest runs were lost
    /// to the old default-discard behavior.)
    /// </summary>
    public static bool ShouldAbandonRun(string? answer) =>
        answer is "n" or "no" or "abandon";

    /// <summary>--quiet / -q anywhere in the args: suppress session chrome (banner,
    /// resume-prompt text, EOF farewell) for scripted pipe-play sessions. Command
    /// output and the stdin protocol are unaffected. Playtest latency work
    /// (playtest 20261223-111153-b86b94, F follow-up).</summary>
    public static bool QuietRequested(string[] args) =>
        args.Any(a => a.Equals("--quiet", StringComparison.OrdinalIgnoreCase)
                   || a.Equals("-q", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Line reader with up/down command history when interactive; falls back to
    /// Console.ReadLine for piped input (tests, scripts).
    /// </summary>
    private static string? ReadInput(string prompt, List<string> history)
    {
        if (!Console.IsInputRedirected && !Console.IsOutputRedirected && Environment.UserInteractive)
        {
            var buffer = new List<char>();
            var cursor = 0;
            var historyIndex = history.Count; // == history.Count means "current line"
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                switch (key.Key)
                {
                    case ConsoleKey.Enter:
                        var text = new string(buffer.ToArray());
                        if (text.Trim().Length > 0 &&
                            (history.Count == 0 || history[^1] != text))
                            history.Add(text);
                        Console.WriteLine();
                        return text;
                    case ConsoleKey.UpArrow:
                        if (historyIndex > 0)
                        {
                            historyIndex--;
                            buffer = history[historyIndex].ToList();
                            cursor = buffer.Count;
                            Redraw(prompt, buffer, cursor);
                        }
                        break;
                    case ConsoleKey.DownArrow:
                        if (historyIndex < history.Count)
                        {
                            historyIndex++;
                            buffer = historyIndex == history.Count ? new List<char>() : history[historyIndex].ToList();
                            cursor = buffer.Count;
                            Redraw(prompt, buffer, cursor);
                        }
                        break;
                    case ConsoleKey.Backspace:
                        if (cursor > 0)
                        {
                            buffer.RemoveAt(cursor - 1);
                            cursor--;
                            Redraw(prompt, buffer, cursor);
                        }
                        break;
                    case ConsoleKey.Delete:
                        if (cursor < buffer.Count)
                        {
                            buffer.RemoveAt(cursor);
                            Redraw(prompt, buffer, cursor);
                        }
                        break;
                    case ConsoleKey.LeftArrow:
                        if (cursor > 0) { cursor--; Console.SetCursorPosition(Console.CursorLeft - 1, Console.CursorTop); }
                        break;
                    case ConsoleKey.RightArrow:
                        if (cursor < buffer.Count) { cursor++; Console.SetCursorPosition(Console.CursorLeft + 1, Console.CursorTop); }
                        break;
                    case ConsoleKey.Home:
                        Console.SetCursorPosition(Console.CursorLeft - cursor, Console.CursorTop);
                        cursor = 0;
                        break;
                    case ConsoleKey.End:
                        Console.SetCursorPosition(Console.CursorLeft + (buffer.Count - cursor), Console.CursorTop);
                        cursor = buffer.Count;
                        break;
                    default:
                        if (key.KeyChar != '\0')
                        {
                            buffer.Insert(cursor, key.KeyChar);
                            cursor++;
                            Console.Write(new string(buffer.Skip(cursor - 1).Take(buffer.Count - cursor + 1).ToArray()));
                            Console.SetCursorPosition(Console.CursorLeft - (buffer.Count - cursor), Console.CursorTop);
                        }
                        break;
                }
            }
        }
        return Console.ReadLine();
    }

    private static void Redraw(string prompt, List<char> buffer, int cursor)
    {
        var row = Console.CursorTop;
        Console.SetCursorPosition(0, row);
        Console.Write(prompt + new string(buffer.ToArray()));
        // Clear any stale characters left by a longer previous line.
        Console.Write(new string(' ', Math.Max(0, Console.BufferWidth - Console.CursorLeft - 1)));
        Console.SetCursorPosition(prompt.Length + cursor, row);
    }

    private static string PromptFor(AppController app)
    {
        if (!app.HasActiveRun) return "sanctum> ";
        return app.Run!.State.Context switch
        {
            RunContext.Combat => "combat> ",
            RunContext.Shop => "shop> ",
            RunContext.Shrine => "shrine> ",
            _ => "> ",
        };
    }

    private static void PrintLines(IEnumerable<Line> lines)
    {
        foreach (var line in lines)
        {
            if (!_colorEnabled || line.Kind == LineKind.Normal)
            {
                Console.WriteLine(line.Text);
                continue;
            }
            var previous = Console.ForegroundColor;
            Console.ForegroundColor = line.Kind switch
            {
                LineKind.Damage => ConsoleColor.DarkRed,
                LineKind.Heal => ConsoleColor.DarkGreen,
                LineKind.Warning => ConsoleColor.Yellow,
                LineKind.Info => ConsoleColor.DarkCyan,
                LineKind.Reward => ConsoleColor.DarkYellow,
                LineKind.Flavor => ConsoleColor.Gray,
                LineKind.Error => ConsoleColor.Red,
                LineKind.Combat => ConsoleColor.DarkMagenta,
                _ => ConsoleColor.Gray,
            };
            Console.WriteLine(line.Text);
            Console.ForegroundColor = previous;
        }
    }
}