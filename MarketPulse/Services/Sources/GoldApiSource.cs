using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

public class GoldApiSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.GoldApi.Id;

    private static readonly (string symbol, string id, string name)[] Metals =
    [
        ("XAU", "gold_usd",      "Gold"),
        ("XAG", "silver_usd",    "Silver"),
        ("XPT", "platinum_usd",  "Platinum"),
        ("XPD", "palladium_usd", "Palladium"),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var results = new List<MarketItem>();
        foreach (var (sym, id, name) in Metals)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Get,
                    $"https://www.goldapi.io/api/{sym}/USD");
                req.Headers.Add("x-access-token", ApiKeys.GoldApi);
                var resp = await http.SendAsync(req, ct);
                if (!resp.IsSuccessStatusCode) continue;
                var json = await resp.Content.ReadFromJsonAsync<JsonObject>(ct);
                if (json is null) continue;

                var price = json["price"]?.GetValue<decimal>() ?? 0;
                var ch    = json["ch"]?.GetValue<decimal>()    ?? 0;
                var chp   = json["chp"]?.GetValue<decimal>()   ?? 0;

                results.Add(new MarketItem
                {
                    Id              = id,
                    Name            = name,
                    Symbol          = sym,
                    Currency        = "USD",
                    Category        = ItemCategory.Commodity,
                    IsPinnedDefault = sym is "XAU" or "XAG",
                    Price           = price,
                    Change24h       = ch,
                    ChangePercent24h= chp,
                    Source          = SourceInfo.GoldApi,
                    LastUpdated     = DateTime.Now,
                });
            }
            catch { /* skip this metal on error */ }
        }
        return results;
    }
}
