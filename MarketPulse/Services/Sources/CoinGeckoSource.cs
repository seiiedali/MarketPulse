using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

public class CoinGeckoSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.CoinGecko.Id;

    // CoinGecko IDs for top coins
    private static readonly (string cgId, string id, string name, string symbol, bool pinned)[] Coins =
    [
        ("bitcoin",          "btc_usd",   "Bitcoin",    "BTC",  true),
        ("ethereum",         "eth_usd",   "Ethereum",   "ETH",  false),
        ("tether",           "usdt_usd",  "Tether",     "USDT", false),
        ("binancecoin",      "bnb_usd",   "BNB",        "BNB",  false),
        ("ripple",           "xrp_usd",   "XRP",        "XRP",  false),
        ("solana",           "sol_usd",   "Solana",     "SOL",  false),
        ("usd-coin",         "usdc_usd",  "USD Coin",   "USDC", false),
        ("dogecoin",         "doge_usd",  "Dogecoin",   "DOGE", false),
        ("cardano",          "ada_usd",   "Cardano",    "ADA",  false),
        ("avalanche-2",      "avax_usd",  "Avalanche",  "AVAX", false),
        ("polkadot",         "dot_usd",   "Polkadot",   "DOT",  false),
        ("chainlink",        "link_usd",  "Chainlink",  "LINK", false),
        ("litecoin",         "ltc_usd",   "Litecoin",   "LTC",  false),
        ("bitcoin-cash",     "bch_usd",   "Bitcoin Cash","BCH", false),
        ("algorand",         "algo_usd",  "Algorand",   "ALGO", false),
        ("stellar",          "xlm_usd",   "Stellar",    "XLM",  false),
        ("cosmos",           "atom_usd",  "Cosmos",     "ATOM", false),
        ("vechain",          "vet_usd",   "VeChain",    "VET",  false),
        ("tron",             "trx_usd",   "TRON",       "TRX",  false),
        ("monero",           "xmr_usd",   "Monero",     "XMR",  false),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var ids  = string.Join(",", Coins.Select(c => c.cgId));
        var url  = $"https://api.coingecko.com/api/v3/simple/price?ids={ids}&vs_currencies=usd&include_24hr_change=true&include_24hr_vol=true";

        JsonObject? json;
        try
        {
            json = await http.GetFromJsonAsync<JsonObject>(url, ct);
        }
        catch { return []; }

        if (json is null) return [];

        var results = new List<MarketItem>();
        foreach (var (cgId, id, name, sym, pinned) in Coins)
        {
            var node = json[cgId]?.AsObject();
            if (node is null) continue;

            var price = node["usd"]?.GetValue<decimal>()            ?? 0;
            var pct   = node["usd_24h_change"]?.GetValue<decimal>() ?? 0;

            results.Add(new MarketItem
            {
                Id              = id,
                Name            = name,
                Symbol          = sym,
                Currency        = "USD",
                Category        = ItemCategory.Crypto,
                IsPinnedDefault = pinned,
                Price           = price,
                Change24h       = price * pct / 100,
                ChangePercent24h= pct,
                Source          = SourceInfo.CoinGecko,
                LastUpdated     = DateTime.Now,
            });
        }
        return results;
    }
}
