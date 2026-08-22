using MarketPulse.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MarketPulse.Views;

public sealed partial class SourcesPage : Page
{
    public SourcesViewModel ViewModel { get; } = new(App.DataService);

    public SourcesPage() => InitializeComponent();

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is SourceRowViewModel row)
            ViewModel.MoveUp(row);
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is SourceRowViewModel row)
            ViewModel.MoveDown(row);
    }
}
