namespace MarketPulse.Models;

public enum SourceKind { Api, Scrape }

public record SourceInfo(
    string Id,
    string ShortCode,
    string Name,
    string Url,
    string HexColor,
    SourceKind Kind = SourceKind.Api,
    string Description = "",
    string UsageLimit = "No published limit",
    bool RequiresApiKey = false
)
{
    public static readonly SourceInfo GoldApi = new("goldapi", "GA", "GoldAPI.io", "https://goldapi.io", "#FFD700",
        SourceKind.Api, "Live spot prices for gold, silver, platinum & palladium (XAU/XAG/XPT/XPD).",
        "Rate limits vary by plan tier", true);

    public static readonly SourceInfo OilPrice = new("oilprice", "OP", "OilPriceAPI", "https://oilpriceapi.com", "#2E8B57",
        SourceKind.Api, "WTI & Brent crude oil prices.",
        "Free tier: limited requests/month", true);

    public static readonly SourceInfo AlphaVantage = new("alphav", "AV", "Alpha Vantage", "https://alphavantage.co", "#7B2D8B",
        SourceKind.Api, "Copper, natural gas, wheat, corn — and a fallback for oil/metals.",
        "25 requests/day free tier (app self-limits to 20/day)", true);

    public static readonly SourceInfo CoinGecko = new("coingecko", "CG", "CoinGecko", "https://coingecko.com", "#8DC63F",
        SourceKind.Api, "Top 20 cryptocurrencies by market cap.",
        "~100 requests/min (public API)", false);

    public static readonly SourceInfo Binance = new("binance", "BN", "Binance", "https://binance.com", "#F0B90B",
        SourceKind.Api, "Crypto fallback via Binance's public ticker API.",
        "Public API, generous rate limit", false);

    public static readonly SourceInfo Bonbast = new("bonbast", "BB", "Bonbast.com", "https://bonbast.com", "#005B96",
        SourceKind.Scrape, "Iranian open-market currency rates and 18K gold.",
        "Unofficial endpoint, no published limit", false);

    public static readonly SourceInfo Tgju = new("tgju", "TJ", "TGJU.org", "https://tgju.org", "#E63946",
        SourceKind.Api, "Iranian currencies plus gold & coin prices (primary Iran source).",
        "Public indicator API, no published limit", false);

    public static readonly SourceInfo Alanchand = new("alanchand", "AC", "AlanChand.com", "https://alanchand.com", "#FF6B35",
        SourceKind.Scrape, "HTML fallback for USDT/Toman and Iran gold prices.",
        "Scraped page, no published limit", false);

    public static readonly SourceInfo Frankfurter = new("frankfurter", "FF", "Frankfurter (ECB)", "https://frankfurter.dev", "#003399",
        SourceKind.Api, "ECB FX cross rates. Not currently wired into any table.",
        "Free, no published limit", false);

    public static readonly SourceInfo Cached = new("cached", "—", "Cached", "", "#888888",
        SourceKind.Api, "Last known value from local cache.", "", false);

    public static readonly IReadOnlyList<SourceInfo> All =
    [
        GoldApi, OilPrice, AlphaVantage, CoinGecko, Binance, Bonbast, Tgju, Alanchand, Frankfurter
    ];

    private static readonly Dictionary<string, SourceInfo> ById =
        All.Append(Cached).ToDictionary(s => s.Id);

    public static SourceInfo FromId(string? id) =>
        id is not null && ById.TryGetValue(id, out var s) ? s : Cached;
}
