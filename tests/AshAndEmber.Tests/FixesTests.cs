using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

/// <summary>Regression tests for the gameplay/UX fixes: summon gate, rest-once,
/// flee cost, ability targeting, Shield Bash, fuzzy upgrades, NG+, RESET, RNG
/// resume, plus playtest 2026-12-23 findings B1 (evade gate), B2 (equip by
/// name), B4 (status-tick grammar) and the UX polish items (again command,
/// stairs-guard hint, death accounting, cursed-equip message).</summary>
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

    // --- Playtest 2026-12-23 regressions (B1, B2, B4) ---------------------

    [Fact]
    public void EvadedAbilityAppliesNoStatusNorBlock_B1()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        var evasive = TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Shadower");
        evasive.EvasionChance = 100; // every hit is dodged — deterministic
        TestHelpers.WithCombat(run, evasive);
        var lines = run.Execute("ability shieldbash");
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies[0];
        Assert.Contains(lines, l => l.Text.Contains("misses"));
        Assert.DoesNotContain(lines, l => l.Text.Contains("afflicted"));
        Assert.DoesNotContain(lines, l => l.Text.Contains("Block"));
        Assert.False(enemy.Entity.HasStatus(StatusKind.Stun));
        Assert.Equal(0, run.State.Player.Entity.Block);
    }

    [Fact]
    public void EquipByNamePrefersExactNameAndBetterRoll_B2()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        // The playtest case: two same-named swords, the weaker one listed first.
        var weak = new Item { Name = "Rusted Shortsword", Kind = ItemKind.Weapon, Value = 10, Mods = { [StatMod.Attack] = 1 } };
        var strong = new Item { Name = "Rusted Shortsword", Kind = ItemKind.Weapon, Value = 55, Mods = { [StatMod.Attack] = 5, [StatMod.CritChance] = 6 } };
        run.State.Player.Inventory.Add(weak);
        run.State.Player.Inventory.Add(strong);
        run.Execute("equip rusted shortsword");
        Assert.Same(strong, run.State.Player.Weapon);
    }

    [Fact]
    public void EquipByNameAmbiguityWarnsAndEquipsNothing_B2()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        var weaponBefore = run.State.Player.Weapon;
        run.State.Player.Inventory.Add(new Item { Name = "Rusted Shortsword", Kind = ItemKind.Weapon, Mods = { [StatMod.Attack] = 1 } });
        run.State.Player.Inventory.Add(new Item { Name = "Gilded Longsword", Kind = ItemKind.Weapon, Mods = { [StatMod.Attack] = 3 } });
        var lines = run.Execute("equip sword"); // matches both names
        Assert.Contains(lines, l => l.Text.Contains("Which one?"));
        Assert.Same(weaponBefore, run.State.Player.Weapon);
    }

    [Fact]
    public void StatusTickGrammarUsesYouForThePlayer_B4()
    {
        var player = new Entity { Name = "You", IsPlayer = true, Hp = 10, MaxHp = 10 };
        player.AddStatus(StatusKind.Poison, 1, 1);
        Assert.Contains(StatusSystem.TickEntity(player), l => l.Text == "You suffer 1 poison damage.");

        var hurt = new Entity { Name = "You", IsPlayer = true, Hp = 4, MaxHp = 10 };
        hurt.AddStatus(StatusKind.Regen, 1, 1);
        Assert.Contains(StatusSystem.TickEntity(hurt), l => l.Text == "You regenerate 3 HP.");

        var foe = new Entity { Name = "Dire Hound", Hp = 10, MaxHp = 10 };
        foe.AddStatus(StatusKind.Burn, 1, 1);
        Assert.Contains(StatusSystem.TickEntity(foe), l => l.Text == "Dire Hound suffers 1 burn damage.");
    }

    // --- Playtest 2026-12-23 UX polish: again, stairs hint, death accounting,
    //     cursed-equip message ------------------------------------------------

    [Fact]
    public void AgainRepeatsTheLastAttack()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "First"),
            TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Second"));
        var enemies = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies;
        run.Execute("attack 2");
        var firstHp = enemies[0].Entity.Hp;
        var secondHp = enemies[1].Entity.Hp;
        run.Execute("again");
        Assert.Equal(firstHp, enemies[0].Entity.Hp); // First stays untouched
        Assert.True(enemies[1].Entity.Hp < secondHp, "again should hit the same target again");
    }

    [Fact]
    public void AgainWithoutAnAttackWarnsAndCostsNothing()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0));
        var turnsBefore = run.State.Turns;
        var hpBefore = run.State.Player.Entity.Hp;
        var lines = run.Execute("again");
        Assert.Contains(lines, l => l.Text.Contains("not attacked"));
        Assert.Equal(turnsBefore, run.State.Turns); // a rejected command costs no turn
        Assert.Equal(hpBefore, run.State.Player.Entity.Hp);
    }

    [Fact]
    public void AgainAfterTheTargetFallsWarns()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 1, atk: 0, name: "Fragile"),
            TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Sturdy"));
        run.Execute("attack 1"); // kills Fragile; the fight continues against Sturdy
        var lines = run.Execute("again");
        Assert.Contains(lines, l => l.Text.Contains("Fragile") && l.Text.Contains("fallen"));
    }

    [Fact]
    public void LookNearGuardedStairsWarnsBeforeEntering()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        var map = run.State.Map;
        var stairs = map.Rooms[map.StairsId];
        var neighborId = stairs.Exits.Values.First(); // a room connecting to the stair
        run.State.CurrentRoomId = neighborId;
        var lines = run.Execute("look");
        Assert.Contains(lines, l => l.Text.Contains("guards bar the stair"));
    }

    [Fact]
    public void DotDeathNamesTheActualKiller()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        run.State.Player.Entity.Hp = 1;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Drips"));
        // Stun the dummy so its retaliation cannot kill us first: the tick does.
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies[0];
        enemy.Entity.AddStatus(StatusKind.Stun, 1, 1);
        run.State.Player.Entity.AddStatus(StatusKind.Poison, 1, 2);
        run.Execute("defend"); // pass the turn → EndRound tick
        Assert.Contains("Poison sings", run.State.EndMessage);
    }

    [Fact]
    public void DeathAccountingRestatesTheKiller()
    {
        var app = new AppController(loadSavedRun: false);
        app.Execute("enter");
        app.Run!.State.Player.Entity.Hp = 1;
        TestHelpers.WithCombat(app.Run!, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Drips"));
        var enemy = app.Run!.State.Map.Room(app.Run!.State.CurrentRoomId).Content.Enemies[0];
        enemy.Entity.AddStatus(StatusKind.Stun, 1, 1);
        app.Run!.State.Player.Entity.AddStatus(StatusKind.Poison, 1, 2);
        var lines = app.Execute("defend");
        Assert.Contains(lines, l => l.Text.Contains("=== THE ACCOUNTING ==="));
        Assert.Contains(lines, l => l.Text.Contains("Poison sings its final chorus"));
    }

    [Fact]
    public void CursedEquipBlockExplainsTheCurseling()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        run.State.Player.Weapon = new Item
        {
            Name = "Bloodiron Edge", Kind = ItemKind.Weapon, Cursed = true,
            Mods = { [StatMod.Attack] = 3 },
        };
        run.State.Player.Inventory.Add(new Item
        {
            Name = "Soldier's Shortsword", Kind = ItemKind.Weapon,
            Mods = { [StatMod.Attack] = 1 },
        });
        var lines = run.Execute("equip soldier");
        Assert.Contains(lines, l => l.Text.Contains("Curseling"));
    }
}
