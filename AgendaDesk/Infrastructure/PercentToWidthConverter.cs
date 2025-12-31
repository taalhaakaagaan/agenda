using System;
using System.Globalization;
using System.Windows.Data;

namespace AgendaDesk.Infrastructure;

public class PercentToWidthConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2)
        {
            return 0d;
        }

        if (values[0] is double totalWidth && values[1] is double percent)
        {
            var clamped = Math.Clamp(percent, 0, 100) / 100d;
            return totalWidth * clamped;
        }

        return 0d;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
