using AshenDepths.Core;
using Xunit;

namespace AshenDepths.Tests;

/// <summary>End-to-end tests of the player-facing loop through AppController.</summary>
public class AppControllerFlowTests : IDisposable
{
    private readonly string _tempDir;

    public AppControllerFlowTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ashendepths-flow-" + Guid.NewGuid().ToString("N"));
        SaveSystem.SaveDirectoryOverride = _tempDir;
    }

    public void Dispose()
    {
        SaveSystem.SaveDirectoryOverride = null;
        try
        {
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }
        catch (IOException)
        {
            // Best effort.
        }
    }

    [Fact]
    public void FullRunCycleSettlesEmbersAndReturnsToSanctum()
    {
        var app = new AppController(loadSavedRun: false);
        Assert.False(app.HasActiveRun);

        app.Execute("enter");
        Assert.True(app.HasActiveRun);

        // Play the run to its end through the AppController (like a real player).
        var bot = new SimulationBot(app.Run!);
        var guard = 0;
        while (app.HasActiveRun && guard++ < 4000)
            app.Execute(bot.NextCommand());

        Assert.False(app.HasActiveRun);
        Assert.Equal(1, app.Meta.Stats.Runs);
        Assert.True(app.Meta.Embers > 0 || app.Meta.Stats.Wins > 0, "the run should pay out");
        Assert.Null(SaveSystem.LoadRun()); // run save cleaned up

        // The Sanctum answers again.
        var lines = app.Execute("status");
        Assert.Contains(lines, l => l.Text.Contains("Runs: 1"));
    }

    [Fact]
    public void MidRunAutosavesAndResumes()
    {
        var app = new AppController(loadSavedRun: false);
        app.Execute("enter");
        app.Execute("look");
        var floor = app.Run!.State.Floor;
        var roomId = app.Run!.State.CurrentRoomId;
        var seed = app.Run!.State.Seed;

        // A fresh controller (like restarting the game) picks the run back up.
        var app2 = new AppController(loadSavedRun: true);
        Assert.True(app2.HasActiveRun);
        Assert.Equal(floor, app2.Run!.State.Floor);
        Assert.Equal(roomId, app2.Run!.State.CurrentRoomId);
        Assert.Equal(seed, app2.Run!.State.Seed);

        app2.AbandonRun();
        Assert.Null(SaveSystem.LoadRun());
        Assert.False(app2.HasActiveRun);
    }

    [Fact]
    public void QuitDuringRunSavesIt()
    {
        var app = new AppController(loadSavedRun: false);
        app.Execute("enter");
        var seed = app.Run!.State.Seed;
        var lines = app.Execute("quit");
        Assert.True(app.ShouldQuit);
        Assert.True(app.HasActiveRun); // run still active, just saved
        Assert.NotNull(SaveSystem.LoadRun());
        Assert.Equal(seed, SaveSystem.LoadRun()!.Seed);
    }

    [Fact]
    public void SanctumCommandsWork()
    {
        var app = new AppController(loadSavedRun: false);
        Assert.NotEmpty(app.Execute("look"));
        Assert.NotEmpty(app.Execute("upgrades"));
        Assert.NotEmpty(app.Execute("classes"));
        Assert.NotEmpty(app.Execute("choose ironclad"));
        // Cannot enter a locked class.
        var lines = app.Execute("choose hexblade");
        Assert.Contains(lines, l => l.Text.Contains("not answered"));
        // Deeper start is gated at the beginning.
        lines = app.Execute("enter 3");
        Assert.Contains(lines, l => l.Text.Contains("Requires"));
        // Normal entry works.
        app.Execute("enter");
        Assert.True(app.HasActiveRun);
    }
}