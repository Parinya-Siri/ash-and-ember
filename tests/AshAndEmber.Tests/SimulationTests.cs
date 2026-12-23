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
    public void ProgressionSimulationFirstKillInTargetWindow()
    {
        // --simulate-progression must measure the arc the GDD promises:
        // first boss kill within a focused window with Ember spending between
        // runs. Recalibrated after 777111 F-02 taught the Ironclad bot its
        // damage abilities: first kill moved from run ~14 (ability-blind bot)
        // to run ~7 (competent-but-greedy bot). The README's ~15-run human
        // target is untouched — this window only guards the measuring tool.
        var result = SimulationRunner.RunProgression(60);
        _output.WriteLine(SimulationRunner.FormatProgression(result));
        Assert.NotNull(result.FirstWinRun);
        Assert.InRange(result.FirstWinRun!.Value, 5, 12);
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

    [Fact]
    public void DeepStartSimulationsComplete()
    {
        // Players who unlock `enter 2` / `enter 3` start deep; the bot must cope.
        foreach (var startFloor in new[] { 2, 3 })
        {
            var report = SimulationRunner.RunMany(20, new MetaState(), startSeed: 4000, startFloor: startFloor);
            _output.WriteLine(SimulationRunner.FormatReport(report, $"Deep start (floor {startFloor}):"));
            Assert.All(report.Results, r => Assert.True(r.CommandsIssued < 4000, "run hit the command cap — possible bot deadlock"));
            Assert.All(report.Results, r => Assert.True(r.FloorReached >= startFloor));
        }
    }

    [Fact]
    public void BotTakesOnlyStrongIdolOfferings()
    {
        // The idol reveals its offering; the bot takes clearly-good curses and
        // smashes the rest.
        var crown = new Item
        {
            Name = "Martyr's Crown", Kind = ItemKind.Trinket, Cursed = true,
            Mods = { [StatMod.Attack] = 3, [StatMod.CritChance] = 8, [StatMod.MaxHp] = -4 }, // raw 13
        };
        var whisper = new Item
        {
            Name = "Gravewhisper", Kind = ItemKind.Trinket, Cursed = true,
            Mods = { [StatMod.Attack] = 3, [StatMod.MaxHp] = -6 }, // raw 3
        };

        string DecideWith(Item offer, int hp)
        {
            var run = TestHelpers.NewRun("ironclad", seed: 42);
            var room = run.State.Map.Room(run.State.CurrentRoomId);
            room.Content.Kind = RoomContentType.Shrine;
            room.Content.ShrineId = "idol";
            room.Content.ShrineOffer = offer;
            run.State.Player.Entity.Hp = hp;
            run.State.Context = RunContext.Shrine;
            return new SimulationBot(run).NextCommand();
        }

        Assert.Equal("choice 1", DecideWith(crown, hp: 34)); // strong, healthy → take
        Assert.Equal("choice 2", DecideWith(whisper, hp: 34)); // weak → smash for gold
        Assert.Equal("choice 2", DecideWith(crown, hp: 10)); // strong but hurting → smash
    }

    [Fact]
    public void BotFallsBackToDewWhenOutOfPotions()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        // Strip the starting potion so the dew fallback is what fires.
        run.State.Player.Inventory.RemoveAll(i => i.Consumable is ConsumableKind.HealingPotion or ConsumableKind.GreaterHealing);
        run.State.Player.Inventory.Add(ItemsData.DraughtOfDew());
        run.State.Player.Entity.Hp = 10; // below the 45% emergency line
        TestHelpers.WithCombat(run, TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Drips"));
        Assert.Equal("use draught of dew", new SimulationBot(run).NextCommand());
    }

    [Fact]
    public void IroncladBotUsesItsDamageAbilities_777111F02()
    {
        var run = TestHelpers.NewRun("ironclad", seed: 42);
        TestHelpers.WithCombat(run,
            TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "First"),
            TestHelpers.DummyEnemy(hp: 200, atk: 0, name: "Second"));
        var bot = new SimulationBot(run);
        // Both damage abilities start off cooldown: Shield Bash fires first.
        Assert.Equal("ability shieldbash 1", bot.NextCommand());
        // Mark it used this round; Hammer Toss (cd 2) is then the ready one.
        run.State.Combat!.AbilityLastUsedRound["shieldbash"] = run.State.Combat.Round;
        Assert.Equal("ability hammertoss 1", bot.NextCommand());
        // Both on cooldown: plain attack resumes.
        run.State.Combat.AbilityLastUsedRound["hammertoss"] = run.State.Combat.Round;
        Assert.Equal("attack", bot.NextCommand());
    }
}