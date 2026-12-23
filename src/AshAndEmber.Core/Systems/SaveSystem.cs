using System.Text.Json;
using System.Text.Json.Serialization;

namespace AshAndEmber.Core;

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
    /// pointing ASH_AND_EMBER_SAVE_DIR at a per-instance directory. Unset/empty = default.
    /// </summary>
    public const string SaveDirectoryEnvVar = "ASH_AND_EMBER_SAVE_DIR";

    public static string SaveDirectory =>
        SaveDirectoryOverride ??
        (Environment.GetEnvironmentVariable(SaveDirectoryEnvVar) is { Length: > 0 } envDir
            ? envDir
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AshAndEmber"));

    /// <summary>Legacy save folder from before the "Ash &amp; Ember" rename.</summary>
    private const string LegacyFolderName = "AshenDepths";

    /// <summary>
    /// One-time, best-effort migration: copies meta.json/run.json from the legacy
    /// folder (%APPDATA%\AshenDepths) into the current one (%APPDATA%\AshAndEmber).
    /// Per file, never overwrites: the target folder may already exist (the renamed
    /// game can create it before migration ever runs), and a missing run.json next
    /// to an existing meta.json must still be restored — that was the rename bug
    /// (playtest 2026-12-23, B3). The legacy folder is left intact. Called by the
    /// CLI at startup.
    /// </summary>
    public static void MigrateLegacySaves(string? legacyDir = null, string? targetDir = null)
    {
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            legacyDir ??= Path.Combine(appData, LegacyFolderName);
            targetDir ??= Path.Combine(appData, "AshAndEmber");
            if (!Directory.Exists(legacyDir)) return;

            foreach (var name in new[] { "meta.json", "run.json" })
            {
                var src = Path.Combine(legacyDir, name);
                var dst = Path.Combine(targetDir, name);
                if (!File.Exists(src) || File.Exists(dst)) continue; // never overwrite
                Directory.CreateDirectory(targetDir);
                File.Copy(src, dst);
            }
        }
        catch (IOException)
        {
            // Best effort: a failed migration never blocks the game.
        }
    }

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