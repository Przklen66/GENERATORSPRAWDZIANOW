using System;
using System.Globalization;
using System.Windows.Data;
using Generator_sprawdzianów.Models;

namespace Generator_sprawdzianów.Converters
{
    public class TextAlignmentDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TextAlignmentOption a)
            {
                return a switch
                {
                    TextAlignmentOption.Left => "Do lewej",
                    TextAlignmentOption.Center => "Wyśrodkowane",
                    TextAlignmentOption.Right => "Do prawej",
                    _ => value.ToString()
                };
            }

            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
