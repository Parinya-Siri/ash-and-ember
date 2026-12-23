using AshAndEmber.Core;
using Xunit;
using Xunit.Abstractions;

namespace AshAndEmber.Tests;

/// <summary>
/// Simulates the full meta-progression arc: a focused player plays run after run,
/// spends Embers on upgrades between runs, and we measure how many runs it takes
/// to finally beat the Ashen King. Design target: roughly 10-20 runs for a human;
/// the sim bot is a lower-bound proxy (recalibrated window after 777111 F-02).
/// </summary>
public class ProgressionArcTests
{
    private readonly ITestOutputHelper _output;

    public ProgressionArcTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>Buys affordable ranks in priority order until nothing is affordable.</summary>
    private static void SpendPolicy(MetaState meta)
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

    [Fact]
    public void FocusedPlayerBeatsBossWithinTheArcWindow()
    {
        var meta = new MetaState();
        int? firstWin = null;
        var log = new List<string>();

        for (var runNum = 1; runNum <= 60; runNum++)
        {
            var run = new RunController(meta, 10000 + runNum, 1);
            var bot = new SimulationBot(run);
            var guard = 0;
            while (!run.State.RunOver && guard++ < 4000) bot.Step();

            var embers = ProgressionSystem.ComputeEmbers(run.State, meta);
            meta.Embers += embers;
            meta.Stats.BestDepth = Math.Max(meta.Stats.BestDepth, run.State.Floor);
            meta.Stats.Runs++;

            if (runNum <= 10 || runNum % 5 == 0 || run.State.Victory)
            {
                log.Add($"run {runNum,2}: floor {run.State.Floor}, +{embers} embers " +
                    $"(total {meta.Embers}), upgrades: " +
                    string.Join(" ", meta.UpgradeRanks.Where(kv => kv.Value > 0).Select(kv => $"{kv.Key}{kv.Value}")) +
                    (run.State.Victory ? "  *** VICTORY ***" : ""));
            }

            if (run.State.Victory)
            {
                firstWin = runNum;
                break;
            }

            SpendPolicy(meta);
        }

        _output.WriteLine(string.Join(Environment.NewLine, log));
        _output.WriteLine($"First boss kill: run {firstWin?.ToString() ?? "none within 60"}");

        Assert.NotNull(firstWin);
        // The bot plays conservatively; a human should do better. Recalibrated
        // after 777111 F-02 taught the Ironclad bot Shield Bash / Hammer Toss:
        // first kill moved from run ~14 to run ~7. Window 5-30 still guards
        // both directions (no-win deadlock, or an arc that collapses into
        // "die to the same boss" repeats).
        Assert.InRange(firstWin!.Value, 5, 30);
    }
}