using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

/// <summary>
/// Migration from the legacy %APPDATA%\AshenDepths folder (pre "Ash &amp; Ember" rename).
/// Uses explicit temp dirs — never touches real appdata.
/// </summary>
public class LegacySaveMigrationTests : IDisposable
{
    private readonly string _root;

    public LegacySaveMigrationTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "ashandember-migration-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }
        catch (IOException)
        {
            // Best effort.
        }
    }

    [Fact]
    public void CopiesMetaAndRunFromLegacyWhenTargetMissing()
    {
        var legacy = Path.Combine(_root, "legacy");
        var target = Path.Combine(_root, "target");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "meta.json"), "{\"Embers\": 7}");
        File.WriteAllText(Path.Combine(legacy, "run.json"), "{\"Seed\": 99}");

        SaveSystem.MigrateLegacySaves(legacy, target);

        Assert.True(File.Exists(Path.Combine(target, "meta.json")));
        Assert.True(File.Exists(Path.Combine(target, "run.json")));
        // Legacy folder is left intact.
        Assert.True(File.Exists(Path.Combine(legacy, "meta.json")));
    }

    [Fact]
    public void NoOpWhenTargetAlreadyExists()
    {
        var legacy = Path.Combine(_root, "legacy2");
        var target = Path.Combine(_root, "target2");
        Directory.CreateDirectory(legacy);
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(legacy, "meta.json"), "{\"Embers\": 7}");
        File.WriteAllText(Path.Combine(target, "meta.json"), "{\"Embers\": 999}");

        SaveSystem.MigrateLegacySaves(legacy, target);

        Assert.Contains("999", File.ReadAllText(Path.Combine(target, "meta.json")));
    }

    [Fact]
    public void NoOpWhenLegacyMissing()
    {
        var legacy = Path.Combine(_root, "missing-legacy");
        var target = Path.Combine(_root, "target3");

        SaveSystem.MigrateLegacySaves(legacy, target);

        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public void CopiesMissingRunJsonWhenTargetFolderAlreadyExists_B3()
    {
        // B3 (playtest 2026-12-23): the renamed game could create the target
        // folder before migration ever ran, and the old "target exists →
        // no-op" guard then stranded an in-progress run. A missing file must
        // still be restored; files already present are never overwritten.
        var legacy = Path.Combine(_root, "legacy-partial");
        var target = Path.Combine(_root, "target-partial");
        Directory.CreateDirectory(legacy);
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(legacy, "meta.json"), "{\"Embers\": 7}");
        File.WriteAllText(Path.Combine(legacy, "run.json"), "{\"Seed\": 1005}");
        File.WriteAllText(Path.Combine(target, "meta.json"), "{\"Embers\": 999}");

        SaveSystem.MigrateLegacySaves(legacy, target);

        Assert.Contains("999", File.ReadAllText(Path.Combine(target, "meta.json"))); // kept
        Assert.True(File.Exists(Path.Combine(target, "run.json"))); // restored
        Assert.Contains("1005", File.ReadAllText(Path.Combine(target, "run.json")));
    }
}