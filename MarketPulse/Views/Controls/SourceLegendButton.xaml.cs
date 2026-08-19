using MarketPulse.Models;
using Microsoft.UI.Xaml.Controls;

namespace MarketPulse.Views.Controls;

public sealed partial class SourceLegendButton : UserControl
{
    public SourceLegendButton()
    {
        InitializeComponent();
        LegendList.ItemsSource = SourceInfo.All;
    }
}
