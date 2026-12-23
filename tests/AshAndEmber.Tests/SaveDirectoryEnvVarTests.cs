using AshAndEmber.Core;
using Xunit;

namespace AshAndEmber.Tests;

/// <summary>
/// ASH_AND_EMBER_SAVE_DIR resolution tests. Safe alongside the rest of the suite:
/// parallelization is disabled assembly-wide, and every other SaveSystem-touching
/// test class sets SaveDirectoryOverride (which takes precedence over the env var).
/// </summary>
public class SaveDirectoryEnvVarTests : IDisposable
{
    private readonly string _previousEnvValue;

    public SaveDirectoryEnvVarTests()
    {
        _previousEnvValue = Environment.GetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar) ?? string.Empty;
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar, _previousEnvValue);
        SaveSystem.SaveDirectoryOverride = null;
    }

    [Fact]
    public void EnvVarRedirectsSaveDirectoryAndRoundTrips()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ashandember-envtest-" + Guid.NewGuid().ToString("N"));
        try
        {
            Environment.SetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar, dir);
            Assert.Equal(dir, SaveSystem.SaveDirectory);
            Assert.Equal(Path.Combine(dir, "meta.json"), SaveSystem.MetaPath);
            Assert.Equal(Path.Combine(dir, "run.json"), SaveSystem.RunPath);

            SaveSystem.SaveMeta(new MetaState { Embers = 42 });
            Assert.Equal(42, SaveSystem.LoadMeta().Embers);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void OverrideTakesPrecedenceOverEnvVar()
    {
        var envDir = Path.Combine(Path.GetTempPath(), "ashandember-env-a-" + Guid.NewGuid().ToString("N"));
        var overrideDir = Path.Combine(Path.GetTempPath(), "ashandember-env-b-" + Guid.NewGuid().ToString("N"));
        try
        {
            Environment.SetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar, envDir);
            SaveSystem.SaveDirectoryOverride = overrideDir;
            Assert.Equal(overrideDir, SaveSystem.SaveDirectory);
        }
        finally
        {
            if (Directory.Exists(envDir)) Directory.Delete(envDir, true);
            if (Directory.Exists(overrideDir)) Directory.Delete(overrideDir, true);
        }
    }

    [Fact]
    public void EmptyEnvVarFallsBackToDefaultDirectory()
    {
        try
        {
            Environment.SetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar, string.Empty);
            var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AshAndEmber");
            Assert.Equal(expected, SaveSystem.SaveDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar, null);
        }
    }

    [Fact]
    public void UnsetEnvVarFallsBackToDefaultDirectory()
    {
        try
        {
            Environment.SetEnvironmentVariable(SaveSystem.SaveDirectoryEnvVar, null);
            var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AshAndEmber");
            Assert.Equal(expected, SaveSystem.SaveDirectory);
        }
        finally
        {
            // nothing to restore: Dispose() puts the original value back
        }
    }
}