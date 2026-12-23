namespace AshAndEmber.Core;

/// <summary>Static enemy definitions, scaled at spawn time by floor depth.</summary>
public static class EnemiesData
{
    public static readonly List<EnemyDef> All = new()
    {
        // ---- Floor 1-2 vermin and walkers ----
        new EnemyDef
        {
            Id = "rotrad", Name = "Rot Rat",
            Description = "A rat the size of a dog, its fur falling out in ash-gray clumps.",
            BaseHp = 8, BaseAttack = 3, BaseDefense = 0, CritChance = 0,
            MinFloor = 1, MaxFloor = 2, Ai = AiTemplate.Aggressive, EvasionChance = 10,
        },
        new EnemyDef
        {
            Id = "caveleech", Name = "Cave Leech",
            Description = "A pulsing leech the color of old bruises. Its bite carries plague.",
            BaseHp = 10, BaseAttack = 3, BaseDefense = 0, CritChance = 0,
            MinFloor = 1, MaxFloor = 2, Ai = AiTemplate.Aggressive,
            OnHitStatus = StatusKind.Poison, OnHitChance = 40, OnHitStacks = 1, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "ghoul", Name = "Ghoul",
            Description = "A grasping corpse-thing that moves like broken marionette.",
            BaseHp = 14, BaseAttack = 4, BaseDefense = 1, CritChance = 5,
            MinFloor = 1, MaxFloor = 3, Ai = AiTemplate.Aggressive,
        },
        new EnemyDef
        {
            Id = "cultist", Name = "Cultist Acolyte",
            Description = "A robed zealot muttering prayers to something that answers in kind.",
            BaseHp = 11, BaseAttack = 4, BaseDefense = 0, CritChance = 5,
            MinFloor = 1, MaxFloor = 3, Ai = AiTemplate.Caster,
            OpenerStatus = StatusKind.Weaken, OpenerStacks = 1, OpenerDuration = 2,
            OnHitStatus = StatusKind.Poison, OnHitChance = 25, OnHitStacks = 1, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "skelethon", Name = "Bleak Skeleton",
            Description = "Dry bones bound in cold will. It raises a shield of ribs.",
            BaseHp = 12, BaseAttack = 4, BaseDefense = 2, CritChance = 0,
            MinFloor = 1, MaxFloor = 3, Ai = AiTemplate.Defensive,
        },

        // ---- Floor 2-4 hunters and horrors ----
        new EnemyDef
        {
            Id = "direhound", Name = "Dire Hound",
            Description = "A half-starved hound that circles, feints, and strikes from angles it shouldn't.",
            BaseHp = 13, BaseAttack = 5, BaseDefense = 0, CritChance = 10,
            MinFloor = 2, MaxFloor = 4, Ai = AiTemplate.Skirmisher, EvasionChance = 25,
        },
        new EnemyDef
        {
            Id = "plaguebearer", Name = "Plague Bearer",
            Description = "A shuffling sack of pus and flies that wants very badly to share its gifts.",
            BaseHp = 16, BaseAttack = 4, BaseDefense = 1, CritChance = 0,
            MinFloor = 2, MaxFloor = 4, Ai = AiTemplate.Caster,
            OpenerStatus = StatusKind.Poison, OpenerStacks = 2, OpenerDuration = 3,
            OnHitStatus = StatusKind.Poison, OnHitChance = 35, OnHitStacks = 1, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "bonewrought", Name = "Bone Golem",
            Description = "A hunched tower of fused femurs and someone's teeth. Slow. Relentless.",
            BaseHp = 22, BaseAttack = 5, BaseDefense = 3, CritChance = 0,
            MinFloor = 2, MaxFloor = 4, Ai = AiTemplate.Defensive,
        },

        // ---- Floor 3-5 the deep dark ----
        new EnemyDef
        {
            Id = "wraith", Name = "Wraith",
            Description = "A hole in the world where something used to be. Your wounds feel... sympathetic.",
            BaseHp = 15, BaseAttack = 6, BaseDefense = 0, CritChance = 10,
            MinFloor = 3, MaxFloor = 5, Ai = AiTemplate.Skirmisher, EvasionChance = 30,
            OnHitStatus = StatusKind.Weaken, OnHitChance = 30, OnHitStacks = 1, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "hollowknight", Name = "Hollow Knight",
            Description = "Armor with nothing inside it, still drilling orders no one gives anymore.",
            BaseHp = 20, BaseAttack = 6, BaseDefense = 3, CritChance = 5,
            MinFloor = 3, MaxFloor = 5, Ai = AiTemplate.Defensive, AttackMultiplier = 1.2,
        },
        new EnemyDef
        {
            Id = "revenant", Name = "Cursed Revenant",
            Description = "It was murdered here. It intends to return the favor, with interest.",
            BaseHp = 18, BaseAttack = 6, BaseDefense = 1, CritChance = 5,
            MinFloor = 3, MaxFloor = 5, Ai = AiTemplate.Aggressive,
            OnHitStatus = StatusKind.Poison, OnHitChance = 35, OnHitStacks = 1, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "flameacolyte", Name = "Flame Acolyte",
            Description = "A cultist who climbed too high in the faith. Fire leaks from their eyes.",
            BaseHp = 14, BaseAttack = 5, BaseDefense = 0, CritChance = 5,
            MinFloor = 3, MaxFloor = 5, Ai = AiTemplate.Caster,
            OpenerStatus = StatusKind.Burn, OpenerStacks = 2, OpenerDuration = 2,
            OnHitStatus = StatusKind.Burn, OnHitChance = 45, OnHitStacks = 1, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "venomstalker", Name = "Venom Stalker",
            Description = "A thing of too many joints and dripping jaws. It already poisoned you. Probably.",
            BaseHp = 16, BaseAttack = 5, BaseDefense = 1, CritChance = 10,
            MinFloor = 3, MaxFloor = 5, Ai = AiTemplate.Skirmisher, EvasionChance = 20,
            OnHitStatus = StatusKind.Poison, OnHitChance = 50, OnHitStacks = 2, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "bonecantor", Name = "Bone Cantor",
            Description = "A hooded figure that sings to the bones beneath the floor. Sometimes, the bones answer.",
            BaseHp = 16, BaseAttack = 4, BaseDefense = 1, CritChance = 0,
            MinFloor = 3, MaxFloor = 4, Ai = AiTemplate.Summoner,
            SummonId = "rotrad", SummonMax = 2,
        },

        // ---- Floor 4-5 apex horrors ----
        new EnemyDef
        {
            Id = "ashenberserker", Name = "Ashen Berserker",
            Description = "A furnace of a person, swinging a door it tore off a chapel.",
            BaseHp = 24, BaseAttack = 7, BaseDefense = 1, CritChance = 10,
            MinFloor = 4, MaxFloor = 5, Ai = AiTemplate.Aggressive, AttackMultiplier = 1.3,
        },
        new EnemyDef
        {
            Id = "doomcaller", Name = "Doomcaller",
            Description = "It writes your eulogy in embers as it casts.",
            BaseHp = 18, BaseAttack = 6, BaseDefense = 1, CritChance = 5,
            MinFloor = 4, MaxFloor = 5, Ai = AiTemplate.Caster,
            OpenerStatus = StatusKind.Weaken, OpenerStacks = 1, OpenerDuration = 3,
            OnHitStatus = StatusKind.Burn, OnHitChance = 40, OnHitStacks = 2, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "shadow", Name = "Living Shadow",
            Description = "Your shadow, detached. It knows all your guards. All of them.",
            BaseHp = 15, BaseAttack = 7, BaseDefense = 0, CritChance = 15,
            MinFloor = 4, MaxFloor = 5, Ai = AiTemplate.Skirmisher, EvasionChance = 35,
        },

        // ---- Elites (guard the stairs on floors 3+) ----
        new EnemyDef
        {
            Id = "marrowknight", Name = "Marrow Knight",
            Description = "An elite warden of the stair. Its guard is a wall of saint-bones.",
            BaseHp = 26, BaseAttack = 7, BaseDefense = 3, CritChance = 5,
            MinFloor = 3, MaxFloor = 4, Ai = AiTemplate.Defensive, AttackMultiplier = 1.2, IsElite = true,
        },
        new EnemyDef
        {
            Id = "cinderwraith", Name = "Cinder Wraith",
            Description = "An elite warden of the stair, burning without fuel, hunting without mercy.",
            BaseHp = 22, BaseAttack = 8, BaseDefense = 1, CritChance = 10,
            MinFloor = 3, MaxFloor = 4, Ai = AiTemplate.Skirmisher, EvasionChance = 25, IsElite = true,
            OnHitStatus = StatusKind.Burn, OnHitChance = 40, OnHitStacks = 2, OnHitDuration = 2,
        },
        new EnemyDef
        {
            Id = "colossus", Name = "Bonewrought Colossus",
            Description = "An elite warden of the stair: a cathedral of femurs that walks and crushes.",
            BaseHp = 34, BaseAttack = 8, BaseDefense = 4, CritChance = 5,
            MinFloor = 4, MaxFloor = 4, Ai = AiTemplate.Aggressive, AttackMultiplier = 1.2, IsElite = true,
        },

        // ---- Mini-bosses (lair encounters, floors 3-4) ----
        new EnemyDef
        {
            Id = "gravewarden", Name = "Grave-Warden",
            Description = "A tomb warden that kept its vigil past death. Its lock-jaw still clicks open for inspection.",
            BaseHp = 30, BaseAttack = 7, BaseDefense = 3, CritChance = 5,
            MinFloor = 3, MaxFloor = 4, Ai = AiTemplate.Defensive, AttackMultiplier = 1.1, IsMiniBoss = true,
        },
        new EnemyDef
        {
            Id = "embermatron", Name = "Ember Matron",
            Description = "A cult mother who fed her congregation to the flame. The flame has been feeding her back.",
            BaseHp = 26, BaseAttack = 7, BaseDefense = 1, CritChance = 5,
            MinFloor = 3, MaxFloor = 4, Ai = AiTemplate.Caster,
            OpenerStatus = StatusKind.Burn, OpenerStacks = 2, OpenerDuration = 2,
            OnHitStatus = StatusKind.Burn, OnHitChance = 40, OnHitStacks = 1, OnHitDuration = 2,
            IsMiniBoss = true,
        },

        // ---- Boss summons ----
        new EnemyDef
        {
            Id = "ashenthral", Name = "Ashen Thrall",
            Description = "A kneeling thing of compacted ash, wearing the armor of a former champion.",
            BaseHp = 14, BaseAttack = 5, BaseDefense = 1, CritChance = 5,
            MinFloor = 5, MaxFloor = 5, Ai = AiTemplate.Aggressive,
        },
    };

