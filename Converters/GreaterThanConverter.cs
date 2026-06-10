using System;
using System.Globalization;
using System.Windows.Data;

namespace Generator_sprawdzianów.Converters
{
    public class GreaterThanConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 2 &&
                values[0] is int left &&
                values[1] is int right)
            {
                return left > right;
            }

            return false;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
