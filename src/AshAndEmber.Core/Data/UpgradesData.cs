namespace AshAndEmber.Core;

public sealed class UpgradeDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public int[] Costs { get; init; } = Array.Empty<int>();

    public int MaxRank => Costs.Length;

    public int CurrentRank(MetaState meta) => meta.Rank(Id);

    public bool IsMaxed(MetaState meta) => CurrentRank(meta) >= MaxRank;

    public int NextCost(MetaState meta) => IsMaxed(meta) ? -1 : Costs[CurrentRank(meta)];
}

/// <summary>Permanent Sanctum upgrades bought with Embers between runs.</summary>
public static class UpgradesData
{
    public static readonly UpgradeDef Vigor = new()
    {
        Id = "vigor", Name = "Vigor",
        Description = "+4 max HP per rank.",
        Costs = new[] { 8, 18, 28, 40, 54, 70, 88, 110 },
    };

    public static readonly UpgradeDef Might = new()
    {
        Id = "might", Name = "Might",
        Description = "+1 ATK per rank (+1 bonus ATK at rank 4).",
        Costs = new[] { 10, 20, 30, 42, 56, 72, 90, 112 },
    };

    public static readonly UpgradeDef Ward = new()
    {
        Id = "ward", Name = "Ward",
        Description = "+1 DEF per rank.",
        Costs = new[] { 10, 20, 30, 44, 60, 80 },
    };

    public static readonly UpgradeDef Fortune = new()
    {
        Id = "fortune", Name = "Fortune",
        Description = "+2% crit chance and +5% gold gained per rank.",
        Costs = new[] { 12, 25, 40, 60, 85 },
    };

    public static readonly UpgradeDef Alchemy = new()
    {
        Id = "alchemy", Name = "Alchemy",
        Description = "Healing potions are 25% more potent per rank.",
        Costs = new[] { 15, 35, 55 },
    };

    public static readonly UpgradeDef Attunement = new()
    {
        Id = "attunement", Name = "Ember Attunement",
        Description = "+10% Embers earned per run per rank.",
        Costs = new[] { 20, 45, 70, 100 },
    };

    public static readonly UpgradeDef HeadStart = new()
    {
        Id = "headstart", Name = "Head Start",
        Description = "Begin each run with an extra Healing Potion.",
        Costs = new[] { 30 },
    };

    public static readonly List<UpgradeDef> All = new() { Vigor, Might, Ward, Fortune, Alchemy, Attunement, HeadStart };

    public static UpgradeDef? Get(string nameOrId)
    {
        if (string.IsNullOrWhiteSpace(nameOrId)) return null;
        return All.FirstOrDefault(u =>
                u.Id.Equals(nameOrId, StringComparison.OrdinalIgnoreCase) ||
                u.Name.Equals(nameOrId, StringComparison.OrdinalIgnoreCase))
            ?? All.FirstOrDefault(u =>
                u.Id.StartsWith(nameOrId, StringComparison.OrdinalIgnoreCase) ||
                u.Name.StartsWith(nameOrId, StringComparison.OrdinalIgnoreCase) ||
                u.Name.Contains(nameOrId, StringComparison.OrdinalIgnoreCase)); // e.g. "ember" → Ember Attunement
    }
}