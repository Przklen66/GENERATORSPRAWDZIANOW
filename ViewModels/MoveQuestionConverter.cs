using System;
using System.Globalization;
using System.Windows.Data;

namespace Generator_sprawdzianów.ViewModels
{
    public class MoveQuestionConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // Na razie nic – ważne tylko, żeby typ istniał
            return null;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
