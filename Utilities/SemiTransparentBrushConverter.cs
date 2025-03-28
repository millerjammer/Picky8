using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Picky8.Utilities
{
    public class SemiTransparentBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var colorBrush = value as Brush;
            if (colorBrush is SolidColorBrush solidBrush)
            {
                Color color = solidBrush.Color;
                color.A = (byte)(color.A * 0.5);  // Set 50% transparency
                return new SolidColorBrush(color);
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }
    }
}
