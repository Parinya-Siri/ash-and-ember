using System.Text.Json.Serialization;

namespace AshAndEmber.Core;

public sealed class EnemyDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int BaseHp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int CritChance { get; set; }
    public int MinFloor { get; set; } = 1;
    public int MaxFloor { get; set; } = 5;
    public AiTemplate Ai { get; set; } = AiTemplate.Aggressive;
    public double AttackMultiplier { get; set; } = 1.0;
    public int EvasionChance { get; set; }
    public bool IsBoss { get; set; }
    public bool IsElite { get; set; }
    /// <summary>Mini-boss: a lair-dweller (floors 3-4) that pays a hoard on death.</summary>
    public bool IsMiniBoss { get; set; }

    /// <summary>Status applied on hit (0 chance = never).</summary>
    public StatusKind? OnHitStatus { get; set; }
    public int OnHitChance { get; set; }
    public int OnHitStacks { get; set; } = 1;
    public int OnHitDuration { get; set; } = 2;

    /// <summary>Status applied by casters on their first turn.</summary>
    public StatusKind? OpenerStatus { get; set; }
    public int OpenerStacks { get; set; } = 1;
    public int OpenerDuration { get; set; } = 2;

    /// <summary>Summoner AI: id of the minion this enemy calls in (empty = never).</summary>
    public string SummonId { get; set; } = "";
    /// <summary>Summoner AI: how many minions it may call over the whole fight.</summary>
    public int SummonMax { get; set; } = 2;
}

public sealed class EnemyInstance
{
    public string DefId { get; set; } = "";

    [JsonIgnore]
    public EnemyDef Def => EnemiesData.Get(DefId);

    public Entity Entity { get; set; } = new();
    public int AiCounter { get; set; }
    public bool UsedHeal { get; set; }
    /// <summary>How many minions a Summoner has already called in (capped by its SummonMax).</summary>
    public int SummonsUsed { get; set; }
    public double DamageMultiplier { get; set; } = 1.0;
    public bool IsElite { get; set; }
    /// <summary>Stable combat number for this room's fight (1-based). Never
    /// renumbered when another enemy dies — assigned at spawn.</summary>
    public int Slot { get; set; }

    public static EnemyInstance Create(EnemyDef def, int floor, int ngPlus = 0, double hpBonus = 1.0, double atkBonus = 1.0)
    {
        // Bosses carry their final stats already — no floor scaling on top.
        // NG+ scaling applies to everything, including the boss. Omen bonuses
        // (hpBonus/atkBonus) apply to non-boss spawns only.
        var hpScale = def.IsBoss
            ? 1.0 + ngPlus * 0.2
            : (1.0 + (floor - 1) * 0.3) * (1.0 + ngPlus * 0.15) * hpBonus;
        var atkScale = def.IsBoss
            ? 1.0 + ngPlus * 0.1
            : (1.0 + (floor - 1) * 0.25) * (1.0 + ngPlus * 0.1) * atkBonus;
        var entity = new Entity
        {
            Name = def.Name,
            MaxHp = Math.Max(1, (int)Math.Round(def.BaseHp * hpScale)),
            Hp = Math.Max(1, (int)Math.Round(def.BaseHp * hpScale)),
            BaseAttack = Math.Max(1, (int)Math.Round(def.BaseAttack * atkScale)),
            BaseDefense = def.IsBoss ? def.BaseDefense + ngPlus / 2 : def.BaseDefense + (floor - 1) / 2 + ngPlus / 2,
            CritChance = def.CritChance,
            EvasionChance = def.EvasionChance,
        };
        return new EnemyInstance
        {
            DefId = def.Id,
            Entity = entity,
            IsElite = def.IsElite,
        };
    }
}