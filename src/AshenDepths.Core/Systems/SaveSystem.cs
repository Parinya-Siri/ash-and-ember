using System.Text.Json;
using System.Text.Json.Serialization;

namespace AshenDepths.Core;

/// <summary>JSON persistence for meta progress and in-progress runs.</summary>
public static class SaveSystem
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Optional override for the save directory (used by tests).</summary>
    public static string? SaveDirectoryOverride { get; set; }

    /// <summary>
    /// Environment variable consulted when no override is set. Lets multiple isolated
    /// instances (e.g. concurrent playtest agents, CI runs) keep separate saves by
    /// pointing ASHEN_DEPTHS_SAVE_DIR at a per-instance directory. Unset/empty = default.
    /// </summary>
    public const string SaveDirectoryEnvVar = "ASHEN_DEPTHS_SAVE_DIR";

    public static string SaveDirectory =>
        SaveDirectoryOverride ??
        (Environment.GetEnvironmentVariable(SaveDirectoryEnvVar) is { Length: > 0 } envDir
            ? envDir
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AshenDepths"));

    public static string MetaPath => Path.Combine(SaveDirectory, "meta.json");
    public static string RunPath => Path.Combine(SaveDirectory, "run.json");

    public static MetaState LoadMeta()
    {
        try
        {
            if (File.Exists(MetaPath))
            {
                var json = File.ReadAllText(MetaPath);
                var meta = JsonSerializer.Deserialize<MetaState>(json, Options);
                if (meta is not null) return meta;
            }
        }
        catch (Exception)
        {
            // Corrupt save: fall through to a fresh state.
        }
        return new MetaState();
    }

    public static void SaveMeta(MetaState meta)
    {
        Directory.CreateDirectory(SaveDirectory);
        File.WriteAllText(MetaPath, JsonSerializer.Serialize(meta, Options));
    }

    public static RunState? LoadRun()
    {
        try
        {
            if (File.Exists(RunPath))
            {
                var json = File.ReadAllText(RunPath);
                var run = JsonSerializer.Deserialize<RunState>(json, Options);
                if (run is not null && !run.RunOver) return run;
            }
        }
        catch (Exception)
        {
            // Corrupt run save: ignore.
        }
        return null;
    }

    public static void SaveRun(RunState run)
    {
        Directory.CreateDirectory(SaveDirectory);
        File.WriteAllText(RunPath, JsonSerializer.Serialize(run, Options));
    }

    public static void DeleteRun()
    {
        try
        {
            if (File.Exists(RunPath)) File.Delete(RunPath);
        }
        catch (Exception)
        {
            // Best effort.
        }
    }

    public static void DeleteAll()
    {
        try
        {
            if (Directory.Exists(SaveDirectory)) Directory.Delete(SaveDirectory, true);
        }
        catch (Exception)
        {
            // Best effort.
        }
    }

    /// <summary>Deep-clone a MetaState via JSON round-trip (used by the simulation).</summary>
    public static MetaState Clone(MetaState meta) =>
        JsonSerializer.Deserialize<MetaState>(JsonSerializer.Serialize(meta, Options), Options)!;
}