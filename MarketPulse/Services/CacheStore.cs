using System.Text.Json;
using System.Text.Json.Serialization;
using MarketPulse.Models;

namespace MarketPulse.Services;

// Persists the last-known market data to disk so the app has something to show
// instantly on launch, and doesn't need to hit APIs just to redraw a tab.
public static partial class CacheStore
{
    private static readonly string CacheDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarketPulse");
    private static readonly string CacheFile = Path.Combine(CacheDir, "cache.json");

    private record CachedItem(
        string Id, string Name, string Symbol, string Currency, ItemCategory Category,
        bool IsPinnedDefault, decimal Price, decimal Change24h, decimal ChangePercent24h,
        string SourceId, DateTime LastUpdated, bool IsPinned, int PinnedOrder);

    private record CacheFileV1(DateTime SavedAtUtc, List<CachedItem> Items);

    [JsonSerializable(typeof(CacheFileV1))]
    private partial class CacheJsonContext : JsonSerializerContext;

    public static DateTime? LastSavedAtUtc { get; private set; }

    public static List<MarketItem> Load()
    {
        try
        {
            if (!File.Exists(CacheFile)) return [];
            var json = File.ReadAllText(CacheFile);
            var data = JsonSerializer.Deserialize(json, CacheJsonContext.Default.CacheFileV1);
            if (data is null) return [];

            LastSavedAtUtc = data.SavedAtUtc;
            return data.Items.Select(c => new MarketItem
            {
                Id               = c.Id,
                Name             = c.Name,
                Symbol           = c.Symbol,
                Currency         = c.Currency,
                Category         = c.Category,
                IsPinnedDefault  = c.IsPinnedDefault,
                Price            = c.Price,
                Change24h        = c.Change24h,
                ChangePercent24h = c.ChangePercent24h,
                Source           = SourceInfo.FromId(c.SourceId),
                LastUpdated      = c.LastUpdated,
                IsPinned         = c.IsPinned,
                PinnedOrder      = c.PinnedOrder,
            }).ToList();
        }
        catch
        {
            return [];
        }
    }

    public static void Save(IEnumerable<MarketItem> items)
    {
        try
        {
            Directory.CreateDirectory(CacheDir);
            var data = new CacheFileV1(DateTime.UtcNow, items.Select(i => new CachedItem(
                i.Id, i.Name, i.Symbol, i.Currency, i.Category, i.IsPinnedDefault,
                i.Price, i.Change24h, i.ChangePercent24h, i.Source.Id, i.LastUpdated,
                i.IsPinned, i.PinnedOrder)).ToList());

            var json = JsonSerializer.Serialize(data, CacheJsonContext.Default.CacheFileV1);
            File.WriteAllText(CacheFile, json);
            LastSavedAtUtc = data.SavedAtUtc;
        }
        catch
        {
            // Non-critical — worst case we just re-fetch on next launch.
        }
    }
}
