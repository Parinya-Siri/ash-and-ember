namespace AshAndEmber.Core;

/// <summary>Loot generation: gear by floor depth, merchant stock, gold drops.</summary>
public static class LootSystem
{
    /// <summary>Gold premium for an affixed item: affixes are real power
    /// (Burn/Poison/Leech/Aegis), so they must cost more and sell for more.</summary>
    public const int AffixPremium = 20;

    private static readonly AffixKind[] AffixPool =
    {
        AffixKind.Cinders, AffixKind.Venom, AffixKind.Leech, AffixKind.Aegis,
    };

    public static Item GenerateItem(int floor, Rng rng, ItemKind? forcedKind = null)
    {
        var kind = forcedKind ?? PickKind(rng);
        var rarity = RollRarity(floor, rng);

        // Stat budget by rarity, scaled slightly by floor.
        var bonus = floor >= 4 ? 1 : 0;
        var atk = rarity switch
        {
            Rarity.Common => rng.NextInt(1, 2) + bonus,
            Rarity.Uncommon => rng.NextInt(2, 3) + bonus,
            _ => rng.NextInt(3, 5) + bonus,
        };
        var def = rarity switch
        {
            Rarity.Common => rng.NextInt(0, 1),
            Rarity.Uncommon => 1,
            _ => rng.NextInt(1, 2),
        };
        var hp = rarity switch
        {
            Rarity.Common => rng.NextInt(0, 4),
            Rarity.Uncommon => rng.NextInt(3, 8),
            _ => rng.NextInt(6, 12),
        };
        var crit = rarity == Rarity.Rare && rng.Chance(50) ? rng.NextInt(3, 6) : 0;
        var affix = rarity == Rarity.Common || rng.Chance(60) ? AffixKind.None : rng.Pick(AffixPool.ToList());

        switch (kind)
        {
            case ItemKind.Weapon:
            {
                var item = ItemsData.MakeWeapon(rng.Pick(ItemsData.WeaponNames.ToList()), atk, rarity, affix);
                if (crit > 0) item.Mods[StatMod.CritChance] = crit;
                if (affix != AffixKind.None) item.Value += AffixPremium;
                return item;
            }
            case ItemKind.Armor:
            {
                // Never generate completely inert armor.
                if (def == 0 && hp == 0) hp = 2;
                var item = ItemsData.MakeArmor(rng.Pick(ItemsData.ArmorNames.ToList()), def, hp, rarity, affix);
                if (crit > 0) item.Mods[StatMod.CritChance] = crit;
                if (affix != AffixKind.None) item.Value += AffixPremium;
                return item;
            }
            default:
            {
                var mods = new Dictionary<StatMod, int>();
                if (atk > 0) mods[StatMod.Attack] = atk;
                if (def > 0) mods[StatMod.Defense] = def;
                if (hp > 0) mods[StatMod.MaxHp] = hp;
                if (crit > 0) mods[StatMod.CritChance] = crit;
                if (mods.Count == 0) mods[StatMod.MaxHp] = 2;
                var item = ItemsData.MakeTrinket(rng.Pick(ItemsData.TrinketNames.ToList()), mods, rarity, affix);
                item.Value = 20 + atk * 6 + def * 8 + hp * 2 + crit * 4;
                if (affix != AffixKind.None) item.Value += AffixPremium;
                return item;
            }
        }
    }

    private static ItemKind PickKind(Rng rng)
    {
        var roll = rng.NextInt(1, 100);
        if (roll <= 40) return ItemKind.Weapon;
        if (roll <= 75) return ItemKind.Armor;
        return ItemKind.Trinket;
    }

    private static Rarity RollRarity(int floor, Rng rng)
    {
        var roll = rng.NextInt(1, 100);
        var rareChance = 5 + floor * 2;        // 7% on floor 1, 13% on floor 4
        var uncommonChance = 30 + floor * 3;
        if (roll <= rareChance) return Rarity.Rare;
        if (roll <= rareChance + uncommonChance) return Rarity.Uncommon;
        return Rarity.Common;
    }

    /// <summary>A loot cache: 1-2 items plus gold.</summary>
    public static List<Item> CachedLoot(int floor, Rng rng)
    {
        var loot = new List<Item>();
        var count = rng.Chance(40) ? 2 : 1;
        for (var i = 0; i < count; i++) loot.Add(GenerateItem(floor, rng));
        if (rng.Chance(35)) loot.Add(ItemsData.HealingPotion());
        return loot;
    }

    /// <summary>Merchant inventory: potions, decent gear, utility.</summary>
    public static List<Item> MerchantStock(int floor, Rng rng)
    {
        var stock = new List<Item>
        {
            ItemsData.HealingPotion(),
            rng.Chance(50) ? ItemsData.GreaterHealingPotion() : ItemsData.HealingPotion(),
            ItemsData.DraughtOfDew(),
            GenerateItem(floor + 1, rng, ItemKind.Weapon),
            GenerateItem(floor + 1, rng, ItemKind.Armor),
            ItemsData.Curseling(),
            rng.Chance(60) ? ItemsData.TeleportScroll() : ItemsData.StrengthElixir(),
        };
        // Price floor: every merchant item is worth at least 15 gold, so even
        // the cheapest stock sells for 7+ and nothing rings the register at 0.
        foreach (var item in stock) item.Value = Math.Max(15, item.Value);
        return stock;
    }

    public static int EnemyGold(int floor, Rng rng) => rng.NextInt(3, 7) + floor * 2;

    public static bool RollDrop(int floor, Rng rng) => rng.Chance(23 + floor * 3);
}