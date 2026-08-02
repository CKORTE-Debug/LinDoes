using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LinDoes.MigrationAssistant.Desktop;

public sealed class NullOrEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Failure-message visibility conversion is one-way.");
}
