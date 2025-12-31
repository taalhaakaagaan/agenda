using System;
using System.Globalization;
using System.Windows.Data;

namespace AgendaDesk.Infrastructure;

public class ActivityOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int count)
        {
            return Math.Clamp(0.2 + count * 0.12, 0.25, 1.0);
        }
        return 0.25;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
