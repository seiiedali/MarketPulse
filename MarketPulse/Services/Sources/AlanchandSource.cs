using System.Net.Http;
using HtmlAgilityPack;
using MarketPulse.Models;

namespace MarketPulse.Services.Sources;

// Fallback HTML scraper for alanchand.com — covers USDT/Toman and Iran gold
public class AlanchandSource(HttpClient http) : IMarketSource
{
    public string SourceId => SourceInfo.Alanchand.Id;

    public async Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default)
    {
        var results = new List<MarketItem>();

        // Crypto prices in Toman (USDT/TMN specifically)
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "https://alanchand.com/en/crypto-price");
            req.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            var html = await (await http.SendAsync(req, ct)).Content.ReadAsStringAsync(ct);
            var doc  = new HtmlDocument();
            doc.LoadHtml(html);

            // USDT to Toman row
            var rows = doc.DocumentNode.SelectNodes("//table//tr");
            if (rows != null)
            {
                foreach (var row in rows)
                {
                    var cells = row.SelectNodes("td");
                    if (cells == null || cells.Count < 3) continue;
                    var sym   = cells[0].InnerText.Trim().ToUpperInvariant();
                    if (sym != "USDT") continue;
                    var priceStr = cells[2].InnerText.Trim().Replace(",", "");
                    if (!decimal.TryParse(priceStr, out var price) || price <= 0) continue;

                    results.Add(new MarketItem
                    {
                        Id              = "usdt_tmn",
                        Name            = "تتر",
                        Symbol          = "USDT",
                        Currency        = "TMN",
                        Category        = ItemCategory.CurrencyToToman,
                        IsPinnedDefault = true,
                        Price           = price,
                        Source          = SourceInfo.Alanchand,
                        LastUpdated     = DateTime.Now,
                    });
                    break;
                }
            }
        }
        catch { }

        // Iran gold page
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Get, "https://alanchand.com/en/gold-price");
            req.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            var html = await (await http.SendAsync(req, ct)).Content.ReadAsStringAsync(ct);
            var doc  = new HtmlDocument();
            doc.LoadHtml(html);

            var rows = doc.DocumentNode.SelectNodes("//table//tr | //div[contains(@class,'price-row')]");
            if (rows != null)
            {
                foreach (var row in rows)
                {
                    var cells = row.SelectNodes("td");
                    if (cells == null || cells.Count < 2) continue;
                    var label    = cells[0].InnerText.Trim();
                    var priceStr = cells[1].InnerText.Trim().Replace(",", "");
                    if (!decimal.TryParse(priceStr, out var price) || price <= 0) continue;

                    var (id, name, sym, cat, pinned) = label.ToLowerInvariant() switch
                    {
                        var s when s.Contains("emami") || (s.Contains("sekk") && s.Contains("full"))
                            => ("sekke_tmn",   "سکه امامی",  "EMAMI", ItemCategory.IranGold, true),
                        var s when s.Contains("half")
                            => ("nim_tmn",     "نیم سکه",    "NIM",   ItemCategory.IranGold, false),
                        var s when s.Contains("quarter")
                            => ("rob_tmn",     "ربع سکه",    "ROB",   ItemCategory.IranGold, false),
                        var s when s.Contains("18") || s.Contains("750")
                            => ("gold18g_tmn", "طلای ۱۸ عیار","18K",  ItemCategory.IranGold, true),
                        var s when s.Contains("24") || s.Contains("995")
                            => ("gold24g_tmn", "طلای ۲۴ عیار","24K",  ItemCategory.IranGold, false),
                        _ => ("", "", "", ItemCategory.IranGold, false)
                    };
                    if (string.IsNullOrEmpty(id)) continue;

                    // Alanchand shows prices in Toman already
                    results.Add(new MarketItem
                    {
                        Id              = id,
                        Name            = name,
                        Symbol          = sym,
                        Currency        = "TMN",
                        Category        = cat,
                        IsPinnedDefault = pinned,
                        Price           = price,
                        Source          = SourceInfo.Alanchand,
                        LastUpdated     = DateTime.Now,
                    });
                }
            }
        }
        catch { }

        return results;
    }
}
