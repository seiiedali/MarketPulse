using MarketPulse.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace MarketPulse.Views;

public sealed partial class IranGoldPage : Page
{
    public IranGoldViewModel ViewModel { get; } = new(App.DataService);

    public IranGoldPage()
    {
        InitializeComponent();
        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.LastRefreshed) && ViewModel.LastRefreshed != DateTime.MinValue)
                LastUpdatedText.Text = "Updated " + ViewModel.LastRefreshed.ToString("HH:mm:ss");
        };
    }
}
