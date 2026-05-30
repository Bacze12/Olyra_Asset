using System.Globalization;

namespace ITInventorySystem.Tablet.Converters;

public class PercentageToProgressConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double doubleValue)
        {
            return Math.Clamp(doubleValue / 100d, 0d, 1d);
        }

        if (value is int intValue)
        {
            return Math.Clamp(intValue / 100d, 0d, 1d);
        }

        return 0d;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
