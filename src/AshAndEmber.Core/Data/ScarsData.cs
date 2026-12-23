namespace AshAndEmber.Core;

/// <summary>An NG+ run-start twist: the Depths remember your past victories and
/// open each cycle differently — a drawback with compensation, on top of the
/// usual random boon. Cycles map onto the table in order and repeat.</summary>
public sealed class ScarDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
}

public static class ScarsData
{
    public static readonly List<ScarDef> All = new()
    {
        new() { Id = "bloodied", Name = "Bloodied Opening",
            Description = "You begin at 60% HP — the Depths remember your last death. +2 ATK and +20 gold for the trouble." },
        new() { Id = "cursedinheritance", Name = "Cursed Inheritance",
            Description = "Something you carried down surfaces in your pack: a random cursed item. +15 gold to compensate." },
        new() { Id = "emberdebt", Name = "Ember Debt",
            Description = "+2 ATK and +1 DEF — bought with every coin you carried in. You start with 0 gold." },
    };

    /// <summary>The scar for a given NG+ cycle (1-based). Null on NG+0.</summary>
    public static ScarDef? ForCycle(int ngPlus) =>
        ngPlus >= 1 ? All[(ngPlus - 1) % All.Count] : null;

    public static ScarDef Get(string id) => All.FirstOrDefault(s => s.Id == id) ?? All[0];
}
