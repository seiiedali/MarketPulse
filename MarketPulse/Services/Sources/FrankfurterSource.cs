using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

// ECB rates via frankfurter.dev — completely free, no key
public class FrankfurterSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.Frankfurter.Id;

    // Provides USD-based cross rates for commodity page currency context
    private static readonly (string code, string name)[] Currencies =
    [
        ("EUR", "Euro"),
        ("GBP", "British Pound"),
        ("CHF", "Swiss Franc"),
        ("JPY", "Japanese Yen"),
        ("CAD", "Canadian Dollar"),
        ("AUD", "Australian Dollar"),
        ("CNY", "Chinese Yuan"),
        ("SEK", "Swedish Krona"),
        ("NOK", "Norwegian Krone"),
        ("DKK", "Danish Krone"),
        ("HUF", "Hungarian Forint"),
        ("MYR", "Malaysian Ringgit"),
        ("SGD", "Singapore Dollar"),
        ("HKD", "Hong Kong Dollar"),
        ("TRY", "Turkish Lira"),
        ("RUB", "Russian Ruble"),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        JsonObject? json;
        try
        {
            var url = "https://api.frankfurter.dev/v1/latest?base=USD";
            json = await http.GetFromJsonAsync<JsonObject>(url, ct);
        }
        catch { return []; }
        if (json is null) return [];

        var rates = json["rates"]?.AsObject();
        if (rates is null) return [];

        var results = new List<MarketItem>();
        foreach (var (code, name) in Currencies)
        {
            if (!rates.TryGetPropertyValue(code, out var rateNode)) continue;
            var rate = rateNode?.GetValue<decimal>() ?? 0;
            if (rate <= 0) continue;

            // rate = how many of `code` per 1 USD → invert for USD per currency
            results.Add(new MarketItem
            {
                Id       = $"{code.ToLower()}_usd",
                Name     = name,
                Symbol   = code,
                Currency = "USD",
                Category = ItemCategory.Commodity, // used as FX reference only
                Price    = Math.Round(1m / rate, 6),
                Source   = SourceInfo.Frankfurter,
                LastUpdated = DateTime.Now,
            });
        }
        return results;
    }
}
