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
    private bool _isExiting;

    public MainWindow()
    {
        InitializeComponent();
        ApplyMica();
        ApplyIcon();
        SetupTray();

        // Select Dashboard by default
        NavView.SelectedItem = NavView.MenuItems[0];
        ContentFrame.Navigate(typeof(DashboardPage));

        ExtendsContentIntoTitleBar = true;
        AppWindow.TitleBar.PreferredHeightOption = Microsoft.UI.Windowing.TitleBarHeightOption.Tall;

        Closed += OnClosed;
    }

    private void ApplyIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
            AppWindow.SetIcon(iconPath);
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
        _tray = new TrayHelper(ShowFromTray, ExitFromTray);
    }

    private void ShowFromTray()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            AppWindow.Show();
            AppWindow.MoveInZOrderAtTop();
        });
    }

    private void ExitFromTray()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            _isExiting = true;
            _tray?.Dispose();
            Application.Current.Exit();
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
            "Gold"        => typeof(GoldPage),
            "Sources"     => typeof(SourcesPage),
            _             => typeof(DashboardPage),
        };
        if (ContentFrame.CurrentSourcePageType != pageType)
            ContentFrame.Navigate(pageType);

        NavView.Header = item.Content;
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        if (_isExiting)
        {
            _tray?.Dispose();
            return;
        }

        // Hide to tray, don't actually close
        args.Handled = true;
        AppWindow.Hide();
    }
}
