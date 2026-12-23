namespace AshAndEmber.Core;

public sealed class ShrineChoiceDef
{
    public string Text { get; init; } = "";
    public string ResultText { get; init; } = "";
}

public sealed class ShrineDef
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public List<ShrineChoiceDef> Choices { get; init; } = new();
}

/// <summary>Shrine event definitions. Resolution logic lives in RunController.</summary>
public static class ShrinesData
{
    public static readonly ShrineDef BloodShrine = new()
    {
        Id = "blood",
        Title = "Shrine of Old Blood",
        Description = "A basalt slab stained black at the top. It is thirsty.",
        Choices = new()
        {
            new ShrineChoiceDef { Text = "Offer blood (-8 HP): +1 ATK for this run", ResultText = "" },
            new ShrineChoiceDef { Text = "Pray: 50% chance of +5 max HP", ResultText = "" },
            new ShrineChoiceDef { Text = "Step away", ResultText = "" },
        },
    };

    public static readonly ShrineDef GildedShrine = new()
    {
        Id = "gilded",
        Title = "Gilded Shrine",
        Description = "A shrine wrapped in offering-ribbons long since rotted. Something glitters inside.",
        Choices = new()
        {
            new ShrineChoiceDef { Text = "Offer gold (-20): a random blessing", ResultText = "" },
            new ShrineChoiceDef { Text = "Scrape for coin: 50% +25 gold, 50% a trap (-5 HP)", ResultText = "" },
            new ShrineChoiceDef { Text = "Step away", ResultText = "" },
        },
    };

    public static readonly ShrineDef PitIdol = new()
    {
        Id = "idol",
        Title = "Idol of the Pit",
        Description = "A crooked wooden idol wearing a collar of broken chains. It wants to be taken.",
        Choices = new()
        {
            new ShrineChoiceDef { Text = "Accept the offering (take the revealed cursed item)", ResultText = "" },
            new ShrineChoiceDef { Text = "Smash it (+20 gold)", ResultText = "" },
            new ShrineChoiceDef { Text = "Step away", ResultText = "" },
        },
    };

    public static readonly ShrineDef NamelessShrine = new()
    {
        Id = "nameless",
        Title = "Nameless Shrine",
        Description = "No god, no name, no prayer left. Just a stone that listens.",
        Choices = new()
        {
            new ShrineChoiceDef { Text = "Gamble (-10 gold): 50% chance of +40 gold", ResultText = "" },
            new ShrineChoiceDef { Text = "Whisper a secret: heal 8 HP", ResultText = "" },
            new ShrineChoiceDef { Text = "Step away", ResultText = "" },
        },
    };

    public static readonly List<ShrineDef> All = new() { BloodShrine, GildedShrine, PitIdol, NamelessShrine };

    public static ShrineDef Get(string id) => All.FirstOrDefault(s => s.Id == id) ?? BloodShrine;
}