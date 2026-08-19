using MarketPulse.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace MarketPulse.Views;

public sealed partial class CommoditiesPage : Page
{
    public CommoditiesViewModel ViewModel { get; } = new(App.DataService);

    public CommoditiesPage()
    {
        InitializeComponent();
        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.LastRefreshed) && ViewModel.LastRefreshed != DateTime.MinValue)
                LastUpdatedText.Text = "Updated " + ViewModel.LastRefreshed.ToString("HH:mm:ss");
        };
    }
}
