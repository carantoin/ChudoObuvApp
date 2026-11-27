using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ChudoObuvApp.Converters
{
    public class LowStockToBackgroundConverter : IValueConverter
    {
        private static readonly SolidColorBrush CriticalBrush =
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF8080"));

        private static readonly SolidColorBrush NormalBrush =
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFFF"));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isLowStock && isLowStock)
            {
                return CriticalBrush;
            }

            return NormalBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
