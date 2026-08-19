using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

// Fallback for crypto when CoinGecko fails
public class BinanceSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.Binance.Id;

    private static readonly (string pair, string id, string name, string symbol)[] Pairs =
    [
        ("BTCUSDT",  "btc_usd",  "Bitcoin",    "BTC"),
        ("ETHUSDT",  "eth_usd",  "Ethereum",   "ETH"),
        ("BNBUSDT",  "bnb_usd",  "BNB",        "BNB"),
        ("XRPUSDT",  "xrp_usd",  "XRP",        "XRP"),
        ("SOLUSDT",  "sol_usd",  "Solana",     "SOL"),
        ("DOGEUSDT", "doge_usd", "Dogecoin",   "DOGE"),
        ("ADAUSDT",  "ada_usd",  "Cardano",    "ADA"),
        ("AVAXUSDT", "avax_usd", "Avalanche",  "AVAX"),
        ("DOTUSDT",  "dot_usd",  "Polkadot",   "DOT"),
        ("LINKUSDT", "link_usd", "Chainlink",  "LINK"),
        ("LTCUSDT",  "ltc_usd",  "Litecoin",   "LTC"),
        ("BCHUSDT",  "bch_usd",  "Bitcoin Cash","BCH"),
        ("XLMUSDT",  "xlm_usd",  "Stellar",    "XLM"),
        ("ATOMUSDT", "atom_usd", "Cosmos",     "ATOM"),
        ("TRXUSDT",  "trx_usd",  "TRON",       "TRX"),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var symbols = "[" + string.Join(",", Pairs.Select(p => $"\"{p.pair}\"")) + "]";
        var url = $"https://api.binance.com/api/v3/ticker/24hr?symbols={Uri.EscapeDataString(symbols)}";

        JsonArray? arr;
        try { arr = await http.GetFromJsonAsync<JsonArray>(url, ct); }
        catch { return []; }
        if (arr is null) return [];

        var map = arr
            .OfType<JsonObject>()
            .ToDictionary(
                o => o["symbol"]?.GetValue<string>() ?? "",
                o => o
            );

        var results = new List<MarketItem>();
        foreach (var (pair, id, name, sym) in Pairs)
        {
            if (!map.TryGetValue(pair, out var node)) continue;
            var price    = node["lastPrice"]?.GetValue<string>()  is { } p  && decimal.TryParse(p, out var pv)  ? pv  : 0;
            var pctStr   = node["priceChangePercent"]?.GetValue<string>();
            var pct      = decimal.TryParse(pctStr, out var pctv) ? pctv : 0;
            var chStr    = node["priceChange"]?.GetValue<string>();
            var ch       = decimal.TryParse(chStr, out var chv) ? chv : 0;

            results.Add(new MarketItem
            {
                Id              = id,
                Name            = name,
                Symbol          = sym,
                Currency        = "USD",
                Category        = ItemCategory.Crypto,
                Price           = price,
                Change24h       = ch,
                ChangePercent24h= pct,
                Source          = SourceInfo.Binance,
                LastUpdated     = DateTime.Now,
            });
        }
        return results;
    }
}
