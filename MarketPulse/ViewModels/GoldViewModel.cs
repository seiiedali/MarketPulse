using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MarketPulse.Models;
using MarketPulse.Services;

namespace MarketPulse.ViewModels;

// A gold/coin row plus its computed "bubble" (market price premium over intrinsic
// gold value). Rebuilt fresh from a MarketItem snapshot on every refresh, so it
// doesn't need its own change notification.
public sealed class GoldRow
{
    public required MarketItem Item { get; init; }
    public string Name => Item.Name;
    public string Symbol => Item.Symbol;
    public string FormattedPrice => Item.FormattedPrice;
    public string FormattedChange => Item.FormattedChange;
    public decimal ChangePercent24h => Item.ChangePercent24h;
    public SourceInfo Source => Item.Source;

    public bool HasBubble { get; init; }
    public decimal BubbleAmount { get; init; }
    public decimal BubblePercent { get; init; }

    public string FormattedBubble => HasBubble
        ? (BubbleAmount >= 0 ? "+" : "") + BubbleAmount.ToString("N0") + " تومان"
        : "—";

    public string FormattedBubblePercent => HasBubble
        ? (BubblePercent >= 0 ? "+" : "") + BubblePercent.ToString("F1") + "%"
        : "—";
}

public partial class GoldViewModel : BaseViewModel
{
    // Approximate fine-gold content in grams (gross coin weight × ~.900 fineness).
    // Emami and Bahar Azadi full coins share the same physical spec.
    private static readonly Dictionary<string, decimal> CoinFineGoldGrams = new()
    {
        ["sekke_tmn"]     = 7.32m,  // Emami (full)
        ["azadi_tmn"]     = 7.32m,  // Bahar Azadi (full)
        ["nim_tmn"]       = 3.66m,  // Half
        ["rob_tmn"]       = 1.83m,  // Quarter
        ["gram_coin_tmn"] = 0.90m,  // Gram coin
    };

    private const decimal GramsPerTroyOunce = 31.1034768m;
    private const decimal Purity24K    = 0.999m;
    private const decimal Purity18K    = 0.750m;
    private const decimal MesghalGrams = 4.6083m;

    public ObservableCollection<GoldRow> Items { get; } = [];

    [ObservableProperty] private string _xauUsdText    = "—";
    [ObservableProperty] private string _usdTmnText    = "—";
    [ObservableProperty] private string _goldParityText = "—";

    public GoldViewModel(MarketDataService svc) : base(svc) => SeedFromCache();

    protected override void OnDataRefreshed(IReadOnlyList<MarketItem> items)
    {
        LastRefreshed = DateTime.Now;
        var byId = items.ToDictionary(i => i.Id);

        // Intrinsic Toman value of one gram of pure (999) gold, derived live from
        // the global XAU/USD spot and the USD/Toman rate.
        decimal fineGramToman = 0;
        if (byId.TryGetValue("gold_usd", out var xau) && byId.TryGetValue("usd_tmn", out var usd)
            && xau.Price > 0 && usd.Price > 0)
            fineGramToman = xau.Price / GramsPerTroyOunce * usd.Price;

        XauUsdText     = byId.TryGetValue("gold_usd", out var x) ? x.FormattedPrice : "—";
        UsdTmnText     = byId.TryGetValue("usd_tmn", out var u) ? u.FormattedPrice : "—";
        GoldParityText = fineGramToman > 0 ? fineGramToman.ToString("N0") + " تومان/گرم" : "—";

        var rows = new List<GoldRow>();
        foreach (var item in items.Where(i => i.Category == ItemCategory.IranGold))
        {
            var intrinsic = IntrinsicPrice(item.Id, fineGramToman);
            var hasBubble = intrinsic > 0;
            rows.Add(new GoldRow
            {
                Item          = item,
                HasBubble     = hasBubble,
                BubbleAmount  = hasBubble ? item.Price - intrinsic : 0,
                BubblePercent = hasBubble ? (item.Price - intrinsic) / intrinsic * 100 : 0,
            });
        }

        // Include the raw global spot price for reference/context.
        if (byId.TryGetValue("gold_usd", out var xauRow))
            rows.Add(new GoldRow { Item = xauRow, HasBubble = false });

        Items.Clear();
        foreach (var row in rows) Items.Add(row);
        ApplySort();
    }

    private static decimal IntrinsicPrice(string id, decimal fineGramToman)
    {
        if (fineGramToman <= 0) return 0;
        return id switch
        {
            "gold18g_tmn" => fineGramToman * Purity18K,
            "gold24g_tmn" => fineGramToman * Purity24K,
            "mesghal_tmn" => fineGramToman * Purity18K * MesghalGrams,
            _ when CoinFineGoldGrams.TryGetValue(id, out var g) => fineGramToman * g,
            _ => 0,
        };
    }

    protected override void ApplySort()
    {
        Func<GoldRow, object?> key = SortColumn switch
        {
            "Price"  => r => r.Item.Price,
            "Bubble" => r => r.BubbleAmount,
            "Change" => r => r.ChangePercent24h,
            "Symbol" => r => r.Symbol,
            _        => r => r.Name,
        };
        SortCollection(Items, key, SortAscending);
    }
}
