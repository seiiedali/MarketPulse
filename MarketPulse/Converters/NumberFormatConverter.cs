using Microsoft.UI.Xaml.Data;

namespace MarketPulse.Converters;

public class NumberFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is decimal d)
        {
            if (d >= 1_000_000_000) return (d / 1_000_000_000m).ToString("F2") + "B";
            if (d >= 1_000_000)     return (d / 1_000_000m).ToString("F2") + "M";
            if (d >= 1_000)         return d.ToString("N2");
            if (d >= 1)             return d.ToString("F4");
            return d.ToString("F6");
        }
        return "—";
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}

public class TomanFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is decimal d && d > 0)
            return d.ToString("N0");
        return "—";
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}
