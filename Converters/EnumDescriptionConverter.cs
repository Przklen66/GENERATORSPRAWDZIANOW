using System;
using System.Globalization;
using System.Windows.Data;
using Generator_sprawdzianów.Models;

namespace Generator_sprawdzianów.Converters
{
    public class AnswerLayoutDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AnswerLayout layout)
            {
                return layout switch
                {
                    AnswerLayout.OnePerLine => "Pytanie + każda odpowiedź w nowym wierszu",
                    AnswerLayout.TwoColumns => "Pytanie + odpowiedzi w dwóch kolumnach",

                    // ⭐ NOWY LAYOUT — MUSIAŁ BYĆ DODANY
                    AnswerLayout.InlineWithQuestion => "Pytanie + odpowiedzi w jednym wierszu",

                    AnswerLayout.Inline => "Same odpowiedzi w jednym wierszu",
                    AnswerLayout.InlineWithSeparator => "Same odpowiedzi w jednym wierszu z separatorem",
                    AnswerLayout.TrueFalseTable => "Zadanie typu 'prawda/fałsz'",
                    AnswerLayout.Matching => "Dopasowywanie (lewa + prawa kolumna)",
                    _ => value.ToString()
                };
            }

            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
