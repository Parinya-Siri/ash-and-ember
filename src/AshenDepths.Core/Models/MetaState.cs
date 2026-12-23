namespace AshenDepths.Core;

public sealed class LifetimeStats
{
    public int Runs { get; set; }
    public int Wins { get; set; }
    public int Deaths { get; set; }
    public int BestDepth { get; set; }
    public int TotalKills { get; set; }
    public int BossAttempts { get; set; }
    public int BossWins { get; set; }
    public int TotalEmbersEarned { get; set; }
    public Dictionary<string, int> RunsByClass { get; set; } = new();
}

public sealed class MetaState
{
    public int Embers { get; set; }
    public Dictionary<string, int> UpgradeRanks { get; set; } = new();
    public HashSet<string> UnlockedClasses { get; set; } = new() { "ironclad" };
    public string SelectedClassId { get; set; } = "ironclad";
    public LifetimeStats Stats { get; set; } = new();
    public int NextSeed { get; set; } = 1000;
    /// <summary>NG+ cycles completed by beating the Ashen King. Raises enemy/boss stats and Ember income.</summary>
    public int NgPlus { get; set; }

    public int Rank(string upgradeId) => UpgradeRanks.GetValueOrDefault(upgradeId, 0);
}