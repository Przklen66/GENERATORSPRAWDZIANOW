using System;
using System.Globalization;
using System.Windows.Data;
using Generator_sprawdzianów.Models;

namespace Generator_sprawdzianów.Converters
{
    public class PdfElementToLabelConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is PdfElement el)
                return el.Label;

            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
