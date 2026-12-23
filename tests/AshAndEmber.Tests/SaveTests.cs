using System.Text.Json;
using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

public class SaveTests : IDisposable
{
    private readonly string _tempDir;

    public SaveTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ashandember-tests-" + Guid.NewGuid().ToString("N"));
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
    public void MetaRoundTrips()
    {
        var meta = new MetaState
        {
            Embers = 250,
            SelectedClassId = "embermage",
        };
        meta.UpgradeRanks["vigor"] = 3;
        meta.UpgradeRanks["might"] = 1;
        meta.UnlockedClasses.Add("embermage");
        meta.Stats.Runs = 7;
        meta.Stats.BestDepth = 4;
        meta.Stats.RunsByClass["ironclad"] = 5;

        SaveSystem.SaveMeta(meta);
        var loaded = SaveSystem.LoadMeta();

        Assert.Equal(250, loaded.Embers);
        Assert.Equal("embermage", loaded.SelectedClassId);
        Assert.Equal(3, loaded.Rank("vigor"));
        Assert.Equal(1, loaded.Rank("might"));
        Assert.Contains("embermage", loaded.UnlockedClasses);
        Assert.Equal(7, loaded.Stats.Runs);
        Assert.Equal(4, loaded.Stats.BestDepth);
        Assert.Equal(5, loaded.Stats.RunsByClass["ironclad"]);
    }

    [Fact]
    public void RunRoundTrips()
    {
        var run = TestHelpers.NewRun("boneshepherd", seed: 777, floor: 2);
        run.State.Gold = 42;
        run.State.Kills = 3;
        run.State.Player.Inventory.Add(ItemsData.HealingPotion());
        run.State.Player.Inventory.Add(ItemsData.MakeCursed(new Rng(1)));
        run.State.Allies.Add(new Entity { Name = "Skeleton", Hp = 8, MaxHp = 12, BaseAttack = 4 });
        run.State.Allies[0].AddStatus(StatusKind.Taunt, 1, 99);

        SaveSystem.SaveRun(run.State);
        var loaded = SaveSystem.LoadRun();

        Assert.NotNull(loaded);
        Assert.Equal(777, loaded!.Seed);
        Assert.Equal(2, loaded.Floor);
        Assert.Equal(42, loaded.Gold);
        Assert.Equal(3, loaded.Kills);
        // Starting potion (+1 if the Ember Flask boon rolled) + 2 added.
        Assert.Equal(run.State.Player.Inventory.Count, loaded.Player.Inventory.Count);
        Assert.Contains(loaded.Player.Inventory, i => i.Cursed);
        Assert.Single(loaded.Allies);
        Assert.True(loaded.Allies[0].HasStatus(StatusKind.Taunt));
        // Map survives: rooms and exits intact.
        Assert.Equal(run.State.Map.Rooms.Count, loaded.Map.Rooms.Count);
        Assert.Equal(run.State.CurrentRoomId, loaded.CurrentRoomId);
    }

    [Fact]
    public void RunRemainsPlayableAfterLoad()
    {
        var run = TestHelpers.NewRun(seed: 555);
        SaveSystem.SaveRun(run.State);
        var loaded = SaveSystem.LoadRun()!;
        var resumed = new RunController(new MetaState(), loaded);

        var lines = resumed.Execute("look");
        Assert.NotEmpty(lines);
        Assert.Equal(run.State.Map.Rooms.Count, resumed.State.Map.Rooms.Count);
    }

    [Fact]
    public void CompletedRunsAreNotLoaded()
    {
        var run = TestHelpers.NewRun(seed: 321);
        run.State.RunOver = true;
        SaveSystem.SaveRun(run.State);
        Assert.Null(SaveSystem.LoadRun());
    }

    [Fact]
    public void CorruptSaveFallsBackGracefully()
    {
        Directory.CreateDirectory(SaveSystem.SaveDirectory);
        File.WriteAllText(SaveSystem.MetaPath, "{ not valid json !!!");
        File.WriteAllText(SaveSystem.RunPath, "][garbage");
        Assert.Equal(0, SaveSystem.LoadMeta().Embers);
        Assert.Null(SaveSystem.LoadRun());
    }

    [Fact]
    public void DeleteAllRemovesEverything()
    {
        SaveSystem.SaveMeta(new MetaState());
        SaveSystem.SaveRun(new RunState());
        SaveSystem.DeleteAll();
        Assert.False(File.Exists(SaveSystem.MetaPath));
        Assert.False(File.Exists(SaveSystem.RunPath));
    }
}