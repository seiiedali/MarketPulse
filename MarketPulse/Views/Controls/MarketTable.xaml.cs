using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using MarketPulse.Models;
using MarketPulse.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MarketPulse.Views.Controls;

public sealed partial class MarketTable : UserControl
{
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(nameof(ViewModel), typeof(BaseViewModel),
            typeof(MarketTable), new PropertyMetadata(null, OnVmChanged));

    public BaseViewModel? ViewModel
    {
        get => (BaseViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    public MarketTable() => InitializeComponent();

    private static void OnVmChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not MarketTable self || e.NewValue is not BaseViewModel vm) return;
        // Bind the ListView's source to the ViewModel's Items collection via reflection
        // (Each concrete VM exposes Items as ObservableCollection<MarketItem>)
        var prop = vm.GetType().GetProperty("Items");
        var items = prop?.GetValue(vm) as System.Collections.IEnumerable;
        if (items is not null)
            self.ItemList.ItemsSource = items;

        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(BaseViewModel.IsLoading))
                self.UpdateEmptyState();
        };
        if (items is INotifyCollectionChanged incc)
            incc.CollectionChanged += (_, _) => self.UpdateEmptyState();

        self.UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        bool hasItems = ItemList.ItemsSource is System.Collections.ICollection { Count: > 0 };
        if (hasItems)
        {
            EmptyState.Visibility = Visibility.Collapsed;
            return;
        }

        EmptyState.Visibility = Visibility.Visible;
        bool loading = ViewModel?.IsLoading ?? false;
        EmptyStateRing.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
        EmptyStateText.Text = loading ? "Fetching market data…" : "No data available yet";
    }

    private void SortName_Click(object s, RoutedEventArgs e)   => Sort("Name");
    private void SortPrice_Click(object s, RoutedEventArgs e)  => Sort("Price");
    private void SortChange_Click(object s, RoutedEventArgs e) => Sort("Change");
    private void SortPct_Click(object s, RoutedEventArgs e)    => Sort("Change");

    private void Sort(string col)
    {
        ViewModel?.Sort(col);
        UpdateSortIndicators(col);
    }

    private void UpdateSortIndicators(string col)
    {
        bool asc = ViewModel?.SortAscending ?? true;
        string asc_ind = asc ? " ▲" : " ▼";

        SortNameBtn.Content   = "Name"   + (col == "Name"   ? asc_ind : " ↕");
        SortPriceBtn.Content  = "Price"  + (col == "Price"  ? asc_ind : " ↕");
        SortChangeBtn.Content = "24h Chg"+ (col == "Change" ? asc_ind : " ↕");
        SortPctBtn.Content    = "%"      + (col == "Change" ? asc_ind : " ↕");
    }
}
