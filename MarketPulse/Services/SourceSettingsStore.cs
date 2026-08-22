using System.Text.Json;

namespace MarketPulse.Services;

// User overrides for source enable/disable and per-group fallback priority.
public sealed class SourcePreferences
{
    public Dictionary<string, bool> Enabled { get; set; } = new();

    // Keyed by "{groupId}:{sourceId}" so the same source can hold a different
    // fallback position in different pipeline groups (e.g. Alpha Vantage is a
    // shared fallback for both the metals and energy commodity chains).
    public Dictionary<string, int> Priority { get; set; } = new();
}

internal static class SourceSettingsStore
{
    private static readonly string SettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MarketPulse", "sources.json");

    public static SourcePreferences Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var json = File.ReadAllText(SettingsFile);
                var data = JsonSerializer.Deserialize<SourcePreferences>(json);
                if (data != null) return data;
            }
        }
        catch { /* non-critical — fall back to defaults */ }
        return new SourcePreferences();
    }

    public static void Save(SourcePreferences prefs)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(prefs));
        }
        catch { /* non-critical */ }
    }
}
