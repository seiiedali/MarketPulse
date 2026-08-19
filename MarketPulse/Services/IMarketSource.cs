using MarketPulse.Models;

namespace MarketPulse.Services;

public interface IMarketSource
{
    string SourceId { get; }
    Task<IReadOnlyList<MarketItem>> FetchAsync(CancellationToken ct = default);
}
