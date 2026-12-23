namespace AshAndEmber.Core;

/// <summary>Static class definitions. Each class has a distinct resource and mechanic.</summary>
public static class ClassesData
{
    public static readonly ClassDef Ironclad = new()
    {
        Id = "ironclad",
        Name = "Ironclad",
        Description = "A veteran of the Ashen Wars. Heavy armor, heavier resolve.",
        PassiveDescription = "Unshakeable: Defend grants +2 block.",
        UnlockCost = 0,
        BaseHp = 34,
        BaseAttack = 5,
        BaseDefense = 2,
        CritChance = 5,
        Resource = ResourceKind.None,
        DefendBlockBonus = 2,
        Abilities = new()
        {
            new AbilityDef
            {
                Id = "rally",
                Name = "Rally",
                Description = "Catch your breath and mend wounds. Heal 20% of max HP. Cooldown 3 rounds.",
                Effect = AbilityEffectKind.Heal,
                HealPercentMaxHp = 0.20,
                Cooldown = 3,
            },
            new AbilityDef
            {
                Id = "hammertoss",
                Name = "Hammer Toss",
                Description = "Hurl your warhammer. Damage x1.35 and Weaken the enemy (-30% ATK) for its next action. Cooldown 2 rounds.",
                Effect = AbilityEffectKind.DamageWithStatus,
                Multiplier = 1.35,
                ApplyStatus = StatusKind.Weaken,
                StatusStacks = 1,
                StatusDuration = 1,
                Cooldown = 2,
            },
            new AbilityDef
            {
                Id = "shieldbash",
                Name = "Shield Bash",
                Description = "Smash a shield into one enemy. Damage x1.2, Stun it for 1 turn, and gain 4 Block. Cooldown 3 rounds.",
                Effect = AbilityEffectKind.DamageWithStatus,
                Multiplier = 1.2,
                ApplyStatus = StatusKind.Stun,
                StatusStacks = 1,
                StatusDuration = 1,
                BlockAmount = 4,
                Cooldown = 3,
            },
        },
    };

    public static readonly ClassDef Sytheblade = new()
    {
        Id = "sytheblade",
        Name = "Sytheblade",
        Description = "A killer for hire who counts every cut. Fragile, fast, lethal.",
        PassiveDescription = "Killer's Rhythm: basic attacks build Combo (+1, max 5).",
        UnlockCost = 75,
        BaseHp = 24,
        BaseAttack = 6,
        BaseDefense = 1,
        CritChance = 10,
        Resource = ResourceKind.Combo,
        Abilities = new()
        {
            new AbilityDef
            {
                Id = "finisher",
                Name = "Finisher",
                Description = "Spend ALL Combo. Damage x(0.8 + 0.5 per Combo spent). Requires 2+ Combo.",
                Effect = AbilityEffectKind.Damage,
                Multiplier = 0.8, // base; scaled by combo at runtime
                MinCombo = 2,
                ConsumeAllCombo = true,
            },
            new AbilityDef
            {
                Id = "smokeveil",
                Name = "Smoke Veil",
                Description = "Costs 2 Combo. Vanish into smoke: dodge the next 2 attacks.",
                Effect = AbilityEffectKind.Veil,
                ComboCost = 2,
            },
        },
    };

