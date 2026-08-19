using System.Collections.ObjectModel;
using MarketPulse.Models;
using MarketPulse.Services;

namespace MarketPulse.ViewModels;

public partial class IranGoldViewModel : BaseViewModel
{
    public ObservableCollection<MarketItem> Items { get; } = [];

    public IranGoldViewModel(MarketDataService svc) : base(svc) => SeedFromCache();

    protected override void OnDataRefreshed(IReadOnlyList<MarketItem> items)
    {
        LastRefreshed = DateTime.Now;
        var fresh = items
            .Where(i => i.Category == ItemCategory.IranGold)
            .ToList();

        Items.Clear();
        foreach (var item in fresh) Items.Add(item);
        ApplySort();
    }

    protected override void ApplySort()
    {
        Func<MarketItem, object?> key = SortColumn switch
        {
            "Price"  => i => i.Price,
            "Change" => i => i.ChangePercent24h,
            "Symbol" => i => i.Symbol,
            _        => i => i.Name,
        };
        SortCollection(Items, key, SortAscending);
    }
}
