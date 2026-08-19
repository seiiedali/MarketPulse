using System.Collections.ObjectModel;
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
        if (prop?.GetValue(vm) is System.Collections.IEnumerable items)
            self.ItemList.ItemsSource = items;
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
