using System.Collections.Concurrent;
using MarketPulse.Models;
using MarketPulse.Services.Sources;

namespace MarketPulse.Services;

public class MarketDataService : IDisposable
{
    // ─── Events ────────────────────────────────────────────────────────────────
    public event Action<IReadOnlyList<MarketItem>>? DataRefreshed;
    public event Action<bool>? LoadingChanged;
    public event Action? SourceSettingsChanged;

    // ─── State ─────────────────────────────────────────────────────────────────
    private readonly ConcurrentDictionary<string, MarketItem> _cache = new();
    private readonly HttpClient _http;
    private readonly List<SourceGroup> _groupDefs;
    private List<(IMarketSource[] sources, ItemCategory[] categories)> _pipeline = [];
    private SourcePreferences _prefs;
    private CancellationTokenSource _cts = new();
    private readonly System.Threading.Timer _timer;
    private bool _refreshing;

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    public MarketDataService()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.Add("Accept", "application/json");
        // CoinGecko's public API returns 403 without a descriptive User-Agent —
        // HttpClient sends none by default (unlike curl/browsers).
        _http.DefaultRequestHeaders.Add("User-Agent", "MarketPulse/1.2 (Windows; WinUI3 desktop app)");

        var goldApi      = new GoldApiSource(_http);
        var oil          = new OilPriceSource(_http);
        var alphaV       = new AlphaVantageSource(_http);
        var coinGecko    = new CoinGeckoSource(_http);
        var binance      = new BinanceSource(_http);
        var bonbast      = new BonbastSource(_http);
        var tgju         = new TgjuSource(_http);
        var alanchand    = new AlanchandSource(_http);
        _ = new FrankfurterSource(_http); // reserved — not wired into a pipeline group yet

        // Each group is an ordered fallback chain + which categories/tables it feeds.
        // The effective order and enabled state can be overridden via the Sources page.
        _groupDefs =
        [
            new SourceGroup("commodities-metals", "Precious Metals",     "Commodities",
                [goldApi, alphaV],          [ItemCategory.Commodity]),
            new SourceGroup("commodities-energy",  "Energy",             "Commodities",
                [oil, alphaV],               [ItemCategory.Commodity]),
            new SourceGroup("crypto",              "Cryptocurrencies",   "Cryptocurrencies",
                [coinGecko, binance],        [ItemCategory.Crypto]),
            new SourceGroup("iran",                "Iran Market",        "Currencies, Gold",
                [tgju, bonbast, alanchand],  [ItemCategory.CurrencyToToman, ItemCategory.IranGold]),
        ];

        _prefs = SourceSettingsStore.Load();
        RebuildPipeline();

        // Load whatever we saved last session so the UI has real data immediately,
        // instead of every tab starting blank until the first network refresh lands.
        foreach (var item in CacheStore.Load())
            _cache.TryAdd(item.Id, item);

        // If the cache is still fresh, don't hammer the APIs the moment the app opens —
        // wait out the remainder of the interval instead.
        var age = CacheStore.LastSavedAtUtc is { } savedAt ? DateTime.UtcNow - savedAt : TimeSpan.MaxValue;
        var dueTime = age < RefreshInterval ? RefreshInterval - age : TimeSpan.Zero;

        _timer = new System.Threading.Timer(_ => _ = RefreshAsync(), null,
            dueTime, RefreshInterval);
    }

    public IReadOnlyDictionary<string, MarketItem> Cache => _cache;
    public IReadOnlyList<SourceGroup> SourceGroups => _groupDefs;

    // ─── Source settings ───────────────────────────────────────────────────────
    public bool IsSourceEnabled(string sourceId) =>
        !_prefs.Enabled.TryGetValue(sourceId, out var enabled) || enabled;

    public IReadOnlyList<IMarketSource> GetOrderedSources(SourceGroup group) =>
        group.AllSources
            .Select((s, i) => (s, i))
            .OrderBy(t => _prefs.Priority.TryGetValue($"{group.Id}:{t.s.SourceId}", out var p) ? p : t.i)
            .Select(t => t.s)
            .ToList();

    public void SetSourceEnabled(string sourceId, bool enabled)
    {
        _prefs.Enabled[sourceId] = enabled;
        SourceSettingsStore.Save(_prefs);
        RebuildPipeline();
        SourceSettingsChanged?.Invoke();
    }

    public void MoveSourcePriority(string groupId, string sourceId, int direction)
    {
        var group = _groupDefs.FirstOrDefault(g => g.Id == groupId);
        if (group is null) return;

        var ordered = GetOrderedSources(group).ToList();
        var idx = ordered.FindIndex(s => s.SourceId == sourceId);
        var newIdx = idx + direction;
        if (idx < 0 || newIdx < 0 || newIdx >= ordered.Count) return;

        (ordered[idx], ordered[newIdx]) = (ordered[newIdx], ordered[idx]);
        for (int i = 0; i < ordered.Count; i++)
            _prefs.Priority[$"{groupId}:{ordered[i].SourceId}"] = i;

        SourceSettingsStore.Save(_prefs);
        RebuildPipeline();
        SourceSettingsChanged?.Invoke();
    }

    private void RebuildPipeline()
    {
        _pipeline = _groupDefs
            .Select(g => (
                sources: GetOrderedSources(g).Where(s => IsSourceEnabled(s.SourceId)).ToArray(),
                categories: g.Categories))
            .ToList();
    }

    public async Task RefreshAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        LoadingChanged?.Invoke(true);

        _cts.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        var tasks = _pipeline.Select(entry => FetchGroupAsync(entry.sources, ct));
        await Task.WhenAll(tasks);

        LoadingChanged?.Invoke(false);
        _refreshing = false;
        var snapshot = _cache.Values.ToList();
        DataRefreshed?.Invoke(snapshot);
        _ = Task.Run(() => CacheStore.Save(snapshot));
    }

    private async Task FetchGroupAsync(IMarketSource[] sources, CancellationToken ct)
    {
        foreach (var source in sources)
        {
            if (ct.IsCancellationRequested) return;
            try
            {
                var items = await source.FetchAsync(ct);
                if (items.Count == 0) continue;

                foreach (var item in items)
                {
                    _cache.AddOrUpdate(item.Id, item, (_, existing) =>
                    {
                        // Preserve pin state across refreshes
                        item.IsPinned    = existing.IsPinned;
                        item.PinnedOrder = existing.PinnedOrder;
                        return item;
                    });
                }
                return; // success — don't try fallbacks
            }
            catch { /* try next source */ }
        }
    }

    // ─── Pin management ────────────────────────────────────────────────────────
    public void SetPinned(string id, bool pinned, int order = -1)
    {
        if (_cache.TryGetValue(id, out var item))
        {
            item.IsPinned    = pinned;
            item.PinnedOrder = order >= 0 ? order : item.PinnedOrder;
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
        _cts.Cancel();
        _http.Dispose();
    }
}
