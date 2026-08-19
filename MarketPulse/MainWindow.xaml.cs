using MarketPulse.Helpers;
using MarketPulse.Views;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace MarketPulse;

public sealed partial class MainWindow : Window
{
    private TrayHelper? _tray;

    public MainWindow()
    {
        InitializeComponent();
        ApplyMica();
        SetupTray();

        // Select Dashboard by default
        NavView.SelectedItem = NavView.MenuItems[0];
        ContentFrame.Navigate(typeof(DashboardPage));

        ExtendsContentIntoTitleBar = true;
        AppWindow.TitleBar.PreferredHeightOption = Microsoft.UI.Windowing.TitleBarHeightOption.Tall;

        Closed += OnClosed;
    }

    private void ApplyMica()
    {
        if (MicaController.IsSupported())
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
        else if (DesktopAcrylicController.IsSupported())
            SystemBackdrop = new DesktopAcrylicBackdrop();
    }

    private void SetupTray()
    {
        _tray = new TrayHelper(ShowFromTray);
    }

    private void ShowFromTray()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            AppWindow.Show();
            AppWindow.MoveInZOrderAtTop();
        });
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item) return;
        var tag = item.Tag?.ToString();
        var pageType = tag switch
        {
            "Dashboard"   => typeof(DashboardPage),
            "Commodities" => typeof(CommoditiesPage),
            "Crypto"      => typeof(CryptoPage),
            "Currencies"  => typeof(CurrenciesPage),
            "IranGold"    => typeof(IranGoldPage),
            _             => typeof(DashboardPage),
        };
        if (ContentFrame.CurrentSourcePageType != pageType)
            ContentFrame.Navigate(pageType);

        NavView.Header = item.Content;
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        // Hide to tray, don't actually close
        args.Handled = true;
        AppWindow.Hide();
    }
}
