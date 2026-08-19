using MarketPulse.Models;
using Microsoft.UI;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace MarketPulse.Converters;

public class SourceColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var hex = value switch
        {
            SourceInfo si => si.HexColor,
            string s       => s,
            _              => "#888888"
        };
        return new SolidColorBrush(ParseHex(hex));
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();

    public static Color ParseHex(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            return Color.FromArgb(255,
                System.Convert.ToByte(hex[..2], 16),
                System.Convert.ToByte(hex[2..4], 16),
                System.Convert.ToByte(hex[4..6], 16));
        }
        return Colors.Gray;
    }
}
