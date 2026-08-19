using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

// Provides copper, natural gas, wheat, corn as Alpha Vantage commodity fallback
public class AlphaVantageSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.AlphaVantage.Id;

    private static readonly (string func, string id, string name, string symbol)[] Commodities =
    [
        ("COPPER",       "copper_usd",  "Copper",       "XCU"),
        ("NATURAL_GAS",  "natgas_usd",  "Natural Gas",  "NG"),
        ("WHEAT",        "wheat_usd",   "Wheat",        "WHEAT"),
        ("CORN",         "corn_usd",    "Corn",         "CORN"),
        ("CRUDE_OIL_WTI","wti_usd",     "WTI Crude",    "WTI"),
        ("BRENT",        "brent_usd",   "Brent Crude",  "BRENT"),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var results = new List<MarketItem>();
        foreach (var (func, id, name, sym) in Commodities)
        {
            if (!AlphaVantageQuota.TryConsume()) break; // daily budget exhausted — stop, keep what we have

            try
            {
                var url = $"https://www.alphavantage.co/query?function={func}&interval=monthly&apikey={ApiKeys.AlphaVantage}";
                var json = await http.GetFromJsonAsync<JsonObject>(url, ct);
                if (json is null) continue;

                var data = json["data"]?.AsArray();
                if (data is null || data.Count == 0) continue;

                var latestStr = data[0]?["value"]?.GetValue<string>();
                if (!decimal.TryParse(latestStr, out var price) || price <= 0) continue;

                decimal prevPrice = 0;
                if (data.Count > 1)
                    decimal.TryParse(data[1]?["value"]?.GetValue<string>(), out prevPrice);

                var chg = prevPrice > 0 ? price - prevPrice : 0;
                var pct = prevPrice > 0 ? (chg / prevPrice) * 100 : 0;

                results.Add(new MarketItem
                {
                    Id              = id,
                    Name            = name,
                    Symbol          = sym,
                    Currency        = "USD",
                    Category        = ItemCategory.Commodity,
                    Price           = price,
                    Change24h       = chg,
                    ChangePercent24h= pct,
                    Source          = SourceInfo.AlphaVantage,
                    LastUpdated     = DateTime.Now,
                });
            }
            catch { }
        }
        return results;
    }
}
