using System.Globalization;
using System.Windows.Media;
using RamManager.Converters;
using Xunit;

namespace RamManager.Tests;

public class ConverterTests
{
    private readonly MemoryToColorConverter _converter = new();

    [Theory]
    [InlineData(0, 76, 175, 80)]       // Green
    [InlineData(50, 76, 175, 80)]      // Green
    [InlineData(99.9, 76, 175, 80)]    // Green
    [InlineData(100, 255, 235, 59)]    // Yellow (exactly 100)
    [InlineData(250, 255, 235, 59)]    // Yellow
    [InlineData(499.9, 255, 235, 59)]  // Yellow
    [InlineData(500, 255, 152, 0)]     // Orange (exactly 500)
    [InlineData(750, 255, 152, 0)]     // Orange
    [InlineData(999.9, 255, 152, 0)]   // Orange
    [InlineData(1000, 244, 67, 54)]    // Red (exactly 1000)
    [InlineData(5000, 244, 67, 54)]    // Red
    public void Convert_ReturnsCorrectColor(double mb, byte r, byte g, byte b)
    {
        var result = _converter.Convert(mb, typeof(SolidColorBrush), null!, CultureInfo.InvariantCulture);

        Assert.IsType<SolidColorBrush>(result);
        var brush = (SolidColorBrush)result;
        Assert.Equal(r, brush.Color.R);
        Assert.Equal(g, brush.Color.G);
        Assert.Equal(b, brush.Color.B);
    }

    [Fact]
    public void Convert_InvalidInput_ReturnsTransparentBrush()
    {
        var result = _converter.Convert("not a double", typeof(SolidColorBrush), null!, CultureInfo.InvariantCulture);

        Assert.IsType<SolidColorBrush>(result);
        var brush = (SolidColorBrush)result;
        Assert.Equal(Colors.Transparent, brush.Color);
    }
}
