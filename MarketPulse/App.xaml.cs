using MarketPulse.Services;
using Microsoft.UI.Xaml;

namespace MarketPulse;

public partial class App : Application
{
    public static MarketDataService DataService { get; } = new();
    public static MainWindow?       Window      { get; private set; }

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Window = new MainWindow();
        Window.Activate();
    }
}