    public static readonly ClassDef Embermage = new()
    {
        Id = "embermage",
        Name = "Embermage",
        Description = "A burnt-out pyromancer trading sanity for fire. Weak body, mighty ceiling.",
        PassiveDescription = "Kindled Mana: regain +1 Mana each round (max 6).",
        UnlockCost = 200,
        BaseHp = 22,
        BaseAttack = 4,
        BaseDefense = 1,
        CritChance = 5,
        Resource = ResourceKind.Mana,
        ManaMax = 6,
        Abilities = new()
        {
            new AbilityDef
            {
                Id = "firebolt",
                Name = "Fire Bolt",
                Description = "2 Mana. Damage x1.6 and apply Burn (3 stacks, 2 turns).",
                Effect = AbilityEffectKind.DamageWithStatus,
                ManaCost = 2,
                Multiplier = 1.6,
                ApplyStatus = StatusKind.Burn,
                StatusStacks = 3,
                StatusDuration = 2,
            },
            new AbilityDef
            {
                Id = "cinderarmor",
                Name = "Cinder Armor",
                Description = "1 Mana. Wreath yourself in embers. Gain 8 Block (+2 per floor).",
                Effect = AbilityEffectKind.Block,
                ManaCost = 1,
                BlockAmount = 8,
            },
            new AbilityDef
            {
                Id = "siphon",
                Name = "Siphon Life",
                Description = "3 Mana. Damage x1.25 and heal for the damage dealt.",
                Effect = AbilityEffectKind.HealAndDamage,
                ManaCost = 3,
                Multiplier = 1.25,
            },
        },
    };

    public static readonly ClassDef BoneShepherd = new()
    {
        Id = "boneshepherd",
        Name = "Bone Shepherd",
        Description = "A grave-talker who pays the dead in blood. Their bones fight for you.",
        PassiveDescription = "Grave Tithe: all abilities are paid for in HP. Max 2 skeletons at once.",
        UnlockCost = 325,
        BaseHp = 28,
        BaseAttack = 5,
        BaseDefense = 1,
        CritChance = 5,
        Resource = ResourceKind.BloodPrice,
        Abilities = new()
        {
            new AbilityDef
            {
                Id = "bonespear",
                Name = "Bone Spear",
                Description = "Costs 4 HP. Hurl a javelin of bone. Damage x1.5.",
                Effect = AbilityEffectKind.Damage,
                HpCost = 4,
                Multiplier = 1.5,
            },
            new AbilityDef
            {
                Id = "summon",
                Name = "Summon Skeleton",
                Description = "Costs 6 HP. Raise a skeleton ally that draws enemy attacks (Taunt).",
                Effect = AbilityEffectKind.SummonSkeleton,
                HpCost = 6,
            },
            new AbilityDef
            {
                Id = "drainlife",
                Name = "Drain Life",
                Description = "Costs 5 HP. Damage x1.25 and heal for the damage dealt.",
                Effect = AbilityEffectKind.HealAndDamage,
                HpCost = 5,
                Multiplier = 1.25,
            },
        },
    };

    public static readonly ClassDef Hexblade = new()
    {
        Id = "hexblade",
        Name = "Hexblade",
        Description = "A warlock bound to a blood pact. Every strike costs blood; every strike hits like a siege.",
        PassiveDescription = "Blood Price: melee attacks cost 1 HP and deal +35% damage.",
        UnlockCost = 500,
        BaseHp = 30,
        BaseAttack = 6,
        BaseDefense = 1,
        CritChance = 8,
        Resource = ResourceKind.BloodPrice,
        Abilities = new()
        {
            new AbilityDef
            {
                Id = "sanguine",
                Name = "Sanguine Circle",
                Description = "Cost HALF your max HP. Damage x2.8 and apply Vulnerable (2 stacks, 2 turns).",
                Effect = AbilityEffectKind.DamageWithStatus,
                HpCost = -1, // sentinel: half max HP, resolved at runtime
                Multiplier = 2.8,
                ApplyStatus = StatusKind.Vulnerable,
                StatusStacks = 2,
                StatusDuration = 2,
            },
            new AbilityDef
            {
                Id = "cascade",
                Name = "Crimson Cascade",
                Description = "Costs 3 HP. A wide arc of spilled blood: damage x1.1 to ALL enemies. Cooldown 2 rounds.",
                Effect = AbilityEffectKind.DamageAll,
                HpCost = 3,
                Multiplier = 1.1,
                Cooldown = 2,
            },
        },
    };

    public static readonly List<ClassDef> All = new() { Ironclad, Sytheblade, Embermage, BoneShepherd, Hexblade };

    // Defensive fallback: an unknown class id (legacy save) resolves to Ironclad.
    public static ClassDef Get(string id) => All.FirstOrDefault(c => c.Id == id) ?? Ironclad;
}