namespace AshAndEmber.Core;

/// <summary>Damage resolution: evasion, Veil, crits, variance, Vulnerable, block absorption.</summary>
public static class CombatSystem
{
    public readonly record struct HitResult(int Damage, bool Crit, bool Evaded, bool Veiled, int BlockAbsorbed, int HpLost);

    public static HitResult ResolveHit(Entity attacker, Entity target, double multiplier, Rng rng)
    {
        if (rng.Chance(target.EvasionChance))
            return new HitResult(0, false, true, false, 0, 0);

        var veil = target.GetStatus(StatusKind.Veil);
        if (veil is not null)
        {
            veil.Stacks--;
            if (veil.Stacks <= 0) target.RemoveStatus(StatusKind.Veil);
            return new HitResult(0, false, false, true, 0, 0);
        }

        var crit = rng.Chance(attacker.CritChance);
        var variance = rng.NextFloat(0.85f, 1.15f);
        var raw = attacker.EffectiveAttack * multiplier * variance * (crit ? 2.0 : 1.0) - target.BaseDefense;
        var damage = Math.Max(1, (int)Math.Round(raw));
        if (target.HasStatus(StatusKind.Vulnerable))
            damage = Math.Max(1, (int)Math.Round(damage * 1.5));

        var absorbed = Math.Min(target.Block, damage);
        target.Block -= absorbed;
        var hpLost = damage - absorbed;
        target.Hp = Math.Max(0, target.Hp - hpLost);
        return new HitResult(damage, crit, false, false, absorbed, hpLost);
    }

    /// <summary>Direct HP loss that ignores block (HP costs, traps).</summary>
    public static int LoseHp(Entity entity, int amount)
    {
        var actual = Math.Min(entity.Hp, amount);
        entity.Hp = Math.Max(0, entity.Hp - amount);
        return actual;
    }

    public static int Heal(Entity entity, int amount)
    {
        var actual = Math.Min(entity.MaxHp - entity.Hp, amount);
        entity.Hp += actual;
        return actual;
    }

    public static int GainBlock(Entity entity, int amount)
    {
        entity.Block += amount;
        return amount;
    }
}