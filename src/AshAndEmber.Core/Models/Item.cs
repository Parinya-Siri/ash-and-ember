namespace AshAndEmber.Core;

public sealed class Item
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public ItemKind Kind { get; set; }
    public Rarity Rarity { get; set; }
    public int Value { get; set; }
    public bool Cursed { get; set; }
    public Dictionary<StatMod, int> Mods { get; set; } = new();
    public AffixKind Affix { get; set; }
    public ConsumableKind? Consumable { get; set; }
    public int Power { get; set; }

    public string ShortSummary()
    {
        var parts = new List<string>();
        if (Mods.TryGetValue(StatMod.Attack, out var atk)) parts.Add($"+{atk} ATK");
        if (Mods.TryGetValue(StatMod.Defense, out var def)) parts.Add($"+{def} DEF");
        if (Mods.TryGetValue(StatMod.MaxHp, out var hp)) parts.Add($"+{hp} HP");
        if (Mods.TryGetValue(StatMod.CritChance, out var crit)) parts.Add($"+{crit}% CRIT");
        if (Affix != AffixKind.None) parts.Add(AffixDisplayName());
        if (Cursed) parts.Add("CURSED");
        // b7f62e F-03: consumables must be evaluable before purchase/use —
        // the effect text was invisible in shop stock and inventory listings.
        if (Consumable is not null) parts.Add(ConsumableEffect());
        return parts.Count == 0 ? "no enchantment" : string.Join(", ", parts);
    }

    /// <summary>One-line effect text for consumables, shown wherever the item is
    /// listed (shop stock, inventory, examine). b7f62e F-03.</summary>
    public string ConsumableEffect() => Consumable switch
    {
        ConsumableKind.HealingPotion => $"Heals {Power} HP",
        ConsumableKind.GreaterHealing => $"Heals {Power} HP",
        ConsumableKind.StrengthElixir => $"+{Power} ATK for this run",
        ConsumableKind.Curseling => "Removes one curse from equipped gear",
        ConsumableKind.TeleportScroll => "Descends to the next floor immediately",
        ConsumableKind.RegenDraught => $"Regen x{Power} for {Power} rounds",
        _ => "",
    };

    public static string AffixDisplayName(AffixKind kind) => kind switch
    {
        AffixKind.Cinders => "of Cinders (attacks apply Burn)",
        AffixKind.Venom => "of Venom (attacks apply Poison)",
        AffixKind.Leech => "of the Leech (+1 HP on kill)",
        AffixKind.Aegis => "of the Aegis (+1 block on Defend)",
        _ => "",
    };

    public string AffixDisplayName() => AffixDisplayName(Affix);
}