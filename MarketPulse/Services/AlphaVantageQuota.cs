using System.Text.Json;

namespace MarketPulse.Services;

// Alpha Vantage's free tier allows 25 calls/day, and AlphaVantageSource burns one call
// per commodity (6 calls per fetch). It's only ever used as a fallback, but if the
// primary source is down for a while, repeated fallback attempts can exhaust the quota
// and get the key rate-limited. This tracks a persisted daily budget so we stop early
// and just fall back to cached data instead of erroring out mid-fetch.
public static class AlphaVantageQuota
{
    private const int DailyLimit = 20; // leave a 5-call buffer under the real 25/day cap

    private static readonly string QuotaFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MarketPulse", "av_quota.json");

    private record State(DateOnly Date, int Count);

    private static readonly object Sync = new();

    public static bool TryConsume()
    {
        lock (Sync)
        {
            var state = ReadState();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (state.Date != today) state = new State(today, 0);

            if (state.Count >= DailyLimit) return false;

            WriteState(state with { Count = state.Count + 1 });
            return true;
        }
    }

    private static State ReadState()
    {
        try
        {
            if (!File.Exists(QuotaFile)) return new State(DateOnly.MinValue, 0);
            var json = File.ReadAllText(QuotaFile);
            return JsonSerializer.Deserialize<State>(json) ?? new State(DateOnly.MinValue, 0);
        }
        catch
        {
            return new State(DateOnly.MinValue, 0);
        }
    }

    private static void WriteState(State state)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(QuotaFile)!);
            File.WriteAllText(QuotaFile, JsonSerializer.Serialize(state));
        }
        catch { /* non-critical */ }
    }
}
