using MarketPulse.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MarketPulse.Views;

public sealed partial class GoldPage : Page
{
    public GoldViewModel ViewModel { get; } = new(App.DataService);

    public GoldPage()
    {
        InitializeComponent();
        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.LastRefreshed) && ViewModel.LastRefreshed != DateTime.MinValue)
                LastUpdatedText.Text = "Updated " + ViewModel.LastRefreshed.ToString("HH:mm:ss");
            if (e.PropertyName == nameof(ViewModel.IsLoading))
                UpdateEmptyState();
        };
        ViewModel.Items.CollectionChanged += (_, _) => UpdateEmptyState();
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        bool hasItems = ViewModel.Items.Count > 0;
        if (hasItems)
        {
            EmptyState.Visibility = Visibility.Collapsed;
            return;
        }

        EmptyState.Visibility = Visibility.Visible;
        EmptyStateRing.Visibility = ViewModel.IsLoading ? Visibility.Visible : Visibility.Collapsed;
        EmptyStateText.Text = ViewModel.IsLoading ? "Fetching gold data…" : "No data available yet";
    }

    private void SortName_Click(object s, RoutedEventArgs e)   => Sort("Name");
    private void SortPrice_Click(object s, RoutedEventArgs e)  => Sort("Price");
    private void SortBubble_Click(object s, RoutedEventArgs e) => Sort("Bubble");
    private void SortChange_Click(object s, RoutedEventArgs e) => Sort("Change");

    private void Sort(string col)
    {
        ViewModel.Sort(col);
        UpdateSortIndicators(col);
    }

    private void UpdateSortIndicators(string col)
    {
        bool asc = ViewModel.SortAscending;
        string ind = asc ? " ▲" : " ▼";

        SortNameBtn.Content   = "Name"   + (col == "Name"   ? ind : " ↕");
        SortPriceBtn.Content  = "Price"  + (col == "Price"  ? ind : " ↕");
        SortBubbleBtn.Content = "Bubble" + (col == "Bubble" ? ind : " ↕");
        SortChangeBtn.Content = "24h %"  + (col == "Change" ? ind : " ↕");
    }
}
