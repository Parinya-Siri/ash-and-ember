namespace AshAndEmber.Core;

/// <summary>Item templates, starting gear, consumables, and cursed items.</summary>
public static class ItemsData
{
    public static readonly string[] WeaponNames =
    {
        "Rusted Shortsword", "Iron Mace", "Notched Cleaver", "Ashwood Club", "Bent Spear",
        "Hooksword", "Widow's Axe", "Duskbow", "Flanged Mace", "Serrated Dagger",
    };

    public static readonly string[] ArmorNames =
    {
        "Leather Jerkin", "Chain Shirt", "Bone Plate", "Ashen Cloak", "Padded Tunic",
        "Rusted Hauberk", "Grave-Worn Shroud", "Studded Leather", "Iron Buckler", "Pilgrim's Robes",
    };

    public static readonly string[] TrinketNames =
    {
        "Bronze Ring", "Hex Charm", "Bone Totem", "Ember Pendant", "Cracked Talisman",
        "Wax-Sealed Locket", "Rat-Fur Bracelet", "Saint's Phalanx", "Obsidian Bead", "Iron Locket",
    };

    public static readonly string[] CursedNames =
    {
        "Gravewhisper", "Bloodiron Edge", "Thornmail Cuirass", "Leaching Band", "Martyr's Crown",
    };

    public static Item MakeWeapon(string name, int attack, Rarity rarity = Rarity.Common, AffixKind affix = AffixKind.None, int value = 0) => new()
    {
        Name = name,
        Description = "A weapon. It ends arguments.",
        Kind = ItemKind.Weapon,
        Rarity = rarity,
        Value = value > 0 ? value : 15 + attack * 8,
        Affix = affix,
        Mods = new Dictionary<StatMod, int> { [StatMod.Attack] = attack },
    };

    public static Item MakeArmor(string name, int defense, int hp = 0, Rarity rarity = Rarity.Common, AffixKind affix = AffixKind.None, int value = 0)
    {
        var mods = new Dictionary<StatMod, int>();
        if (defense != 0) mods[StatMod.Defense] = defense;
        if (hp != 0) mods[StatMod.MaxHp] = hp;
        return new Item
        {
            Name = name,
            Description = "Armor. It keeps the dungeon's teeth out.",
            Kind = ItemKind.Armor,
            Rarity = rarity,
            Value = value > 0 ? value : 15 + defense * 10 + hp * 2,
            Affix = affix,
            Mods = mods,
        };
    }

    public static Item MakeTrinket(string name, Dictionary<StatMod, int> mods, Rarity rarity = Rarity.Common, AffixKind affix = AffixKind.None, int value = 0) => new()
    {
        Name = name,
        Description = "A trinket. It hums faintly around the edges.",
        Kind = ItemKind.Trinket,
        Rarity = rarity,
        Value = value > 0 ? value : 25,
        Affix = affix,
        Mods = mods,
    };

    public static Item MakeConsumable(ConsumableKind kind, int power, string name, string description, int value) => new()
    {
        Name = name,
        Description = description,
        Kind = ItemKind.Consumable,
        Rarity = Rarity.Common,
        Value = value,
        Consumable = kind,
        Power = power,
    };

    public static Item HealingPotion(int power = 12) =>
        MakeConsumable(ConsumableKind.HealingPotion, power, "Healing Potion",
            "Bitter red. Tastes like copper and regret. Restores HP.", 20);

    public static Item GreaterHealingPotion(int power = 26) =>
        MakeConsumable(ConsumableKind.GreaterHealing, power, "Greater Healing Potion",
            "Bright gold and humming. Restores a lot of HP.", 45);

    public static Item StrengthElixir() =>
        MakeConsumable(ConsumableKind.StrengthElixir, 2, "Strength Elixir",
            "Molten muscle in a bottle. Permanently +2 ATK for this run.", 35);

    public static Item Curseling() =>
        MakeConsumable(ConsumableKind.Curseling, 0, "Curseling",
            "A tiny iron hook on a chain. Removes the curse from one equipped item.", 30);

    public static Item TeleportScroll() =>
        MakeConsumable(ConsumableKind.TeleportScroll, 0, "Teleport Scroll",
            "Step into the fold of space. Descend to the next floor immediately. Useless on the boss floor.", 25);

    public static Item DraughtOfDew() =>
        MakeConsumable(ConsumableKind.RegenDraught, 3, "Draught of Dew",
            "Mist that mends. Regen x3 for 3 rounds: heals 3 HP at the end of each round.", 18);

    /// <summary>Starting gear per class. Equipped immediately at run start.</summary>
    public static (Item Weapon, Item Armor) StartingGear(string classId) => classId switch
    {
        "sytheblade" => (
            MakeWeapon("Sacrificial Daggers", 1),
            MakeArmor("Shadowcloak", 0, hp: 3)),
        "embermage" => (
            MakeWeapon("Charred Staff", 1),
            MakeArmor("Pilgrim's Robes", 0, hp: 2)),
        "boneshepherd" => (
            MakeWeapon("Bone Cleaver", 1),
            MakeArmor("Grave-Worn Shroud", 0, hp: 2)),
        "hexblade" => (
            MakeWeapon("The Hexblade", 2),
            MakeArmor("Ashen Wraps", 0, hp: 2)),
        _ => ( // ironclad
            MakeWeapon("Soldier's Shortsword", 1),
            MakeArmor("Soldier's Chainshirt", 1)),
    };

    /// <summary>A cursed item: strong stats, real drawback. Deeper idols offer
    /// sharper curses: Gravewhisper's ATK grows on floor 3+ (playtest 2026-12-23:
    /// a flat +4 ATK was a floor-1 power spike).</summary>
    public static Item MakeCursed(Rng rng, int floor = 1)
    {
        var pick = rng.NextInt(0, CursedNames.Length - 1);
        Item item = pick switch
        {
            0 => MakeTrinket("Gravewhisper",
                new Dictionary<StatMod, int> { [StatMod.Attack] = floor >= 3 ? 4 : 3, [StatMod.MaxHp] = -6 },
                Rarity.Cursed, value: 40),
            1 => MakeWeapon("Bloodiron Edge", 3, Rarity.Cursed, value: 40).Also(it => it.Mods[StatMod.Defense] = -1),
            2 => MakeArmor("Thornmail Cuirass", 0, 0, Rarity.Cursed)
                .Also(it =>
                {
                    it.Mods[StatMod.Attack] = 2;
                    it.Mods[StatMod.MaxHp] = -4;
                }),
            3 => MakeTrinket("Leaching Band",
                new Dictionary<StatMod, int> { [StatMod.Attack] = 2, [StatMod.Defense] = 1, [StatMod.MaxHp] = -5 },
                Rarity.Cursed, value: 40),
            _ => MakeTrinket("Martyr's Crown",
                new Dictionary<StatMod, int> { [StatMod.Attack] = 3, [StatMod.CritChance] = 8, [StatMod.MaxHp] = -4 },
                Rarity.Cursed, value: 45),
        };
        item.Cursed = true;
        item.Description = "It gives far more than it takes. That is the curse.";
        return item;
    }
}

internal static class ItemExtensions
{
    public static T Also<T>(this T item, Action<T> action)
    {
        action(item);
        return item;
    }
}