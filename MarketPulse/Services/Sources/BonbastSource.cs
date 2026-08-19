using System.Net.Http.Json;
using System.Text.Json.Nodes;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

// Bonbast.com — open-market USD/IRR rates + gold
public class BonbastSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.Bonbast.Id;

    private static readonly Dictionary<string, (string id, string name, string symbol, ItemCategory cat, bool pinned)> _map = new()
    {
        ["usd"]   = ("usd_tmn",      "دلار آمریکا",  "USD",   ItemCategory.CurrencyToToman, true),
        ["eur"]   = ("eur_tmn",      "یورو",         "EUR",   ItemCategory.CurrencyToToman, false),
        ["gbp"]   = ("gbp_tmn",      "پوند انگلیس", "GBP",   ItemCategory.CurrencyToToman, false),
        ["chf"]   = ("chf_tmn",      "فرانک سوئیس","CHF",   ItemCategory.CurrencyToToman, false),
        ["cad"]   = ("cad_tmn",      "دلار کانادا","CAD",   ItemCategory.CurrencyToToman, false),
        ["aud"]   = ("aud_tmn",      "دلار استرالیا","AUD",  ItemCategory.CurrencyToToman, false),
        ["sek"]   = ("sek_tmn",      "کرون سوئد",  "SEK",   ItemCategory.CurrencyToToman, false),
        ["nok"]   = ("nok_tmn",      "کرون نروژ",  "NOK",   ItemCategory.CurrencyToToman, false),
        ["rub"]   = ("rub_tmn",      "روبل روسیه", "RUB",   ItemCategory.CurrencyToToman, false),
        ["thb"]   = ("thb_tmn",      "بات تایلند", "THB",   ItemCategory.CurrencyToToman, false),
        ["sgd"]   = ("sgd_tmn",      "دلار سنگاپور","SGD",  ItemCategory.CurrencyToToman, false),
        ["hkd"]   = ("hkd_tmn",      "دلار هنگ‌کنگ","HKD", ItemCategory.CurrencyToToman, false),
        ["azn"]   = ("azn_tmn",      "منات آذربایجان","AZN",ItemCategory.CurrencyToToman, false),
        ["amd"]   = ("amd_tmn",      "درام ارمنستان","AMD", ItemCategory.CurrencyToToman, false),
        ["dkk"]   = ("dkk_tmn",      "کرون دانمارک","DKK", ItemCategory.CurrencyToToman, false),
        ["aed"]   = ("aed_tmn",      "درهم امارات","AED",  ItemCategory.CurrencyToToman, false),
        ["jpy"]   = ("jpy_tmn",      "ین ژاپن",   "JPY",   ItemCategory.CurrencyToToman, false),
        ["try"]   = ("try_tmn",      "لیر ترکیه", "TRY",   ItemCategory.CurrencyToToman, false),
        ["cny"]   = ("cny_tmn",      "یوان چین",  "CNY",   ItemCategory.CurrencyToToman, false),
        ["huf"]   = ("huf_tmn",      "فورینت مجارستان","HUF",ItemCategory.CurrencyToToman, false),
        ["myr"]   = ("myr_tmn",      "رینگیت مالزی","MYR", ItemCategory.CurrencyToToman, false),
        ["afn"]   = ("afn_tmn",      "افغانی",     "AFN",  ItemCategory.CurrencyToToman, false),
        ["kwd"]   = ("kwd_tmn",      "دینار کویت","KWD",   ItemCategory.CurrencyToToman, false),
        ["iqd"]   = ("iqd_tmn",      "دینار عراق","IQD",   ItemCategory.CurrencyToToman, false),
        ["gold"]  = ("gold18g_tmn",  "طلای ۱۸ عیار","18K", ItemCategory.IranGold, true),
    };

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        JsonObject? json;
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "https://bonbast.com/json");
            req.Headers.Add("Referer", "https://bonbast.com/");
            req.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            json = await (await http.SendAsync(req, ct)).Content.ReadFromJsonAsync<JsonObject>(ct);
        }
        catch { return []; }
        if (json is null) return [];

        var results = new List<MarketItem>();
        foreach (var (key, (id, name, sym, cat, pinned)) in _map)
        {
            var node = json[key]?.AsObject();
            if (node is null) continue;

            var sell  = node["s"]?.GetValue<string>()?.Replace(",", "");
            var buy   = node["b"]?.GetValue<string>()?.Replace(",", "");
            if (!decimal.TryParse(sell ?? buy, out var priceRials) || priceRials <= 0) continue;

            // bonbast values are already in Toman
            results.Add(new MarketItem
            {
                Id              = id,
                Name            = name,
                Symbol          = sym,
                Currency        = "TMN",
                Category        = cat,
                IsPinnedDefault = pinned,
                Price           = priceRials,
                Source          = SourceInfo.Bonbast,
                LastUpdated     = DateTime.Now,
            });
        }
        return results;
    }
}
