using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

public class BoonTests
{
    [Fact]
    public void EveryRunGetsARealBoon()
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var run = TestHelpers.NewRun(seed: seed * 37);
            Assert.Contains(BoonsData.All, b => b.Id == run.State.BoonId);
            Assert.Contains(run.OpeningLines, l => l.Text.Contains("Run boon"));
        }
    }

    [Fact]
    public void BoonIsDeterministicPerSeed()
    {
        Assert.Equal(TestHelpers.NewRun(seed: 42).State.BoonId,
                     TestHelpers.NewRun(seed: 42).State.BoonId);
    }

    [Fact]
    public void WarBannerAndIronHideBakeIntoStartingStats()
    {
        // Find seeds that roll each stat boon, then check the baked stat.
        string? warSeed = null, hideSeed = null;
        for (var seed = 1; seed <= 200 && (warSeed is null || hideSeed is null); seed++)
        {
            var id = TestHelpers.NewRun(seed: seed).State.BoonId;
            warSeed ??= id == "warbanner" ? seed.ToString() : null;
            hideSeed ??= id == "ironhide" ? seed.ToString() : null;
        }
        Assert.NotNull(warSeed);
        Assert.NotNull(hideSeed);

        // Ironclad base: ATK 5, DEF 2. Boons add +1 on top, gear aside.
        var war = TestHelpers.NewRun(seed: int.Parse(warSeed!));
        Assert.Equal(6, war.State.Player.BaseAttack);
        var hide = TestHelpers.NewRun(seed: int.Parse(hideSeed!));
        Assert.Equal(3, hide.State.Player.BaseDefense);
    }
}
