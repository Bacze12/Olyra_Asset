using System.Globalization;
using ITInventorySystem.Helpers;

namespace ITInventorySystem.Tablet.Converters;

public class EnumDisplayConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null)
        {
            return parameter?.ToString() switch
            {
                "asset-categories" => "Todas las familias",
                "asset-statuses" => "Todos los estados",
                _ => "-"
            };
        }

        return value is Enum enumValue
            ? EnumHelper.GetDisplayName(enumValue)
            : value.ToString() ?? string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
