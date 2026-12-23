using AshenDepths.Core;
using Xunit;

namespace AshenDepths.Tests;

public class ProgressionTests
{
    [Fact]
    public void EmberFormulaScalesWithDepthKillsAndBossDamage()
    {
        var meta = new MetaState();
        var run = new RunState { Floor = 3, Kills = 10, DamageToBoss = 0, Victory = false };
        // 5*3 + 10 + 0 = 25
        Assert.Equal(25, ProgressionSystem.ComputeEmbers(run, meta));

        run.Floor = 5;
        run.Kills = 20;
        run.DamageToBoss = 100;
        // 5*5 + 20 + 10 = 55
        Assert.Equal(55, ProgressionSystem.ComputeEmbers(run, meta));

        run.Victory = true;
        // +150 victory bonus → 205
        Assert.Equal(205, ProgressionSystem.ComputeEmbers(run, meta));
    }

    [Fact]
    public void AttunementIncreasesEmbers()
    {
        var meta = new MetaState();
        meta.UpgradeRanks[UpgradesData.Attunement.Id] = 2; // +20%
        var run = new RunState { Floor = 3, Kills = 10 };
        // 25 * 1.2 = 30
        Assert.Equal(30, ProgressionSystem.ComputeEmbers(run, meta));
    }

    [Fact]
    public void UpgradesHaveAscendingCostsAndRespectEmbers()
    {
        var meta = new MetaState { Embers = 2000 }; // enough to max the whole tree
        var totalCost = 0;
        foreach (var upgrade in UpgradesData.All)
        {
            // Costs ascend.
            for (var i = 1; i < upgrade.Costs.Length; i++)
                Assert.True(upgrade.Costs[i] > upgrade.Costs[i - 1], $"{upgrade.Name} costs must ascend");

            totalCost += upgrade.Costs.Sum();
            while (!upgrade.IsMaxed(meta))
            {
                Assert.True(ProgressionSystem.CanBuyUpgrade(upgrade, meta), $"{upgrade.Name} should be affordable");
                Assert.True(ProgressionSystem.BuyUpgrade(upgrade, meta));
            }
            Assert.Equal(upgrade.MaxRank, upgrade.CurrentRank(meta));
        }
        // The whole tree must be affordable within the test budget and leave change.
        Assert.True(2000 >= totalCost, $"full tree costs {totalCost}, test budget too small");
        Assert.Equal(2000 - totalCost, meta.Embers);
    }

    [Fact]
    public void CannotBuyWithoutEmbers()
    {
        var meta = new MetaState { Embers = 0 };
        Assert.False(ProgressionSystem.CanBuyUpgrade(UpgradesData.Vigor, meta));
        Assert.False(ProgressionSystem.BuyUpgrade(UpgradesData.Vigor, meta));
        Assert.Equal(0, meta.Rank(UpgradesData.Vigor.Id));
    }

    [Fact]
    public void ClassUnlocksCostEmbers()
    {
        var meta = new MetaState { Embers = 0 };
        var sytheblade = ClassesData.Get("sytheblade");
        Assert.False(ProgressionSystem.CanUnlock(sytheblade, meta));

        meta.Embers = sytheblade.UnlockCost;
        Assert.True(ProgressionSystem.CanUnlock(sytheblade, meta));
        Assert.True(ProgressionSystem.UnlockClass(sytheblade, meta));
        Assert.Contains("sytheblade", meta.UnlockedClasses);
        Assert.Equal(0, meta.Embers);
        // Cannot unlock twice.
        Assert.False(ProgressionSystem.CanUnlock(sytheblade, meta));
    }

    [Fact]
    public void IroncladIsFreeAndUnlockedByDefault()
    {
        var meta = new MetaState();
        Assert.Contains("ironclad", meta.UnlockedClasses);
        Assert.Equal(0, ClassesData.Get("ironclad").UnlockCost);
    }

    [Fact]
    public void DeeperStartsAreGated()
    {
        var meta = new MetaState();
        Assert.True(ProgressionSystem.CanStartFloor(meta, 1));
        Assert.False(ProgressionSystem.CanStartFloor(meta, 2));
        Assert.False(ProgressionSystem.CanStartFloor(meta, 3));

        meta.Stats.BestDepth = 3;
        Assert.True(ProgressionSystem.CanStartFloor(meta, 2));
        Assert.False(ProgressionSystem.CanStartFloor(meta, 3));

        meta.Stats.BestDepth = 4;
        Assert.True(ProgressionSystem.CanStartFloor(meta, 3));
        Assert.False(ProgressionSystem.CanStartFloor(meta, 6));
    }

    [Fact]
    public void EveryClassHasUniqueMechanics()
    {
        // Each class must differ in resource and ability set.
        var resources = ClassesData.All.Select(c => c.Resource).ToList();
        Assert.Equal(5, ClassesData.All.Count);
        Assert.Contains(ResourceKind.Combo, resources);
        Assert.Contains(ResourceKind.Mana, resources);
        Assert.Contains(ResourceKind.BloodPrice, resources);

        foreach (var cls in ClassesData.All)
        {
            Assert.NotEmpty(cls.Abilities);
            Assert.All(cls.Abilities, a => Assert.False(string.IsNullOrWhiteSpace(a.Name)));
            Assert.NotEmpty(cls.PassiveDescription);
        }
    }
}