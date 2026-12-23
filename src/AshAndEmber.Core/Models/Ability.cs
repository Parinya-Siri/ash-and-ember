namespace AshAndEmber.Core;

public sealed class AbilityDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int HpCost { get; set; }
    public int ManaCost { get; set; }
    public int ComboCost { get; set; }          // exact combo consumed (0 if none)
    public int MinCombo { get; set; }           // minimum combo required
    public bool ConsumeAllCombo { get; set; }   // Finisher-style: spend everything
    public AbilityEffectKind Effect { get; set; }
    public double Multiplier { get; set; } = 1.0;
    public StatusKind? ApplyStatus { get; set; }
    public int StatusStacks { get; set; }
    public int StatusDuration { get; set; }
    public int BlockAmount { get; set; }
    public int HealAmount { get; set; }
    /// <summary>Fraction of max HP healed (0 = use HealAmount). Scales instead of fading.</summary>
    public double HealPercentMaxHp { get; set; }
    /// <summary>Minimum rounds between uses of this ability (per combat). 0 = no cooldown.</summary>
    public int Cooldown { get; set; }
}

public sealed class ClassDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string PassiveDescription { get; set; } = "";
    public int UnlockCost { get; set; }
    public int BaseHp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int CritChance { get; set; }
    public ResourceKind Resource { get; set; }
    public int ManaMax { get; set; }
    public int DefendBlockBonus { get; set; }
    public List<AbilityDef> Abilities { get; set; } = new();
}