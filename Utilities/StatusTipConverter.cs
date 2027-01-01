using System.Globalization;
using System.Windows.Data;

namespace Picky8.Utilities
{
    public class StatusTipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string? text = value as string;
            return string.IsNullOrWhiteSpace(text) ? "Status unavailable" : text;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
