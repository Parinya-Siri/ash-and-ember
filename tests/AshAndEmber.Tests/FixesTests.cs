using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

/// <summary>Regression tests for the gameplay/UX fixes: summon gate, rest-once,
/// flee cost, ability targeting, Shield Bash, fuzzy upgrades, NG+, RESET, RNG resume.</summary>
public class FixesTests : IDisposable
{
    private readonly string _tempDir;

    public FixesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ashandember-fixes-" + Guid.NewGuid().ToString("N"));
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
    public void SummonAtCapDoesNotChargeHp()
    {
        var run = TestHelpers.NewRun("boneshepherd", seed: 42);
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy());
        run.State.Allies.Add(new Entity { Name = "Skeleton", MaxHp = 10, Hp = 10, BaseAttack = 3 });
        run.State.Allies.Add(new Entity { Name = "Skeleton", MaxHp = 10, Hp = 10, BaseAttack = 3 });
        var hpBefore = run.State.Player.Entity.Hp;
        var lines = run.Execute("ability summon");
        Assert.Equal(hpBefore, run.State.Player.Entity.Hp);
        Assert.Equal(2, run.State.Allies.Count);
        Assert.Contains(lines, l => l.Text.Contains("refuse"));
    }

    [Fact]
    public void RestingTwiceInSameRoomHealsOnce()
    {
        // Pick a seed whose first rest doesn't ambush (ambush is a 35% roll).
        RunController? run = null;
        for (var seed = 1; seed <= 100 && run is null; seed++)
        {
            var candidate = TestHelpers.NewRun("ironclad", seed: seed);
            candidate.State.Player.Entity.Hp = 10;
            candidate.Execute("rest");
            if (candidate.State.Context == RunContext.Dungeon &&
                candidate.State.Player.Entity.Hp > 10)
                run = candidate;
        }
        Assert.NotNull(run);
        var hpAfterFirst = run!.State.Player.Entity.Hp;
        var lines = run.Execute("rest");
        Assert.Equal(hpAfterFirst, run.State.Player.Entity.Hp);
        Assert.Contains(lines, l => l.Text.Contains("already rested"));
    }

    [Fact]
    public void FleeWithNowhereToRunCostsTheTurn()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 7);
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 5));
        run.State.LastRoomId = null; // entrance: no previous room to flee to
        var hpBefore = run.State.Player.Entity.Hp;
        run.Execute("flee");
        // Whether the flee fails or "succeeds" in place, the enemy gets its
        // action — fleeing in place is no longer a free, repeatable pass.
        Assert.True(run.State.Player.Entity.Hp < hpBefore,
            "the enemy must have struck after the failed/in-place flee");
    }

    [Fact]
    public void AbilityTargetArgumentHitsTheChosenEnemy()
    {
        var run = TestHelpers.NewRun("embermage", seed: 42);
        run.State.Player.Mana = 2;
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "First"),
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "Second"));
        var enemies = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies;
        var firstHp = enemies[0].Entity.Hp;
        var secondHp = enemies[1].Entity.Hp;
        run.Execute("ability firebolt 2");
        Assert.Equal(firstHp, enemies[0].Entity.Hp);
        Assert.True(enemies[1].Entity.Hp < secondHp, "Fire Bolt should hit enemy #2");
        Assert.True(enemies[1].Entity.HasStatus(StatusKind.Burn));
    }

    [Fact]
    public void AbilityTargetByNameWorksAndBadTargetCostsNothing()
    {
        var run = TestHelpers.NewRun("embermage", seed: 42);
        run.State.Player.Mana = 2;
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "Alpha"),
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "Beta"));
        var lines = run.Execute("ability firebolt nobody");
        Assert.Contains(lines, l => l.Text.Contains("no 'nobody'"));
        Assert.Equal(2, run.State.Player.Mana); // rejected before paying
    }

    [Fact]
    public void IroncladShieldBashStunsTarget()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        // A 10-ATK enemy would chunk the player for ~7 if it acted.
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 100, atk: 10, name: "Dullard"));
        var hpBefore = run.State.Player.Entity.Hp;
        var lines = run.Execute("ability shieldbash");
        // The stun is consumed by the enemy's skipped action, so the proof is
        // in the log and in the player taking no retaliation damage.
        Assert.Contains(lines, l => l.Text.Contains("afflicted") && l.Text.Contains("Stun"));
        Assert.Equal(hpBefore, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void UpgradeLookupAcceptsPrefixes()
    {
        Assert.Equal("attunement", UpgradesData.Get("ember")?.Id);
        Assert.Equal("might", UpgradesData.Get("m")?.Id);
        Assert.Equal("vigor", UpgradesData.Get("vigor")?.Id);
        Assert.Null(UpgradesData.Get("nonsense"));
    }

    [Fact]
    public void NgPlusScalesEnemiesAndBoss()
    {
        var baseEnemy = EnemyInstance.Create(EnemiesData.Get("ghoul"), 1, ngPlus: 0);
        var ngEnemy = EnemyInstance.Create(EnemiesData.Get("ghoul"), 1, ngPlus: 1);
        Assert.True(ngEnemy.Entity.MaxHp > baseEnemy.Entity.MaxHp);
        Assert.True(ngEnemy.Entity.BaseAttack >= baseEnemy.Entity.BaseAttack);

        var baseBoss = EnemyInstance.Create(EnemiesData.AshenKing, 5, ngPlus: 0);
        var ngBoss = EnemyInstance.Create(EnemiesData.AshenKing, 5, ngPlus: 1);
        Assert.True(ngBoss.Entity.MaxHp > baseBoss.Entity.MaxHp);
        Assert.True(ngBoss.Entity.BaseAttack > baseBoss.Entity.BaseAttack);
    }

    [Fact]
    public void NgPlusRunPaysMoreEmbers()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        run.State.Kills = 5;
        run.State.NgPlus = 0;
        var cycle0 = ProgressionSystem.ComputeEmbers(run.State, new MetaState());
        run.State.NgPlus = 1;
        var cycle1 = ProgressionSystem.ComputeEmbers(run.State, new MetaState());
        Assert.Equal((int)Math.Round(cycle0 * 1.25), cycle1);
    }

    [Fact]
    public void VictoryRaisesNgPlus()
    {
        var app = new AppController(loadSavedRun: false);
        app.Execute("enter");
        // Drop a 1-HP boss into the entrance room and kill it: FinishRun settles.
        var boss = new EnemyDef
        {
            Id = "ashenking", Name = "The Ashen King", Description = "test boss",
            BaseHp = 1, BaseAttack = 1, BaseDefense = 0, CritChance = 0,
            MinFloor = 5, MaxFloor = 5, Ai = AiTemplate.Boss, IsBoss = true,
        };
        TestHelpers.WithCombat(app.Run!, boss);
        app.Execute("attack 1");
        Assert.Equal(1, app.Meta.NgPlus);
        Assert.Equal(1, app.Meta.Stats.Wins);
        Assert.False(app.HasActiveRun);
    }

    [Fact]
    public void ResetYesActuallyErasesProgress()
    {
        var app = new AppController(loadSavedRun: false);
        app.Meta.Embers = 500;
        app.Meta.UpgradeRanks["might"] = 3;
        SaveSystem.SaveMeta(app.Meta);

        app.Execute("reset yes");
        Assert.Equal(0, app.Meta.Embers);
        Assert.Equal(0, app.Meta.Rank("might"));
        Assert.Equal(0, app.Meta.NgPlus);

        // A subsequent save must not resurrect the old progress.
        SaveSystem.SaveMeta(app.Meta);
        var reloaded = SaveSystem.LoadMeta();
        Assert.Equal(0, reloaded.Embers);
        Assert.Equal(0, reloaded.Rank("might"));
    }

    [Fact]
    public void RngStatePersistsThroughSaveAndResume()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        run.Execute("look");
        run.Execute("status");
        var stateAfterCommands = run.State.RngState;
        Assert.NotEqual(0, stateAfterCommands);

        SaveSystem.SaveRun(run.State);
        var loaded = SaveSystem.LoadRun();
        Assert.NotNull(loaded);
        Assert.Equal(stateAfterCommands, loaded!.RngState);

        // Resumed run starts from the saved position, not from the seed.
        var resumed = new RunController(new MetaState(), loaded);
        Assert.Equal(stateAfterCommands, resumed.State.RngState);
    }

    [Fact]
    public void SythebladeIsCheapEnoughForEarlyRuns()
    {
        Assert.Equal(75, ClassesData.Get("sytheblade").UnlockCost);
    }
}
