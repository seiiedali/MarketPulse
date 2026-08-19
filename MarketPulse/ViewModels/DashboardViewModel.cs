using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarketPulse.Models;
using MarketPulse.Services;

namespace MarketPulse.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    // Default pinned IDs in display order
    private static readonly string[] DefaultPins =
    [
        "usdt_tmn", "usd_tmn", "gold18g_tmn", "sekke_tmn",
        "gold_usd", "silver_usd", "btc_usd", "brent_usd"
    ];

    public ObservableCollection<MarketItem> PinnedItems { get; } = [];

    public DashboardViewModel(MarketDataService svc) : base(svc)
    {
        // Seed placeholder items so the UI shows loading state immediately
        for (int i = 0; i < DefaultPins.Length; i++)
        {
            PinnedItems.Add(new MarketItem
            {
                Id          = DefaultPins[i],
                Name        = DefaultPins[i],
                IsPinned    = true,
                PinnedOrder = i,
                IsLoading   = true,
            });
        }

        SeedFromCache();
    }

    protected override void OnDataRefreshed(IReadOnlyList<MarketItem> items)
    {
        LastRefreshed = DateTime.Now;
        var byId = items.ToDictionary(i => i.Id);

        // Ensure all default pins are initialised
        foreach (var (id, idx) in DefaultPins.Select((id, i) => (id, i)))
        {
            if (DataService.Cache.TryGetValue(id, out _)) continue;
            DataService.SetPinned(id, true, idx);
        }

        var pinned = items
            .Where(i => DefaultPins.Contains(i.Id))
            .OrderBy(i => Array.IndexOf(DefaultPins, i.Id))
            .ToList();

        // Also add user-pinned items not in defaults
        pinned.AddRange(items
            .Where(i => i.IsPinned && !DefaultPins.Contains(i.Id))
            .OrderBy(i => i.PinnedOrder));

        PinnedItems.Clear();
        foreach (var item in pinned)
            PinnedItems.Add(item);
    }

    public void SwapPins(int indexA, int indexB)
    {
        if (indexA < 0 || indexB < 0 || indexA >= PinnedItems.Count || indexB >= PinnedItems.Count) return;
        PinnedItems.Move(indexA, indexB);
        for (int i = 0; i < PinnedItems.Count; i++)
            PinnedItems[i].PinnedOrder = i;
    }
}
