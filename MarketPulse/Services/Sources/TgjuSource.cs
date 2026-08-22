using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

// TGJU.org public API — Iranian currency, gold and coin prices
public class TgjuSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.Tgju.Id;

    private record TgjuItem(string ApiKey, string Id, string Name, string Symbol,
        ItemCategory Category, bool Pinned, string Currency = "TMN");

    private static readonly TgjuItem[] Items =
    [
        new("price_dollar_rl",  "usd_tmn",      "دلار آمریکا",    "USD",   ItemCategory.CurrencyToToman, true),
        new("price_eur",        "eur_tmn",      "یورو",           "EUR",   ItemCategory.CurrencyToToman, false),
        new("price_gbp",        "gbp_tmn",      "پوند انگلیس",   "GBP",   ItemCategory.CurrencyToToman, false),
        new("price_aed",        "aed_tmn",      "درهم امارات",   "AED",   ItemCategory.CurrencyToToman, false),
        new("price_cad",        "cad_tmn",      "دلار کانادا",   "CAD",   ItemCategory.CurrencyToToman, false),
        new("price_aud",        "aud_tmn",      "دلار استرالیا", "AUD",   ItemCategory.CurrencyToToman, false),
        new("price_chf",        "chf_tmn",      "فرانک سوئیس",  "CHF",   ItemCategory.CurrencyToToman, false),
        new("price_cny",        "cny_tmn",      "یوان چین",      "CNY",   ItemCategory.CurrencyToToman, false),
        new("price_jpy",        "jpy_tmn",      "ین ژاپن",       "JPY",   ItemCategory.CurrencyToToman, false),
        new("price_try",        "try_tmn",      "لیر ترکیه",     "TRY",   ItemCategory.CurrencyToToman, false),
        new("price_rub",        "rub_tmn",      "روبل روسیه",    "RUB",   ItemCategory.CurrencyToToman, false),

        new("geram18",          "gold18g_tmn",  "طلای ۱۸ عیار",  "18K",   ItemCategory.IranGold, true),
        new("geram24",          "gold24g_tmn",  "طلای ۲۴ عیار",  "24K",   ItemCategory.IranGold, false),
        new("mesghal",          "mesghal_tmn",  "مثقال طلا",     "MESG",  ItemCategory.IranGold, false),
        new("sekee",            "sekke_tmn",    "سکه امامی",     "EMAMI", ItemCategory.IranGold, true),
        new("sekeb",            "azadi_tmn",    "سکه آزادی",     "AZADI", ItemCategory.IranGold, false),
        new("nim",               "nim_tmn",      "نیم سکه",       "NIM",   ItemCategory.IranGold, false),
        new("rob",               "rob_tmn",      "ربع سکه",       "ROB",   ItemCategory.IranGold, false),
        new("gerami",            "gram_coin_tmn", "سکه گرمی",     "GRAM",  ItemCategory.IranGold, false),
    ];

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var results = new List<MarketItem>();
        foreach (var item in Items)
        {
            try
            {
                var url = $"https://api.tgju.org/v1/market/indicator/summary-table-data/{item.ApiKey}";
                var json = await http.GetFromJsonAsync<JsonObject>(url, ct);
                if (json is null) continue;

                var data = json["data"]?.AsArray();
                if (data is null || data.Count == 0) continue;

                var first = data[0]?.AsArray();
                if (first is null || first.Count < 2) continue;

                // tgju data[0] is [price_string, date, time, change, change_pct, ...]
                var priceStr = first[0]?.GetValue<string>()?.Replace(",", "");
                if (!decimal.TryParse(priceStr, out var price) || price <= 0) continue;

                // Convert Rials to Toman (÷10)
                price /= 10;

                decimal chPct = 0;
                if (first.Count > 4)
                {
                    var pctStr = first[4]?.GetValue<string>()?.TrimEnd('%');
                    decimal.TryParse(pctStr, out chPct);
                }

                results.Add(new MarketItem
                {
                    Id              = item.Id,
                    Name            = item.Name,
                    Symbol          = item.Symbol,
                    Currency        = item.Currency,
                    Category        = item.Category,
                    IsPinnedDefault = item.Pinned,
                    Price           = price,
                    Change24h       = price * chPct / 100,
                    ChangePercent24h= chPct,
                    Source          = SourceInfo.Tgju,
                    LastUpdated     = DateTime.Now,
                });
            }
            catch { }
        }
        return results;
    }
}
