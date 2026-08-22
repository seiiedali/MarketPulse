using MarketPulse.Models;

namespace MarketPulse.Services;

// A fallback chain: sources are tried in order until one returns data.
// Used both by MarketDataService's refresh pipeline and by the Sources page
// to display/edit which sources feed which tables.
public sealed record SourceGroup(
    string Id,
    string DisplayName,
    string TablesUsed,
    IMarketSource[] AllSources,
    ItemCategory[] Categories);
