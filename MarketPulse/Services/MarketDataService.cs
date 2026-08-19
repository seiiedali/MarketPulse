using System.Collections.Concurrent;
using MarketPulse.Models;
using MarketPulse.Services.Sources;

namespace MarketPulse.Services;

public class MarketDataService : IDisposable
{
    // ─── Events ────────────────────────────────────────────────────────────────
    public event Action<IReadOnlyList<MarketItem>>? DataRefreshed;
    public event Action<bool>? LoadingChanged;

    // ─── State ─────────────────────────────────────────────────────────────────
    private readonly ConcurrentDictionary<string, MarketItem> _cache = new();
    private readonly HttpClient _http;
    private readonly List<(IMarketSource[] sources, ItemCategory[] categories)> _pipeline;
    private CancellationTokenSource _cts = new();
    private readonly System.Threading.Timer _timer;
    private bool _refreshing;

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    public MarketDataService()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.Add("Accept", "application/json");

        // Sources grouped by what they cover, with fallback order
        var goldApi      = new GoldApiSource(_http);
        var oil          = new OilPriceSource(_http);
        var alphaV       = new AlphaVantageSource(_http);
        var coinGecko    = new CoinGeckoSource(_http);
        var binance      = new BinanceSource(_http);
        var bonbast      = new BonbastSource(_http);
        var tgju         = new TgjuSource(_http);
        var alanchand    = new AlanchandSource(_http);
        var frankfurter  = new FrankfurterSource(_http);

        // Each entry: ordered fallback list + which categories it covers
        _pipeline =
        [
            ([goldApi, alphaV],           [ItemCategory.Commodity]),
            ([oil, alphaV],               [ItemCategory.Commodity]),
            ([coinGecko, binance],        [ItemCategory.Crypto]),
            ([tgju, bonbast, alanchand],  [ItemCategory.CurrencyToToman, ItemCategory.IranGold]),
        ];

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
