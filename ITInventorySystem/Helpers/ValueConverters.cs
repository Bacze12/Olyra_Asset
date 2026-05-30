using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ITInventorySystem.Models;

namespace ITInventorySystem.Helpers;

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        bool boolValue = value is bool b && b;
        bool invert = parameter?.ToString() == "invert";
        if (invert) boolValue = !boolValue;
        return boolValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        return value is Visibility v && v == Visibility.Visible;
    }
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is bool boolValue)
        {
            return !boolValue;
        }

        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is bool boolValue)
        {
            return !boolValue;
        }

        return false;
    }
}

public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        bool hasValue = value != null && !(value is string s && string.IsNullOrEmpty(s));
        if (targetType == typeof(bool))
            return hasValue;
        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
        => throw new NotImplementedException();
}

public class EnumToStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value == null)
        {
            return parameter?.ToString() switch
            {
                "asset-categories" => "Todas las familias",
                "asset-statuses" => "Todos los estados",
                _ => "Todos"
            };
        }

        var type = value.GetType();
        if (!type.IsEnum) return value.ToString() ?? string.Empty;

        var fieldInfo = type.GetField(value.ToString() ?? string.Empty);
        var displayAttribute = fieldInfo?
            .GetCustomAttributes(typeof(DisplayAttribute), false)
            .FirstOrDefault() as DisplayAttribute;

        return displayAttribute?.Name ?? value.ToString() ?? string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
        => throw new NotImplementedException();
}

public class DateTimeToStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is DateTime dt)
        {
            return dt.ToString("yyyy-MM-dd");
        }

        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is string str && DateTime.TryParse(str, out var dt))
        {
            return dt;
        }

        return DateTime.MinValue;
    }
}

public class AssetStatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is not AssetStatus status)
            return new SolidColorBrush(Colors.Gray);

        return status switch
        {
            AssetStatus.Active => new SolidColorBrush(Color.FromRgb(46, 204, 113)),
            AssetStatus.Inactive => new SolidColorBrush(Color.FromRgb(149, 165, 166)),
            AssetStatus.UnderMaintenance => new SolidColorBrush(Color.FromRgb(243, 156, 18)),
            AssetStatus.Damaged => new SolidColorBrush(Color.FromRgb(231, 76, 60)),
            AssetStatus.Retired => new SolidColorBrush(Color.FromRgb(108, 117, 125)),
            AssetStatus.Lost => new SolidColorBrush(Color.FromRgb(189, 28, 28)),
            _ => new SolidColorBrush(Colors.Gray)
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        throw new NotImplementedException();
    }
}

public class AssetCategoryToIconConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is not AssetCategory category)
            return "[ ]";

        return category switch
        {
            AssetCategory.PC => "[PC]",
            AssetCategory.Laptop => "[NB]",
            AssetCategory.Printer => "[PRN]",
            AssetCategory.Monitor => "[MON]",
            AssetCategory.NetworkDevice => "[NET]",
            AssetCategory.Other => "[OTR]",
            _ => "[ ]"
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        throw new NotImplementedException();
    }
}

public class ZeroToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is int intValue)
        {
            return intValue == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        return Visibility.Visible;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        if (value is bool boolValue && boolValue)
        {
            return new SolidColorBrush(Color.FromRgb(79, 142, 247));
        }

        return new SolidColorBrush(Color.FromRgb(49, 49, 73));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
    {
        throw new NotImplementedException();
    }
}
