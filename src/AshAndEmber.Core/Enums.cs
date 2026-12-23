namespace AshAndEmber.Core;

/// <summary>Output line kinds used by the CLI to apply subtle coloring.</summary>
public enum LineKind
{
    Normal,
    Flavor,
    Damage,
    Heal,
    Warning,
    Info,
    Reward,
    Error,
    Combat,
}

public sealed record Line(string Text, LineKind Kind = LineKind.Normal);

public enum Direction
{
    North,
    South,
    East,
    West,
}

public enum RoomContentType
{
    Entrance,
    Empty,
    Monsters,
    Loot,
    Shrine,
    Merchant,
    Lore,
    TrappedChest,
    Stairs,
    BossArena,
    Lair, // mini-boss home, floors 3-4 (appended last: saves serialize enums by name)
}

public enum AiTemplate
{
    Aggressive,
    Defensive,
    Caster,
    Skirmisher,
    Summoner,
    Boss,
}

public enum ItemKind
{
    Weapon,
    Armor,
    Trinket,
    Consumable,
}

public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Cursed,
}

public enum StatMod
{
    Attack,
    Defense,
    MaxHp,
    CritChance,
}

public enum AffixKind
{
    None,
    Cinders, // attacks apply Burn
    Venom,   // attacks apply Poison
    Leech,   // +1 HP on kill
    Aegis,   // +1 block on Defend
}

public enum ConsumableKind
{
    HealingPotion,
    GreaterHealing,
    StrengthElixir,
    Curseling,
    TeleportScroll,
    RegenDraught,
}

public enum ResourceKind
{
    None,
    Combo,
    Mana,
    BloodPrice,
}

public enum AbilityEffectKind
{
    Damage,
    DamageWithStatus,
    Heal,
    HealAndDamage,
    Block,
    SummonSkeleton,
    Veil,
    DamageAll, // wide arc: hits every living enemy (Crimson Cascade)
}

public enum StatusKind
{
    Poison,
    Burn,
    Stun,
    Weaken,
    Vulnerable,
    Regen,
    Enrage,
    Taunt,
    Veil, // dodge charges (Smoke Veil)
}

public enum RunContext
{
    Dungeon,
    Combat,
    Shop,
    Shrine,
}