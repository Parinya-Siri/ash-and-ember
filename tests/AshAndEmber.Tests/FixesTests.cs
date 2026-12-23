using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

/// <summary>Regression tests for the gameplay/UX fixes: summon gate, rest-once,
/// flee cost, ability targeting, Shield Bash, fuzzy upgrades, NG+, RESET, RNG
/// resume, plus playtest 2026-12-23 findings B1 (evade gate), B2 (equip by
/// name), B4 (status-tick grammar), the UX polish items (again command,
/// stairs-guard hint, death accounting, cursed-equip message) and the D-wave
/// features (skirmisher rhythm, summoners, mini-boss lairs, NG+ boons, sim bot).</summary>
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

    // --- C-batch: idol reveal, curse scaling, Crimson Cascade, Draught of Dew --

    [Fact]
    public void IdolRevealsItsOfferingAndTakesWhatYouSaw()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        var room = run.State.Map.Room(run.State.CurrentRoomId);
        room.Content.Kind = RoomContentType.Shrine;
        room.Content.ShrineId = "idol";
        var lines = run.Execute("talk");
        var reveal = lines.FirstOrDefault(l => l.Text.Contains("hollow breathes"));
        Assert.NotNull(reveal);
        // The reveal is stable across re-looks: same item, no extra rng burn.
        var reveal2 = run.Execute("look").FirstOrDefault(l => l.Text.Contains("hollow breathes"));
        Assert.Equal(reveal!.Text, reveal2!.Text);
        // Taking gives exactly the revealed item.
        run.Execute("choice 1");
        var cursed = run.State.Player.Inventory.FirstOrDefault(i => i.Cursed);
        Assert.NotNull(cursed);
        Assert.Contains(cursed!.Name, reveal!.Text);
    }

    [Fact]
    public void GravewhisperScalesWithFloorDepth()
    {
        Item? atFloor1 = null, atFloor3 = null;
        for (var seed = 1; seed <= 200 && (atFloor1 is null || atFloor3 is null); seed++)
        {
            // Same seed → same pick; floor only changes the stats.
            var f1 = ItemsData.MakeCursed(new Rng(seed), 1);
            if (f1.Name == "Gravewhisper") atFloor1 = f1;
            var f3 = ItemsData.MakeCursed(new Rng(seed), 3);
            if (f3.Name == "Gravewhisper") atFloor3 = f3;
        }
        Assert.NotNull(atFloor1);
        Assert.NotNull(atFloor3);
        Assert.Equal(3, atFloor1!.Mods[StatMod.Attack]); // floor 1-2: no spike
        Assert.Equal(4, atFloor3!.Mods[StatMod.Attack]); // floor 3+: the spike returns
        Assert.Equal(-6, atFloor1.Mods[StatMod.MaxHp]);
    }

    [Fact]
    public void CrimsonCascadeHitsEveryEnemy()
    {
        var run = TestHelpers.NewRun("hexblade", seed: 42);
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "A"),
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "B"),
            TestHelpers.DummyEnemy(hp: 100, atk: 0, name: "C"));
        var enemies = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies;
        var hpBefore = run.State.Player.Entity.Hp;
        run.Execute("ability cascade");
        foreach (var e in enemies)
            Assert.True(e.Entity.Hp < 100, $"{e.Entity.Name} should have been hit");
        // 3 HP ability cost (+ retaliation on top) — the blood was paid.
        Assert.True(hpBefore - run.State.Player.Entity.Hp >= 3);
        // Cooldown 2: immediate re-use is refused.
        Assert.Contains(run.Execute("ability cascade"), l => l.Text.Contains("not ready"));
    }

    [Fact]
    public void DraughtOfDewGrantsTickingRegen()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        run.State.Player.Inventory.Add(ItemsData.DraughtOfDew());
        run.State.Player.Entity.Hp = 10;
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Drips"));
        // Stun the dummy so its retaliation cannot interfere with the math.
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies[0];
        enemy.Entity.AddStatus(StatusKind.Stun, 1, 1);
        var lines = run.Execute("use draught");
        Assert.Contains(lines, l => l.Text.Contains("Regen"));
        Assert.True(run.State.Player.Entity.HasStatus(StatusKind.Regen));
        // The end-of-round tick already healed 3 (10 → 13); the stunned enemy skipped.
        Assert.Equal(13, run.State.Player.Entity.Hp);
    }

    // --- D-wave: skirmisher rhythm, summoners, mini-boss lairs, NG+ boons, sim ---

    [Fact]
    public void SkirmisherSlipsIntoShadowsOnARhythm()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        // templateId "direhound" resolves to a real Skirmisher def; stats below override.
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Skittish", templateId: "direhound"));
        run.Execute("attack"); // enemy turn, counter 0: strike
        run.Execute("attack"); // counter 1: strike
        var lines = run.Execute("attack"); // counter 2: slip away
        Assert.Contains(lines, l => l.Text.Contains("slips into the shadows"));
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies[0];
        Assert.True(enemy.Entity.HasStatus(StatusKind.Veil));
    }

    [Fact]
    public void VeilOnEnemySwallowsTheNextStrikeAndIsVisible()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Skittish"));
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies[0];
        enemy.Entity.AddStatus(StatusKind.Veil, 1, 99);
        // Enemy statuses are visible in combat — no hidden information.
        var look = run.Execute("look");
        Assert.Contains(look, l => l.Text.Contains("Veil x1") && !l.Text.Contains("(99t)"));
        var hp = enemy.Entity.Hp;
        var lines = run.Execute("attack");
        Assert.Equal(hp, enemy.Entity.Hp); // the strike passed through smoke
        Assert.False(enemy.Entity.HasStatus(StatusKind.Veil)); // charge consumed
        Assert.Contains(lines, l => l.Text.Contains("passes through smoke"));
    }

    [Fact]
    public void StatusSummaryHidesVeilDuration()
    {
        var e = new Entity { Name = "X", Hp = 5, MaxHp = 5 };
        e.AddStatus(StatusKind.Veil, 2, 99);
        Assert.Equal("Veil x2", e.StatusSummary());
    }

    [Fact]
    public void BoneCantorSingsARatInOnTheThirdTurn()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        // templateId "bonecantor" resolves to the real Summoner def (stats overridden below).
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Cantor", templateId: "bonecantor"));
        run.Execute("attack cantor"); // counter 0: strike
        run.Execute("attack cantor"); // counter 1: strike
        var lines = run.Execute("attack cantor"); // counter 2: sing
        Assert.Contains(lines, l => l.Text.Contains("sings") && l.Text.Contains("Rot Rat"));
        var enemies = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies;
        Assert.Equal(2, enemies.Count);
        Assert.Contains(enemies, e => e.DefId == "rotrad");
    }

    [Fact]
    public void BoneCantorStopsAfterSummonMax()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 300, atk: 0, name: "Cantor", templateId: "bonecantor"));
        // Summons land at counters 2 and 5 — six rounds, two rats, no more.
        for (var i = 0; i < 6; i++) run.Execute("attack cantor");
        var enemies = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies;
        Assert.Equal(2, enemies.Count(e => e.DefId == "rotrad"));
        var cantor = enemies.First(e => e.DefId == "bonecantor");
        Assert.Equal(2, cantor.SummonsUsed);
        // Wind the counter to the next summon beat: the attempt must be refused.
        cantor.AiCounter = 2;
        var lines = run.Execute("attack cantor");
        Assert.DoesNotContain(lines, l => l.Text.Contains("sings"));
        Assert.Equal(2, run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies.Count(e => e.DefId == "rotrad"));
    }

    [Fact]
    public void BoneCantorWillNotOvercrowdTheFight()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(
            run,
            TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Cantor", templateId: "bonecantor"),
            TestHelpers.DummyEnemy(hp: 50, atk: 0, name: "One"),
            TestHelpers.DummyEnemy(hp: 50, atk: 0, name: "Two"),
            TestHelpers.DummyEnemy(hp: 50, atk: 0, name: "Three"));
        run.Execute("attack cantor"); // counter 0: strike
        run.Execute("attack cantor"); // counter 1: strike
        var lines = run.Execute("attack cantor"); // counter 2 would sing — but 4 enemies already
        Assert.DoesNotContain(lines, l => l.Text.Contains("sings"));
        Assert.Equal(4, run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies.Count);
    }

    [Fact]
    public void LairsAppearOnFloorsThreeAndFourOnly()
    {
        var sawLair = false;
        for (var seed = 1; seed <= 60; seed++)
        {
            // Floors 1-2 never host a lair.
            foreach (var shallow in new[] { 1, 2 })
            {
                var map = GenerationSystem.Generate(shallow, new Rng(seed));
                Assert.DoesNotContain(map.Rooms.Values, r => r.Content.Kind == RoomContentType.Lair);
            }
            // Floors 3-4: lairs appear (not every seed — Quiet Deep skips them),
            // each holding exactly one mini-boss.
            foreach (var deep in new[] { 3, 4 })
            {
                var map = GenerationSystem.Generate(deep, new Rng(seed));
                foreach (var lair in map.Rooms.Values.Where(r => r.Content.Kind == RoomContentType.Lair))
                {
                    sawLair = true;
                    Assert.Single(lair.Content.Enemies);
                    Assert.True(lair.Content.Enemies[0].Def.IsMiniBoss);
                    Assert.Contains("Lair", lair.Name);
                }
            }
        }
        Assert.True(sawLair, "no lair generated across 60 seeds — spawn rate is broken");
    }

    [Fact]
    public void MiniBossesNeverAppearInRegularEncounters()
    {
        for (var seed = 1; seed <= 100; seed++)
        {
            var rng = new Rng(seed);
            foreach (var def in EnemiesData.EncounterForFloor(3, rng))
                Assert.False(def.IsMiniBoss, $"{def.Id} should only appear in lairs");
            foreach (var def in EnemiesData.EncounterForFloor(4, rng))
                Assert.False(def.IsMiniBoss, $"{def.Id} should only appear in lairs");
        }
    }

    [Fact]
    public void MiniBossHoardPaysOutOnDeath()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        // templateId "gravewarden" resolves to the real mini-boss def (IsMiniBoss).
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 5, atk: 0, name: "Warden", templateId: "gravewarden"));
        var goldBefore = run.State.Gold;
        var itemsBefore = run.State.Player.Inventory.Count;
        for (var i = 0; i < 3 && run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies.Count > 0; i++)
            run.Execute("attack warden");
        // Floor 1 hoard: 12 + 1*4 = 16 gold, plus one floor-deeper item.
        Assert.True(run.State.Gold - goldBefore >= 16, $"hoard missing: {run.State.Gold - goldBefore} gold");
        Assert.True(run.State.Player.Inventory.Count >= itemsBefore + 1);
    }

    // --- D2: NG+ scars ------------------------------------------------------

    [Fact]
    public void ScarTableCyclesInOrder()
    {
        Assert.Null(ScarsData.ForCycle(0));
        Assert.Equal("bloodied", ScarsData.ForCycle(1)!.Id);
        Assert.Equal("cursedinheritance", ScarsData.ForCycle(2)!.Id);
        Assert.Equal("emberdebt", ScarsData.ForCycle(3)!.Id);
        Assert.Equal("bloodied", ScarsData.ForCycle(4)!.Id); // cycles repeat
    }

    [Fact]
    public void NgPlusZeroRunsHaveNoScar()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        Assert.Equal("", run.State.ScarId);
    }

    [Fact]
    public void BloodiedScarOpensAtSixtyPercentWithCompensation()
    {
        var meta = TestHelpers.FreshMeta();
        meta.NgPlus = 1;
        var run = TestHelpers.NewRun("ironclad", seed: 42, meta: meta);
        var plain = TestHelpers.NewRun("ironclad", seed: 42); // same seed → same boon

        Assert.Equal("bloodied", run.State.ScarId);
        var p = run.State.Player.Entity;
        Assert.Equal(Math.Max(1, (int)Math.Round(p.MaxHp * 0.6)), p.Hp);
        Assert.Equal(plain.State.Player.Entity.BaseAttack + 2, p.BaseAttack);
        Assert.Equal(30, run.State.Gold); // 10 base + 20 scar
    }

    [Fact]
    public void CursedInheritanceScarPacksACurse()
    {
        var meta = TestHelpers.FreshMeta();
        meta.NgPlus = 2;
        var run = TestHelpers.NewRun("ironclad", seed: 42, meta: meta);
        Assert.Equal("cursedinheritance", run.State.ScarId);
        Assert.Contains(run.State.Player.Inventory, i => i.Cursed);
        Assert.Equal(25, run.State.Gold); // 10 base + 15 scar
    }

    [Fact]
    public void EmberDebtScarBuysPowerWithGold()
    {
        var meta = TestHelpers.FreshMeta();
        meta.NgPlus = 3;
        var run = TestHelpers.NewRun("ironclad", seed: 42, meta: meta);
        var plain = TestHelpers.NewRun("ironclad", seed: 42);

        Assert.Equal("emberdebt", run.State.ScarId);
        Assert.Equal(0, run.State.Gold);
        Assert.Equal(plain.State.Player.Entity.BaseAttack + 2, run.State.Player.Entity.BaseAttack);
        Assert.Equal(plain.State.Player.Entity.BaseDefense + 1, run.State.Player.Entity.BaseDefense);
    }

    // --- 777111 F-01 / b7f62e F-05: single article for The-named enemies ------

    [Fact]
    public void WithArticleKeepsExactlyOneArticle()
    {
        Assert.Equal("The Ashen King", RunController.WithArticle("The Ashen King"));
        Assert.Equal("the Venom Stalker", RunController.WithArticle("Venom Stalker"));
        Assert.Equal("The Venom Stalker", RunController.WithArticle("Venom Stalker", sentenceStart: true));
    }

    [Fact]
    public void AshenKingCombatLogNeverDoublesTheArticle()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run, EnemiesData.AshenKing);
        var lines = run.Execute("attack 1");
        Assert.Contains(lines, l => l.Text.Contains("You hit The Ashen King for"));
        // The old bug printed "the The Ashen King" / "The The Ashen King" anywhere.
        Assert.DoesNotContain(lines, l => l.Text.Contains("the The", StringComparison.OrdinalIgnoreCase));
        // Let the King act once: its generic lines (hit/afflict/etc.) must stay single-article too.
        var lines2 = run.Execute("defend");
        Assert.DoesNotContain(lines2, l => l.Text.Contains("the The", StringComparison.OrdinalIgnoreCase));
    }

    // --- b7f62e F-03: consumables show their effect where they are listed -----

    [Fact]
    public void ConsumableListingsShowEffectText()
    {
        // The summary itself.
        Assert.Contains("Regen x3 for 3 rounds", ItemsData.DraughtOfDew().ShortSummary());
        Assert.Contains("Heals 12 HP", ItemsData.HealingPotion().ShortSummary());
        Assert.Contains("Heals 26 HP", ItemsData.GreaterHealingPotion().ShortSummary());

        // Shop stock line — the playtest case: a blind purchase decision.
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        var room = run.State.Map.Room(run.State.CurrentRoomId);
        room.Content.Kind = RoomContentType.Merchant;
        room.Content.MerchantStock.Add(ItemsData.DraughtOfDew());
        var stock = run.Execute("talk");
        Assert.Contains(stock, l => l.Text.Contains("Draught of Dew") && l.Text.Contains("Regen"));

        // Inventory line.
        run.State.Player.Inventory.Add(ItemsData.DraughtOfDew());
        var inv = run.Execute("inventory");
        Assert.Contains(inv, l => l.Text.Contains("Draught of Dew") && l.Text.Contains("Regen"));
    }

    // --- b7f62e F-04 (Critical): DoT-tick kills pay like direct-hit kills -----

    [Fact]
    public void DotKillPaysGoldAndKillCredit()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 1, atk: 0, name: "Drips"));
        var enemy = run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies[0];
        enemy.Entity.AddStatus(StatusKind.Poison, 1, 2);
        var goldBefore = run.State.Gold;
        var killsBefore = run.State.Kills;
        var lines = run.Execute("defend"); // pass the turn; the poison tick finishes it
        Assert.Contains(lines, l => l.Text.Contains("falls!") && l.Text.Contains("Drips"));
        Assert.Equal(killsBefore + 1, run.State.Kills);
        Assert.True(run.State.Gold > goldBefore, "a DoT kill must pay gold like any kill");
        Assert.Empty(run.State.Map.Room(run.State.CurrentRoomId).Content.Enemies);
    }

    [Fact]
    public void DotKillOnTheKingTriggersVictory()
    {
        var app = new AppController(loadSavedRun: false);
        app.Execute("enter");
        var boss = new EnemyDef
        {
            Id = "ashenking", Name = "The Ashen King", Description = "test boss",
            BaseHp = 1, BaseAttack = 1, BaseDefense = 0, CritChance = 0,
            MinFloor = 5, MaxFloor = 5, Ai = AiTemplate.Boss, IsBoss = true,
        };
        TestHelpers.WithCombat(app.Run!, boss);
        var king = app.Run!.State.Map.Room(app.Run!.State.CurrentRoomId).Content.Enemies[0];
        king.Entity.AddStatus(StatusKind.Poison, 1, 2);
        // The old bug: the DoT kill skipped HandleEnemyDeath entirely, so the
        // only victory path in the game never ran — the player was left in a
        // cleared throne room with no accounting.
        app.Execute("defend");
        Assert.False(app.HasActiveRun, "the run must settle");
        Assert.Equal(1, app.Meta.Stats.Wins);
        Assert.Equal(1, app.Meta.NgPlus);
    }
}
