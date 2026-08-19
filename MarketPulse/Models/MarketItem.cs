using CommunityToolkit.Mvvm.ComponentModel;

namespace MarketPulse.Models;

public enum ItemCategory { Commodity, Crypto, CurrencyToToman, IranGold }

public partial class MarketItem : ObservableObject
{
    public string Id        { get; init; } = "";
    public string Name      { get; init; } = "";
    public string Symbol    { get; init; } = "";
    public string Currency  { get; init; } = "USD";
    public ItemCategory Category { get; init; }
    public bool IsPinnedDefault  { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedPrice))]
    [NotifyPropertyChangedFor(nameof(FormattedChange))]
    [NotifyPropertyChangedFor(nameof(IsPositive))]
    private decimal _price;

    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(FormattedPrice));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedChange))]
    private decimal _change24h;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedChange))]
    [NotifyPropertyChangedFor(nameof(IsPositive))]
    private decimal _changePercent24h;
    [ObservableProperty] private SourceInfo _source = SourceInfo.Cached;
    [ObservableProperty] private DateTime _lastUpdated = DateTime.MinValue;
    [ObservableProperty] private bool _isPinned;
    [ObservableProperty] private int _pinnedOrder;
    [ObservableProperty] private bool _isLoading;

    public string FormattedPrice
    {
        get
        {
            if (IsLoading && Price == 0) return "···";
            return Currency switch
            {
                "TMN" => Price.ToString("N0") + " تومان",
                "USD" => "$" + (Price >= 1000 ? Price.ToString("N2") : Price.ToString("N4")),
                _     => Price.ToString("N2") + " " + Currency
            };
        }
    }

    public string FormattedChange =>
        (ChangePercent24h >= 0 ? "+" : "") + ChangePercent24h.ToString("F2") + "%";

    public bool IsPositive => ChangePercent24h >= 0;
}
