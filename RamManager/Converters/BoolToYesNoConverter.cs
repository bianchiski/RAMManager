using System.Globalization;
using System.Windows.Data;

namespace RamManager.Converters;

/// <summary>
/// Converts a boolean to "Yes"/"No" string display.
/// </summary>
public class BoolToYesNoConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? "Yes" : "No";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string s && s.Equals("Yes", StringComparison.OrdinalIgnoreCase);
    }
}
