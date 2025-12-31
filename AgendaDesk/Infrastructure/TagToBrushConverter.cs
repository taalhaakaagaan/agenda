using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using AgendaDesk.Models;

namespace AgendaDesk.Infrastructure;

public class TagToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Work = new(Color.FromRgb(74, 222, 128));
    private static readonly SolidColorBrush Focus = new(Color.FromRgb(96, 165, 250));
    private static readonly SolidColorBrush Self = new(Color.FromRgb(247, 174, 248));
    private static readonly SolidColorBrush Growth = new(Color.FromRgb(255, 181, 69));
    private static readonly SolidColorBrush DefaultBrush = new(Color.FromRgb(7, 196, 195));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            AgendaTag tag when tag == AgendaTag.Spor => Work,
            AgendaTag tag when tag == AgendaTag.Uyku => Focus,
            AgendaTag tag when tag == AgendaTag.Mola => Self,
            AgendaTag tag when tag == AgendaTag.YemekMolasi => Growth,
            AgendaTag tag when tag == AgendaTag.AkademikCalisma => System.Windows.Media.Brushes.MediumPurple,
            AgendaTag tag when tag == AgendaTag.OzelCalisma => System.Windows.Media.Brushes.Orange,
            AgendaTag tag when tag == AgendaTag.OzelAktivite => System.Windows.Media.Brushes.DeepPink,
            _ => DefaultBrush
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
