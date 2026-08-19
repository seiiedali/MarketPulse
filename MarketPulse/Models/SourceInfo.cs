namespace MarketPulse.Models;

public record SourceInfo(
    string Id,
    string ShortCode,
    string Name,
    string Url,
    string HexColor
)
{
    public static readonly SourceInfo GoldApi     = new("goldapi",     "GA",  "GoldAPI.io",       "https://goldapi.io",         "#FFD700");
    public static readonly SourceInfo OilPrice    = new("oilprice",    "OP",  "OilPriceAPI",      "https://oilpriceapi.com",    "#2E8B57");
    public static readonly SourceInfo AlphaVantage= new("alphav",      "AV",  "Alpha Vantage",    "https://alphavantage.co",    "#7B2D8B");
    public static readonly SourceInfo CoinGecko   = new("coingecko",   "CG",  "CoinGecko",        "https://coingecko.com",      "#8DC63F");
    public static readonly SourceInfo Binance     = new("binance",     "BN",  "Binance",          "https://binance.com",        "#F0B90B");
    public static readonly SourceInfo Bonbast     = new("bonbast",     "BB",  "Bonbast.com",      "https://bonbast.com",        "#005B96");
    public static readonly SourceInfo Tgju        = new("tgju",        "TJ",  "TGJU.org",         "https://tgju.org",           "#E63946");
    public static readonly SourceInfo Alanchand   = new("alanchand",   "AC",  "AlanChand.com",    "https://alanchand.com",      "#FF6B35");
    public static readonly SourceInfo Frankfurter = new("frankfurter", "FF",  "Frankfurter (ECB)","https://frankfurter.dev",    "#003399");
    public static readonly SourceInfo Cached      = new("cached",      "—",  "Cached",            "",                           "#888888");

    public static readonly IReadOnlyList<SourceInfo> All =
    [
        GoldApi, OilPrice, AlphaVantage, CoinGecko, Binance, Bonbast, Tgju, Alanchand, Frankfurter
    ];

    private static readonly Dictionary<string, SourceInfo> ById =
        All.Append(Cached).ToDictionary(s => s.Id);

    public static SourceInfo FromId(string? id) =>
        id is not null && ById.TryGetValue(id, out var s) ? s : Cached;
}
