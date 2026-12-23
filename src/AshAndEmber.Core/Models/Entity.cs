namespace AshAndEmber.Core;

/// <summary>Base combatant: player, enemy, or summoned ally.</summary>
public class Entity
{
    public string Name { get; set; } = "";
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int CritChance { get; set; } // percent
    public int Block { get; set; }
    public int EvasionChance { get; set; } // percent
    public bool IsPlayer { get; set; }
    public List<StatusEffect> Statuses { get; set; } = new();

    public bool Alive => Hp > 0;

    /// <summary>Attack after Weaken/Enrage modifiers.</summary>
    public int EffectiveAttack
    {
        get
        {
            var atk = (double)BaseAttack;
            if (HasStatus(StatusKind.Weaken)) atk *= 0.7;
            if (HasStatus(StatusKind.Enrage)) atk *= 1.3;
            return Math.Max(1, (int)Math.Round(atk));
        }
    }

    public bool HasStatus(StatusKind kind) => Statuses.Any(s => s.Kind == kind);

    public StatusEffect? GetStatus(StatusKind kind) => Statuses.FirstOrDefault(s => s.Kind == kind);

    public void AddStatus(StatusKind kind, int stacks, int duration)
    {
        var existing = GetStatus(kind);
        if (existing is null)
        {
            Statuses.Add(new StatusEffect(kind, stacks, duration));
        }
        else if (kind is StatusKind.Poison or StatusKind.Burn)
        {
            // DoTs refresh rather than stack additively — otherwise repeated
            // applications snowball into unwinnable damage spirals.
            existing.Stacks = Math.Max(existing.Stacks, stacks);
            existing.Duration = Math.Max(existing.Duration, duration);
        }
        else
        {
            existing.Stacks = Math.Min(12, existing.Stacks + stacks);
            existing.Duration = Math.Max(existing.Duration, duration);
        }
    }

    public void RemoveStatus(StatusKind kind) => Statuses.RemoveAll(s => s.Kind == kind);

    public string StatusSummary()
    {
        if (Statuses.Count == 0) return "none";
        return string.Join(", ", Statuses.Select(s =>
        {
            var suffix = s.Kind is StatusKind.Poison or StatusKind.Burn or StatusKind.Regen or StatusKind.Veil
                ? $" x{s.Stacks}"
                : "";
            // Veil counts charges, not rounds — its duration is meaningless noise.
            return s.Kind is StatusKind.Veil ? $"{s.Kind}{suffix}" : $"{s.Kind}{suffix} ({s.Duration}t)";
        }));
    }
}