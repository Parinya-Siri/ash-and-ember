namespace AshenDepths.Core;

/// <summary>
/// A floor omen: one random twist per regular floor (1-4), rolled at generation.
/// Each omen trades danger for reward so no two floors play the same way.
/// Effects are baked into the generated floor (enemy scaling, room density,
/// loot quality, shrine/chest counts) — no runtime combat changes.
/// </summary>
public sealed class OmenDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
}

public static class OmensData
{
    public static readonly List<OmenDef> All = new()
    {
        new()
        {
            Id = "bloodmoon", Name = "Blood Moon",
            Description = "The moon bleeds above the stairwell. Enemies here are stronger (+10% HP and ATK) — but there is one extra loot cache.",
        },
        new()
        {
            Id = "emberbloom", Name = "Ember Bloom",
            Description = "Embers bloom like flowers in the dark. Loot is generated as if one floor deeper, and a merchant always waits here — but monster rooms are denser (70%).",
        },
        new()
        {
            Id = "quietdeep", Name = "Quiet Deep",
            Description = "The Depths hold their breath. Enemies are weaker (-10% HP and ATK) and monster rooms are sparse (35%) — but no trapped chests lie here.",
        },
        new()
        {
            Id = "shrineflood", Name = "The Shrines Wake",
            Description = "Shrine-light flickers from every corner. This floor holds 2-3 shrines — but monster rooms are denser (65%).",
        },
    };

    public static OmenDef Get(string id) => All.FirstOrDefault(o => o.Id == id) ?? All[0];
}
