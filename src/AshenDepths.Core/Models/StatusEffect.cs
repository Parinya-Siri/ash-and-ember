namespace AshenDepths.Core;

public sealed class StatusEffect
{
    public StatusKind Kind { get; set; }
    public int Stacks { get; set; }
    public int Duration { get; set; }

    public StatusEffect()
    {
    }

    public StatusEffect(StatusKind kind, int stacks, int duration)
    {
        Kind = kind;
        Stacks = stacks;
        Duration = duration;
    }

    public StatusEffect Clone() => new(Kind, Stacks, Duration);
}