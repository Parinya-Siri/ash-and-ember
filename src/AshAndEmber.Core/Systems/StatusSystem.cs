namespace AshAndEmber.Core;

/// <summary>End-of-round status ticks: damage over time, regen, duration decay.</summary>
public static class StatusSystem
{
    public static List<Line> TickEntity(Entity entity)
    {
        var lines = new List<Line>();
        // The player entity is named "You": "You suffer", not "You suffers". (B4)
        var s = entity.IsPlayer ? "" : "s";
        foreach (var status in entity.Statuses.ToList())
        {
            switch (status.Kind)
            {
                case StatusKind.Poison:
                case StatusKind.Burn:
                    var dot = status.Stacks;
                    entity.Hp = Math.Max(0, entity.Hp - dot);
                    lines.Add(new Line($"{entity.Name} suffer{s} {dot} {status.Kind.ToString().ToLowerInvariant()} damage.", LineKind.Damage));
                    status.Stacks--;
                    break;
                case StatusKind.Regen:
                    var healed = CombatSystem.Heal(entity, 3);
                    if (healed > 0)
                        lines.Add(new Line($"{entity.Name} regenerate{s} {healed} HP.", LineKind.Heal));
                    status.Stacks--;
                    break;
            }
            status.Duration--;
            if (status.Stacks <= 0 || status.Duration <= 0)
                entity.Statuses.Remove(status);
        }
        return lines;
    }

    public static void TickAll(IEnumerable<Entity> entities, List<Line> log)
    {
        foreach (var entity in entities)
            log.AddRange(TickEntity(entity));
    }
}