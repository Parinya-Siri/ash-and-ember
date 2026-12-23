using AshAndEmber.Core;
using Xunit;
using Xunit.Abstractions;

namespace AshAndEmber.Tests;

public class SimulationTests
{
    private readonly ITestOutputHelper _output;

    public SimulationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void SameSeedProducesSameRun()
    {
        var meta = new MetaState();
        var a = SimulationRunner.RunMany(5, meta, startSeed: 100);
        var b = SimulationRunner.RunMany(5, meta, startSeed: 100);
        for (var i = 0; i < a.Results.Count; i++)
        {
            Assert.Equal(a.Results[i].FloorReached, b.Results[i].FloorReached);
            Assert.Equal(a.Results[i].Victory, b.Results[i].Victory);
            Assert.Equal(a.Results[i].Kills, b.Results[i].Kills);
        }
    }

    [Fact]
    public void RunsCompleteWithoutHanging()
    {
        var report = SimulationRunner.RunMany(25, new MetaState(), startSeed: 500);
        Assert.Equal(25, report.Runs);
        // Every run must have actually ended (not hit the command cap).
        Assert.All(report.Results, r => Assert.True(r.CommandsIssued < 4000, "run hit the command cap — possible bot deadlock"));
        _output.WriteLine(SimulationRunner.FormatReport(report, "Fresh meta (no upgrades):"));
    }

    [Fact]
    public void FreshMetaCannotBeatTheBoss()
    {
        var report = SimulationRunner.RunMany(40, new MetaState(), startSeed: 900);
        _output.WriteLine(SimulationRunner.FormatReport(report, "Fresh meta:"));
        // With zero upgrades the boss should be unreachable/unwinnable.
        Assert.Equal(0, report.Wins);
        // Most runs should die in the early floors.
        Assert.True(report.AvgFloor < 4.0, $"avg floor {report.AvgFloor} too high for a fresh meta");
    }

    [Fact]
    public void EndgameMetaCanBeatTheBoss()
    {
        var meta = new MetaState();
        // A heavily invested Ironclad: the intended "run ~30" power level.
        meta.UpgradeRanks[UpgradesData.Vigor.Id] = 8;
        meta.UpgradeRanks[UpgradesData.Might.Id] = 8;
        meta.UpgradeRanks[UpgradesData.Ward.Id] = 6;
        meta.UpgradeRanks[UpgradesData.Fortune.Id] = 5;
        meta.UpgradeRanks[UpgradesData.Alchemy.Id] = 3;

        var report = SimulationRunner.RunMany(120, meta, startSeed: 2000);
        _output.WriteLine(SimulationRunner.FormatReport(report, "Endgame meta (Ironclad, full offense/defense):"));
        Assert.True(report.Wins > 0, "a fully invested build should sometimes beat the boss");
    }

    [Fact]
    public void AllClassesSurviveTheDescent()
    {
        // Every class should be able to make progress (no class is instantly broken).
        foreach (var cls in ClassesData.All)
        {
            var meta = new MetaState();
            meta.SelectedClassId = cls.Id;
            meta.UnlockedClasses.Add(cls.Id);
            var report = SimulationRunner.RunMany(15, meta, startSeed: 3000);
            _output.WriteLine(SimulationRunner.FormatReport(report, $"Class {cls.Name}:"));
            Assert.True(report.AvgFloor >= 1.5, $"{cls.Name} made no progress at all");
            Assert.All(report.Results, r => Assert.True(r.CommandsIssued < 4000));
        }
    }
}