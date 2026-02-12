using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace RamManager.Converters;

/// <summary>
/// Converts working set size in MB to a color brush:
/// Green &lt; 100 MB, Yellow &lt; 500 MB, Orange &lt; 1 GB, Red &gt;= 1 GB.
/// </summary>
public class MemoryToColorConverter : IValueConverter
{
    private static readonly SolidColorBrush GreenBrush = new(Color.FromRgb(76, 175, 80));
    private static readonly SolidColorBrush YellowBrush = new(Color.FromRgb(255, 235, 59));
    private static readonly SolidColorBrush OrangeBrush = new(Color.FromRgb(255, 152, 0));
    private static readonly SolidColorBrush RedBrush = new(Color.FromRgb(244, 67, 54));
    private static readonly SolidColorBrush DefaultBrush = new(Colors.Transparent);

    static MemoryToColorConverter()
    {
        GreenBrush.Freeze();
        YellowBrush.Freeze();
        OrangeBrush.Freeze();
        RedBrush.Freeze();
        DefaultBrush.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double mb)
        {
            return mb switch
            {
                < 100 => GreenBrush,
                < 500 => YellowBrush,
                < 1000 => OrangeBrush,
                _ => RedBrush
            };
        }
        return DefaultBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