    public static readonly EnemyDef AshenKing = new()
    {
        Id = "ashenking",
        Name = "The Ashen King",
        Description = "The crowned ember on a throne of bones. The dungeon's oldest wound, and angriest.",
        BaseHp = 95, BaseAttack = 10, BaseDefense = 4, CritChance = 10,
        MinFloor = 5, MaxFloor = 5, Ai = AiTemplate.Boss, IsBoss = true,
    };

    public static EnemyDef Get(string id)
    {
        if (id == AshenKing.Id) return AshenKing;
        // Defensive fallback: an unknown id (e.g. a save written before an enemy
        // rename) resolves to a Rot Rat rather than crashing a resumed run.
        return All.FirstOrDefault(e => e.Id == id) ?? All[0];
    }

    /// <summary>Pick 1-2 enemies appropriate for the given floor.</summary>
    public static List<EnemyDef> EncounterForFloor(int floor, Rng rng)
    {
        var pool = All.Where(e => e.MinFloor <= floor && e.MaxFloor >= floor && !e.IsElite && !e.IsBoss && !e.IsMiniBoss).ToList();
        if (pool.Count == 0) pool = All.Where(e => !e.IsElite && !e.IsBoss && !e.IsMiniBoss).ToList();
        var count = floor <= 2 ? rng.NextInt(1, 2) : rng.NextInt(1, floor >= 4 ? 3 : 2);
        var chosen = new List<EnemyDef>();
        for (var i = 0; i < count; i++) chosen.Add(rng.Pick(pool));
        return chosen;
    }

    public static EnemyDef EliteForFloor(int floor, Rng rng)
    {
        var pool = All.Where(e => e.IsElite && e.MinFloor <= floor && e.MaxFloor >= floor).ToList();
        if (pool.Count == 0) return Get("marrowknight");
        return rng.Pick(pool);
    }

    public static EnemyDef MiniBossForFloor(int floor, Rng rng)
    {
        var pool = All.Where(e => e.IsMiniBoss && e.MinFloor <= floor && e.MaxFloor >= floor).ToList();
        if (pool.Count == 0) pool = All.Where(e => e.IsMiniBoss).ToList();
        return rng.Pick(pool);
    }
}