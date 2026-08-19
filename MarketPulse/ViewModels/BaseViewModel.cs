using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarketPulse.Models;
using MarketPulse.Services;
using Microsoft.UI.Dispatching;

namespace MarketPulse.ViewModels;

public abstract partial class BaseViewModel : ObservableObject
{
    protected readonly MarketDataService DataService;
    private readonly DispatcherQueue? _dispatcher;

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private DateTime _lastRefreshed;
    [ObservableProperty] private string _sortColumn  = "Name";
    [ObservableProperty] private bool   _sortAscending = true;

    protected BaseViewModel(MarketDataService svc)
    {
        DataService  = svc;
        _dispatcher  = DispatcherQueue.GetForCurrentThread();

        // Timer fires on thread-pool; marshal to UI thread before touching collections
        svc.LoadingChanged += v     => _dispatcher?.TryEnqueue(() => IsLoading = v);
        svc.DataRefreshed  += items => _dispatcher?.TryEnqueue(() => OnDataRefreshed(items));
    }

    protected abstract void OnDataRefreshed(IReadOnlyList<MarketItem> items);

    // Call at the end of a derived constructor (after its Items collection is
    // initialized) so a tab shows whatever data is already cached instead of
    // sitting empty until the next timer-driven refresh.
    protected void SeedFromCache()
    {
        if (DataService.Cache.Count > 0)
            OnDataRefreshed([.. DataService.Cache.Values]);
    }

    [RelayCommand]
    public async Task RefreshAsync() => await DataService.RefreshAsync();

    protected void SortCollection<T>(ObservableCollection<T> col,
        Func<T, object?> keySelector, bool ascending)
    {
        var sorted = ascending
            ? col.OrderBy(keySelector).ToList()
            : col.OrderByDescending(keySelector).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            var cur = col.IndexOf(sorted[i]);
            if (cur != i) col.Move(cur, i);
        }
    }

    public void Sort(string column)
    {
        if (SortColumn == column)
            SortAscending = !SortAscending;
        else
        {
            SortColumn    = column;
            SortAscending = true;
        }
        ApplySort();
    }

    protected virtual void ApplySort() { }
}
