using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

public class OilPriceSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.OilPrice.Id;

    private static readonly (string code, string id, string name)[] Oils =
    [
        ("BRENT_CRUDE_USD", "brent_usd", "Brent Crude"),
        ("WTI_USD",         "wti_usd",   "WTI Crude"),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var results = new List<MarketItem>();
        foreach (var (code, id, name) in Oils)
        {
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Get,
                    $"https://api.oilpriceapi.com/v1/prices/latest?by_code={code}");
                req.Headers.Add("Authorization", $"Token {ApiKeys.OilPrice}");
                var resp = await http.SendAsync(req, ct);
                if (!resp.IsSuccessStatusCode) continue;
                var json = await resp.Content.ReadFromJsonAsync<JsonObject>(ct);
                if (json is null) continue;

                var data  = json["data"]?.AsObject();
                var price = data?["price"]?.GetValue<decimal>() ?? 0;

                results.Add(new MarketItem
                {
                    Id              = id,
                    Name            = name,
                    Symbol          = code,
                    Currency        = "USD",
                    Category        = ItemCategory.Commodity,
                    IsPinnedDefault = code == "BRENT_CRUDE_USD",
                    Price           = price,
                    Source          = SourceInfo.OilPrice,
                    LastUpdated     = DateTime.Now,
                });
            }
            catch { }
        }
        return results;
    }
}
