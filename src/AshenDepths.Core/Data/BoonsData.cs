namespace AshenDepths.Core;

/// <summary>A run-start boon: one random blessing per descent, so no two runs open the same way.
/// Effects are baked into the run's starting stats/inventory by RunController.BuildNewRun.</summary>
public sealed class BoonDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
}

public static class BoonsData
{
    public static readonly List<BoonDef> All = new()
    {
        new() { Id = "warbanner", Name = "War Banner", Description = "+1 ATK this run." },
        new() { Id = "ironhide", Name = "Iron Hide", Description = "+1 DEF this run." },
        new() { Id = "emberflask", Name = "Ember Flask", Description = "Begin with an extra Healing Potion." },
        new() { Id = "keeneye", Name = "Keen Eye", Description = "+4% crit chance this run." },
    };

    public static BoonDef Get(string id) => All.FirstOrDefault(b => b.Id == id) ?? All[0];
}
