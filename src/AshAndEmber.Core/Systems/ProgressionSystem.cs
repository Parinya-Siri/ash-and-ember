namespace AshAndEmber.Core;

/// <summary>Meta-progression math: Ember payouts, upgrade purchases, class unlocks, depth gating.</summary>
public static class ProgressionSystem
{
    /// <summary>
    /// Embers earned at run end: depth reached + kills + boss damage, plus a victory bonus,
    /// scaled by Ember Attunement.
    /// </summary>
    public static int ComputeEmbers(RunState run, MetaState meta)
    {
        // Depth pays a little more than before: a run that fights its way down
        // should visibly fund the next one, not drip-feed a single rank.
        var baseEmbers = 7 * run.Floor + run.Kills + run.DamageToBoss / 10;
        if (run.Victory) baseEmbers += 150;
        var attunement = 1.0 + 0.10 * meta.Rank(UpgradesData.Attunement.Id);
        var ngPlus = 1.0 + 0.25 * run.NgPlus; // deeper cycles pay more for harder fights
        return Math.Max(1, (int)Math.Round(baseEmbers * attunement * ngPlus * 1.3));
    }

    public static bool CanBuyUpgrade(UpgradeDef upgrade, MetaState meta)
    {
        if (upgrade.IsMaxed(meta)) return false;
        return meta.Embers >= upgrade.NextCost(meta);
    }

    public static bool BuyUpgrade(UpgradeDef upgrade, MetaState meta)
    {
        if (!CanBuyUpgrade(upgrade, meta)) return false;
        meta.Embers -= upgrade.NextCost(meta);
        meta.UpgradeRanks[upgrade.Id] = meta.Rank(upgrade.Id) + 1;
        return true;
    }

    public static bool CanUnlock(ClassDef cls, MetaState meta)
    {
        if (meta.UnlockedClasses.Contains(cls.Id)) return false;
        return meta.Embers >= cls.UnlockCost;
    }

    public static bool UnlockClass(ClassDef cls, MetaState meta)
    {
        if (!CanUnlock(cls, meta)) return false;
        meta.Embers -= cls.UnlockCost;
        meta.UnlockedClasses.Add(cls.Id);
        return true;
    }

    /// <summary>Deeper run starts unlock as the player proves themselves.</summary>
    public static bool CanStartFloor(MetaState meta, int floor) => floor switch
    {
        <= 1 => true,
        2 => meta.Stats.BestDepth >= 3,
        3 => meta.Stats.BestDepth >= 4,
        _ => false,
    };

    public static string StartFloorRequirement(int floor) => floor switch
    {
        2 => "Requires reaching floor 3 in a previous run.",
        3 => "Requires reaching floor 4 in a previous run.",
        _ => "That descent does not exist.",
    };
}